using DungeonWorldBot.Dashboard.Models.Auth;
using DungeonWorldBot.Dashboard.Models.Party;
using DungeonWorldBot.Dashboard.Services.Shared;
using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Characters;
using DungeonWorldBot.Features.Combat;
using DungeonWorldBot.Features.Leveling;
using DungeonWorldBot.Features.Rolls;
using DungeonWorldBot.Rules;
using Remora.Rest.Core;

namespace DungeonWorldBot.Dashboard.Services.Party;

/// <summary>
/// Changing a character's sheet by hand: their armor and damage after new gear, their alignment and race, and for whoever
/// runs the game, their stats and level. The bot's own services do each change, as /armor set, /character damage-dice,
/// /dm stat set and /dm level set do, so max HP follows CON and new levels give stat points. Nothing's posted in game chat.
/// </summary>
public class CharacterEditor(GameWrites writes)
{
    /// <summary>
    /// The dialog the sheet is edited in, which a mistake reopens.
    /// </summary>
    public const string Dialog = "sheet-edit";

    public const int MaxArmor = 10;
    public const int MaxDamageFromGear = 10;
    public const int MaxDiceLength = 20;
    public const int MinStat = 1;
    public const int MaxStat = 18;
    public const int MaxLevel = 10;

    /// <summary>
    /// Whether they can change the character's sheet: their own player, or whoever runs the game, as with /armor set.
    /// </summary>
    public static bool CanEdit(ulong characterID, Viewer viewer) => viewer.Is(characterID) || viewer.CanRunGame;

    public static string ArmorField(ArmorType type) => $"armor-{type.ToString().ToLowerInvariant()}";

    public static string StatField(StatType stat) => $"stat-{stat.ToString().ToLowerInvariant()}";

    /// <returns>Why it couldn't, or null once it has.</returns>
    public async Task<string?> SaveAsync(ulong characterID, SheetEdit edit)
    {
        await using var write = writes.Open();
        if (WhyNot(edit, write.Get<IDiceRoller>()) is { } problem)
            return problem;

        var characters = write.Get<ICharacterService>();
        if (await characters.GetCharacterFromUserAsync(new Snowflake(characterID)) is not { } character)
            return "There's no such character.";

        await SetArmorAsync(write.Get<IArmorService>(), character, edit.Armor);
        await SetProfileAsync(write, characters, character, edit);
        if (edit.GameMaster is { } gameMaster)
            await SetStatsAndLevelAsync(write, characters, character, gameMaster);
        return null;
    }

    private static string? WhyNot(SheetEdit edit, IDiceRoller dice)
    {
        if (edit.Armor.Values.Any(a => a is < 0 or > MaxArmor))
            return $"Armor goes from 0 to {MaxArmor}.";
        if (Dice(edit.DamageDice) is { } notation && (notation.Length > MaxDiceLength || !dice.TryRoll(notation, out _)))
            return $"{notation} isn't a dice roll the bot can make, like d8+1.";
        if (Math.Abs(edit.DamageFromGear) > MaxDamageFromGear)
            return $"Damage from gear goes from -{MaxDamageFromGear} to {MaxDamageFromGear}.";
        if (edit.Alignment is null || edit.Race is null)
            return "Pick an alignment and a race.";
        if (edit.GameMaster is { } gameMaster)
            return WhyNot(gameMaster);
        return null;
    }

    private static string? WhyNot(GameMasterSheetEdit edit)
    {
        if (edit.Level is < 1 or > MaxLevel)
            return $"Levels go from 1 to {MaxLevel}.";
        if (edit.Stats.Values.Any(s => s is < MinStat or > MaxStat))
            return $"Stats go from {MinStat} to {MaxStat}.";
        return null;
    }

    // Blank means their class's die
    private static string? Dice(string? notation) => FormText.Clean(notation)?.ToLowerInvariant();

    // Only what changed, so the timeline doesn't fill with armor set to what it already was
    private static async Task SetArmorAsync(IArmorService armor, Character character, IReadOnlyDictionary<ArmorType, int> values)
    {
        foreach (var (type, value) in values.Where(a => DamageRules.BaseArmor(character, a.Key) != a.Value))
            await armor.SetArmorAsync(character, type, value);
    }

    private static async Task SetProfileAsync(GameWrite write, ICharacterService characters, Character character, SheetEdit edit)
    {
        var dice = Dice(edit.DamageDice);
        if (dice != character.DamageModifier)
            await characters.UpdateCharacterDamageModifierAsync(character, dice);

        character.DamageRating = edit.DamageFromGear;
        character.Alignment = edit.Alignment!.Value;
        character.Race = edit.Race!.Value;
        await write.Context.SaveChangesAsync();
    }

    private static async Task SetStatsAndLevelAsync(GameWrite write, ICharacterService characters, Character character, GameMasterSheetEdit edit)
    {
        foreach (var (stat, value) in edit.Stats)
        {
            if (character.Stats.FirstOrDefault(s => s.StatType == stat) is { } now && now.Value != value)
                await characters.UpdateCharacterStatAsync(character, stat, value);
        }

        if (edit.Level is { } level && level != character.Level)
            await write.Get<ILevelingService>().ChangeLevelAsync(character, level);
    }
}
