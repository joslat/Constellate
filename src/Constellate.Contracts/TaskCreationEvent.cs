using System.Security.Cryptography;
using System.Text;

namespace Constellate.Contracts;

public static class TaskCreationEvent
{
    public const string Owner = "constellate-workspace-tasks";
    public const string SourcePrefix = "host:task-created:";

    public static string Identity(string workspace, string task)
    {
        var input = $"{Encoding.UTF8.GetByteCount(workspace)}:{workspace}{Encoding.UTF8.GetByteCount(task)}:{task}";
        return SourcePrefix + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }
}
