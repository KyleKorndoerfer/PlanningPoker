using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace PlanningPoker.Core.Avatars;

/// <summary>
/// Every avatar pack the site offers, read once at startup from the <c>packs.json</c> manifest.
/// This is the only place that turns a pack and avatar id into an image URL.
/// </summary>
public sealed class AvatarCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    // Keyed by pack id for lookups; keeps the manifest's order for Packs.
    private readonly OrderedDictionary<string, AvatarPack> _packs;
    private readonly string _baseUrl;

    /// <summary>
    /// Builds a catalog. <paramref name="baseUrl"/> is the URL path of the folder that holds the
    /// pack folders, such as <c>/avatars</c>. Throws <see cref="InvalidOperationException"/> if a
    /// pack is not usable, so a bad manifest stops the app at startup instead of showing broken images.
    /// </summary>
    public AvatarCatalog(string defaultPackId, IEnumerable<AvatarPack> packs, string baseUrl)
    {
        ArgumentNullException.ThrowIfNull(packs);
        ArgumentNullException.ThrowIfNull(baseUrl);

        _baseUrl = baseUrl.TrimEnd('/');
        _packs = new OrderedDictionary<string, AvatarPack>(StringComparer.Ordinal);
        foreach (AvatarPack pack in packs)
        {
            Validate(pack);
            if (!_packs.TryAdd(pack.Id, pack))
            {
                throw new InvalidOperationException($"Avatar pack '{pack.Id}' is listed twice.");
            }
        }

        Default = Find(defaultPackId)
            ?? throw new InvalidOperationException($"The default avatar pack '{defaultPackId}' is not in the catalog.");
    }

    /// <summary>The pack a new table uses.</summary>
    public AvatarPack Default { get; }

    /// <summary>Every pack, in the order the manifest lists them (the order the lobby offers them in).</summary>
    public IReadOnlyList<AvatarPack> Packs => _packs.Values;

    /// <summary>Reads a catalog from the text of a <c>packs.json</c> manifest.</summary>
    public static AvatarCatalog FromJson(string json, string baseUrl)
    {
        ArgumentNullException.ThrowIfNull(json);

        Manifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<Manifest>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"The avatar manifest is not valid JSON: {ex.Message}", ex);
        }

        if (manifest?.DefaultPack is null || manifest.Packs is null)
        {
            throw new InvalidOperationException("The avatar manifest needs a defaultPack and a packs list.");
        }

        return new AvatarCatalog(manifest.DefaultPack, manifest.Packs, baseUrl);
    }

    /// <summary>The pack with this id (exact match), or null.</summary>
    public AvatarPack? Find(string? packId) =>
        packId is not null && _packs.TryGetValue(packId, out var pack) ? pack : null;

    /// <summary>The image URL of an avatar, or null if there is no such pack or avatar (show initials then).</summary>
    public string? UrlFor(string? packId, string? avatarId) =>
        TryResolve(packId, avatarId, out var url) ? url : null;

    /// <summary>Looks up an avatar and builds its image URL, such as <c>/avatars/casino-regulars/07.svg</c>.</summary>
    public bool TryResolve(string? packId, string? avatarId, [NotNullWhen(true)] out string? url)
    {
        url = null;
        if (Find(packId) is not { } pack || pack.Find(avatarId) is not { } avatar)
        {
            return false;
        }

        url = UrlFor(pack, avatar);
        return true;
    }

    /// <summary>The image URL of one avatar in a pack, for listing a whole pack in the picker.</summary>
    public string UrlFor(AvatarPack pack, AvatarOption avatar)
    {
        ArgumentNullException.ThrowIfNull(pack);
        ArgumentNullException.ThrowIfNull(avatar);

        return $"{_baseUrl}/{Uri.EscapeDataString(pack.Folder)}/{Uri.EscapeDataString(avatar.File)}";
    }

    private static void Validate(AvatarPack pack)
    {
        if (pack is null)
        {
            throw new InvalidOperationException("The avatar manifest has an empty pack entry.");
        }

        RequireSafeName(pack.Id, "pack id");
        RequireSafeName(pack.Folder, $"folder of pack '{pack.Id}'");
        if (string.IsNullOrWhiteSpace(pack.Name))
        {
            throw new InvalidOperationException($"Avatar pack '{pack.Id}' needs a name.");
        }

        if (pack.Avatars is not { Count: > 0 })
        {
            throw new InvalidOperationException($"Avatar pack '{pack.Id}' has no avatars.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (AvatarOption? avatar in pack.Avatars)
        {
            if (avatar is null)
            {
                throw new InvalidOperationException($"Avatar pack '{pack.Id}' has an empty avatar entry.");
            }

            RequireSafeName(avatar.Id, $"avatar id in pack '{pack.Id}'");
            RequireSafeName(avatar.File, $"file of avatar '{avatar.Id}' in pack '{pack.Id}'");
            if (!ids.Add(avatar.Id))
            {
                throw new InvalidOperationException($"Avatar '{avatar.Id}' is listed twice in pack '{pack.Id}'.");
            }
        }

        if (pack.Attribution is { } credit)
        {
            if (string.IsNullOrWhiteSpace(credit.Text))
            {
                throw new InvalidOperationException($"The attribution of pack '{pack.Id}' needs text.");
            }

            RequireWebLink(credit.AuthorUrl, pack.Id);
            RequireWebLink(credit.LicenseUrl, pack.Id);
            RequireWebLink(credit.SourceUrl, pack.Id);
        }
    }

    /// <summary>
    /// Ids, folders and file names end up in URLs and in the avatar cookie ("pack/avatar"), so
    /// they are limited to letters, digits, '.', '-' and '_', and may not start with a dot.
    /// </summary>
    private static void RequireSafeName(string? value, string what)
    {
        if (string.IsNullOrEmpty(value)
            || value.Length > 64
            || value[0] == '.'
            || !value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))
        {
            throw new InvalidOperationException(
                $"The {what} '{value}' must be 1 to 64 letters, digits, '.', '-' or '_', and not start with '.'.");
        }
    }

    private static void RequireWebLink(Uri? link, string packId)
    {
        if (link is not null && !(link.IsAbsoluteUri && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp)))
        {
            throw new InvalidOperationException($"Attribution links in pack '{packId}' must be absolute http or https URLs.");
        }
    }

    private sealed record Manifest(string? DefaultPack, IReadOnlyList<AvatarPack>? Packs);
}
