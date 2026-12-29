using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Themes.Application;

namespace TideWatch.Themes.Controllers;

/// <summary>Turns the application's own errors into problem details. Anything else stays a plain 500.</summary>
public sealed class ErrorResponses(IProblemDetailsService problems) : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        int? status = exception switch
        {
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            _ => null,
        };
        if (status is null)
        {
            return ValueTask.FromResult(false);
        }

        context.Response.StatusCode = status.Value;
        return problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Detail = exception.Message },
        });
    }
}
