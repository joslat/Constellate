using System.Security.Cryptography;

namespace Constellate.App;

/// <summary>
/// A secret this process makes for one private connection: a coding scope and its observer, the check recorder, the hand-over.
/// 32 random bytes as hex, registered with the run log as it is made, so no line ever holds it (docs/cross-platform/diagnostics.md).
/// </summary>
internal static class MintedSecret
{
    internal static string New()
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        RunLog.Redact(secret);
        return secret;
    }
}
