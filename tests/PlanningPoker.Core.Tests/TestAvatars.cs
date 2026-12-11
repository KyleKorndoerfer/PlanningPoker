using PlanningPoker.Core.Avatars;

namespace PlanningPoker.Core.Tests;

/// <summary>A small avatar catalog for tests: one pack, "regulars", with avatars "01" to "03".</summary>
internal static class TestAvatars
{
    public static AvatarPack Regulars { get; } = new(
        "regulars",
        "Regulars",
        "regulars",
        Attribution: null,
        [new("01", "01.svg"), new("02", "02.svg"), new("03", "03.svg")]);

    public static AvatarCatalog Catalog { get; } = new("regulars", [Regulars], "/avatars");
}
