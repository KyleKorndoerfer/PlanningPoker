using Microsoft.Extensions.FileProviders;
using PlanningPoker.Core.Avatars;

namespace PlanningPoker.Web.Services;

/// <summary>Registers the avatar packs listed in <c>wwwroot/avatars/packs.json</c>.</summary>
public static class AvatarCatalogSetup
{
    /// <summary>Where the manifest lives, relative to wwwroot.</summary>
    public const string ManifestPath = "avatars/packs.json";

    /// <summary>The URL path of the folder that holds the pack folders.</summary>
    public const string BaseUrl = "/avatars";

    /// <summary>
    /// Reads the avatar manifest once, now, and registers the <see cref="AvatarCatalog"/> as a
    /// singleton. A missing or broken manifest stops the app at startup rather than showing
    /// broken images later.
    /// </summary>
    public static WebApplicationBuilder AddAvatarCatalog(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        IFileInfo manifest = builder.Environment.WebRootFileProvider.GetFileInfo(ManifestPath);
        if (!manifest.Exists)
        {
            throw new InvalidOperationException($"wwwroot/{ManifestPath} is missing.");
        }

        using var reader = new StreamReader(manifest.CreateReadStream());
        builder.Services.AddSingleton(AvatarCatalog.FromJson(reader.ReadToEnd(), BaseUrl));

        return builder;
    }
}
