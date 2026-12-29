using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Flow.Infrastructure.Gmgn;

namespace TideWatch.Flow.Infrastructure;

/// <summary>When GMGN gives no answer, says why instead of failing with a bare 500.</summary>
public sealed class GmgnProblemHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not GmgnException refusal)
        {
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = refusal.Message,
                Extensions = { ["code"] = refusal.Problem.ToString() },
            },
        });
    }
}
