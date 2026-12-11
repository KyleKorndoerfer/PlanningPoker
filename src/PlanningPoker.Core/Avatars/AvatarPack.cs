namespace PlanningPoker.Core.Avatars;

/// <summary>
/// A set of avatars players can pick from at one table. <see cref="Folder"/> is the pack's folder
/// under the site's avatars folder. <see cref="Attribution"/> is null for art made for this site.
/// </summary>
public sealed record AvatarPack(
    string Id,
    string Name,
    string Folder,
    PackAttribution? Attribution,
    IReadOnlyList<AvatarOption> Avatars)
{
    /// <summary>The avatar with this id (exact match), or null.</summary>
    public AvatarOption? Find(string? avatarId) =>
        avatarId is null ? null : Avatars.FirstOrDefault(a => string.Equals(a.Id, avatarId, StringComparison.Ordinal));

    public bool Contains(string? avatarId) => Find(avatarId) is not null;
}
