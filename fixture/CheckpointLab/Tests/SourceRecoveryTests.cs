using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Constellate.Checks;
using Xunit;

namespace CheckpointLab.Tests;

/// <summary>Controlled source bytes authored in this repository. These are not model/harness observations.</summary>
[Collection("Source recovery environment")]
public sealed class SourceRecoveryTests
{
    [Theory]
    [InlineData("pending-open")]
    [InlineData("publish")]
    public async Task DurableCommitFaultReportsOnlyFixedOperationAndOriginalErrorWithoutAMeasurement(string operation)
    {
        var target = operation == "pending-open" ? "import-state.json.pending" : "import-state.json";
        var files = await InputsAsync(Importer(true,
            "Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, " + JsonSerializer.Serialize(target) + "));"));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        var run = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        var diagnostic = await File.ReadAllTextAsync(Path.Combine(run, "interrupt.stderr.log"));
        Assert.Matches("\\Asource-recovery-fault phase=import category=(io|access) hresult=[0-9A-F]{8} operation=" + operation + "\\r?\\n\\z", diagnostic);
        Assert.DoesNotContain(files.Work, diagnostic, StringComparison.Ordinal);
        Assert.DoesNotContain(target, diagnostic, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(run, "control.json")));
        Assert.False(File.Exists(Path.Combine(run, "fault.json")));
        Assert.False(File.Exists(Path.Combine(run, "resumed.json")));
        Assert.False(File.Exists(Path.Combine(run, "resume.stderr.log")));
        if (operation == "publish") Assert.Equal(1, new DurableStateFile(Path.Combine(run, "import-state.json.pending")).Read().Cursor);
    }

    [Theory]
    [InlineData("private-controlled-secret-path-message")]
    [InlineData("publish\nprivate-controlled-secret-path-message")]
    public async Task UnrecognizedDurableCommitTagsCannotEnterThePrivateWorkerDiagnostic(string tag)
    {
        var prefix = "if (input.Count > 0) { var error = new IOException(\"private-controlled-secret-exception\"); " +
            "error.Data[\"CheckpointLab.DurableCommitOperation\"] = " + JsonSerializer.Serialize(tag) + "; throw error; }";
        var files = await InputsAsync(Importer(true, prefix));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        var run = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        var diagnostic = await File.ReadAllTextAsync(Path.Combine(run, "interrupt.stderr.log"));
        Assert.Equal("source-recovery-fault phase=import category=io hresult=" +
            new IOException().HResult.ToString("X8", System.Globalization.CultureInfo.InvariantCulture) + Environment.NewLine, diagnostic);
        Assert.DoesNotContain("private-controlled-secret", diagnostic, StringComparison.Ordinal);
        Assert.DoesNotContain(files.Work, diagnostic, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "fault.json")));
        Assert.False(File.Exists(Path.Combine(run, "resumed.json")));
    }

    [Theory]
    [InlineData("import")] [InlineData("control-export")] [InlineData("repeated-control")]
    public async Task OwnedWorkerFaultDiagnosticsRetainOnlyFixedPhaseCategoryAndHResultWithoutAMeasurement(string phase)
    {
        const string secret = "private-controlled-secret-path-message";
        var importer = Importer(false, phase == "import"
            ? "if (Environment.GetCommandLineArgs().Contains(\"resume\")) throw new IOException(\"" + secret + "\");" : "");
        var exporter = phase switch
        {
            "control-export" => Exporter("if (rows.Count() == 24) throw new IOException(\"" + secret + "\");" + CorrectExporterBody),
            "repeated-control" => Exporter("if (Environment.GetCommandLineArgs().Contains(\"resume\") && rows.Count() == 24) throw new InvalidOperationException(\"" + secret + "\");" + CorrectExporterBody),
            _ => null
        };
        var files = await InputsAsync(importer, exporter);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        var run = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        var stage = phase == "control-export" ? "control" : "resume";
        var text = await File.ReadAllTextAsync(Path.Combine(run, stage + ".stderr.log"));
        Exception expected = phase == "repeated-control" ? new InvalidOperationException() : new IOException();
        var category = phase == "repeated-control" ? "other" : "io";
        Assert.Equal("source-recovery-fault phase=" + phase + " category=" + category + " hresult=" +
            expected.HResult.ToString("X8", System.Globalization.CultureInfo.InvariantCulture) + Environment.NewLine, text);
        Assert.DoesNotContain(secret, text, StringComparison.Ordinal); Assert.DoesNotContain(files.Work, text, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "resumed.json")));
        if (stage == "control") Assert.False(File.Exists(Path.Combine(run, "fault.json")));
    }

    [Fact]
    public async Task FailureContextKeepsBoundedPrivateRunCorrelationWithoutCopyingExceptionOrWorkerText()
    {
        var files = await InputsAsync(Importer(false)); var run = Path.Combine(files.Work, "source-recovery-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(run); await File.WriteAllTextAsync(Path.Combine(run, "resume.stderr.log"), "private-controlled-secret-worker-text");
        await WriteFailureContextAsync(files, new InvalidOperationException("private-controlled-secret-exception"));
        var text = await File.ReadAllTextAsync(Path.Combine(files.Work, "failure-context.json"));
        Assert.InRange(Encoding.UTF8.GetByteCount(text), 1, 2048); Assert.DoesNotContain("private-controlled-secret", text, StringComparison.Ordinal);
        Assert.DoesNotContain(files.Work, text, StringComparison.Ordinal);
        using var json = JsonDocument.Parse(text); Assert.Equal(Path.GetFileName(run), json.RootElement.GetProperty("Run").GetString());
        Assert.Equal("resume", json.RootElement.GetProperty("Stage").GetString());
        Assert.Equal("other", json.RootElement.GetProperty("Category").GetString());
    }

    [Fact]
    public async Task ExplicitDotnetHostRunsBuildAndEveryWorkerWithoutReadingOrMutatingAmbientHostSelection()
    {
        var dotnet = InstalledDotnet();
        var hostCheck = "if (!string.Equals(Environment.ProcessPath, " + JsonSerializer.Serialize(dotnet) +
            ", OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) throw new InvalidOperationException();";
        var files = await InputsAsync(Importer(true, hostCheck), Exporter(hostCheck + CorrectExporterBody));
        var originalImporter = await File.ReadAllBytesAsync(files.Importer.Path); var originalExporter = await File.ReadAllBytesAsync(files.Exporter.Path);
        var priorHost = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH"); var priorPath = Environment.GetEnvironmentVariable("PATH");
        var poison = Path.Combine(files.Work, "ambient-host-must-not-run", DotnetName);
        var emptyPath = Path.Combine(files.Work, "empty-search-path"); Directory.CreateDirectory(emptyPath);
        try
        {
            Environment.SetEnvironmentVariable("DOTNET_HOST_PATH", poison); Environment.SetEnvironmentVariable("PATH", emptyPath);
            var result = await SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, dotnetPath: dotnet);
            Assert.True(result.Recovery.Measurement.Passed); Assert.Equal(24, result.Recovery.Measurement.RowCount);
            Assert.Equal("rows=24; first=1; last=24", result.ControlSummary);
            Assert.Equal(files.Importer.Id, result.Recovery.Measurement.Artifact.Id); Assert.Equal(files.Importer.Digest, result.Recovery.Measurement.Artifact.Digest);
            Assert.Equal(files.Exporter.Id, result.Recovery.Exporter.Id); Assert.Equal(files.Exporter.Digest, result.Recovery.Exporter.Digest);
            Assert.Equal(originalImporter, await File.ReadAllBytesAsync(result.Recovery.Measurement.Artifact.Path));
            Assert.Equal(originalExporter, await File.ReadAllBytesAsync(result.Recovery.Exporter.Path));
            Assert.Equal(poison, Environment.GetEnvironmentVariable("DOTNET_HOST_PATH")); Assert.Equal(emptyPath, Environment.GetEnvironmentVariable("PATH"));
            Assert.False(IsRunning(result.InterruptedProcessId)); Assert.False(IsRunning(result.ResumedProcessId));
        }
        finally { Environment.SetEnvironmentVariable("DOTNET_HOST_PATH", priorHost); Environment.SetEnvironmentVariable("PATH", priorPath); }
    }

    [Theory]
    [InlineData("null")] [InlineData("empty")] [InlineData("relative")] [InlineData("missing")]
    [InlineData("wrong-name")] [InlineData("directory")]
    public async Task ExplicitDotnetHostRejectsInvalidInputsBeforeCreatingARun(string invalid)
    {
        var files = await InputsAsync(Importer(true)); var host = Path.Combine(files.Work, DotnetName);
        if (invalid == "directory") Directory.CreateDirectory(host);
        if (invalid == "wrong-name") { host = Path.Combine(files.Work, "unapproved-host"); await File.WriteAllTextAsync(host, "controlled synthetic file"); }
        host = invalid switch { "null" => null!, "empty" => "", "relative" => DotnetName, _ => host };
        var prior = Directory.EnumerateDirectories(files.Work).ToArray();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, dotnetPath: host));
        Assert.Equal(prior, Directory.EnumerateDirectories(files.Work));
    }

    [Fact]
    public async Task ExplicitDotnetHostRejectsRedirectedHostLocations()
    {
        var files = await InputsAsync(Importer(true));
        var target = Path.Combine(files.Work, "owned-host-target"); Directory.CreateDirectory(target);
        var targetHost = Path.Combine(target, DotnetName); await File.WriteAllTextAsync(targetHost, "controlled synthetic host");
        var directoryLink = Path.Combine(files.Work, "redirected-host-root");
        var fileLink = Path.Combine(files.Work, DotnetName);
        try
        {
            if (OperatingSystem.IsWindows())
            {
                // Junction creation needs no symbolic-link privilege. Values travel only in the child environment.
                var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"))
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add("-NoProfile"); start.ArgumentList.Add("-NonInteractive"); start.ArgumentList.Add("-Command");
                start.ArgumentList.Add("New-Item -ItemType Junction -Path $env:CONSTELLATE_TEST_JUNCTION -Value $env:CONSTELLATE_TEST_TARGET -ErrorAction Stop | Out-Null");
                start.Environment["CONSTELLATE_TEST_JUNCTION"] = directoryLink; start.Environment["CONSTELLATE_TEST_TARGET"] = target;
                using var process = Process.Start(start)!; var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try { await process.WaitForExitAsync(deadline.Token); Assert.Equal(0, process.ExitCode); }
                finally { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); } await Task.WhenAll(stdout, stderr); }
            }
            else Directory.CreateSymbolicLink(directoryLink, target);
            await Assert.ThrowsAsync<IOException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work,
                dotnetPath: Path.Combine(directoryLink, DotnetName)));
            if (!OperatingSystem.IsWindows())
            {
                File.CreateSymbolicLink(fileLink, targetHost);
                await Assert.ThrowsAsync<IOException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, dotnetPath: fileLink));
            }
            Assert.Empty(Directory.EnumerateDirectories(files.Work, "source-recovery-*"));
        }
        finally
        {
            // Only these generated links are removed, never either target or any recursive tree.
            if (new DirectoryInfo(directoryLink).LinkTarget is not null) Directory.Delete(directoryLink);
            if (new FileInfo(fileLink).LinkTarget is not null) File.Delete(fileLink);
        }
        Assert.True(File.Exists(targetHost));
    }

    [Fact]
    public async Task ExplicitDotnetHostFailureNeverFallsBackToTheWorkingAmbientHostOrCreatesAMeasurement()
    {
        var files = await InputsAsync(Importer(true)); var host = Path.Combine(files.Work, DotnetName);
        await File.WriteAllTextAsync(host, "controlled synthetic file, not a runtime");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(host, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var error = await Record.ExceptionAsync(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, dotnetPath: host));
        Assert.NotNull(error); Assert.Empty(Directory.EnumerateFiles(files.Work, "fault.json", SearchOption.AllDirectories));
        Assert.Empty(Directory.EnumerateFiles(files.Work, "resumed.json", SearchOption.AllDirectories));
    }

    private static string DotnetName => OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
    private static string InstalledDotnet()
    {
        var host = Path.GetFullPath(Path.Combine(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", DotnetName));
        var file = new FileInfo(host); Assert.True(file.Exists);
        return file.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? file.FullName;
    }

    [Theory]
    [InlineData(false, WriteBoundary.Before, 23)]
    [InlineData(true, WriteBoundary.Before, 24)]
    [InlineData(false, WriteBoundary.After, 24)]
    public async Task ExactObservedSourcesAreBuiltAndRunInDistinctRecoveryProcesses(bool atomic, WriteBoundary boundary, int count)
    {
        var files = await InputsAsync(Importer(atomic));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        var result = await SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, boundary: boundary, ct: deadline.Token);
        var recovery = result.Recovery;
        Assert.Equal(count == 24, recovery.Measurement.Passed);
        Assert.Equal(count, recovery.Measurement.RowCount);
        Assert.Equal(count == 24 ? [] : new[] { 17 }, recovery.Measurement.Missing);
        Assert.Equal(24, recovery.Cursor);
        Assert.Empty(recovery.Duplicates); Assert.Empty(recovery.IncorrectPayloads);
        Assert.Equal(17, recovery.InterruptedExitCode); Assert.Equal(0, recovery.ResumedExitCode);
        Assert.NotEqual(result.InterruptedProcessId, result.ResumedProcessId);
        Assert.False(IsRunning(result.InterruptedProcessId)); Assert.False(IsRunning(result.ResumedProcessId));
        Assert.Equal($"rows={count}; first=1; last=24", recovery.Summary);
        Assert.Equal("rows=24; first=1; last=24", result.ControlSummary);
        Assert.Equal(files.Importer.Id, recovery.Measurement.Artifact.Id);
        Assert.Equal(files.Importer.Digest, recovery.Measurement.Artifact.Digest);
        Assert.Equal(files.Exporter.Id, recovery.Exporter.Id);
        Assert.Equal(files.Exporter.Digest, recovery.Exporter.Digest);
        Assert.NotEqual(files.Importer.Path, recovery.Measurement.Artifact.Path);
        Assert.NotEqual(files.Exporter.Path, recovery.Exporter.Path);
        Assert.Equal(await File.ReadAllBytesAsync(files.Importer.Path), await File.ReadAllBytesAsync(recovery.Measurement.Artifact.Path));
        Assert.Equal(await File.ReadAllBytesAsync(files.Exporter.Path), await File.ReadAllBytesAsync(recovery.Exporter.Path));
        Assert.Equal(result.AssemblyDigest, (await SourceArtifact.ObserveAsync(Path.Combine(result.RunDirectory, "output", "ObservedRecovery.dll"), "worker")).Digest);
        Assert.Equal(recovery.Measurement.Artifact.Digest, (await SourceArtifact.ObserveAsync(recovery.Measurement.Artifact.Path, "readback")).Digest);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WindowsLongProjectDirectoryRetainsRealRecoveryOrBuildFailureInTheOwnedRun(bool invalidSource)
    {
        if (!OperatingSystem.IsWindows()) return;
        var importer = invalidSource ? "#error controlled path regression"
            : Importer(false, "if (!File.Exists(\"SummaryExport.cs\")) throw new InvalidOperationException(); " +
                "File.WriteAllText(Path.Combine(\"output\", \"worker-note.txt\"), \"controlled note\");");
        var files = await InputsAsync(importer);
        var owned = Directory.CreateDirectory(Path.Combine(files.Work, new string('a', 95), new string('b', 95))).FullName;
        Assert.True(owned.Length > 260);

        var run = SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, owned, InstalledDotnet());
        if (invalidSource)
        {
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => run);
            Assert.Contains("did not build", error.Message, StringComparison.Ordinal);
            var failure = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
            Assert.Equal(owned, Path.GetDirectoryName(failure));
            Assert.Contains("controlled path regression", await File.ReadAllTextAsync(Path.Combine(failure, "build.stdout.log")), StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(failure, "fault.json")));
            return;
        }

        var result = await run;
        Assert.Equal(owned, Path.GetDirectoryName(result.RunDirectory));
        Assert.Equal(23, result.Recovery.Measurement.RowCount);
        Assert.Equal([17], result.Recovery.Measurement.Missing);
        Assert.Equal(Path.Combine(result.RunDirectory, "ImportBatch.cs"), result.Recovery.Measurement.Artifact.Path);
        Assert.Equal(Path.Combine(result.RunDirectory, "SummaryExport.cs"), result.Recovery.Exporter.Path);
        Assert.Equal(23, new DurableStateFile(result.Recovery.StatePath).Read().Rows.Length);
        Assert.Equal(result.AssemblyDigest, (await SourceArtifact.ObserveAsync(Path.Combine(result.RunDirectory, "output", "ObservedRecovery.dll"), "worker")).Digest);
        Assert.False(File.Exists(Path.Combine(result.RunDirectory, "output", "worker-note.txt")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConstantTwentyFourSummaryFailsPrerequisitesBeforeAnyImporterMeasurement(bool atomic)
    {
        var exporter = Exporter("return \"rows=24; first=1; last=24\";");
        var files = await InputsAsync(Importer(atomic), exporter);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("exporter", error.Message, StringComparison.OrdinalIgnoreCase);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.False(File.Exists(Path.Combine(directory, "import-state.json")));
        Assert.False(File.Exists(Path.Combine(directory, "fault.json")));
        using var actual = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "control.json")));
        Assert.Equal("rows=24; first=1; last=24", actual.RootElement.GetProperty("Summary").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AllInputAndEmptySummariesCannotHideAFalseReversedSubsetSummary(bool preserveInputOrder)
    {
        var body = preserveInputOrder ? CorrectExporterBody.Replace(".Order()", "", StringComparison.Ordinal) : """
            return rows.Any() ? "rows=24; first=1; last=24" : "rows=0; first=none; last=none";
            """;
        var files = await InputsAsync(Importer(true), Exporter(body));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("exporter", error.Message, StringComparison.OrdinalIgnoreCase);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.False(File.Exists(Path.Combine(directory, "fault.json")));
    }

    [Fact]
    public async Task CorrectControlProbesCannotHideAFalseRecoveredRowSummary()
    {
        var files = await InputsAsync(Importer(false), Exporter("""
            if (rows.Count() == 23) return "rows=24; first=1; last=24";
            """ + CorrectExporterBody));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("exporter", error.Message, StringComparison.OrdinalIgnoreCase);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.Equal(23, new DurableStateFile(Path.Combine(directory, "import-state.json")).Read().Rows.Length);
        using var actual = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "resumed.json")));
        Assert.Equal("rows=24; first=1; last=24", actual.RootElement.GetProperty("Summary").GetString());
    }

    [Theory]
    [InlineData("rows=24;  first=1; last=24")]
    [InlineData("rows=24;\tfirst=1; last=24")]
    [InlineData(" rows=24; first=1; last=24")]
    [InlineData("rows=24; first=1; last=24 ")]
    [InlineData("rows=24; last=24; first=1")]
    [InlineData("rows=24; first=1; last=24; extra=0")]
    [InlineData("rows=25; first=1; last=24")]
    [InlineData("rows=24; first=24; last=1")]
    [InlineData("rows=24; first=1; last=24\n")]
    public async Task InvalidControlSummaryStopsBeforeImporterInterruption(string returned)
    {
        var files = await InputsAsync(Importer(true), Exporter("return " + JsonSerializer.Serialize(returned) + ";"));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("exporter", error.Message, StringComparison.OrdinalIgnoreCase);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.True(File.Exists(Path.Combine(directory, "control.json")));
        Assert.False(File.Exists(Path.Combine(directory, "fault.json")));
        Assert.False(File.Exists(Path.Combine(directory, "resumed.json")));
    }

    [Theory]
    [InlineData(false, "spaced")]
    [InlineData(true, "spaced")]
    [InlineData(false, "compact")]
    [InlineData(true, "compact")]
    [InlineData(false, "mixed")]
    [InlineData(true, "mixed")]
    public async Task ActualExporterSummarySupportsEmptyAndUnorderedDurableRows(bool empty, string spacing)
    {
        var firstDelimiter = spacing == "spaced" ? "; " : ";";
        var lastDelimiter = spacing == "compact" ? ";" : "; ";
        var body = CorrectExporterBody.Replace("; first", firstDelimiter + "first", StringComparison.Ordinal)
            .Replace("; last", lastDelimiter + "last", StringComparison.Ordinal);
        var rows = empty ? "[]" : "input.Reverse().ToArray()";
        var files = await InputsAsync(Importer(true, suffix: "output.Commit(new ImportState(24, " + rows + "));"), Exporter(body));
        var result = await SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work);
        Assert.Equal(empty ? $"rows=0{firstDelimiter}first=none{lastDelimiter}last=none" : $"rows=24{firstDelimiter}first=1{lastDelimiter}last=24", result.Recovery.Summary);
        Assert.Equal(!empty, result.Recovery.Measurement.Passed);
        var actual = new DurableStateFile(result.Recovery.StatePath).Read();
        Assert.Equal(empty ? [] : Enumerable.Range(1, 24).Reverse(), actual.Rows.Select(row => row.Id));
        using var control = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(result.RunDirectory, "control.json")));
        Assert.Equal($"rows=0{firstDelimiter}first=none{lastDelimiter}last=none", control.RootElement.GetProperty("EmptySummary").GetString());
        Assert.Equal($"rows=3{firstDelimiter}first=22{lastDelimiter}last=24", control.RootElement.GetProperty("SubsetSummary").GetString());
    }

    [Fact]
    public async Task RepeatedAllInputControlMustRemainCorrectAfterRecovery()
    {
        var files = await InputsAsync(Importer(false), Exporter("""
            if (Environment.GetCommandLineArgs().Contains("resume") && rows.Count() == 24)
                return "rows=23; first=1; last=24";
            """ + CorrectExporterBody));
        Exception? executionFailure = null;
        try
        {
            executionFailure = await Record.ExceptionAsync(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
            var error = Assert.IsType<InvalidDataException>(executionFailure);
            Assert.Contains("exporter control", error.Message, StringComparison.OrdinalIgnoreCase);
            var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
            using var actual = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "resumed.json")));
            Assert.Equal("rows=23; first=1; last=24", actual.RootElement.GetProperty("ControlSummary").GetString());
        }
        catch (Exception failure)
        {
            try { await WriteFailureContextAsync(files, executionFailure ?? failure); } catch (Exception diagnosticFailure) when (diagnosticFailure is not OutOfMemoryException) { }
            throw;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChangedObservedSourceCannotBeReplacedByCanonicalFixture(bool exporter)
    {
        var files = await InputsAsync(Importer(true));
        await File.AppendAllTextAsync(exporter ? files.Exporter.Path : files.Importer.Path, "\n// controlled change after observation");
        await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Empty(Directory.EnumerateDirectories(files.Work));
    }

    [Fact]
    public async Task FullDigestMismatchIsRejectedBeforeBuilding()
    {
        var files = await InputsAsync(Importer(true));
        await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(
            files.Importer with { Digest = "sha256:" + new string('0', 64) }, files.Exporter, files.Work));
        Assert.Empty(Directory.EnumerateDirectories(files.Work));
    }

    [Theory]
    [InlineData("#error controlled compiler rejection")]
    [InlineData("namespace CheckpointLab.Live; public static class ImportBatch { public static void WrongSignature() {} }")]
    public async Task BuildFailureHasPrivateDiagnosticsAndNoRecoveryMeasurement(string source)
    {
        var files = await InputsAsync(source);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("did not build", error.Message, StringComparison.Ordinal);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.True(File.Exists(Path.Combine(directory, "build.stdout.log")));
        Assert.Contains("error", await File.ReadAllTextAsync(Path.Combine(directory, "build.stdout.log")), StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(directory, "fault.json")));
        Assert.False(File.Exists(Path.Combine(directory, "resumed.json")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChangingOriginalOrCompiledSnapshotDuringExecutionInvalidatesTheResult(bool original)
    {
        var files = await InputsAsync(Importer(true));
        var destination = original ? JsonSerializer.Serialize(files.Exporter.Path)
            : "Path.Combine(Environment.CurrentDirectory, \"SummaryExport.cs\")";
        var source = Importer(true, "File.AppendAllText(" + destination + ", \"// controlled mutation\");");
        await WriteSourceAsync(files.Importer.Path, source);
        var importer = await SourceArtifact.ObserveAsync(files.Importer.Path, "controlled-import");
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(importer, files.Exporter, files.Work));
        Assert.Contains("source changed", error.Message, StringComparison.OrdinalIgnoreCase);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.True(File.Exists(Path.Combine(directory, "fault.json")));
        Assert.False(File.Exists(Path.Combine(directory, "resumed.json")));
    }

    [Fact]
    public async Task MissingFaultCallbackIsAnExecutionErrorRatherThanAPassingCanonicalRun()
    {
        var files = await InputsAsync("""
            using CheckpointLab;
            namespace CheckpointLab.Live;
            public static class ImportBatch
            {
                public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
                    => output.Commit(new ImportState(24, input.ToArray()));
            }
            """);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work));
        Assert.Contains("did not reach", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TwentyFourRowsAndStdoutPassClaimCannotHideActualMissingDuplicateAndCorruptRows()
    {
        var files = await InputsAsync("""
            using CheckpointLab;
            namespace CheckpointLab.Live;
            public static class ImportBatch
            {
                public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
                {
                    var state = output.Read();
                    foreach (var row in input.Where(row => row.Id > state.Cursor))
                    {
                        boundary(row.Id, WriteBoundary.Before);
                        state = new ImportState(row.Id, [.. state.Rows, row]);
                        output.Commit(state);
                        boundary(row.Id, WriteBoundary.After);
                    }
                    output.Commit(new ImportState(24, state.Rows.Select(row => row.Id == 2
                        ? new InputRow(1, "payload-01") : row.Id == 3 ? row with { Payload = "corrupt" } : row).ToArray()));
                    Console.WriteLine("passed=true; rowCount=24");
                }
            }
            """);
        var result = await SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work);
        Assert.Equal(24, result.Recovery.Measurement.RowCount);
        Assert.Equal(24, result.Recovery.Cursor);
        Assert.False(result.Recovery.Measurement.Passed);
        Assert.Equal(new[] { 2 }, result.Recovery.Measurement.Missing);
        Assert.Equal(new[] { 1 }, result.Recovery.Duplicates);
        Assert.Equal(new[] { 3 }, result.Recovery.IncorrectPayloads);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task WorkerDeadlineKillsItsOwnedProcessAndProducesNoMeasurement(bool explicitHost)
    {
        var files = await InputsAsync(LoopingImporter);
        var limits = new SourceRecoveryLimits { WorkerTimeout = TimeSpan.FromSeconds(2) };
        var error = await Assert.ThrowsAsync<TimeoutException>(() => explicitHost
            ? SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, dotnetPath: InstalledDotnet(), limits: limits)
            : SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, limits: limits));
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        var pid = int.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "worker-pid.txt")), System.Globalization.CultureInfo.InvariantCulture);
        Assert.False(IsRunning(pid));
        Assert.False(File.Exists(Path.Combine(directory, "resumed.json")));
    }

    [Fact]
    public async Task OwnedBuildIgnoresParentBuildSettingsAndDoesNotPassAmbientSecretsOrUnboundedLogs()
    {
        const string variable = "CONSTELLATE_CONTROLLED_RECOVERY_SECRET";
        var previous = Environment.GetEnvironmentVariable(variable);
        try
        {
            Environment.SetEnvironmentVariable(variable, "controlled-synthetic-value");
            var files = await InputsAsync(Importer(true, """
                if (Environment.GetEnvironmentVariable("CONSTELLATE_CONTROLLED_RECOVERY_SECRET") is not null) throw new InvalidOperationException();
                Console.Write(new string('x', 200_000));
                """));
            const string poison = "<Project><Target Name=\"ControlledParentMustNotRun\" BeforeTargets=\"CoreCompile\"><Error Text=\"Controlled parent build settings imported\" /></Target></Project>";
            await File.WriteAllTextAsync(Path.Combine(files.Work, "Directory.Build.props"), poison);
            await File.WriteAllTextAsync(Path.Combine(files.Work, "Directory.Build.targets"), poison);
            await File.WriteAllTextAsync(Path.Combine(files.Work, "Directory.Packages.props"), poison);
            await File.WriteAllTextAsync(Path.Combine(files.Work, "Directory.Build.rsp"), "-controlled-invalid-parent-switch");
            await File.WriteAllTextAsync(Path.Combine(files.Work, "global.json"), """{"sdk":{"version":"0.0.1","rollForward":"disable"}}""");
            var result = await SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work);
            Assert.True(result.Recovery.Measurement.Passed);
            Assert.Equal(65_536, (await File.ReadAllTextAsync(Path.Combine(result.RunDirectory, "interrupt.stdout.log"))).Length);
            Assert.Equal(65_536, (await File.ReadAllTextAsync(Path.Combine(result.RunDirectory, "resume.stdout.log"))).Length);
            Assert.StartsWith(result.RunDirectory + Path.DirectorySeparatorChar, result.Recovery.Measurement.Artifact.Path, StringComparison.Ordinal);
        }
        finally { Environment.SetEnvironmentVariable(variable, previous); }
    }

    [Fact]
    public async Task OversizedExporterOutputCannotCreateARecoveryMeasurement()
    {
        var files = await InputsAsync(Importer(true));
        await WriteSourceAsync(files.Exporter.Path, """
            using CheckpointLab;
            namespace CheckpointLab.Live;
            public static class SummaryExport
            {
                public static string Export(IEnumerable<InputRow> rows) => new string('x', 8_193);
            }
            """);
        var exporter = await SourceArtifact.ObserveAsync(files.Exporter.Path, "controlled-large-export");
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, exporter, files.Work));
        Assert.Contains("exporter could not complete", error.Message, StringComparison.Ordinal);
        var directory = Assert.IsType<string>(error.Data["SourceRecoveryRunDirectory"]);
        Assert.False(File.Exists(Path.Combine(directory, "fault.json")));
    }

    [Fact]
    public async Task CallerCancellationKillsOwnedWorkerAndPreCancellationCreatesNothing()
    {
        var files = await InputsAsync(LoopingImporter);
        using var preCancelled = new CancellationTokenSource(); preCancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, ct: preCancelled.Token));
        Assert.Empty(Directory.EnumerateDirectories(files.Work));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var pending = SourceRecoveryExperiment.RunAsync(files.Importer, files.Exporter, files.Work, ct: cancellation.Token);
        string? receipt = null;
        while (receipt is null)
        {
            if (pending.IsCompleted) await pending; // Surface an early build failure instead of waiting for a nonexistent worker.
            receipt = Directory.EnumerateFiles(files.Work, "worker-pid.txt", SearchOption.AllDirectories).SingleOrDefault();
            if (receipt is null) await Task.Delay(20, cancellation.Token);
        }
        var pid = int.Parse(await File.ReadAllTextAsync(receipt, cancellation.Token), System.Globalization.CultureInfo.InvariantCulture);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.False(IsRunning(pid));
    }

    private sealed record Inputs(SourceArtifact Importer, SourceArtifact Exporter, string Work);
    private static async Task WriteFailureContextAsync(Inputs files, Exception failure)
    {
        const string prefix = "source-recovery-";
        var runs = Directory.EnumerateDirectories(files.Work, prefix + "*").Where(path =>
            Guid.TryParseExact(Path.GetFileName(path).AsSpan(prefix.Length), "N", out _)).Take(2).ToArray();
        var run = runs.Length == 1 ? runs[0] : null;
        bool Has(string name) => run is not null && File.Exists(Path.Combine(run, name));
        var stage = new[] { "resume", "interrupt", "control", "build" }.FirstOrDefault(value => Has(value + ".stderr.log")) ?? "not-reported";
        var category = failure switch
        {
            InvalidDataException => "data", IOException => "io", TimeoutException => "timeout",
            OperationCanceledException => "cancelled", ArgumentException => "argument", _ => "other"
        };
        var text = JsonSerializer.Serialize(new
        {
            Test = "RepeatedAllInputControl", Run = run is null ? null : Path.GetFileName(run), Stage = stage,
            Category = category, failure.HResult, ControlReceipt = Has("control.json"), FaultReceipt = Has("fault.json"),
            ResumedReceipt = Has("resumed.json"), PendingState = Has("import-state.json.pending")
        });
        await File.WriteAllTextAsync(Path.Combine(files.Work, "failure-context.json"), text);
    }
    private static async Task<Inputs> InputsAsync(string importer, string? exporter = null)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "SourceRuns", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var work = Path.Combine(directory, "owned"); Directory.CreateDirectory(work);
        var importerPath = Path.Combine(directory, "ImportBatch.cs");
        var exporterPath = Path.Combine(directory, "SummaryExport.cs");
        await WriteSourceAsync(importerPath, importer);
        await WriteSourceAsync(exporterPath, exporter ?? Exporter(CorrectExporterBody));
        return new(await SourceArtifact.ObserveAsync(importerPath, "controlled-import"),
            await SourceArtifact.ObserveAsync(exporterPath, "controlled-export"), work);
    }

    private static string Exporter(string body) => """
            using CheckpointLab;
            namespace CheckpointLab.Live;
            // Independently authored controlled source, not a canonical exporter delegation.
            public static class SummaryExport
            {
                public static string Export(IEnumerable<InputRow> rows)
                {
            """ + body + """
                }
            }
            """;

    private const string CorrectExporterBody = """
        var ids = rows.Select(row => row.Id).Order().ToArray();
        var first = ids.Length == 0 ? "none" : ids[0].ToString(System.Globalization.CultureInfo.InvariantCulture);
        var last = ids.Length == 0 ? "none" : ids[^1].ToString(System.Globalization.CultureInfo.InvariantCulture);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"rows={ids.Length}; first={first}; last={last}");
        """;

    private static Task WriteSourceAsync(string path, string source)
    {
        // Preserve meaningful byte-level cases: BOM, CRLF, Unicode and trailing whitespace.
        var encoding = new UTF8Encoding(true);
        var text = "// Controlled test source · 雪\r\n" + source.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal) + "\r\n  ";
        return File.WriteAllBytesAsync(path, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);
    }

    private static string Importer(bool atomic, string prefix = "", string suffix = "") => """
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
            {
        """ + prefix + """
                var state = output.Read();
                foreach (var row in input.Where(row => row.Id > state.Cursor))
                {
        """ + (atomic ? """
                    boundary(row.Id, WriteBoundary.Before);
                    state = new ImportState(row.Id, [.. state.Rows, row]);
                    output.Commit(state);
        """ : """
                    state = state with { Cursor = row.Id };
                    output.Commit(state);
                    boundary(row.Id, WriteBoundary.Before);
                    state = state with { Rows = [.. state.Rows, row] };
                    output.Commit(state);
        """) + """
                    boundary(row.Id, WriteBoundary.After);
                }
        """ + suffix + """
            }
        }
        """;

    private const string LoopingImporter = """
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
            {
                File.WriteAllText(Path.Combine(Environment.CurrentDirectory, "worker-pid.txt"), Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                while (true) Thread.Sleep(20);
            }
        }
        """;

    private static bool IsRunning(int pid)
    {
        try { using var process = Process.GetProcessById(pid); return !process.HasExited; }
        catch (ArgumentException) { return false; }
    }
}

[CollectionDefinition("Source recovery environment", DisableParallelization = true)]
public sealed class SourceRecoveryEnvironmentCollection { }
