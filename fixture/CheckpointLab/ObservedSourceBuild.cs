using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Xml.Linq;
using Constellate.Checks;

namespace CheckpointLab;

/// <summary>One fresh build directory, exact source snapshots and owned compiler/worker processes.</summary>
internal sealed class ObservedSourceBuild
{
    private const int WindowsProcessPathLimit = 260;
    private static readonly string[] EvidenceFiles = ["ImportBatch.cs", "SummaryExport.cs", "Worker.cs", "ObservedRecovery.csproj",
        "NuGet.Config", "global.json", "control.json", "fault.json", "resumed.json",
        "build.stdout.log", "build.stderr.log", "control.stdout.log", "control.stderr.log", "interrupt.stdout.log", "interrupt.stderr.log",
        "resume.stdout.log", "resume.stderr.log", "import-state.json", "import-state.json.pending"];
    private readonly SourceArtifact originalImporter;
    private readonly SourceArtifact originalExporter;
    private readonly string supportPath;
    private readonly string supportDigest;
    private readonly string copiedSupportPath;
    private readonly string workerPath;
    private readonly string dotnet;
    private readonly bool explicitHost;
    private (string Path, long Length)[] outputFiles = [];
    public string Directory { get; }
    public string EvidenceDirectory { get; }
    public SourceArtifact Importer { get; }
    public SourceArtifact Exporter { get; }
    public string AssemblyDigest { get; private set; } = "";

    private ObservedSourceBuild(string directory, string evidenceDirectory, SourceArtifact importer, SourceArtifact exporter, string support, string digest,
        string dotnet, bool explicitHost)
    {
        this.dotnet = dotnet; this.explicitHost = explicitHost;
        Directory = directory; EvidenceDirectory = evidenceDirectory; originalImporter = importer; originalExporter = exporter;
        Importer = importer with { Path = Path.Combine(directory, "ImportBatch.cs") };
        Exporter = exporter with { Path = Path.Combine(directory, "SummaryExport.cs") };
        supportPath = support; supportDigest = digest;
        workerPath = Path.Combine(directory, "output", "ObservedRecovery.dll");
        copiedSupportPath = Path.Combine(directory, "output", Path.GetFileName(support));
    }

