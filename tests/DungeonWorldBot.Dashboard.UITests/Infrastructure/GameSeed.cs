using DungeonWorldBot.Data;
using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Bridge;
using DungeonWorldBot.Features.Characters;
using DungeonWorldBot.Features.Classes;
using DungeonWorldBot.Features.Classes.DungeonWorld;
using DungeonWorldBot.Features.Resources;
using DungeonWorldBot.Features.Shapeshifting;
using DungeonWorldBot.Features.Subclasses.Homebrew;
using DungeonWorldBot.Infrastructure;
using DungeonWorldBot.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Remora.Discord.Gateway.Extensions;
using Remora.Rest.Core;

namespace DungeonWorldBot.Dashboard.UITests.Infrastructure;

/// <param name="Moves">The moves and abilities they have, which decide their <paramref name="Mechanic"/>.</param>
/// <param name="Mechanic">What only some characters have, like Shapeshifting, or null for none.</param>
/// <param name="CommandGroup">The bot's commands for their mechanic, e.g. "shapeshift" for /shapeshift ..., or null when
/// it's not a group of its own (Appetites is an option on each move instead).</param>
public record SeededCharacter(
    ulong ID,
    string Name,
    ClassType Class,
    IReadOnlyList<string> Moves,
    ClassMechanic? Mechanic = null,
    string? CommandGroup = null)
{
    public override string ToString() => $"{Name} ({Class})";
}

/// <summary>
/// The game the dashboard is shown: a fresh database with every migration, a party with a character for each class
/// mechanic the dashboard treats differently, and the bot's real list of commands beside it, as the bot writes when it
/// starts.
/// </summary>
public static class GameSeed
{
    /// <summary>
    /// The druid the signed-in tests play as (see DevSignIn).
    /// </summary>
    public static readonly SeededCharacter Druid = new(900_000_000_000_000_001, "Fern", ClassType.Druid,
        [ShapeshiftRules.Shapeshifter], ClassMechanic.Shapeshifting, "shapeshift");

    /// <summary>
    /// A character with nothing only some have, so none of the mechanics' commands are theirs.
    /// </summary>
    public static readonly SeededCharacter Fighter = new(900_000_000_000_000_002, "Brakka", ClassType.Fighter, ["Bend Bars, Lift Gates"]);

    public static readonly SeededCharacter Barbarian = new(900_000_000_000_000_011, "Grosh", ClassType.Barbarian,
        [$"{Features.Classes.DungeonWorld.Barbarian.AppetitePrefix}Conquest"], ClassMechanic.Appetites);

    /// <summary>
    /// One character for each class mechanic with commands of its own, each found by the same rules the bot uses (see
    /// <see cref="ClassMechanics.Has"/>).
    /// </summary>
    public static readonly IReadOnlyList<SeededCharacter> WithCommands =
    [
        Druid,
        new(900_000_000_000_000_003, "Ilsa", ClassType.Wizard, ["Spellbook", "Cast a Spell"], ClassMechanic.Spellcasting, "spell"),
        new(900_000_000_000_000_004, "Kesh", ClassType.Channeler, [TechniqueRules.Channel], ClassMechanic.Techniques, "technique"),
        new(900_000_000_000_000_005, "Hatter", ClassType.Battlemaster, [TacticRules.Tactics], ClassMechanic.Tactics, "tactic"),
        new(900_000_000_000_000_006, "Cinder", ClassType.Immolator, [BrandRules.BurningBrand], ClassMechanic.BurningBrand, "brand"),
        new(900_000_000_000_000_007, "Morrow", ClassType.Necromancer, [JarRules.CorpseCollector], ClassMechanic.HexedJars, "jar"),
        new(900_000_000_000_000_008, "Tova", ClassType.Shaman, [SpiritCatcherRules.SpiritCatcher], ClassMechanic.SpiritCatcher, "spirit"),
        new(900_000_000_000_000_009, "Aldric", ClassType.Paladin, [QuestRules.Quest], ClassMechanic.Quest, "quest"),
        new(900_000_000_000_000_010, "Wisp", ClassType.Lantern, [], ClassMechanic.Light, "light"),
        new(900_000_000_000_000_012, "Selene", ClassType.Ranger, [ChampionOfLuna.Name], ClassMechanic.ChampionOfLuna, "luna"),
        // The subclasses with commands of their own
        new(900_000_000_000_000_013, "Ash", ClassType.Druid, [CircleOfTheEclipse.Name], ClassMechanic.CircleOfTheEclipse, "eclipse"),
        new(900_000_000_000_000_014, "Vale", ClassType.Fighter, [TacticalGuardian.Name], ClassMechanic.TacticalGuardian, "guardian"),
    ];

    public static readonly IReadOnlyList<SeededCharacter> Party = [.. WithCommands, Fighter, Barbarian];

    /// <summary>
    /// The DM, who has no character.
    /// </summary>
    public const ulong DungeonMasterID = 900_000_000_000_000_099;

    public const string DruidForm = "Wolf";

    /// <summary>
    /// The first game night, long over, with <see cref="PastFight"/> in it.
    /// </summary>
    public const string FirstSession = "The Drowned Road";

    public const string SecondSession = "Ashes at Thornwood";

    /// <summary>
    /// Tonight's game, going on now, with <see cref="LiveFight"/> in it.
    /// </summary>
    public const string LiveSession = "The Ford";

    public const string PastFight = "Bandits on the Road";

