using DungeonWorldBot.Dashboard.Models.Party;
using DungeonWorldBot.Features.Bridge;
using DungeonWorldBot.Features.Classes.Guides;

namespace DungeonWorldBot.Dashboard.Models.Bridge;

/// <summary>
/// What someone can do as the character they're playing, in the order it's reached for at the table: the Play panel
/// and the character's sheet both show it.
/// </summary>
/// <param name="Character">Who they're playing, or null for the DM, or anyone without a character.</param>
/// <param name="Played">Whose character they're playing, and their own if they've taken over someone else's.</param>
/// <param name="Moves">Their class and subclass moves, their class's mechanics and the basic moves (see
/// <see cref="PanelSections.First"/>), without their resources.</param>
/// <param name="Resources">Their resources, gained and spent with a counter each.</param>
/// <param name="Rest">Everything else the guide lists for them, like reading their sheet or making camp.</param>
/// <param name="More">Every other command they can use, past what the guide lists, or the DM's own.</param>
/// <param name="Fight">The fight they're in, if there is one, for the panel's fight mode.</param>
public record PlayMenu(
    CharacterView? Character,
    PlayedCharacters Played,
    IReadOnlyList<GuideStep> Moves,
    IReadOnlyList<ResourceLine> Resources,
    IReadOnlyList<GuideStep> Rest,
    IReadOnlyList<CatalogCommand> More,
    CurrentFight? Fight = null);
