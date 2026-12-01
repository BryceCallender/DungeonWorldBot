using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Encounters;

namespace DungeonWorldBot.Dashboard.Models.Party;

/// <summary>
/// The fight a character is in, for the Play panel's fight mode.
/// </summary>
/// <param name="Latest">The last thing that happened in it, like a roll or an enemy's attack, or null before anything
/// has.</param>
public record CurrentFight(Encounter Encounter, EncounterAction? Latest)
{
    /// <summary>
    /// Its scene's page, or null for a fight started without one.
    /// </summary>
    public string? SceneUrl => Encounter.SceneID is { } scene ? $"scene/{scene}" : null;

    /// <summary>
    /// Enemies still standing first, then the defeated, as everywhere else (see <see cref="EnemySheet.Ordered"/>).
    /// </summary>
    public IEnumerable<Enemy> Enemies => EnemySheet.Ordered(Encounter.Enemies);
}
