using HomeBudget.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HomeBudget.Api.Common.Endpoints;

/// <summary>Translates use-case results into HTTP responses (RFC 9457 problem details for failures).</summary>
internal static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Failure!);
    }

    public static IResult ToHttpResult<T>(this Result<T> result) => result.ToHttpResult(value =>
        value is Unit ? TypedResults.NoContent() : TypedResults.Ok(value));

    public static IResult ToCreated(this Result<Guid> result, Func<Guid, string> location) =>
        result.ToHttpResult(id => TypedResults.Created(location(id), new CreatedResponse(id)));

    private static ProblemHttpResult ToProblem(Failure failure) => TypedResults.Problem(
        title: failure.Code,
        detail: failure.Message,
        statusCode: StatusCodeOf(failure.Kind),
        extensions: failure.Details.Count == 0
            ? null
            : new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["errors"] = failure.Details.Select(d => new FailureDetail(d.Code, d.Message)).ToList(),
            });

    private static int StatusCodeOf(FailureKind kind) => kind switch
    {
        FailureKind.Validation => StatusCodes.Status400BadRequest,
        FailureKind.NotFound => StatusCodes.Status404NotFound,
        FailureKind.Conflict => StatusCodes.Status409Conflict,
        FailureKind.Forbidden => StatusCodes.Status403Forbidden,
        FailureKind.Unauthorized => StatusCodes.Status401Unauthorized,
        _ => StatusCodes.Status500InternalServerError,
    };
}

internal sealed record CreatedResponse(Guid Id);

internal sealed record FailureDetail(string Code, string Message);
