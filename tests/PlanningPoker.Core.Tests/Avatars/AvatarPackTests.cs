namespace PlanningPoker.Core.Tests.Avatars;

public class AvatarPackTests
{
    [Fact]
    public void Find_matches_the_exact_id()
    {
        var pack = TestAvatars.Regulars;

        Assert.Equal("02.svg", pack.Find("02")?.File);
        Assert.Null(pack.Find("2"));
        Assert.Null(pack.Find(null));
    }

    [Fact]
    public void Contains_is_false_for_unknown_or_null_ids()
    {
        var pack = TestAvatars.Regulars;

        Assert.True(pack.Contains("03"));
        Assert.False(pack.Contains("99"));
        Assert.False(pack.Contains(null));
    }
}
