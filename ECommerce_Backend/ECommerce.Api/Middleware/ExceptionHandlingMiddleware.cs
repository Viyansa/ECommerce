using ECommerce.Api.Services;

namespace ECommerce.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (NotFoundException exception)
        {
            await WriteErrorAsync(context, StatusCodes.Status404NotFound, "Not Found", exception.Message);
        }
        catch (ConflictException exception)
        {
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, "Conflict", exception.Message);
        }
        catch (BusinessValidationException exception)
        {
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, "Validation Error", exception.Message);
        }
    }

    private async Task WriteErrorAsync(HttpContext context, int statusCode, string title, string detail)
    {
        logger.LogInformation("Request failed with {StatusCode}: {Detail}", statusCode, detail);
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new
        {
            status = statusCode,
            title,
            detail
        });
    }
}
