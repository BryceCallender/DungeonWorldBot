using DungeonWorldBot.Dashboard.Models.Reference;
using DungeonWorldBot.Dashboard.Services.Party;
using DungeonWorldBot.Features.Classes;
using DungeonWorldBot.Features.Moves;
using DungeonWorldBot.Features.Spells;
using DungeonWorldBot.Features.Subclasses;

namespace DungeonWorldBot.Dashboard.Services.Reference;

/// <summary>
/// Every rule the bot knows in one list, for the rulebook to search: the basic and special moves, each class's and
/// subclass's moves as their sheets order them, then each spell list's spells by level.
/// </summary>
public static class Rulebook
{
    public static IReadOnlyList<RuleEntry> All()
    {
        var ids = new UniqueIDs();
        return
        [
            .. BasicMoves.All.Select(m => new RuleEntry(ids.For("basic", m.Name), RuleKind.BasicMove, m.Name, Rolls("Basic move", m)) { Rolled = m }),
            .. SpecialMoves.All.Select(m => new RuleEntry(ids.For("special", m.Name), RuleKind.SpecialMove, m.Name, Rolls("Special move", m)) { Rolled = m }),
            .. ClassSheetLibrary.All.OrderBy(s => PartyReader.ClassName(s.Type)).SelectMany(s => ClassMoves(s, ids)),
            .. SubclassLibrary.All.OrderBy(s => s.Name).SelectMany(s => SubclassMoves(s, ids)),
            .. Enum.GetValues<SpellList>().SelectMany(list => Spells(list, ids)),
        ];
    }

    /// <summary>
    /// What a kind is called on its button, e.g. "Class moves".
    /// </summary>
    public static string Label(RuleKind kind) => kind switch
    {
        RuleKind.BasicMove => "Basic moves",
        RuleKind.SpecialMove => "Special moves",
        RuleKind.ClassMove => "Class moves",
        RuleKind.SubclassMove => "Subclass moves",
        _ => "Spells",
    };

    private static IEnumerable<RuleEntry> ClassMoves(ClassSheet sheet, UniqueIDs ids)
    {
        var name = PartyReader.ClassName(sheet.Type);
        IEnumerable<SheetPart> parts =
        [
            .. sheet.StartingMoves.Select(m => new SheetPart("Starting move", m)),
            .. (sheet.DeathMove is { } death ? [new SheetPart("Death move", death)] : Array.Empty<SheetPart>()),
            .. sheet.Features.SelectMany(f => f.Options.Select(m => new SheetPart(f.Name, m))),
            .. sheet.AdvancedMoves.Select(m => new SheetPart(m.Tier == MoveTier.Level2To5 ? "Levels 2–5" : "Levels 6–10", m)),
            .. sheet.Extras.Select(m => new SheetPart("Extra", m)),
        ];
        return parts.Select(p => new RuleEntry(ids.For(sheet.Type.ToString(), p.Move.Name), RuleKind.ClassMove, p.Move.Name, $"{name} · {p.Part}")
        {
            Move = p.Move,
            Class = sheet.Type,
        });
    }

    private static IEnumerable<RuleEntry> SubclassMoves(Subclass subclass, UniqueIDs ids) =>
        subclass.Moves.Where(m => !m.Hidden).OrderBy(m => m.Level).Select(m =>
            new RuleEntry(ids.For(subclass.Name, m.Move.Name), RuleKind.SubclassMove, m.Move.Name, $"{subclass.Name} · Level {m.Level}") { Move = m.Move });

    private static IEnumerable<RuleEntry> Spells(SpellList list, UniqueIDs ids) =>
        SpellLists.For(list).OrderBy(s => s.Level).ThenBy(s => s.Name).Select(s =>
            new RuleEntry(ids.For($"{list}-spell", s.Name), RuleKind.Spell, s.Name, $"{list} · {s.LevelLabel}") { Spell = s });

    // "Basic move · +STR"
    private static string Rolls(string kind, MoveDefinition move) =>
        move.Stat is { } stat ? $"{kind} · +{stat.ToString().ToUpper()}" : kind;

    /// <summary>
    /// A move on a class sheet, with the part of the sheet it's in, like "Starting move".
    /// </summary>
    private record SheetPart(string Part, ClassMove Move);

    /// <summary>
    /// Card IDs from where a rule's from and its name, numbered when two would be the same, like a move offered by two
    /// of a class's features.
    /// </summary>
    private class UniqueIDs
    {
        private readonly HashSet<string> _taken = [];

        public string For(string group, string name)
        {
            var id = Lookup.Slug($"{group} {name}");
            var unique = id;
            for (var n = 2; !_taken.Add(unique); n++)
                unique = $"{id}-{n}";
            return unique;
        }
    }
}
