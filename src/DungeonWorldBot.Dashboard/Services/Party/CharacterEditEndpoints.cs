using DungeonWorldBot.Dashboard.Models.Auth;
using DungeonWorldBot.Dashboard.Models.Party;
using DungeonWorldBot.Dashboard.Services.Shared;
using DungeonWorldBot.Data.Entities;

namespace DungeonWorldBot.Dashboard.Services.Party;

/// <summary>
/// The form post for editing a character's sheet (see <see cref="CharacterEditor"/>). Their own player or whoever runs
/// the game can; only the latter's stats and level are taken. It goes back to the sheet, with the mistake if there was one.
/// </summary>
public static class CharacterEditEndpoints
{
    public static RouteHandlerBuilder MapCharacterEditEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/characters/{id}/sheet", async (ulong id, IFormCollection form, Viewer viewer, CharacterEditor editor, PartyReader party) =>
        {
            if (!CharacterEditor.CanEdit(id, viewer))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            if (await party.GetCharacterAsync(id) is not { } character)
                return Results.NotFound();

            var error = await editor.SaveAsync(id, EditFrom(form, viewer.CanRunGame));
            return DeskForms.Back($"/{character.Url}", error, error is null ? null : CharacterEditor.Dialog);
        });

    private static SheetEdit EditFrom(IFormCollection form, bool gameMaster) => new(
        Enum.GetValues<ArmorType>().ToDictionary(t => t, t => FormText.Number(form[CharacterEditor.ArmorField(t)]) ?? 0),
        form["damageDice"],
        FormText.Number(form["damageFromGear"]) ?? 0,
        Choice<Alignment>(form["alignment"]),
        Choice<Race>(form["race"]),
        gameMaster ? GameMasterEditFrom(form) : null);

    private static GameMasterSheetEdit GameMasterEditFrom(IFormCollection form) =>
        new(FormText.Number(form["level"]), StatsFrom(form));

    // Stats left blank stay as they are
    private static Dictionary<StatType, int> StatsFrom(IFormCollection form)
    {
        var stats = new Dictionary<StatType, int>();
        foreach (var stat in Enum.GetValues<StatType>())
        {
            if (FormText.Number(form[CharacterEditor.StatField(stat)]) is { } value)
                stats[stat] = value;
        }

        return stats;
    }

    // Only one of the enum's own names, not any number
    private static T? Choice<T>(string? value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var choice) && Enum.IsDefined(choice) && !int.TryParse(value, out _) ? choice : null;
}
