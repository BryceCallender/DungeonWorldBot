using DungeonWorldBot.Dashboard.Models.Party;
using DungeonWorldBot.Data.Entities;

namespace DungeonWorldBot.Tests.Dashboard;

public class CurrentFightTests
{
    private static Enemy Enemy(int id, string name, int hp) => new() { ID = id, Name = name, CurrentHP = hp, MaxHP = 6 };

    [Fact]
    public void Enemies_StillStandingFirst_ByName()
    {
        var fight = new CurrentFight(new Encounter { Name = "Gate", Enemies = [Enemy(1, "Cultist", 0), Enemy(2, "Ghoul", 5), Enemy(3, "Archer", 6)] }, null);

        Assert.Equal(["Archer", "Ghoul", "Cultist"], fight.Enemies.Select(e => e.Name));
    }

    [Fact]
    public void SceneUrl_IsTheScenesPage_OrNullWithoutOne()
    {
        Assert.Equal("scene/dEsXAr", new CurrentFight(new Encounter { Name = "Gate", SceneID = "dEsXAr" }, null).SceneUrl);
        Assert.Null(new CurrentFight(new Encounter { Name = "Gate" }, null).SceneUrl);
    }
}
