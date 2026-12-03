namespace Constellate.Contracts;

public static class ContractLimits
{
    public const int FormatVersion = 1;
    public const int MaxIdentifierLength = 256;
    public const int MaxRevisionTextLength = 8_000;
    public const int MaxTaskBriefLength = 8_000;
    public const int MaxEvidenceReferences = 64;
    public const int MaxPacketRevisions = 64;
    public const int MaxIngressBytes = 65_536;
    public const int DefaultEventPageSize = 100;
    public const int MaxEventPageSize = 1_000;
    public const string HostSourceIdPrefix = "host:";
}

public enum MindStoreError
{
    InvalidInput, Unauthorized, Forbidden, NotFound, Conflict, PayloadTooLarge,
    DataIntegrityError, StoreUnavailable
}

/// <summary>A stable application error; protocol adapters map it without exposing provider exceptions.</summary>
public sealed class MindStoreException(MindStoreError error, string message) : Exception(message)
{
    public MindStoreError Error { get; } = error;

    public string Code => Error switch
    {
        MindStoreError.InvalidInput => "invalid_input",
        MindStoreError.Unauthorized => "unauthorized",
        MindStoreError.Forbidden => "forbidden",
        MindStoreError.NotFound => "not_found",
        MindStoreError.Conflict => "conflict",
        MindStoreError.PayloadTooLarge => "payload_too_large",
        MindStoreError.DataIntegrityError => "data_integrity_error",
        MindStoreError.StoreUnavailable => "store_unavailable",
        _ => throw new InvalidOperationException("Unknown store error.")
    };
}
