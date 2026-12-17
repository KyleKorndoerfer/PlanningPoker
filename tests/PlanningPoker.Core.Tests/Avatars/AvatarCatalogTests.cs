using PlanningPoker.Core.Avatars;

namespace PlanningPoker.Core.Tests.Avatars;

public class AvatarCatalogTests
{
    private const string Manifest = """
        {
          "defaultPack": "casino-regulars",
          "packs": [
            {
              "id": "casino-regulars",
              "name": "Casino regulars",
              "folder": "casino-regulars",
              "attribution": null,
              "avatars": [ { "id": "01", "file": "01.svg" }, { "id": "02", "file": "02.svg" } ]
            },
            {
              "id": "holiday",
              "name": "Holiday",
              "folder": "holiday",
              "attribution": {
                "text": "Holiday art by Someone",
                "author": "Someone",
                "authorUrl": "https://example.com/someone",
                "license": "CC BY 4.0",
                "licenseUrl": "https://creativecommons.org/licenses/by/4.0/",
                "sourceUrl": "https://example.com/holiday"
              },
              "avatars": [ { "id": "elf", "file": "elf.svg" } ]
            }
          ]
        }
        """;

    [Fact]
    public void FromJson_reads_packs_and_the_default()
    {
        var catalog = AvatarCatalog.FromJson(Manifest, "/avatars");

        Assert.Equal("casino-regulars", catalog.Default.Id);
        Assert.Equal(2, catalog.Packs.Count);
        Assert.Null(catalog.Default.Attribution);
        Assert.Equal(["01", "02"], catalog.Default.Avatars.Select(a => a.Id));
    }

    [Fact]
    public void Packs_keep_the_manifest_order()
    {
        var catalog = AvatarCatalog.FromJson(Manifest, "/avatars");

        Assert.Equal(["casino-regulars", "holiday"], catalog.Packs.Select(p => p.Id));
    }

    [Fact]
    public void FromJson_reads_the_attribution()
    {
        var catalog = AvatarCatalog.FromJson(Manifest, "/avatars");

        var credit = catalog.Find("holiday")!.Attribution!;

        Assert.Equal("Holiday art by Someone", credit.Text);
        Assert.Equal("Someone", credit.Author);
        Assert.Equal(new Uri("https://example.com/someone"), credit.AuthorUrl);
        Assert.Equal("CC BY 4.0", credit.License);
        Assert.Equal(new Uri("https://creativecommons.org/licenses/by/4.0/"), credit.LicenseUrl);
        Assert.Equal(new Uri("https://example.com/holiday"), credit.SourceUrl);
    }

    [Fact]
    public void TryResolve_builds_the_image_url()
    {
        var catalog = AvatarCatalog.FromJson(Manifest, "/avatars/");

        Assert.True(catalog.TryResolve("casino-regulars", "02", out var url));
        Assert.Equal("/avatars/casino-regulars/02.svg", url);
        Assert.Equal("/avatars/holiday/elf.svg", catalog.UrlFor("holiday", "elf"));
    }

    [Theory]
    [InlineData(null, "01")]
    [InlineData("casino-regulars", null)]
    [InlineData("casino-regulars", "99")]
    [InlineData("holiday", "01")]
    [InlineData("no-such-pack", "01")]
    public void UrlFor_is_null_for_anything_not_in_the_catalog(string? packId, string? avatarId)
    {
        var catalog = AvatarCatalog.FromJson(Manifest, "/avatars");

        Assert.Null(catalog.UrlFor(packId, avatarId));
        Assert.False(catalog.TryResolve(packId, avatarId, out _));
    }

    [Fact]
    public void A_missing_default_pack_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("other", [TestAvatars.Regulars], "/avatars"));
    }

    [Fact]
    public void A_pack_listed_twice_is_refused()
    {
        Assert.Throws<InvalidOperationException>(
            () => new AvatarCatalog("regulars", [TestAvatars.Regulars, TestAvatars.Regulars], "/avatars"));
    }

    [Fact]
    public void A_pack_without_avatars_is_refused()
    {
        var empty = TestAvatars.Regulars with { Avatars = [] };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [empty], "/avatars"));
    }

    [Fact]
    public void An_avatar_listed_twice_is_refused()
    {
        var twice = TestAvatars.Regulars with { Avatars = [new("01", "01.svg"), new("01", "02.svg")] };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [twice], "/avatars"));
    }

    [Theory]
    [InlineData("../secrets.svg")]
    [InlineData("sub/01.svg")]
    [InlineData(".hidden.svg")]
    [InlineData("01 copy.svg")]
    [InlineData("")]
    public void Unsafe_file_names_are_refused(string file)
    {
        var pack = TestAvatars.Regulars with { Avatars = [new("01", file)] };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [pack], "/avatars"));
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("..")]
    [InlineData("pack id")]
    public void Unsafe_pack_ids_and_folders_are_refused(string value)
    {
        var badId = TestAvatars.Regulars with { Id = value };
        var badFolder = TestAvatars.Regulars with { Folder = value };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog(value, [badId], "/avatars"));
        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [badFolder], "/avatars"));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative/link")]
    [InlineData("ftp://example.com/art")]
    public void Attribution_links_must_be_web_addresses(string link)
    {
        var pack = TestAvatars.Regulars with { Attribution = new PackAttribution("Art by Someone", SourceUrl: new Uri(link, UriKind.RelativeOrAbsolute)) };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [pack], "/avatars"));
    }

    [Fact]
    public void Attribution_needs_text()
    {
        var pack = TestAvatars.Regulars with { Attribution = new PackAttribution(" ") };

        Assert.Throws<InvalidOperationException>(() => new AvatarCatalog("regulars", [pack], "/avatars"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{ "defaultPack": "x" }""")]
    public void FromJson_refuses_a_broken_manifest(string json)
    {
        Assert.Throws<InvalidOperationException>(() => AvatarCatalog.FromJson(json, "/avatars"));
    }

    [Fact]
    public void The_shipped_manifest_loads_and_every_image_exists()
    {
        var wwwroot = Path.Combine(RepositoryRoot(), "src", "PlanningPoker.Web", "wwwroot");
        var json = File.ReadAllText(Path.Combine(wwwroot, "avatars", "packs.json"));

        var catalog = AvatarCatalog.FromJson(json, "/avatars");

        Assert.Equal("casino-regulars", catalog.Default.Id);
        Assert.Equal(24, catalog.Default.Avatars.Count);
        Assert.Equal(12, catalog.Find("poker-dogs")?.Avatars.Count);
        Assert.All(
            catalog.Packs.SelectMany(p => p.Avatars.Select(a => Path.Combine(wwwroot, "avatars", p.Folder, a.File))),
            path => Assert.True(File.Exists(path), $"Missing avatar image {path}"));
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "PlanningPoker.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Could not find the repository root.");
    }
}
