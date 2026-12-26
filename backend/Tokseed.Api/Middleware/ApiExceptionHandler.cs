using Microsoft.AspNetCore.Diagnostics;
using Tokseed.Api.Exceptions;

namespace Tokseed.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception error, CancellationToken token)
    {
        if (error is ApiException known)
        {
            await Results.Problem(statusCode: known.StatusCode, detail: known.Message).ExecuteAsync(context);
            return true;
        }

        logger.LogError(error, "Request {TraceIdentifier} failed.", context.TraceIdentifier);
        await Results.Problem(statusCode: 500).ExecuteAsync(context);
        return true;
    }
}
