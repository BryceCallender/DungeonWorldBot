namespace DungeonWorldBot.Dashboard.Services.Party;

public static class PartyServices
{
    /// <summary>
    /// Reading the party's characters and their timelines, and what players change about them: their journals, pictures
    /// and sheets.
    /// </summary>
    public static IServiceCollection AddParty(this IServiceCollection services) =>
        services
            .AddScoped<PartyReader>()
            .AddScoped<CharacterHistory>()
            .AddSingleton<CharacterJournal>()
            .AddSingleton<CharacterEditor>()
            .AddSingleton<PortraitStore>();
}
