using Microsoft.AspNetCore.WebUtilities;

namespace MockPlayFab.Server.Infrastructure;

/// <summary>Response envelopes shaped like PlayFab's: { code, status, data } or { code, status, error, errorCode, errorMessage }.</summary>
internal static class PlayFabResults
{
    public static IResult Ok(object data) =>
        Results.Json(new { code = 200, status = "OK", data });

    public static IResult Error(int httpStatus, string error, int errorCode, string errorMessage) =>
        Results.Json(
            new { code = httpStatus, status = ReasonPhrases.GetReasonPhrase(httpStatus), error, errorCode, errorMessage },
            statusCode: httpStatus);

    public static IResult NotAuthenticated() =>
        Error(401, "NotAuthenticated", 1074, "This API method requires a valid session ticket");

    public static IResult InvalidParams(string message) =>
        Error(400, "InvalidParams", 1000, message);

    // Real PlayFab wraps CloudScript exceptions in a 200 response. This mock returns 500 for anything unhandled.
    public static IApplicationBuilder UsePlayFabErrors(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            try
            {
                await next(context);
            }
            catch (Exception ex) when (!context.Response.HasStarted)
            {
                var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("MockPlayFab");
                logger.LogError(ex, "Unhandled error on {Path}", context.Request.Path);
                await Error(500, "InternalServerError", 1110, ex.Message).ExecuteAsync(context);
            }
        });
}
