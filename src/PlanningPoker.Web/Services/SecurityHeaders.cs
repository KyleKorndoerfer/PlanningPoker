namespace PlanningPoker.Web.Services;

/// <summary>
/// Adds browser security headers to every response. The Content Security Policy only allows
/// scripts, styles, fonts and connections from this site, so even if someone managed to inject
/// markup, the browser would refuse to load or run anything from elsewhere.
/// </summary>
/// <remarks>
/// <c>style-src 'unsafe-inline'</c> is needed because seat positions and colours are set with
/// inline <c>style</c> attributes. Scripts get no such exception: the page has no inline scripts.
/// </remarks>
public static class SecurityHeaders
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; " +
        "script-src 'self'; " +
        "style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; " +
        "font-src 'self'; " +
        "connect-src 'self'; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "form-action 'self'; " +
        "frame-ancestors 'none'";

    public static Task AddAsync(HttpContext context, Func<Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            return Task.CompletedTask;
        });

        return next();
    }
}
