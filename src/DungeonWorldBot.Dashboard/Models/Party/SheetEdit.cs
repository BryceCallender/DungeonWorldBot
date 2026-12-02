using DungeonWorldBot.Data.Entities;

namespace DungeonWorldBot.Dashboard.Models.Party;

/// <summary>
/// A character's sheet changed by hand on the dashboard, as their player or the DM would with /armor set and
/// /character damage-dice.
/// </summary>
/// <param name="Armor">Each kind of armor before temporary armor.</param>
/// <param name="DamageDice">Dice notation for their damage, e.g. d8+1, or blank for their class's.</param>
/// <param name="DamageFromGear">Damage added by their gear.</param>
/// <param name="Alignment">Null when the form didn't pick a real one.</param>
/// <param name="Race">Null when the form didn't pick a real one.</param>
/// <param name="GameMaster">Stats and level, which only whoever runs the game changes. Null to leave them.</param>
public record SheetEdit(
    IReadOnlyDictionary<ArmorType, int> Armor,
    string? DamageDice,
    int DamageFromGear,
    Alignment? Alignment,
    Race? Race,
    GameMasterSheetEdit? GameMaster = null);
