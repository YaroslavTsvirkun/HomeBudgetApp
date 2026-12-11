using HomeBudget.Domain.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HomeBudget.Api.Common.Errors;

/// <summary>Maps invariant violations and persistence conflicts to RFC 9457 responses.</summary>
internal sealed class ApiExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = ProblemFor(exception);
        if (problem is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = problem.Status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = problem.Status, Title = problem.Title, Detail = problem.Detail },
        });
    }

    private static KnownProblem? ProblemFor(Exception exception) => exception switch
    {
        DomainException e => new KnownProblem(StatusCodes.Status400BadRequest, e.Code, e.Message),
        DbUpdateConcurrencyException => new KnownProblem(
            StatusCodes.Status409Conflict, "concurrency.conflict", "The record was changed by another user. Reload and try again."),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => new KnownProblem(
            StatusCodes.Status409Conflict, "unique.violation", "A record with the same values already exists."),
        _ => null,
    };

    private sealed record KnownProblem(int Status, string Title, string Detail);
}
