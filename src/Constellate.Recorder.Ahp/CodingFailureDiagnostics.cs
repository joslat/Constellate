namespace Constellate.Recorder.Ahp;

public enum CodingHttpFaultStage { NotReported, Forward, Body }
public enum CodingHttpFaultCategory { NotReported, Io, HttpRequest, Cancellation, Other }

/// <summary>Fixed historical HTTP observations, not response-body content or execution authority.</summary>
public sealed record CodingHttpDiagnostics(int Responses, int? LastStatusCode, CodingRoutingValueState LastStatusValue,
    CodingHttpFaultStage FirstFaultStage, CodingHttpFaultCategory FirstFaultCategory, int UnexpectedNativeCancellations);

public enum CodingSessionErrorType
{
    NotReported, Invalid, OtherReported, Authentication, Authorization, Policy, Quota, RateLimit, ContextLimit, Query
}
public enum CodingSessionErrorCode
{
    NotReported, Invalid, OtherReported, UserWeeklyRateLimited, UserGlobalRateLimited, RateLimited,
    UserModelRateLimited, IntegrationRateLimited, QuotaExceeded, SessionQuotaExceeded, BillingNotConfigured
}

/// <summary>Only closed classifications and validated numeric status; no native error strings.</summary>
public sealed record CodingSessionErrorFacts(bool DataReported, CodingSessionErrorType ErrorType, CodingSessionErrorCode ErrorCode,
    int? StatusCode, CodingRoutingValueState StatusValue, bool? SubmittedMessageMatches = null);

internal static class CodingFailureDiagnostics
{
    internal static (int? Code, CodingRoutingValueState State) HttpStatus(int? value) => value is null
        ? (null, CodingRoutingValueState.NotReported) : value is >= 100 and <= 599
        ? (value, CodingRoutingValueState.Valid) : (null, CodingRoutingValueState.Invalid);

    internal static CodingHttpFaultCategory Fault(Exception error) => error switch
    {
        OperationCanceledException => CodingHttpFaultCategory.Cancellation,
        HttpRequestException => CodingHttpFaultCategory.HttpRequest,
        IOException => CodingHttpFaultCategory.Io,
        _ => CodingHttpFaultCategory.Other
    };

    internal static CodingSessionErrorFacts SessionError(bool dataReported, string? type, string? code, int? status)
    {
        var numeric = HttpStatus(status);
        return new(dataReported, ErrorType(type), ErrorCode(code), numeric.Code, numeric.State);
    }
    private static CodingSessionErrorType ErrorType(string? value) => value switch
    {
        null => CodingSessionErrorType.NotReported,
        _ when !Valid(value) => CodingSessionErrorType.Invalid,
        "authentication" => CodingSessionErrorType.Authentication,
        "authorization" => CodingSessionErrorType.Authorization,
        "policy" => CodingSessionErrorType.Policy,
        "quota" => CodingSessionErrorType.Quota,
        "rate_limit" => CodingSessionErrorType.RateLimit,
        "context_limit" => CodingSessionErrorType.ContextLimit,
        "query" => CodingSessionErrorType.Query,
        _ => CodingSessionErrorType.OtherReported
    };
    private static CodingSessionErrorCode ErrorCode(string? value) => value switch
    {
        null => CodingSessionErrorCode.NotReported,
        _ when !Valid(value) => CodingSessionErrorCode.Invalid,
        "user_weekly_rate_limited" => CodingSessionErrorCode.UserWeeklyRateLimited,
        "user_global_rate_limited" => CodingSessionErrorCode.UserGlobalRateLimited,
        "rate_limited" => CodingSessionErrorCode.RateLimited,
        "user_model_rate_limited" => CodingSessionErrorCode.UserModelRateLimited,
        "integration_rate_limited" => CodingSessionErrorCode.IntegrationRateLimited,
        "quota_exceeded" => CodingSessionErrorCode.QuotaExceeded,
        "session_quota_exceeded" => CodingSessionErrorCode.SessionQuotaExceeded,
        "billing_not_configured" => CodingSessionErrorCode.BillingNotConfigured,
        _ => CodingSessionErrorCode.OtherReported
    };
    private static bool Valid(string value) => value.Length is > 0 and <= 256 && !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
}
