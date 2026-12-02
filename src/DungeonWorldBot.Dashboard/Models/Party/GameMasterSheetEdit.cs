using DungeonWorldBot.Data.Entities;

namespace DungeonWorldBot.Dashboard.Models.Party;

/// <summary>
/// The part of a <see cref="SheetEdit"/> only whoever runs the game can change, as with /dm stat set and /dm level set.
/// </summary>
/// <param name="Level">Their new level, or null to leave it.</param>
/// <param name="Stats">Each stat's new value. Stats left out stay as they are.</param>
public record GameMasterSheetEdit(int? Level, IReadOnlyDictionary<StatType, int> Stats);
