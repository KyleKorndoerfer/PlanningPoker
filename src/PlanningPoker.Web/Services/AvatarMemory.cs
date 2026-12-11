using PlanningPoker.Core.Avatars;

namespace PlanningPoker.Web.Services;

/// <summary>
/// Remembers the avatar a player last picked, as <c>packId/avatarId</c> in the <c>pp_avatar</c>
/// cookie, so joining another table (or rejoining after a long drop) can preselect it. One per
/// circuit: <c>Routes</c> fills it from the cookie read during the first request, and the avatar
/// picker updates it (and rewrites the cookie in the browser) whenever a new avatar is chosen.
/// </summary>
/// <remarks>
/// This is a convenience, not a secret, so the cookie is readable by the page's own script.
/// The value is only ever used after checking it against the table's pack.
/// </remarks>
public sealed class AvatarMemory
{
    public const string CookieName = "pp_avatar";

    /// <summary>How long the browser keeps the choice; matches the player cookie.</summary>
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(30);

    private const int MaxLength = 130;

    /// <summary>The remembered <c>packId/avatarId</c>, or null.</summary>
    public string? Value { get; private set; }

    /// <summary>Reads the cookie from the first request, ignoring anything that is not a plausible value.</summary>
    public static string? Read(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var value = context.Request.Cookies[CookieName];
        return Split(value) is null ? null : value;
    }

    public void Set(string? value) => Value = Split(value) is null ? null : value;

    /// <summary>Remembers a choice. A null avatar (initials) forgets it.</summary>
    public void Remember(string packId, string? avatarId) => Value = avatarId is null ? null : Format(packId, avatarId);

    /// <summary>The cookie value for a choice.</summary>
    public static string Format(string packId, string avatarId) => $"{packId}/{avatarId}";

    /// <summary>The remembered avatar if it belongs to <paramref name="pack"/>; otherwise null (a different pack is ignored).</summary>
    public string? PreselectFor(AvatarPack? pack)
    {
        if (pack is null || Split(Value) is not var (packId, avatarId))
        {
            return null;
        }

        return packId == pack.Id && pack.Contains(avatarId) ? avatarId : null;
    }

    private static (string PackId, string AvatarId)? Split(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength)
        {
            return null;
        }

        string[] parts = value.Split('/');
        return parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0 ? (parts[0], parts[1]) : null;
    }
}
