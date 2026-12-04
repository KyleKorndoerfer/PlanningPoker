namespace PlanningPoker.Web.Services;

/// <summary>
/// Gives every browser a random player id in an HttpOnly cookie, so refreshing the page or
/// following an invite link again keeps your seat and your dealer role.
/// </summary>
/// <remarks>
/// The id is only ever compared on the server. It never appears in a <c>TableView</c>, so other
/// players cannot learn it and pretend to be you. There is no sign-in: clearing cookies or
/// switching browsers makes you a new player.
/// </remarks>
public static class PlayerCookie
{
    public const string Name = "pp_player";
    private static readonly object ItemKey = new();

    /// <summary>Middleware: reads the cookie, or issues a new one, before any page renders.</summary>
    public static Task EnsureAsync(HttpContext context, Func<Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (!Guid.TryParse(context.Request.Cookies[Name], out var id) || id == Guid.Empty)
        {
            id = Guid.NewGuid();
            context.Response.Cookies.Append(Name, id.ToString("N"), new CookieOptions
            {
                HttpOnly = true,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                MaxAge = TimeSpan.FromDays(30),
                Path = "/",
            });
        }

        context.Items[ItemKey] = id;
        return next();
    }

    /// <summary>The player id for this request. Only valid after <see cref="EnsureAsync"/> has run.</summary>
    public static Guid Get(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Items[ItemKey] is Guid id
            ? id
            : throw new InvalidOperationException("PlayerCookie middleware has not run for this request.");
    }
}
