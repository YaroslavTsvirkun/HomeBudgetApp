using HomeBudget.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Http.HttpResults;

namespace HomeBudget.Api.Common.Endpoints;

/// <summary>Перетворює результати сценаріїв на HTTP-відповіді (відмови — у форматі problem details за RFC 9457).</summary>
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

    /// <summary>201 Created з адресою нового ресурсу, побудованою за іменем маршруту, а не складеною рядком.</summary>
    /// <param name="routeValues">Параметри маршруту для ідентифікатора створеного ресурсу.</param>
    public static IResult ToCreatedAtRoute(this Result<Guid> result, string routeName, Func<Guid, object> routeValues)
    {
        ArgumentNullException.ThrowIfNull(routeValues);
        return result.ToHttpResult(id => TypedResults.CreatedAtRoute(new CreatedResponse(id), routeName, routeValues(id)));
    }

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

/// <summary>Тіло відповіді 201 Created: ідентифікатор нового ресурсу.</summary>
public sealed record CreatedResponse(Guid Id);

/// <summary>Окрема помилка валідації в полі <c>errors</c> problem details.</summary>
public sealed record FailureDetail(string Code, string Message);
