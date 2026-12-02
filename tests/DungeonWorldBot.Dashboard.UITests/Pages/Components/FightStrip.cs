using Microsoft.Playwright;

namespace DungeonWorldBot.Dashboard.UITests.Pages.Components;

/// <summary>
/// The Play panel's fight mode (FightStrip.razor), while the character played is in a fight: the enemies, a tap for
/// each hit taken, and what happened last.
/// </summary>
public class FightStrip(ILocator panel)
{
    public ILocator Root => panel.Locator("section.fight-strip");

    public ILocator Name => Root.Locator(".fight-head strong");

    public ILocator Enemies => Root.Locator(".fight-enemies li");

    public ILocator Enemy(string name) => Enemies.Filter(new() { HasText = name });

    /// <summary>
    /// How hurt each enemy looks, as players see it.
    /// </summary>
    public ILocator Conditions => Root.Locator(".fight-enemies .chip.condition");

    /// <summary>
    /// Each enemy's HP, for whoever runs the game.
    /// </summary>
    public ILocator HealthBars => Root.Locator(".fight-enemies .hp");

    public ILocator Latest => Root.Locator(".fight-latest");

    /// <summary>
    /// Takes a hit of that much damage, straight away, as /character damage.
    /// </summary>
    public Task TakeHitAsync(int damage) => Root.GetByRole(AriaRole.Button, new() { Name = $"Take {damage} damage", Exact = true }).ClickAsync();
}