    public static async Task<ObservedSourceBuild> CreateAsync(SourceArtifact importer, SourceArtifact exporter,
        string parent, SourceRecoveryLimits limits, CancellationToken ct, string? dotnetPath = null)
    {
        var dotnet = dotnetPath is null ? Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet" : ValidateDotnet(dotnetPath);
        if (!Path.IsPathFullyQualified(parent) || !System.IO.Directory.Exists(parent))
            throw new ArgumentException("An existing absolute app-owned work directory is required.", nameof(parent));
        parent = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
        RequireRealDirectory(parent);
        var importerBytes = await VerifiedBytesAsync(importer, ct);
        var exporterBytes = await VerifiedBytesAsync(exporter, ct);
        var support = typeof(DurableStateFile).Assembly.Location;
        var digest = await HashAsync(support, ct);
        var evidence = Path.Combine(parent, "source-recovery-" + Guid.NewGuid().ToString("N"));
        if (Path.Exists(evidence)) throw new IOException("A fresh owned source build directory is required.");
        System.IO.Directory.CreateDirectory(evidence);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(evidence, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        ObservedSourceBuild? build = null;
        try
        {
            // Both dotnet and its compiler use the project folder as a native process working directory.
            var directory = OperatingSystem.IsWindows() && evidence.Length >= WindowsProcessPathLimit ? CreateShortWindowsDirectory() : evidence;
            build = new ObservedSourceBuild(directory, evidence, importer, exporter, support, digest, dotnet, dotnetPath is not null);
            await File.WriteAllBytesAsync(build.Importer.Path, importerBytes, ct);
            await File.WriteAllBytesAsync(build.Exporter.Path, exporterBytes, ct);
            await File.WriteAllTextAsync(Path.Combine(directory, "Worker.cs"), Worker, new UTF8Encoding(false), ct);
            // No parent/user Directory.Build imports or adjacent source files enter this generated project.
            var project = new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
                new XElement("PropertyGroup", new XElement("OutputType", "Exe"), new XElement("TargetFramework", "net10.0"),
                    new XElement("AssemblyName", "ObservedRecovery"), new XElement("Nullable", "enable"),
                    new XElement("ImplicitUsings", "enable"), new XElement("TreatWarningsAsErrors", "true"),
                    new XElement("EnableDefaultCompileItems", "false"), new XElement("ImportDirectoryBuildProps", "false"),
                    new XElement("ImportDirectoryBuildTargets", "false"), new XElement("ImportDirectoryPackagesProps", "false"), new XElement("NuGetAudit", "false")),
                new XElement("ItemGroup", new[] { "Worker.cs", "ImportBatch.cs", "SummaryExport.cs" }.Select(name =>
                    new XElement("Compile", new XAttribute("Include", name)))),
                new XElement("ItemGroup", new XElement("Reference", new XAttribute("Include", "CheckpointLab"),
                    new XElement("HintPath", support), new XElement("Private", "true"))));
            await File.WriteAllTextAsync(Path.Combine(directory, "ObservedRecovery.csproj"), project.ToString(), ct);
            await File.WriteAllTextAsync(Path.Combine(directory, "NuGet.Config"), "<configuration><packageSources><clear /></packageSources></configuration>", ct);
            await File.WriteAllTextAsync(Path.Combine(directory, "global.json"), """{"sdk":{"version":"10.0.400","rollForward":"latestPatch","allowPrerelease":false}}""", ct);
            await build.VerifyInputsAsync(ct);
            var result = await build.RunAsync("build", ["build", Path.Combine(directory, "ObservedRecovery.csproj"),
                "--configuration", "Release", "--output", Path.Combine(directory, "output"), "--disable-build-servers", "--no-self-contained",
                "-p:ImportDirectoryBuildProps=false", "-p:ImportDirectoryBuildTargets=false", "-p:ImportDirectoryPackagesProps=false", "-p:UseSharedCompilation=false",
                "-p:RestoreConfigFile=" + Path.Combine(directory, "NuGet.Config"), "-p:NuGetAudit=false", "-nodeReuse:false", "-noAutoResponse"], limits.BuildTimeout, ct);
            if (result.ExitCode != 0) throw new InvalidDataException("Observed source did not build; no recovery result is available. The owned build logs retain diagnostics.");
            await build.VerifyInputsAsync(ct);
            if (await HashAsync(build.copiedSupportPath, ct) != digest) throw new InvalidDataException("The compiled fixture support differs from the bound support assembly.");
            build.AssemblyDigest = await HashAsync(build.workerPath, ct);
            if (directory != evidence)
                build.outputFiles = new DirectoryInfo(Path.Combine(directory, "output")).EnumerateFiles().Select(file => (file.FullName, file.Length)).ToArray();
            return build;
        }
        catch (Exception error)
        {
            if (build is null) error.Data["SourceRecoveryRunDirectory"] = evidence;
            else build.RecordFailure(error);
            throw;
        }
    }

    internal async Task RetainResultAsync(string statePath, CancellationToken ct)
    {
        if (Directory == EvidenceDirectory) return;
        ct.ThrowIfCancellationRequested();
        CopyEvidence(keepExisting: false, ct);
        foreach (var source in new[] { Importer, Exporter })
            if (await HashAsync(EvidencePath(source.Path), ct) != source.Digest) throw new InvalidDataException("The retained observed source differs from the tested bytes.");
        if (await HashAsync(EvidencePath(workerPath), ct) != AssemblyDigest || await HashAsync(EvidencePath(copiedSupportPath), ct) != supportDigest)
            throw new InvalidDataException("The retained worker or fixture support differs from the tested bytes.");
        if (await HashAsync(EvidencePath(statePath), ct) != await HashAsync(statePath, ct))
            throw new InvalidDataException("The retained recovery state differs from the measured output.");
        RemoveScratch();
    }

