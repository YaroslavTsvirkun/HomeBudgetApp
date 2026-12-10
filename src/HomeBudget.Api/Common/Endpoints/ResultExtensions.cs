using HomeBudget.Api.Common.Messaging;

namespace HomeBudget.Api.Common.Endpoints;

internal static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Error!);
    }

    public static IResult ToHttpResult<T>(this Result<T> result) => result.ToHttpResult(value =>
        value is Unit ? TypedResults.NoContent() : TypedResults.Ok(value));

    private static Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult ToProblem(Error error) => TypedResults.Problem(
        title: error.Code,
        detail: error.Message,
        statusCode: error.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError,
        });
}
