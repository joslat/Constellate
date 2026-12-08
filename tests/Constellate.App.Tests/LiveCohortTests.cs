using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Shared;
using Microsoft.Win32.SafeHandles;
using Xunit;

namespace Constellate.App.Tests;

public sealed class LiveCohortTests(ITestOutputHelper diagnostics)
{
    [Theory]
    [InlineData("opt-in")]
    [InlineData("duplicate")]
    [InlineData("workspace")]
    [InlineData("copilot")]
    [InlineData("conflict")]
    [InlineData("binary")]
    [InlineData("unknown")]
    public void CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var args = Arguments(paths);
        switch (fault)
        {
            case "opt-in": args.Remove("--allow-actual-model"); break;
            case "duplicate": args.Add("--allow-actual-model"); break;
            case "workspace": args.AddRange(["--workspace", paths.Root]); break;
            case "copilot": args[args.IndexOf("claude-code")] = "copilot"; break;
            case "conflict": args.Add("--verify-live-startup"); break;
            case "binary": args[args.IndexOf("--relate-binary") + 1] = "relative"; break;
            default: args.Add("--fake-coding"); break;
        }
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(args.ToArray()));
        Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Root));
    }

    [Fact]
    public void CohortOptInDoesNotAlterOrdinaryStartupOrReplay()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var cohort = AppLaunchOptions.Parse(Arguments(paths).ToArray());
        Assert.Equal(AppLaunchMode.RunLiveCohort, cohort.Mode); Assert.True(cohort.AllowActualModel);
        var startup = AppLaunchOptions.Parse(["--verify-live-startup", "--dotnet", paths.Options.DotnetPath]);
        Assert.Equal(AppLaunchMode.VerifyLiveStartup, startup.Mode); Assert.False(startup.AllowActualModel);
        Assert.Equal(AppLaunchMode.Replay, AppLaunchOptions.Parse([]).Mode);
        Assert.Throws<ArgumentException>(() => { _ = LiveCohortRun.RunAsync(cohort.Live!, false, TextWriter.Null, TestContext.Current.CancellationToken); });
        Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Root));
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("extra")]
    [InlineData("stage")]
    [InlineData("nonce")]
    [InlineData("digest")]
    [InlineData("oversized")]
    [InlineData("utf8")]
    [InlineData("type")]
    public void ExactCommandShapeRejectsAdverseInput(string fault)
    {
        var expected = new Dictionary<string, string> { ["run"] = "r", ["stage"] = "run-baseline", ["nonce"] = "n", ["action"] = "run-baseline", ["importerDigest"] = "i", ["controlDigest"] = "c" };
        var changed = new Dictionary<string, string>(expected);
        if (fault == "extra") changed.Add("path", "replacement.cs");
        if (fault is "stage" or "nonce") changed[fault] = "wrong";
        if (fault == "digest") changed["importerDigest"] = "wrong";
        var json = JsonSerializer.Serialize(changed);
        if (fault == "duplicate") json = "{\"run\":\"r\"," + json[1..];
        if (fault == "type") json = json.Replace("\"nonce\":\"n\"", "\"nonce\":true", StringComparison.Ordinal);
        var bytes = fault == "oversized" ? new byte[LiveCohortControl.MaxCommandBytes + 1] : fault == "utf8" ? [byte.MaxValue] : Encoding.UTF8.GetBytes(json);
        var error = Record.Exception(() => LiveCohortControl.Decode(bytes, expected, false));
        Assert.NotNull(error); Assert.True(error is InvalidDataException or JsonException or DecoderFallbackException);
    }

    [Fact]
    public async Task FutureAndNonFileCommandsFailClosedAndAcceptedBytesCannotBeOverwritten()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using (var control = new LiveCohortControl(paths.Root))
        {
            await LiveCohortControl.PublishAsync(Path.Combine(control.DirectoryPath, "02-run-baseline.command.json"), "{}"u8.ToArray(), TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<InvalidDataException>(() => control.WaitAsync("start", null, TestContext.Current.CancellationToken));
        }
        var second = Path.Combine(paths.Root, "second"); Directory.CreateDirectory(second);
        await using (var control = new LiveCohortControl(second))
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var wait = control.WaitAsync("start", null, cancellation.Token);
            try
            {
                var request = await RequestAsync(second, "01-start", wait);
                Directory.CreateDirectory(request.Replace(".request.json", ".command.json", StringComparison.Ordinal));
                await Assert.ThrowsAsync<InvalidDataException>(() => wait);
            }
            finally { cancellation.Cancel(); try { await wait; } catch (InvalidDataException) { } catch (OperationCanceledException) { } }
        }
        var third = Path.Combine(paths.Root, "third"); Directory.CreateDirectory(third);
        await using (var control = new LiveCohortControl(third))
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var wait = control.WaitAsync("start", null, cancellation.Token);
            try
            {
                var request = await RequestAsync(third, "01-start", wait);
                var command = await CommandAsync(request);
                await wait;
                Assert.Equal(await File.ReadAllBytesAsync(command, TestContext.Current.CancellationToken),
                    await File.ReadAllBytesAsync(request.Replace(".request.json", ".accepted.bytes", StringComparison.Ordinal), TestContext.Current.CancellationToken));
                await Assert.ThrowsAsync<IOException>(() => LiveCohortControl.PublishAsync(command, "{}"u8.ToArray(), TestContext.Current.CancellationToken));
                try { await File.WriteAllTextAsync(command, "{}", TestContext.Current.CancellationToken); } catch (IOException) { }
                var currentBytes = await File.ReadAllBytesAsync(command, TestContext.Current.CancellationToken);
                var acceptedBytes = await File.ReadAllBytesAsync(request.Replace(".request.json", ".accepted.bytes", StringComparison.Ordinal), TestContext.Current.CancellationToken);
                var intact = currentBytes.AsSpan().SequenceEqual(acceptedBytes);
                if (intact) await control.ValidateAsync(null, TestContext.Current.CancellationToken);
                else await Assert.ThrowsAsync<InvalidDataException>(() => control.ValidateAsync(null, TestContext.Current.CancellationToken));
            }
            finally { cancellation.Cancel(); try { await wait; } catch (OperationCanceledException) { } }
        }
    }

    [Fact]
    public async Task WindowsCommandWaitsForThePublishedFileToBecomeReadable()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var paths = new LiveWorkspaceTests.Paths();
        await using var control = new LiveCohortControl(paths.Root);
        var ct = TestContext.Current.CancellationToken;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var waiting = control.WaitAsync("start", null, cancellation.Token);
        try
        {
            var requestPath = await RequestAsync(paths.Root, "01-start", waiting);
            using var request = JsonDocument.Parse(await ReadPublishedRequestAsync(requestPath));
            var pending = Path.Combine(control.DirectoryPath, "start.pending");
            var command = Path.Combine(control.DirectoryPath, "01-start.command.json");
            var expected = JsonSerializer.SerializeToUtf8Bytes(request.RootElement.GetProperty("Expected"));
            await LiveCohortControl.PublishAsync(pending, expected, ct);
            using (var lockHandle = new FileStream(pending, FileMode.Open, FileAccess.Read, FileShare.Delete))
            {
                File.Move(pending, command);
                await Assert.ThrowsAsync<TimeoutException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(1), ct));
                Assert.Empty(control.Receipts);
            }
            Assert.Null(await waiting.WaitAsync(TimeSpan.FromSeconds(10), ct));
            Assert.Single(control.Receipts);
            Assert.Equal(expected, await File.ReadAllBytesAsync(Path.Combine(control.DirectoryPath, "01-start.accepted.bytes"), ct));
            Assert.Throws<IOException>(() => File.Open(command, FileMode.Open, FileAccess.Write, FileShare.Read).Dispose());
        }
        finally
        {
            cancellation.Cancel();
            try { await waiting; } catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task WindowsOwnedNullDaclDirectoryIsNotClassifiedAsPrivate()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var paths = new LiveWorkspaceTests.Paths();
        var ancestor = Path.Combine(paths.Root, "owned-private-parent"); LiveCohortControl.CreatePrivate(ancestor);
        var parentBefore = new DirectoryInfo(ancestor).GetAccessControl().GetSecurityDescriptorBinaryForm();
        var control = new LiveCohortControl(ancestor);
        var target = new DirectoryInfo(control.DirectoryPath);
        var original = target.GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
        try
        {
            var changed = new DirectorySecurity(); changed.SetSecurityDescriptorBinaryForm(ProtectedNullDacl(), AccessControlSections.Access);
            target.SetAccessControl(changed); // Only the fresh owned child simulates the unsupported descriptor.
            AssertInstalledNullDacl(target.GetAccessControl());
            NullDaclMilestone("directory-installed");
            await Assert.ThrowsAsync<InvalidDataException>(() => control.ValidateAsync(null, TestContext.Current.CancellationToken));
            NullDaclMilestone("directory-rejected");
        }
        finally
        {
            try { await control.DisposeAsync(); }
            finally
            {
                var restored = new DirectorySecurity();
                restored.SetSecurityDescriptorBinaryForm(original, AccessControlSections.Access);
                target.SetAccessControl(restored);
                Assert.NotNull(new RawSecurityDescriptor(target.GetAccessControl().GetSecurityDescriptorBinaryForm(), 0).DiscretionaryAcl);
                Assert.Equal(parentBefore, new DirectoryInfo(ancestor).GetAccessControl().GetSecurityDescriptorBinaryForm());
                NullDaclMilestone("directory-restored");
            }
        }
    }

    [Fact]
    public async Task WindowsOwnedNullDaclCommandIsRejectedBeforeItCanAdvanceTheStage()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var paths = new LiveWorkspaceTests.Paths();
        var ancestor = Path.Combine(paths.Root, "owned-private-parent"); LiveCohortControl.CreatePrivate(ancestor);
        var parentBefore = new DirectoryInfo(ancestor).GetAccessControl().GetSecurityDescriptorBinaryForm();
        var control = new LiveCohortControl(ancestor);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var wait = control.WaitAsync("start", null, cancellation.Token);
        byte[]? original = null; string? target = null;
        try
        {
            var request = await RequestAsync(ancestor, "01-start", wait);
            using var document = JsonDocument.Parse(await ReadPublishedRequestAsync(request));
            var fields = document.RootElement.GetProperty("Expected").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetString()!);
            target = Path.Combine(control.DirectoryPath, ".tmp-owned-null-command");
            await File.WriteAllBytesAsync(target, JsonSerializer.SerializeToUtf8Bytes(fields), TestContext.Current.CancellationToken);
            original = new FileInfo(target).GetAccessControl(AccessControlSections.Access).GetSecurityDescriptorBinaryForm();
            var changed = new FileSecurity(); changed.SetSecurityDescriptorBinaryForm(ProtectedNullDacl(), AccessControlSections.Access);
            new FileInfo(target).SetAccessControl(changed);
            AssertInstalledNullDacl(new FileInfo(target).GetAccessControl());
            var published = request.Replace(".request.json", ".command.json", StringComparison.Ordinal);
            File.Move(target, published, overwrite: false); target = published;
            AssertInstalledNullDacl(new FileInfo(target).GetAccessControl());
            NullDaclMilestone("command-installed");
            await Assert.ThrowsAsync<InvalidDataException>(() => wait);
            Assert.Empty(control.Receipts);
            NullDaclMilestone("command-rejected");
        }
        finally
        {
            cancellation.Cancel();
            try { try { await wait; } catch (InvalidDataException) { } catch (OperationCanceledException) { } }
            finally
            {
                try { await control.DisposeAsync(); }
                finally
                {
                    var restorationConfirmed = false;
                    if (original is not null && target is not null && File.Exists(target))
                    {
                        var restored = new FileSecurity();
                        restored.SetSecurityDescriptorBinaryForm(original, AccessControlSections.Access);
                        new FileInfo(target).SetAccessControl(restored);
                        Assert.NotNull(new RawSecurityDescriptor(new FileInfo(target).GetAccessControl().GetSecurityDescriptorBinaryForm(), 0).DiscretionaryAcl);
                        restorationConfirmed = true;
                    }
                    Assert.Equal(parentBefore, new DirectoryInfo(ancestor).GetAccessControl().GetSecurityDescriptorBinaryForm());
                    if (restorationConfirmed) NullDaclMilestone("command-restored");
                }
            }
        }
    }

    private void NullDaclMilestone(string value)
    {
        try { diagnostics.WriteLine("Controlled Windows null-DACL milestone=" + value); }
        catch { } // Observation must not bypass the original fixture cleanup.
    }
    [SupportedOSPlatform("windows")]
    private static byte[] ProtectedNullDacl()
    {
        // Same B7 late-null fixture mechanism, with protection retained so the old directory classifier would admit it.
        var descriptor = new RawSecurityDescriptor("D:NO_ACCESS_CONTROL");
        descriptor.SetFlags(descriptor.ControlFlags | ControlFlags.DiscretionaryAclPresent | ControlFlags.DiscretionaryAclProtected);
        var bytes = new byte[descriptor.BinaryLength]; descriptor.GetBinaryForm(bytes, 0); return bytes;
    }

    [SupportedOSPlatform("windows")]
    private static void AssertInstalledNullDacl(FileSystemSecurity policy)
    {
        var raw = new RawSecurityDescriptor(policy.GetSecurityDescriptorBinaryForm(), 0);
        // .NET GetBinaryForm clears PRESENT for its crafted NULL-DACL replacement.
        // Verify the raw null ACL itself; production rejects absent and null DACLs.
        Assert.True(raw.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclProtected));
        Assert.Null(raw.DiscretionaryAcl); // Empty non-null ACLs do not establish this unrestricted shape.
        // The owner is one the classifier accepts (the user, or an elevated token's default owner), so only the null DACL
        // can be what rejects it.
        var owner = Assert.IsType<SecurityIdentifier>(policy.GetOwner(typeof(SecurityIdentifier)));
        Assert.True(WindowsOwnership.AcceptsForCurrentProcess(owner), "owner " + owner.Value + " is not this process's");
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationAtStartPauseClosesTheSameOwnerWithoutAnyCodingAttempt(bool outputFailure)
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        ClaudeWorkflowTests.ControlledClaude? coding = null;
        var output = new StringWriter();
        var run = LiveCohortRun.RunControlledAsync(Options(paths), output, inputs => coding = new(inputs), cancellation.Token);
        try
        {
            var request = await RequestAsync(paths.Root, "01-start", run);
            if (outputFailure)
                await LiveCohortControl.PublishAsync(Path.Combine(Path.GetDirectoryName(request)!, "evidence", "final.facts.json"), "{}"u8.ToArray(), TestContext.Current.CancellationToken);
            Assert.NotNull(coding); Assert.Equal(0, coding.Attempts); Assert.Equal(0, coding.SourcePosts);
        }
        finally { cancellation.Cancel(); Assert.Equal(outputFailure ? 1 : 130, await run); }
        Assert.True(coding!.Status.DisposalReturned);
        using var report = JsonDocument.Parse(output.ToString());
        Assert.Equal(outputFailure ? "unconfirmed" : "cancelled", report.RootElement.GetProperty("Outcome").GetString());
        Assert.True(report.RootElement.GetProperty("CloseConfirmed").GetBoolean());
        Assert.False(report.RootElement.GetProperty("UiInitialized").GetBoolean());
        Assert.DoesNotContain(paths.Root, output.ToString(), StringComparison.Ordinal);
        AssertOwnedRelateClosed(paths.Root);
    }

    [Fact]
    public async Task ControlledCompleteFlowKeepsInspectionAndSyntheticComposerPausesDistinct()
    {
        // Synthetic CLI observations and words; real Host, Relate, original sources and public check runner.
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        ClaudeWorkflowTests.ControlledClaude? coding = null;
        var output = new StringWriter();
        var run = LiveCohortRun.RunControlledAsync(Options(paths), output, inputs => coding = new(inputs), cancellation.Token);
        const string words = "  Synthetic café 🧭 e\u0301\r\nKeep whitespace.  ";
        Task<string> PauseAsync(string name) => RequestAsync(paths.Root, name, run, includeControlledExit: true);
        try
        {
            await CommandAsync(await PauseAsync("01-start"));
            var baseline = await PauseAsync("02-run-baseline");
            Assert.Equal(2, coding!.Attempts);
            Assert.Empty(Directory.EnumerateDirectories(paths.Root, "baseline-check-*", SearchOption.AllDirectories));
            var evidence = Path.Combine(Path.GetDirectoryName(baseline)!, "evidence");
            Assert.Equal(BaselineRecoveryTests.ControlledImporter, await File.ReadAllTextAsync(Path.Combine(evidence, "baseline-importer.cs"), TestContext.Current.CancellationToken));
            Assert.Equal(BaselineRecoveryTests.ControlledExporter, await File.ReadAllTextAsync(Path.Combine(evidence, "baseline-control.cs"), TestContext.Current.CancellationToken));
            await CommandAsync(baseline);
            var propose = await PauseAsync("03-propose");
            Assert.Equal(2, coding.Attempts);
            await CommandAsync(propose);
            var approve = await PauseAsync("04-approve");
            Assert.Equal(3, coding.Attempts);
            using (var request = JsonDocument.Parse(await ReadPublishedRequestAsync(approve)))
                Assert.False(request.RootElement.GetProperty("Expected").TryGetProperty("text", out _));
            await CommandAsync(approve, words);
            var fix = await PauseAsync("05-fix");
            Assert.Equal(3, coding.Attempts); // Saving words did not implicitly start the Fixer.
            using (var approval = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(evidence, "approval.json"), TestContext.Current.CancellationToken)))
            {
                Assert.True(approval.RootElement.GetProperty("CanonicalMatch").GetBoolean());
                Assert.Equal(words, approval.RootElement.GetProperty("Capture").GetProperty("Event").GetProperty("Payload").GetProperty("Interaction").GetProperty("text").GetString());
            }
            await CommandAsync(fix);
            var fixedRun = await PauseAsync("06-run-fixed");
            Assert.Equal(4, coding.Attempts);
            Assert.Empty(Directory.EnumerateDirectories(paths.Root, "fixed-check-*", SearchOption.AllDirectories));
            Assert.Equal(FixedSourceRecoveryTests.FixedImporter, await File.ReadAllTextAsync(Path.Combine(evidence, "fixed-importer.cs"), TestContext.Current.CancellationToken));
            await CommandAsync(fixedRun);
            Assert.Equal(0, await run);
            using var selected = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(evidence, "selected-result.json"), TestContext.Current.CancellationToken));
            Assert.Equal(words, selected.RootElement.GetProperty("ReturnedTrace")[0].GetProperty("Words").GetString());
            Assert.Equal(6, selected.RootElement.GetProperty("Path").GetArrayLength());
            Assert.Equal(4, coding.Attempts); Assert.Equal(3, coding.SourcePosts); Assert.True(coding.Status.DisposalReturned);
            AssertOwnedRelateClosed(paths.Root);
            Assert.DoesNotContain(words, output.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain(paths.Root, output.ToString(), StringComparison.Ordinal);
            using var report = JsonDocument.Parse(output.ToString());
            Assert.Equal("controlled-synthetic", report.RootElement.GetProperty("SourceRun").GetString());
            Assert.False(report.RootElement.GetProperty("StrictSourceRun").GetBoolean());
            Assert.True(report.RootElement.GetProperty("CloseConfirmed").GetBoolean());
        }
        finally { cancellation.Cancel(); await run; }
    }

    [Theory]
    [InlineData("\"InvalidDataException\"", true)]
    [InlineData("{\"Text\":\"private closure text\"}", false)]
    [InlineData("\"private closure text\"", false)]
    public async Task MissingPauseReportsTerminalStageAndCheckStatusWithoutSourceText(string failureType, bool recognized)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var evidence = Directory.CreateDirectory(Path.Combine(paths.Root, "evidence"));
        File.WriteAllText(Path.Combine(paths.Root, "closure.json"),
            $$"""{"Outcome":"unconfirmed","Stage":"run-baseline","FailureType":{{failureType}},"Text":"private report text"}""");
        var status = new BaselineCheckStatus(BaselineCheckState.Unconfirmed, BaselineCheckState.Running, MeasurementAvailable: false);
        File.WriteAllText(Path.Combine(evidence.FullName, "final.facts.json"), JsonSerializer.Serialize(new { BaselineCheck = status, Text = "private source" }));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => RequestAsync(paths.Root, "03-propose", Task.CompletedTask, includeControlledExit: true));
        Assert.Contains("03-propose", error.Message);
        Assert.Contains("outcome=unconfirmed stage=run-baseline", error.Message);
        Assert.Equal(recognized, error.Message.Contains("failure=InvalidDataException", StringComparison.Ordinal));
        Assert.Contains("baseline=Unconfirmed stoppedAt=Running measurement=False", error.Message);
        Assert.DoesNotContain("private report text", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("private closure text", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("private source", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(paths.Root, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0x00010000u, true)] // DELETE access held across closed-file publication.
    [InlineData(0x40000000u, false)] // GENERIC_WRITE must continue to prevent reading.
    public async Task PublishedRequestReaderSharesDeleteButRefusesAnActiveWriter(uint access, bool readable)
    {
        if (!OperatingSystem.IsWindows()) return; // Native Windows sharing semantics only.
        using var paths = new LiveWorkspaceTests.Paths();
        const string expected = "  {\r\n\"Expected\":{\"run\":\"controlled-run\",\"stage\":\"start\",\"nonce\":\"controlled-nonce\",\"action\":\"start\"},\"TextRequired\":false,\"HumanOrigin\":\"controlled café 🧭 e\u0301\"}\r\n";
        byte[] content = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(expected)];
        var pending = Path.Combine(paths.Root, "published-request.pending");
        var request = Path.Combine(paths.Root, "01-start.request.json");
        await LiveCohortControl.PublishAsync(pending, content, TestContext.Current.CancellationToken);
        using var holder = CreateFileW(pending, access, 0x00000005, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (holder.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
        File.Move(pending, request, overwrite: false);
        Assert.False(File.Exists(pending));
        if (readable)
        {
            string actual;
            try { actual = await ReadPublishedRequestAsync(request); }
            catch (IOException error)
            {
                diagnostics.WriteLine($"Published request open failed with Win32 code {error.HResult & 0xffff}; access=0x{access:X8}.");
                throw;
            }
            Assert.Equal(expected, actual); // BOM detection, Unicode and whitespace semantics stay intact.
            using var document = JsonDocument.Parse(actual);
            Assert.Equal("controlled-nonce", document.RootElement.GetProperty("Expected").GetProperty("nonce").GetString());
        }
        else
        {
            var error = await Assert.ThrowsAsync<IOException>(() => ReadPublishedRequestAsync(request));
            Assert.Equal(32, error.HResult & 0xffff);
            diagnostics.WriteLine("Active WRITE-access holder remains refused with Win32 code 32.");
        }
        Assert.False(holder.IsClosed); // Admission/refusal occurred while the native access was held.
        holder.Dispose();
        Assert.Equal(content, await File.ReadAllBytesAsync(request, TestContext.Current.CancellationToken));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint sharing,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr template);

    private static async Task<string> ReadPublishedRequestAsync(string path)
    {
        var ct = TestContext.Current.CancellationToken;
        ct.ThrowIfCancellationRequested();
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        using var reader = new StreamReader(file);
        return await reader.ReadToEndAsync(ct);
    }

    private static LiveWorkspaceOptions Options(LiveWorkspaceTests.Paths paths) => paths.Options with
    { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath, RelateBinaryPath = ReplayBinary.Resolve(null) };
    private static List<string> Arguments(LiveWorkspaceTests.Paths paths) => ["--run-live-cohort", "--allow-actual-model", "--dotnet", paths.Options.DotnetPath,
        "--relate-binary", ReplayBinary.Resolve(null), "--live-root", paths.Root, "--harness", "claude-code", "--claude-executable", paths.Options.DotnetPath];

    private static async Task<string> RequestAsync(string root, string name, Task run, bool includeControlledExit = false)
    {
        while (true)
        {
            var request = Directory.EnumerateFiles(root, name + ".request.json", SearchOption.AllDirectories).SingleOrDefault();
            if (request is not null) return request;
            if (run.IsCompleted)
            {
                await run;
                var evidence = includeControlledExit ? DescribeControlledExit(root) : "";
                throw new InvalidOperationException($"The cohort ended before the {name} pause.{evidence}");
            }
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    private static string DescribeControlledExit(string root)
    {
        var summary = "";
        try
        {
            var path = Directory.EnumerateFiles(root, "closure.json", SearchOption.AllDirectories).FirstOrDefault();
            if (path is null) return " Closure receipt unavailable.";
            using var closure = JsonDocument.Parse(File.ReadAllText(path));
            string? ReadClosure(string name) => closure.RootElement.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String
                ? field.GetString() : null;
            var outcome = ReadClosure("Outcome");
            if (outcome is "completed" or "cancelled" or "unconfirmed" or "non-story" or "cleanup-unconfirmed") summary += $" outcome={outcome}";
            var stage = ReadClosure("Stage");
            if (stage is "start" or "run-baseline" or "propose" or "approve" or "fix" or "run-fixed") summary += $" stage={stage}";
            var failure = ReadClosure("FailureType");
            if (failure is { Length: <= 80 } && failure.EndsWith("Exception", StringComparison.Ordinal) && failure.All(char.IsAsciiLetterOrDigit))
                summary += $" failure={failure}";
            var factsPath = Path.Combine(Path.GetDirectoryName(path)!, "evidence", "final.facts.json");
            if (!File.Exists(factsPath)) return summary;
            using var facts = JsonDocument.Parse(File.ReadAllText(factsPath));
            if (facts.RootElement.TryGetProperty("BaselineCheck", out var value) && value.Deserialize<BaselineCheckStatus>() is { } check)
                summary += $" baseline={check.State} stoppedAt={check.StoppedAt} measurement={check.MeasurementAvailable} receipt={check.ReceiptConfirmed}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        { summary += $" Receipt read failed ({error.GetType().Name})."; }
        return summary;
    }

    private static async Task<string> CommandAsync(string request, string? text = null)
    {
        using var document = JsonDocument.Parse(await ReadPublishedRequestAsync(request));
        var fields = document.RootElement.GetProperty("Expected").EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetString()!);
        if (text is not null) fields.Add("text", text);
        var path = request.Replace(".request.json", ".command.json", StringComparison.Ordinal);
        await LiveCohortControl.PublishAsync(path, JsonSerializer.SerializeToUtf8Bytes(fields), TestContext.Current.CancellationToken);
        return path;
    }
    private static void AssertOwnedRelateClosed(string root)
    {
        var file = Directory.EnumerateFiles(root, "closure.json", SearchOption.AllDirectories).Single();
        using var closure = JsonDocument.Parse(File.ReadAllText(file));
        Assert.True(closure.RootElement.GetProperty("CloseConfirmed").GetBoolean());
        Assert.True(closure.RootElement.GetProperty("CommandHandlesClosed").GetBoolean());
        var pid = closure.RootElement.GetProperty("RelateProcessId").GetInt32();
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(pid));
    }
}
