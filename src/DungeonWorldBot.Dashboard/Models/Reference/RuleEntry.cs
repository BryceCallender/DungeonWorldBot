using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Classes;
using DungeonWorldBot.Features.Moves;
using DungeonWorldBot.Features.Spells;

namespace DungeonWorldBot.Dashboard.Models.Reference;

/// <summary>
/// What kind of rule a rulebook entry is, which its buttons narrow the list by.
/// </summary>
public enum RuleKind
{
    BasicMove,
    SpecialMove,
    ClassMove,
    SubclassMove,
    Spell,
}

/// <summary>
/// One rule in the rulebook: a move from any sheet, or a spell. One of <see cref="Rolled"/>, <see cref="Move"/> and
/// <see cref="Spell"/> says what it is in full.
/// </summary>
/// <param name="ID">Its card's ID, unique in the rulebook, e.g. "basic-hack-and-slash".</param>
/// <param name="Line">Where it's from, under its name, e.g. "Ranger · Starting move".</param>
public record RuleEntry(string ID, RuleKind Kind, string Name, string Line)
{
    /// <summary>
    /// A basic or special move, rolled with its outcomes.
    /// </summary>
    public MoveDefinition? Rolled { get; init; }

    /// <summary>
    /// A move from a class or subclass sheet.
    /// </summary>
    public ClassMove? Move { get; init; }

    public Spell? Spell { get; init; }

    /// <summary>
    /// The class it's from, for its color and a link to the class.
    /// </summary>
    public ClassType? Class { get; init; }

    /// <summary>
    /// How it's rolled, if it is: the move's own outcomes, or a class move's.
    /// </summary>
    public MoveDefinition? Roll => Rolled ?? Move?.Roll;
}
