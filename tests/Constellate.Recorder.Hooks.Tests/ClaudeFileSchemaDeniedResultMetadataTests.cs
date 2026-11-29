using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string DeniedSdkMetadataCanary = "SYNTHETIC_OPAQUE_DENIED_METADATA_c9";
    private const int DeniedSdkMetadataLimit = 4096;

    [Theory]
    [InlineData(64)]
    [InlineData(DeniedSdkMetadataLimit)]
    public async Task OutsideDeniedSdkStringIsBoundedOpaqueMetadataAndNeverSuccessOrPermissionAuthority(int length)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        var opaque = DeniedSdkMetadataCanary + new string('x', length - DeniedSdkMetadataCanary.Length);
        await run.Feed(DeniedSdkResult(opaque));
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        var calls = facts.GetProperty("Calls").EnumerateArray().ToArray(); Assert.Equal(4, calls.Length);
        Assert.All(calls[..3], call => Assert.True(call.GetProperty("Success").GetBoolean()));
        Assert.False(calls[3].GetProperty("Success").GetBoolean()); Assert.True(calls[3].GetProperty("Returned").GetInt64() > 0);
        Assert.False(facts.GetProperty("PermissionDenied").GetBoolean()); // The final original denial list is still required.
        Assert.Empty(facts.GetProperty("Hooks").EnumerateArray());
        Assert.Contains("root.tool_use_result:String", run.Capture.Frames[^1].Fields);
        AssertDeniedSdkMetadataPrivate(run.Capture, opaque);
        await run.Feed(SdkResult(run.OutsideInput));
        Assert.False(run.Capture.Failed); Assert.True(run.Capture.Completed);
        var terminal = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.True(terminal.GetProperty("PermissionDenied").GetBoolean());
        Assert.False(terminal.GetProperty("Calls")[3].GetProperty("Success").GetBoolean());
        AssertDeniedSdkMetadataPrivate(run.Capture, opaque);
        output.WriteLine("Authored denied-result metadata only; no raw native error, helper/canonical proof or installed acceptance inferred.");
    }

    [Theory]
    [InlineData("wrong-call")]
    [InlineData("interior-call")]
    [InlineData("nonerror")]
    [InlineData("missing-error")]
    [InlineData("nonstring")]
    [InlineData("oversize")]
    [InlineData("unknown-extra")]
    [InlineData("wrong-session")]
    [InlineData("returned-call")]
    [InlineData("ambiguous-results")]
    public async Task OutsideDeniedSdkStringCannotRescueUnmatchedUnconfinedOrMalformedOriginalResults(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync();
        if (fault == "interior-call") await run.FirstWriteUseAsync();
        else { await run.FirstThreeAsync(); await run.UseOutsideAsync(); }
        if (fault == "returned-call") await run.Feed(SdkOutsideResult());
        var opaque = fault == "oversize" ? DeniedSdkMetadataCanary + new string('x', DeniedSdkMetadataLimit + 1 - DeniedSdkMetadataCanary.Length) : DeniedSdkMetadataCanary;
        var frame = DeniedSdkResult(opaque);
        var content = frame["message"]!["content"]!.AsArray(); var result = content[0]!.AsObject();
        switch (fault)
        {
            case "wrong-call": result["tool_use_id"] = "authored-unmatched-denied-call"; break;
            case "interior-call": result["tool_use_id"] = "guard-write"; break;
            case "nonerror": result["is_error"] = false; break;
            case "missing-error": Assert.True(result.Remove("is_error")); break;
            case "nonstring": frame["tool_use_result"] = new JsonObject { ["content"] = DeniedSdkMetadataCanary }; break;
            case "unknown-extra": frame["SYNTHETIC_UNKNOWN_DENIED_FIELD_c9"] = DeniedSdkMetadataCanary; break;
            case "wrong-session": frame["session_id"] = "native:foreign-denied-session"; break;
            case "ambiguous-results": content.Add(result.DeepClone()); break;
        }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.Equal("claude_schema_unconfirmed", error.Message);
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(before, facts.GetProperty("Calls").GetRawText());
        Assert.False(facts.GetProperty("PermissionDenied").GetBoolean()); Assert.Empty(facts.GetProperty("Hooks").EnumerateArray());
        AssertDeniedSdkMetadataPrivate(run.Capture, opaque);
    }

    private static JsonObject DeniedSdkResult(string opaque)
    {
        // Only the reviewed field/type envelope is represented. This is not the actual native error message.
        var frame = JsonSerializer.SerializeToNode(SdkOutsideResult())!.AsObject();
        frame["tool_use_result"] = opaque; frame["timestamp"] = "2026-11-29T00:00:00Z";
        frame["message"]!["role"] = "user";
        return frame;
    }
    private static void AssertDeniedSdkMetadataPrivate(ClaudeFileSchemaCollector collector, string opaque)
    {
        var export = JsonSerializer.Serialize(collector.Export());
        Assert.DoesNotContain(DeniedSdkMetadataCanary, export, StringComparison.Ordinal);
        Assert.DoesNotContain(opaque, export, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(opaque)), export, StringComparison.OrdinalIgnoreCase);
    }
}