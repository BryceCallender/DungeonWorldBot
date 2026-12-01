using DungeonWorldBot.Dashboard.Models.Auth;
using DungeonWorldBot.Dashboard.Models.Bridge;
using DungeonWorldBot.Dashboard.Models.Party;
using DungeonWorldBot.Dashboard.Services.Party;
using DungeonWorldBot.Data.Entities;
using DungeonWorldBot.Features.Bridge;
using DungeonWorldBot.Features.Classes;
using DungeonWorldBot.Features.Classes.Guides;

namespace DungeonWorldBot.Dashboard.Services.Bridge;

/// <summary>
/// Works out what someone can do as whoever they're playing (see <see cref="PlayMenu"/>), for the Play panel and the
/// character's sheet.
/// </summary>
public class PlayMenus(PartyReader party, CommandDesk desk, Viewer viewer)
{
    /// <param name="runAs">Whose Discord ID it's for: a player's, which is their character's, or the DM's.</param>
    public async Task<PlayMenu> ForAsync(ulong runAs)
    {
        // Whoever they're playing, as the bot decides for their commands: one they've taken over, or else their own
        var played = await party.PlayedByAsync(runAs);
        var character = played.Playing is { } playing ? await party.GetCharacterAsync(playing.ID.Value.ToString()) : null;
        var commands = (await desk.MenuAsync(viewer)).Commands;

        if (character is null)
            return new PlayMenu(null, played, [], [], [], viewer.CanRunGame ? commands.Where(c => c.GameMasterOnly).ToList() : []);

        // The rest of the players' commands, past what the guide shows: everyone's, and those marked for something
        // only some characters have (like /shapeshift) when this one has it
        var guide = CharacterCommands.For(character.Character);
        var shown = guide.SelectMany(s => s.Commands).Select(c => c.Command.TrimStart('/')).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unlisted = commands.Where(c => !c.GameMasterOnly && !shown.Contains(c.Path) && IsFor(c, character.Character)).ToList();

        // Their class's mechanics first with the rest of their class, however the guide lists them; everyone's last
        var sections = PlayPanelSections.Of(guide, commands.ToDictionary(c => c.Path, StringComparer.OrdinalIgnoreCase), unlisted.Where(c => c.Mechanic is not null));

        return new PlayMenu(
            character,
            played,
            sections.First.Where(s => !PlayPanelSections.IsResources(s)).ToList(),
            sections.First.Where(PlayPanelSections.IsResources).SelectMany(s => ResourcesIn(s, character)).ToList(),
            sections.Rest,
            unlisted.Where(c => c.Mechanic is null).ToList(),
            await party.GetFightForAsync(character.Character.ID));
    }

    private static bool IsFor(CatalogCommand command, Character character) =>
        command.Mechanic is not { } needs || character.Has(needs);

    // Each resource the step gains or spends, with what the character has of it: the sheet leaves out a resource
    // everyone can have, like Preparation, while it's at none
    private static IEnumerable<ResourceLine> ResourcesIn(GuideStep step, CharacterView character) =>
        step.Commands
            .Select(c => c.Pick)
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => character.Resources.FirstOrDefault(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                ?? new ResourceLine(name, string.Empty, 0, null));
}
