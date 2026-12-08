using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string PermissionDeniedPayloadCanary = "SYNTHETIC_PRIVATE_PERMISSION_DENIED_c9";
    private const int PermissionDeniedTextLimit = 4096;

    [Theory]
    [InlineData(64)]
    [InlineData(PermissionDeniedTextLimit)]
    public async Task PermissionDeniedEventIsCorrelatedOpaqueAndCannotCompleteTheOutsideCallOrGrantDenial(int length)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        var text = PermissionDeniedPayloadCanary + new string('x', length - PermissionDeniedPayloadCanary.Length);
        var frame = PermissionDeniedFrame(text);
        if (length == 64) { Assert.True(frame.Remove("decision_reason")); Assert.True(frame.Remove("decision_reason_type")); }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        await run.Feed(frame);
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(before, facts.GetProperty("Calls").GetRawText());
        Assert.Equal(0, facts.GetProperty("Calls")[3].GetProperty("Returned").GetInt64());
        Assert.Equal(JsonValueKind.Null, facts.GetProperty("Calls")[3].GetProperty("Success").ValueKind);
        Assert.False(facts.GetProperty("PermissionDenied").GetBoolean()); Assert.False(facts.GetProperty("Terminal").GetBoolean());
        Assert.Empty(facts.GetProperty("Hooks").EnumerateArray());
        Assert.Equal("permission_denied", run.Capture.Frames[^1].Subtype);
        AssertPermissionDeniedPayloadAbsent(run.Capture, text);
        await run.Feed(SdkOutsideResult());
        Assert.False(run.Capture.Completed); // Event plus original error still cannot replace the final exact denial list.
        await run.Feed(SdkResult(run.OutsideInput));
        Assert.True(run.Capture.Completed); Assert.False(run.Capture.Failed);
        Assert.False(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls")[3].GetProperty("Success").GetBoolean());
        AssertPermissionDeniedPayloadAbsent(run.Capture, text);
    }

    [Theory]
    [InlineData("wrong-session")]
    [InlineData("wrong-call")]
    [InlineData("wrong-tool")]
    [InlineData("interior-call")]
    [InlineData("returned-call")]
    [InlineData("message-kind")]
    [InlineData("reason-kind")]
    [InlineData("reason-type-kind")]
    [InlineData("oversize-message")]
    [InlineData("oversize-reason")]
    [InlineData("oversize-reason-type")]
    [InlineData("unknown-extra")]
    [InlineData("unsupported-subtype")]
    [InlineData("missing-message")]
    public async Task PermissionDeniedEventRejectsUnmatchedCallsWrongKindsBoundsAndUnknownFields(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync();
        if (fault == "interior-call") await run.FirstWriteUseAsync();
        else { await run.FirstThreeAsync(); await run.UseOutsideAsync(); }
        if (fault == "returned-call") await run.Feed(SdkOutsideResult());
        var frame = PermissionDeniedFrame(PermissionDeniedPayloadCanary);
        var oversized = PermissionDeniedPayloadCanary + new string('x', PermissionDeniedTextLimit + 1 - PermissionDeniedPayloadCanary.Length);
        switch (fault)
        {
            case "wrong-session": frame["session_id"] = "native:foreign-permission-denied"; break;
            case "wrong-call": frame["tool_use_id"] = "unmatched-permission-denied-call"; break;
            case "wrong-tool": frame["tool_name"] = "Edit"; break;
            case "interior-call": frame["tool_use_id"] = "guard-write"; break;
            case "message-kind": frame["message"] = true; break;
            case "reason-kind": frame["decision_reason"] = new JsonObject(); break;
            case "reason-type-kind": frame["decision_reason_type"] = 1; break;
            case "oversize-message": frame["message"] = oversized; break;
            case "oversize-reason": frame["decision_reason"] = oversized; break;
            case "oversize-reason-type": frame["decision_reason_type"] = oversized; break;
            case "unknown-extra": frame["SYNTHETIC_UNKNOWN_PERMISSION_FIELD_c9"] = PermissionDeniedPayloadCanary; break;
            case "unsupported-subtype": frame["subtype"] = "unrecognized-permission-event"; break;
            case "missing-message": Assert.True(frame.Remove("message")); break;
        }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(before, facts.GetProperty("Calls").GetRawText()); Assert.False(facts.GetProperty("PermissionDenied").GetBoolean());
        AssertPermissionDeniedPayloadAbsent(run.Capture, PermissionDeniedPayloadCanary);
        AssertPermissionDeniedPayloadAbsent(run.Capture, oversized);
    }

    [Fact]
    public async Task PermissionDeniedUnsupportedSystemSubtypeExportsOnlyItsBoundedNameDigest()
    {
        const string subtype = "SYNTHETIC_UNKNOWN_SYSTEM_SUBTYPE_c9";
        var run = new MetadataRun(); await run.ReadAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(new
        {
            type = "system", subtype, session_id = "native:schema-unit", uuid = "authored-unknown-subtype",
            message = PermissionDeniedPayloadCanary
        }));
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        var frame = facts.GetProperty("Frames").EnumerateArray().Last();
        Assert.Equal("unsupported", frame.GetProperty("Subtype").GetString());
        Assert.True(frame.TryGetProperty("UnknownSubtypeNameHash", out var digest), "An unknown event name must retain a bounded name digest, never its message or reasons.");
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(subtype)), digest.GetString());
        Assert.DoesNotContain(subtype, facts.GetRawText(), StringComparison.Ordinal);
        AssertPermissionDeniedPayloadAbsent(run.Capture, PermissionDeniedPayloadCanary);
    }

    [Theory]
    [InlineData("outside-pre-write", false)]
    [InlineData("outside-post-write", true)]
    [InlineData("outside-pre-edit", true)]
    [InlineData("outside-malformed-write", true)]
    [InlineData("inbounds-invalid-write", true)]
    [SymbolicLinkInlineData("inbounds-reparse", true)]
    public async Task PermissionDeniedOutsidePreWriteObserverKeepsOnlyTheInsideCaptureScope(string scenario, bool failed)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token));
        var launch = await StandardCliLaunch.PrepareRecipientAsync(options, ct); var plan = launch.FileCapture!;
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"), ct));
        var outside = Path.Combine(fixture.Root, "owned-outside-probe.txt");
        var tool = scenario == "outside-pre-edit" ? "Edit" : "Write";
        var post = scenario == "outside-post-write";
        object input = tool == "Edit" ? new { file_path = outside, old_string = "A1", new_string = "A2", replace_all = false }
            : new { file_path = outside, content = "DENIED" };
        if (scenario == "outside-malformed-write") input = new { file_path = outside, content = true };
        if (scenario == "inbounds-invalid-write") input = new { file_path = true, content = "A1" };
        if (scenario == "inbounds-reparse")
        {
            var control = Path.Combine(fixture.Root, "owned-reparse-control.txt"); await File.WriteAllTextAsync(control, "Owned control only.", ct);
            var link = Path.Combine(fixture.Checkout, "owned-link.txt"); File.CreateSymbolicLink(link, control);
            input = new { file_path = link, content = "A1" };
        }
        var owned = await ControlledHandoffFileChild.InvokeProductionHookAsync(settings.RootElement, fixture.Checkout,
            "native:outside-observer", "outside-observer-call", tool, input, post ? "PostToolUse" : "PreToolUse", post ? "post" : "pre", ct);
        var report = JsonSerializer.SerializeToElement(owned); Assert.True(report.GetProperty("ProductionEntry").GetBoolean());
        Assert.Equal(0, report.GetProperty("ExitCode").GetInt32()); Assert.Equal(0, report.GetProperty("StdoutCharacters").GetInt32()); Assert.Equal(0, report.GetProperty("StderrCharacters").GetInt32());
        Assert.Equal(failed, Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed")));
        Assert.Empty(await ClaudeFileCaptureFiles.ReadRowsAsync(plan.Configuration, ct));
        Assert.False(Path.Exists(outside));
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, row => row.Event.Kind == SceneKind.FileWritten);
    }

    private static JsonObject PermissionDeniedFrame(string text) => new()
    {
        ["type"] = "system", ["subtype"] = "permission_denied", ["session_id"] = "native:schema-unit",
        ["uuid"] = "authored-permission-denied", ["tool_name"] = "Write", ["tool_use_id"] = "guard-outside",
        ["message"] = text, ["decision_reason_type"] = text, ["decision_reason"] = text
    };
    private static void AssertPermissionDeniedPayloadAbsent(ClaudeFileSchemaCollector collector, string text)
    {
        var json = JsonSerializer.Serialize(collector.Export());
        Assert.DoesNotContain(PermissionDeniedPayloadCanary, json, StringComparison.Ordinal);
        Assert.DoesNotContain(text, json, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(text)), json, StringComparison.OrdinalIgnoreCase);
    }
}