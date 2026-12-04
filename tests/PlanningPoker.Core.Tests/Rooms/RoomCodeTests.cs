using PlanningPoker.Core.Rooms;

namespace PlanningPoker.Core.Tests.Rooms;

public class RoomCodeTests
{
    [Fact]
    public void Generate_makes_four_then_three_characters_from_the_alphabet()
    {
        var code = RoomCode.Generate();

        Assert.Matches("^[23456789ABCDEFGHJKMNPQRSTWXYZ]{4}-[23456789ABCDEFGHJKMNPQRSTWXYZ]{3}$", code);
    }

    [Fact]
    public void Generate_does_not_repeat_itself()
    {
        var codes = Enumerable.Range(0, 1_000).Select(_ => RoomCode.Generate()).ToHashSet();

        Assert.Equal(1_000, codes.Count);
    }

    [Fact]
    public void Generated_codes_normalize_to_themselves()
    {
        var code = RoomCode.Generate();

        Assert.Equal(code, RoomCode.Normalize(code));
    }

    [Theory]
    [InlineData("k7qm-2xr")]
    [InlineData(" K7QM 2XR ")]
    [InlineData("k7qm2xr")]
    public void Normalize_ignores_case_spaces_and_hyphens(string typed)
    {
        Assert.Equal("K7QM-2XR", RoomCode.Normalize(typed));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("K7QM-2X")]
    [InlineData("K7QM-2XRR")]
    [InlineData("K0QM-2XR")]
    [InlineData("FELT-7Q2")]
    public void Normalize_rejects_anything_that_cannot_be_a_code(string? typed)
    {
        Assert.Null(RoomCode.Normalize(typed));
    }
}
