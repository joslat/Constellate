using GitHub.Copilot;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class CodingFailureDiagnosticsTests
{
    [Theory]
    [InlineData("authentication", CodingSessionErrorType.Authentication)]
    [InlineData("authorization", CodingSessionErrorType.Authorization)]
    [InlineData("policy", CodingSessionErrorType.Policy)]
    [InlineData("quota", CodingSessionErrorType.Quota)]
    [InlineData("rate_limit", CodingSessionErrorType.RateLimit)]
    [InlineData("context_limit", CodingSessionErrorType.ContextLimit)]
    [InlineData("query", CodingSessionErrorType.Query)]
    [InlineData("private-secret-unknown", CodingSessionErrorType.OtherReported)]
    [InlineData(" ", CodingSessionErrorType.Invalid)]
    [InlineData(null, CodingSessionErrorType.NotReported)]
    public void NativeErrorDiagnosticsKeepOnlyDocumentedExactCategories(string? type, CodingSessionErrorType expected)
    {
        var error = Capture(new { errorType = type, message = "private-secret-message", stack = "private-secret-stack",
            statusCode = 429, providerErrorCode = "private-secret-provider", url = "https://private-secret.invalid" });
        Assert.True(error.DataReported); Assert.Equal(expected, error.ErrorType);
        Assert.Equal(429, error.StatusCode); Assert.Equal(CodingRoutingValueState.Valid, error.StatusValue);
        Assert.Equal(CodingSessionErrorCode.NotReported, error.ErrorCode);
        Assert.DoesNotContain("private-secret", JsonSerializer.Serialize(error), StringComparison.Ordinal);
        Assert.DoesNotContain("private-secret", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void NativeErrorDiagnosticsClassifyOnlyDocumentedCodesAndNeverGuessUnknownValues()
    {
        (string? Code, CodingSessionErrorCode Expected)[] cases =
        [
            ("user_weekly_rate_limited", CodingSessionErrorCode.UserWeeklyRateLimited),
            ("user_global_rate_limited", CodingSessionErrorCode.UserGlobalRateLimited),
            ("rate_limited", CodingSessionErrorCode.RateLimited),
            ("user_model_rate_limited", CodingSessionErrorCode.UserModelRateLimited),
            ("integration_rate_limited", CodingSessionErrorCode.IntegrationRateLimited),
            ("quota_exceeded", CodingSessionErrorCode.QuotaExceeded),
            ("session_quota_exceeded", CodingSessionErrorCode.SessionQuotaExceeded),
            ("billing_not_configured", CodingSessionErrorCode.BillingNotConfigured),
            ("private-secret-unknown", CodingSessionErrorCode.OtherReported),
            ("RATE_LIMITED", CodingSessionErrorCode.OtherReported),
            ("\u0001private-secret", CodingSessionErrorCode.Invalid),
            (new string('x', 257), CodingSessionErrorCode.Invalid),
            (null, CodingSessionErrorCode.NotReported)
        ];
        foreach (var (code, expected) in cases)
        {
            var error = Capture(new { errorType = "rate_limit", errorCode = code, message = "private-secret-message" });
            Assert.Equal(expected, error.ErrorCode); Assert.Null(error.StatusCode);
            Assert.Equal(CodingRoutingValueState.NotReported, error.StatusValue);
            Assert.DoesNotContain("private-secret", JsonSerializer.Serialize(error), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void NativeErrorDiagnosticsDistinguishMissingDataFromAnObjectWithUnreportedFields(bool dataReported)
    {
        var error = Capture(dataReported ? new { errorType = (string?)null, message = (string?)null } : null);
        Assert.Equal(dataReported, error.DataReported); Assert.Equal(CodingSessionErrorType.NotReported, error.ErrorType);
        Assert.Equal(CodingSessionErrorCode.NotReported, error.ErrorCode); Assert.Null(error.StatusCode);
        Assert.Null(error.SubmittedMessageMatches);
    }

    [Fact]
    public void NativeErrorDiagnosticsNeverExposeAnInvalidNumericStatusAsAnHttpCode()
    {
        foreach (var status in new[] { 0, 99, 600, int.MaxValue })
        {
            var error = Capture(new { errorType = "query", message = "synthetic", statusCode = status });
            Assert.Null(error.StatusCode); Assert.Equal(CodingRoutingValueState.Invalid, error.StatusValue);
        }
    }

    private static CodingSessionErrorFacts Capture(object? data)
    {
        var value = SessionEvent.FromJson(JsonSerializer.Serialize(new { type = "session.error", id = Guid.NewGuid(), timestamp = DateTimeOffset.UtcNow, data }));
        return Assert.IsType<CodingSessionErrorFacts>(CodingNativeCapture.Capture(CodingRole.Importer, value).Error);
    }
}
