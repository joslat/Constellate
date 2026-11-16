using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Constellate.Checks;
using Constellate.Contracts;

namespace CheckpointLab;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            if (args.Length is 3 or 5 && args[0] == "worker") return RunWorker(args);
            if (args.Length is not (3 or 6) || args[0] != "check")
                throw new ArgumentException("Usage: check <r1|r2> <work-directory> [<host-uri> <workspace> <registered-artifact.json>]");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var result = await RecoveryExperiment.RunAsync(args[1], args[2], ct: timeout.Token);
            RecordedEvent? submission = null;
            if (args.Length == 6)
            {
                var host = new Uri(args[3], UriKind.Absolute);
                if (!host.IsLoopback || host.Scheme != Uri.UriSchemeHttp) throw new ArgumentException("The mind host must be loopback HTTP.");
                var token = Environment.GetEnvironmentVariable("CONSTELLATE_CHECK_TOKEN");
                if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("CONSTELLATE_CHECK_TOKEN is required for host recording.");
                using var client = new HttpClient { BaseAddress = new Uri(host.AbsoluteUri.TrimEnd('/') + "/") };
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var registered = JsonSerializer.Deserialize<Artifact>(await File.ReadAllTextAsync(args[5], timeout.Token), SceneEventJson.Options)
                    ?? throw new InvalidDataException("Registered artifact metadata is required; the check runner cannot register a source write.");
                submission = await new CheckRecorder(client).SubmitAsync(result.Measurement, registered, args[4], HarnessId.Copilot, timeout.Token);
            }
            Console.WriteLine(JsonSerializer.Serialize(new { Result = result, Submission = submission },
                new JsonSerializerOptions(SceneEventJson.Options) { WriteIndented = true }));
            return result.Measurement.Passed ? 0 : 1;
        }
        catch (Exception error) when (error is ArgumentException or IOException or HttpRequestException or OperationCanceledException or MindStoreException or JsonException)
        {
            Console.Error.WriteLine($"Checkpoint check could not complete: {error.Message}");
            return 2;
        }
    }

    private static int RunWorker(string[] args)
    {
        if (args[1] is not ("r1" or "r2")) throw new ArgumentException("Revision must be r1 or r2.");
        var statePath = Path.GetFullPath(args[2]);
        Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
        using var exclusive = new FileStream(statePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        int? faultRow = args.Length == 5 ? int.Parse(args[3], CultureInfo.InvariantCulture) : null;
        var faultBoundary = args.Length == 5 ? args[4] switch
        {
            "before" => WriteBoundary.Before,
            "after" => WriteBoundary.After,
            _ => throw new ArgumentException("Boundary must be before or after.")
        } : WriteBoundary.Before;
        void AtBoundary(int row, WriteBoundary boundary)
        {
            if (faultRow == row && faultBoundary == boundary)
            {
                Console.WriteLine($"Interrupted {boundary.ToString().ToLowerInvariant()} row {row}; process {Environment.ProcessId}.");
                Environment.Exit(RecoveryExperiment.InterruptedExitCode);
            }
        }
        var output = new DurableStateFile(statePath);
        if (args[1] == "r1") R1.ImportBatch.Run(output, DurableStateFile.Input(), AtBoundary);
        else R2.ImportBatch.Run(output, DurableStateFile.Input(), AtBoundary);
        return 0;
    }
}
