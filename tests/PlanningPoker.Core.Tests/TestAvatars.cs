using PlanningPoker.Core.Avatars;

namespace PlanningPoker.Core.Tests;

/// <summary>
/// Small avatar catalogs for tests. <see cref="Catalog"/> has one pack, "regulars", with avatars
/// "01" to "03"; <see cref="TwoPacks"/> adds a "dogs" pack with "beagle" and "pug".
/// </summary>
internal static class TestAvatars
{
    public static AvatarPack Regulars { get; } = new(
        "regulars",
        "Regulars",
        "regulars",
        Attribution: null,
        [new("01", "01.svg"), new("02", "02.svg"), new("03", "03.svg")]);

    public static AvatarPack Dogs { get; } = new(
        "dogs",
        "Dogs",
        "dogs",
        Attribution: null,
        [new("beagle", "beagle.svg"), new("pug", "pug.svg")]);

    public static AvatarCatalog Catalog { get; } = new("regulars", [Regulars], "/avatars");

    public static AvatarCatalog TwoPacks { get; } = new("regulars", [Regulars, Dogs], "/avatars");
}