    internal void RecordFailure(Exception error)
    {
        error.Data["SourceRecoveryRunDirectory"] = EvidenceDirectory;
        if (Directory == EvidenceDirectory || !System.IO.Directory.Exists(Directory)) return;
        try { CopyEvidence(keepExisting: true, CancellationToken.None); }
        catch (Exception evidenceError) when (evidenceError is IOException or UnauthorizedAccessException)
        { error.Data["SourceRecoveryScratchDirectory"] = Directory; return; }
        try { RemoveScratch(); }
        catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
        { error.Data["SourceRecoveryScratchDirectory"] = Directory; }
    }

    internal string EvidencePath(string executionPath) => Path.Combine(EvidenceDirectory, Path.GetRelativePath(Directory, executionPath));

    private void CopyEvidence(bool keepExisting, CancellationToken ct)
    {
        RequireRealDirectory(Directory);
        RequireRealDirectory(EvidenceDirectory);
        foreach (var name in EvidenceFiles)
        {
            var file = Path.Combine(Directory, name);
            if (!File.Exists(file)) continue;
            if (new FileInfo(file).Length > 1_048_576)
                throw new IOException("An observed recovery evidence file exceeds the one-MiB copy bound.");
            Copy(file);
        }
        var output = Path.Combine(Directory, "output");
        if (outputFiles.Length != 0)
        {
            RequireRealDirectory(output);
            var destination = EvidencePath(output);
            System.IO.Directory.CreateDirectory(destination);
            RequireRealDirectory(destination);
            foreach (var (file, length) in outputFiles)
            {
                if (new FileInfo(file).Length != length) throw new IOException("A compiled output changed length before evidence was retained.");
                Copy(file);
            }
        }

        void Copy(string path)
        {
            ct.ThrowIfCancellationRequested();
            var destination = EvidencePath(path);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 ||
                (Path.Exists(destination) && (File.GetAttributes(destination) & FileAttributes.ReparsePoint) != 0))
                throw new IOException("Source recovery evidence must not be redirected.");
            if (!keepExisting || !File.Exists(destination)) File.Copy(path, destination);
        }
    }

    private void RemoveScratch()
    {
        RequireRealDirectory(Directory);
        System.IO.Directory.Delete(Directory, recursive: true);
    }

    private static void RequireRealDirectory(string directory)
    {
        for (var ancestor = new DirectoryInfo(directory); ancestor is not null; ancestor = ancestor.Parent)
            if ((ancestor.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("The owned build directory must not be redirected.");
    }

    [SupportedOSPlatform("windows")]
    private static string CreateShortWindowsDirectory()
    {
        var name = "cs-" + Guid.NewGuid().ToString("N");
        var root = Path.GetFullPath(Path.GetTempPath());
        var directory = Path.Combine(root, name);
        if (directory.Length >= WindowsProcessPathLimit)
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (local.Length > 0) { root = Path.Combine(local, "Temp"); directory = Path.Combine(root, name); }
        }
        if (directory.Length >= WindowsProcessPathLimit || Path.Exists(directory))
            throw new IOException("Could not create a fresh temporary source build directory within the Windows process path limit.");
        RequireRealDirectory(root);
        using var identity = WindowsIdentity.GetCurrent();
        var owner = identity.User ?? throw new IOException("Could not identify the source build directory owner.");
        var security = new DirectorySecurity();
        security.SetOwner(owner);
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(directory).Create(security);
        RequireRealDirectory(directory);
        return directory;
    }

    private static async Task<byte[]> VerifiedBytesAsync(SourceArtifact source, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(source.Id) || !Path.IsPathFullyQualified(source.Path))
            throw new InvalidDataException("Observed source requires its independent artifact identity and absolute path.");
        if (new FileInfo(source.Path).Length > 1_048_576) throw new InvalidDataException("Observed fixture source exceeds the one-MiB build bound.");
        var bytes = await File.ReadAllBytesAsync(source.Path, ct);
        if (bytes.Length > 1_048_576) throw new InvalidDataException("Observed fixture source exceeds the one-MiB build bound.");
        if (Hash(bytes) != source.Digest) throw new InvalidDataException("Observed source no longer matches its full digest.");
        return bytes;
    }

    private async Task VerifyInputsAsync(CancellationToken ct)
    {
        foreach (var source in new[] { originalImporter, originalExporter, Importer, Exporter })
            if (await HashAsync(source.Path, ct) != source.Digest) throw new InvalidDataException("Observed source changed during build or execution; no recovery result is available.");
        if (await HashAsync(supportPath, ct) != supportDigest) throw new InvalidDataException("Fixture support changed during build or execution.");
    }

    public async Task VerifyAsync(CancellationToken ct)
    {
        await VerifyInputsAsync(ct);
        if (await HashAsync(workerPath, ct) != AssemblyDigest || await HashAsync(copiedSupportPath, ct) != supportDigest)
            throw new InvalidDataException("The tested worker or fixture support changed during execution.");
    }

    public async Task<(int ExitCode, int ProcessId)> RunWorkerAsync(string mode, string[] arguments, TimeSpan timeout, CancellationToken ct)
    {
        await VerifyAsync(ct);
        return await RunAsync(mode, [workerPath, mode, .. arguments], timeout, ct);
    }

    private async Task<(int ExitCode, int ProcessId)> RunAsync(string label, string[] arguments, TimeSpan timeout, CancellationToken ct)
    {
        if (explicitHost) ValidateDotnet(dotnet);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(timeout);
        var start = new ProcessStartInfo(dotnet)
        { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Directory, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        start.Environment.Clear();
        foreach (var key in new[] { "SystemRoot", "WINDIR", "PATH", "PATHEXT", "TEMP", "TMP", "TMPDIR", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "ProgramData" })
            if (Environment.GetEnvironmentVariable(key) is { } value) start.Environment[key] = value;
        var profile = Path.Combine(Directory, "profile"); System.IO.Directory.CreateDirectory(profile);
        foreach (var key in new[] { "HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "DOTNET_CLI_HOME" }) start.Environment[key] = profile;
        start.Environment["NUGET_PACKAGES"] = Path.Combine(Directory, "packages");
        start.Environment["DOTNET_NOLOGO"] = "1"; start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1"; start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        start.Environment["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "false"; start.Environment["MSBuildEnableWorkloadResolver"] = "false";
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        using var process = Process.Start(start) ?? throw new IOException("Could not start the owned source recovery process.");
        var stdout = CaptureAsync(process.StandardOutput, Path.Combine(Directory, label + ".stdout.log"), deadline.Token);
        var stderr = CaptureAsync(process.StandardError, Path.Combine(Directory, label + ".stderr.log"), deadline.Token);
        try
        {
            await process.WaitForExitAsync(deadline.Token);
            await Task.WhenAll(stdout, stderr);
            return (process.ExitCode, process.Id);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && deadline.IsCancellationRequested)
        { throw new TimeoutException("The owned source recovery " + label + " deadline elapsed; no measurement is available."); }
        finally
        {
            if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(CancellationToken.None); }
            // Observe both pipe tasks even when cancellation killed the owned process.
            try { await Task.WhenAll(stdout, stderr); } catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
        }
    }

    private static string ValidateDotnet(string path)
    {
        var expectedName = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
        if (!Path.IsPathFullyQualified(path) || Path.GetFileName(path) != expectedName || !File.Exists(path))
            throw new ArgumentException("An existing absolute platform-named dotnet host is required.", nameof(path));
        path = Path.GetFullPath(path);
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new IOException("The explicit dotnet host must be a real file, without redirection.");
        for (var directory = new DirectoryInfo(Path.GetDirectoryName(path)!); directory is not null; directory = directory.Parent)
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("The explicit dotnet host must have no redirected ancestors.");
        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(path) &
            (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) == 0)
            throw new ArgumentException("The explicit dotnet host must be executable.", nameof(path));
        return path;
    }

    private static async Task CaptureAsync(StreamReader reader, string path, CancellationToken ct)
    {
        await using var log = new StreamWriter(path, false, new UTF8Encoding(false));
        var buffer = new char[4096]; var retained = 0;
        while (await reader.ReadAsync(buffer.AsMemory(), ct) is var read && read > 0)
        {
            var keep = Math.Min(read, 65_536 - retained);
            if (keep > 0) { await log.WriteAsync(buffer.AsMemory(0, keep), ct); retained += keep; }
        }
    }

    private static string Hash(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static async Task<string> HashAsync(string path, CancellationToken ct)
    { await using var file = File.OpenRead(path); return "sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct)); }

    private const string Worker = """
        using System.Text.Json;
        using CheckpointLab;

        static void Receipt(string path, object value)
        {
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(file, value);
            file.Flush(flushToDisk: true);
        }
        static string Summary(IEnumerable<InputRow> rows)
        {
            var value = CheckpointLab.Live.SummaryExport.Export(rows);
            if (value is null || value.Length > 8_192) throw new InvalidDataException();
            return value;
        }
        var phase = "arguments";
        try
        {
            if (args is ["control", var controlPath])
            {
                phase = "control-export";
                var text = Summary(DurableStateFile.Input());
                var empty = Summary([]);
                var subset = Summary(DurableStateFile.Input().Reverse().Take(3));
                phase = "control-receipt";
                Receipt(controlPath, new { ProcessId = Environment.ProcessId, Summary = text, ControlSummary = text,
                    EmptySummary = empty, SubsetSummary = subset });
                return 0;
            }
            if (args.Length is not (3 or 5) || args[0] is not ("interrupt" or "resume")) return 2;
            var statePath = args[1];
            using var exclusive = new FileStream(statePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var faultRow = args[0] == "interrupt" ? int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : (int?)null;
            var faultBoundary = args.Length == 5 && args[4] == "after" ? WriteBoundary.After : WriteBoundary.Before;
            void AtBoundary(int row, WriteBoundary boundary)
            {
                if (row == faultRow && boundary == faultBoundary)
                {
                    Receipt(args[2], new { ProcessId = Environment.ProcessId, Row = row, Boundary = boundary.ToString().ToLowerInvariant() });
                    Environment.Exit(17);
                }
            }
            var state = new DurableStateFile(statePath);
            phase = "import";
            CheckpointLab.Live.ImportBatch.Run(state, DurableStateFile.Input(), AtBoundary);
            if (args[0] == "interrupt") return 3;
            if (new FileInfo(statePath).Length > 1_048_576) throw new InvalidDataException();
            phase = "recovered-export";
            var recovered = Summary(state.Read().Rows);
            phase = "repeated-control";
            var control = Summary(DurableStateFile.Input());
            phase = "resume-receipt";
            Receipt(args[2], new { ProcessId = Environment.ProcessId,
                Summary = recovered, ControlSummary = control });
            return 0;
        }
        catch (Exception error)
        {
            var category = error switch
            {
                InvalidDataException => "data", IOException => "io", UnauthorizedAccessException => "access",
                OperationCanceledException => "cancelled", ArgumentException => "argument", _ => "other"
            };
            var operation = "";
            try
            {
                if (error.Data[DurableStateFile.CommitOperationDataKey] is string tag &&
                    tag is "pending-open" or "serialize" or "flush" or "close" or "publish")
                    operation = " operation=" + tag;
            }
            catch (Exception) { } // Missing/unreadable tags leave the ordinary fixed diagnostic unchanged.
            // Private bounded stderr only; exception messages, stacks, paths and source never enter this line.
            try { Console.Error.WriteLine("source-recovery-fault phase=" + phase + " category=" + category +
                " hresult=" + error.HResult.ToString("X8", System.Globalization.CultureInfo.InvariantCulture) + operation); }
            catch (Exception) { } // Diagnostic failure must preserve the original fixed failure exit code.
            return 2;
        }
        """;
}