    /// <summary>
    /// The fight going on now, the druid and the fighter against two goblins.
    /// </summary>
    public const string LiveFight = "Ambush at the Ford";

    public static readonly IReadOnlyList<string> LiveEnemies = ["Goblin 1", "Goblin 2"];

    /// <summary>
    /// An NPC who follows the druid.
    /// </summary>
    public const string Hireling = "Grub";

    public const string Witch = "Mother Ash";

    /// <summary>
    /// The one monster saved to the bestiary.
    /// </summary>
    public const string Monster = "Goblin";

    public static async Task CreateAsync(string gamePath)
    {
        await using (var context = Context(gamePath))
        {
            await context.Database.MigrateAsync();
            await AddPartyAsync(context);
            await AddWorldAsync(context, DateTimeOffset.UtcNow);
        }

        await WriteCatalogAsync(gamePath);
    }

    public static DungeonWorldContext Context(string gamePath) =>
        new(new DbContextOptionsBuilder<DungeonWorldContext>().UseSqlite($"Data Source={gamePath};Pooling=False").Options);

    private static async Task AddPartyAsync(DungeonWorldContext context)
    {
        var characters = new CharacterService(context);
        foreach (var seeded in Party)
        {
            var character = new Character
            {
                ID = new Snowflake(seeded.ID),
                Name = seeded.Name,
                Class = new Class { Type = seeded.Class },
                Health = new Health { CurrentHP = 12, MaxHP = 20 },
                Inventory = new Inventory(),
                Stats = Enum.GetValues<StatType>().Select(s => new Stat { StatType = s, Value = 13 }).ToList(),
                Abilities = seeded.Moves.Select(m => new Ability { Name = m }).ToList(),
            };
            await characters.AddCharacterAsync(character);

            if (seeded.Mechanic is { } mechanic && !character.Has(mechanic))
                throw new InvalidOperationException($"{seeded} was seeded without {seeded.Mechanic}; the rules for it have changed.");
            if (seeded == Druid)
                await new TransformationService(context, new ResourceService(context)).LearnAsync(character, DruidForm, "Fast and fierce", null);
        }
    }

    // Two nights played and one going on now, a fight in the first and one going on, the party's NPCs and a monster
    private static async Task AddWorldAsync(DungeonWorldContext context, DateTimeOffset now)
    {
        var fighters = new[] { Druid, Fighter };
        context.Sessions.AddRange(
            new GameSession { Title = FirstSession, StartedAt = now.AddDays(-14), EndedAt = now.AddDays(-14).AddHours(3) },
            new GameSession { Title = SecondSession, StartedAt = now.AddDays(-7), EndedAt = now.AddDays(-7).AddHours(3) },
            new GameSession { Title = LiveSession, StartedAt = now.AddHours(-1) });

        var past = Fight(PastFight, now.AddDays(-14).AddHours(1), fighters, ("Bandit", 0, 6));
        past.EndedAt = past.EndAnnouncedAt = past.StartedAt.AddMinutes(25);
        var live = Fight(LiveFight, now.AddMinutes(-30), fighters, (LiveEnemies[0], 3, 3), (LiveEnemies[1], 1, 3));
        context.Encounters.AddRange(past, live);
        await context.SaveChangesAsync();

        foreach (var fight in new[] { past, live })
        {
            fight.Actions.Add(new EncounterAction
            {
                At = fight.StartedAt.AddMinutes(5), Actor = Fighter.Name, CharacterID = new Snowflake(Fighter.ID),
                Action = "Hack and Slash", Roll = "2d6+1 = 10", Target = fight.Enemies[0].Name, Result = "⚔️ 10+ · -2",
                EnemyID = fight.Enemies[0].ID,
            });
        }

        context.Npcs.AddRange(
            new Npc { Name = Hireling, Role = "Hireling", CurrentHP = 6, MaxHP = 6, Loyalty = 1, Damage = "d6", FollowsID = new Snowflake(Druid.ID) },
            new Npc { Name = Witch, Role = "Witch of the fen", CurrentHP = 8, MaxHP = 8, Wis = 2 });
        context.MonsterTemplates.Add(new MonsterTemplate
        {
            Name = Monster, MaxHP = 3, Armor = 1, Damage = "d6", Tags = "Horde, Small", Instinct = "To multiply",
        });
        await context.SaveChangesAsync();
    }

    private static Encounter Fight(string name, DateTimeOffset at, IEnumerable<SeededCharacter> fighters, params (string Name, int HP, int MaxHP)[] enemies) => new()
    {
        Name = name,
        StartedAt = at,
        AnnouncedAt = at.AddSeconds(30),
        SceneName = "The ford",
        Enemies = enemies.Select(e => new Enemy { Name = e.Name, CurrentHP = e.HP, MaxHP = e.MaxHP, Armor = 1, Damage = "d6" }).ToList(),
        Participants = fighters.Select(f => new EncounterParticipant { CharacterID = new Snowflake(f.ID) }).ToList(),
    };

    // Read off the bot's own command tree, so a command added to the bot is offered in these tests too
    private static async Task WriteCatalogAsync(string gamePath)
    {
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddDiscordGateway(_ => "token")
            .AddScoped(_ => Context(gamePath))
            .AddCoreServices()
            .AddAttributedServices(typeof(CommandBridge).Assembly)
            .AddRemoraServices();
        services.AddBotSettings();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CommandCatalogBuilder>().Build().WriteAsync(gamePath);
    }
}
