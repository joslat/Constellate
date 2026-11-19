using System.Diagnostics;
using System.Globalization;
using System.Text;
using Constellate.Contracts;

namespace Constellate.Shared;

/// <summary>One exact creation rule, linked internally into both ends of the private CLI handoff.</summary>
internal static class CliProcessCreation
{
    internal static string Read(Process process)
    {
        var pid = process.Id;
        if (pid <= 0) throw Invalid();
        if (OperatingSystem.IsLinux())
            return Linux(pid, ReadBounded($"/proc/{pid.ToString(CultureInfo.InvariantCulture)}/stat", 4096),
                ReadBounded("/proc/sys/kernel/random/boot_id", 64));
        var platform = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : throw Invalid();
        var ticks = process.StartTime.ToUniversalTime().Ticks;
        if (ticks <= 0 || ticks > DateTime.MaxValue.Ticks) throw Invalid();
        return "v2:" + platform + ":" + ticks.ToString(CultureInfo.InvariantCulture);
    }

    internal static bool Matches(Process process, string stamp) =>
        stamp is { Length: > 0 and <= CliBridgeProtocol.MaxCreationStampCharacters } &&
        string.Equals(Read(process), stamp, StringComparison.Ordinal);

    internal static string Linux(int pid, string stat, string bootId)
    {
        if (pid <= 0 || stat.Length > 4096 || bootId.Length > 64) throw Invalid();
        // Kernel lines have one LF; no culture, whitespace or case normalization supplies identity.
        var boot = bootId.EndsWith('\n') ? bootId[..^1] : bootId;
        if (!Guid.TryParseExact(boot, "D", out var parsedBoot) || parsedBoot == Guid.Empty ||
            boot != parsedBoot.ToString("D")) throw Invalid();
        var prefix = pid.ToString(CultureInfo.InvariantCulture) + " (";
        var close = stat.LastIndexOf(')');
        if (!stat.StartsWith(prefix, StringComparison.Ordinal) || close < prefix.Length ||
            close + 1 >= stat.Length || stat[close + 1] != ' ') throw Invalid();
        // The command can contain spaces and parentheses. Fields after its final ')' begin at field3.
        var fields = stat[(close + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 20 || fields[0].Length != 1 ||
            !ulong.TryParse(fields[19], NumberStyles.None, CultureInfo.InvariantCulture, out var counter) ||
            fields[19] != counter.ToString(CultureInfo.InvariantCulture)) throw Invalid();
        return "v2:linux:" + boot + ":" + fields[19];
    }

    private static string ReadBounded(string path, int limit)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var bytes = new byte[limit + 1]; var count = 0;
        while (count < bytes.Length)
        {
            var read = file.Read(bytes.AsSpan(count));
            if (read == 0) break;
            count += read;
        }
        if (count == 0 || count > limit) throw Invalid();
        return Encoding.UTF8.GetString(bytes, 0, count);
    }

    private static InvalidDataException Invalid() => new("cli_process_creation_unavailable");
}
