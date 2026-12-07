using System.Text.Json;
using ECommerce.Api.Middleware;
using ECommerce.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerce.Tests.Middleware;

public class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData("not-found", StatusCodes.Status404NotFound, "Not Found")]
    [InlineData("conflict", StatusCodes.Status409Conflict, "Conflict")]
    [InlineData("validation", StatusCodes.Status400BadRequest, "Validation Error")]
    public async Task InvokeAsync_MapsKnownExceptionsToTheirHttpResponses(
        string exceptionType,
        int expectedStatusCode,
        string expectedTitle)
    {
        Exception exception = exceptionType switch
        {
            "not-found" => new NotFoundException("Missing record."),
            "conflict" => new ConflictException("Duplicate record."),
            "validation" => new BusinessValidationException("Invalid input."),
            _ => throw new ArgumentOutOfRangeException(nameof(exceptionType))
        };
        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromException(exception),
            NullLogger<ExceptionHandlingMiddleware>.Instance);
        var context = new DefaultHttpContext();
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        responseBody.Position = 0;
        using var document = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(expectedStatusCode, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(expectedTitle, document.RootElement.GetProperty("title").GetString());
    }
}
