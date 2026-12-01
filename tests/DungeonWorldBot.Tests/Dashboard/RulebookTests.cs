using DungeonWorldBot.Dashboard.Models.Reference;
using DungeonWorldBot.Dashboard.Services.Reference;
using DungeonWorldBot.Features.Moves;

namespace DungeonWorldBot.Tests.Dashboard;

public class RulebookTests
{
    private static readonly IReadOnlyList<RuleEntry> Rules = Rulebook.All();

    // Each card is found by its ID, so two the same would show the wrong rule
    [Fact]
    public void EveryRule_HasItsOwnID()
    {
        Assert.Equal(Rules.Count, Rules.Select(r => r.ID).Distinct().Count());
    }

    [Fact]
    public void HasEveryKind_TheBasicMovesFirst()
    {
        Assert.Equal(Enum.GetValues<RuleKind>().Order(), Rules.Select(r => r.Kind).Distinct().Order());
        Assert.Equal(BasicMoves.All.Select(m => m.Name), Rules.Take(BasicMoves.All.Count).Select(r => r.Name));
    }

    [Fact]
    public void ABasicMove_SaysWhatItRolls_AndHowEachResultGoes()
    {
        var hack = Assert.Single(Rules, r => r.Name == BasicMoves.HackAndSlash.Name);

        Assert.Equal("basic-hack-and-slash", hack.ID);
        Assert.Equal("Basic move · +STR", hack.Line);
        Assert.Same(BasicMoves.HackAndSlash, hack.Roll);
    }
}
