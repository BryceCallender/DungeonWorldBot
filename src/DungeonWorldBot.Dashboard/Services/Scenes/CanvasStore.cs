using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using DungeonWorldBot.Data;
using DungeonWorldBot.Dashboard.Services.Encounters;
using Microsoft.EntityFrameworkCore;
using DungeonWorldBot.Data.Entities;

namespace DungeonWorldBot.Dashboard.Services.Scenes;

/// <summary>
/// Reads and saves canvases and what's drawn on them.
/// </summary>
public class CanvasStore(CanvasContext db, TimeProvider time)
{
    public const int MaxNameLength = Canvas.MaxNameLength;
    public const int MaxItemIDLength = CanvasItem.MaxIDLength;

    // A long freehand stroke is a few thousand numbers; this leaves plenty of room without letting one item be huge
    public const int MaxItemLength = 256 * 1024;

    public Task<List<Canvas>> ListAsync(bool archived = false) =>
        db.Canvases.AsNoTracking()
            .Where(c => archived ? c.ArchivedAt != null : c.ArchivedAt == null)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync();

    /// <returns>The encounter scenes made in a stretch of time, oldest first, whether or not they've been put away
    /// since.</returns>
    public Task<List<Canvas>> MadeBetweenAsync(DateTimeOffset from, DateTimeOffset? to)
    {
        var start = from.UtcDateTime;
        var end = to?.UtcDateTime;
        return db.Canvases.AsNoTracking()
            .Where(c => c.Kind == CanvasKind.Encounter && c.CreatedAt >= start && (end == null || c.CreatedAt <= end))
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();
    }

    public Task<Canvas?> FindAsync(int id) =>
        db.Canvases.AsNoTracking().FirstOrDefaultAsync(c => c.ID == id);

    public async Task<Canvas> CreateAsync(string name, CanvasKind kind, string? createdBy)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var canvas = new Canvas { Name = name, Kind = kind, CreatedBy = createdBy, CreatedAt = now, UpdatedAt = now };
        db.Canvases.Add(canvas);
        await db.SaveChangesAsync();
        return canvas;
    }

    /// <returns>Whether there was such a canvas.</returns>
    public async Task<bool> SetArchivedAsync(int id, bool archived) =>
        await db.Canvases.Where(c => c.ID == id)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.ArchivedAt, archived ? time.GetUtcNow().UtcDateTime : null)) > 0;

    /// <summary>
    /// Deletes a canvas for good, with everything drawn on it, its pictures and its thumbnail.
    /// </summary>
    /// <returns>Whether there was such a canvas.</returns>
    public async Task<bool> DeleteAsync(int id) =>
        await db.Canvases.Where(c => c.ID == id).ExecuteDeleteAsync() > 0;

    /// <returns>Everything on the canvas, oldest first, so later strokes draw over earlier ones.</returns>
    public Task<List<CanvasItem>> ItemsAsync(int canvasID) =>
        db.CanvasItems.AsNoTracking()
            .Where(i => i.CanvasID == canvasID)
            .OrderBy(i => i.CreatedAt)
            .ToListAsync();

    public Task<CanvasItem?> FindItemAsync(int canvasID, string itemID) =>
        db.CanvasItems.AsNoTracking().FirstOrDefaultAsync(i => i.CanvasID == canvasID && i.ID == itemID);

    /// <summary>
    /// Adds an item, or replaces it if the page sends the same ID again (like after reconnecting).
    /// </summary>
    public async Task SaveItemAsync(int canvasID, string itemID, CanvasItemType type, JsonElement item, string authorID)
    {
        var json = item.GetRawText();
        var existing = await db.CanvasItems.FindAsync(canvasID, itemID);
        if (existing is null)
            db.CanvasItems.Add(new CanvasItem
            {
                ID = itemID, CanvasID = canvasID, Type = type, Json = json, AuthorID = authorID, CreatedAt = time.GetUtcNow().UtcDateTime,
            });
        else
        {
            existing.Type = type;
            existing.Json = json;
        }

        await db.SaveChangesAsync();
        await TouchAsync(canvasID);
    }

    /// <summary>
    /// Saves where an item was dragged to: its attrs.x and attrs.y for a Konva node, or x and y otherwise.
    /// </summary>
    /// <returns>Whether there was such an item.</returns>
    public async Task<bool> MoveItemAsync(int canvasID, string itemID, double x, double y)
    {
        var item = await db.CanvasItems.FindAsync(canvasID, itemID);
        // Fog is never dragged; it's only drawn and cleared
        if (item is null || item.Type == CanvasItemType.Fog || JsonNode.Parse(item.Json) is not JsonObject root)
            return false;

        var position = root["attrs"] as JsonObject ?? root;
        // A picture locked in place (from its right-click menu) has to be unlocked before it moves
        if (IsLocked(position))
            return false;
        position["x"] = x;
        position["y"] = y;
        item.Json = root.ToJsonString();

        await db.SaveChangesAsync();
        await TouchAsync(canvasID);
        return true;
    }

    /// <summary>
    /// Whether an item was put there by someone other than a person, like an enemy's token, which only the DM may take
    /// away.
    /// </summary>
    public Task<bool> IsLockedAsync(int canvasID, string itemID) =>
        db.CanvasItems.AnyAsync(i => i.CanvasID == canvasID && i.ID == itemID && i.AuthorID == EnemyTokens.AuthorID);

    /// <summary>
    /// Whether an item is fog of war, which only whoever runs the game may change or take away.
    /// </summary>
    public Task<bool> IsFogAsync(int canvasID, string itemID) =>
        db.CanvasItems.AnyAsync(i => i.CanvasID == canvasID && i.ID == itemID && i.Type == CanvasItemType.Fog);

    /// <summary>
    /// Whether an item is a picture locked in place from its right-click menu, which has to be unlocked before it's
    /// removed.
    /// </summary>
    public async Task<bool> IsLockedInPlaceAsync(int canvasID, string itemID)
    {
        var json = await db.CanvasItems
            .Where(i => i.CanvasID == canvasID && i.ID == itemID && i.Type == CanvasItemType.Image)
            .Select(i => i.Json)
            .FirstOrDefaultAsync();
        return json is not null && JsonNode.Parse(json) is JsonObject root && IsLocked(root["attrs"] as JsonObject ?? root);
    }

    private static bool IsLocked(JsonObject attrs) =>
        attrs["locked"] is JsonValue locked && locked.TryGetValue(out bool value) && value;

    public async Task RemoveItemAsync(int canvasID, string itemID)
    {
        if (await db.CanvasItems.Where(i => i.CanvasID == canvasID && i.ID == itemID).ExecuteDeleteAsync() > 0)
            await TouchAsync(canvasID);
    }

    /// <returns>The new image's ID.</returns>
    public async Task<string> SaveImageAsync(int canvasID, string contentType, byte[] data, string? uploadedBy)
    {
        // Random rather than counting up, so one image's link doesn't lead to the others
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
        db.CanvasImages.Add(new CanvasImage
        {
            ID = id, CanvasID = canvasID, ContentType = contentType, Data = data, UploadedBy = uploadedBy, CreatedAt = time.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync();
        return id;
    }

    public Task<CanvasImage?> FindImageAsync(int canvasID, string imageID) =>
        db.CanvasImages.AsNoTracking().FirstOrDefaultAsync(i => i.CanvasID == canvasID && i.ID == imageID);

    /// <summary>
    /// Saves a canvas's picture, replacing the one before.
    /// </summary>
    public async Task SaveThumbnailAsync(int canvasID, string contentType, byte[] data)
    {
        var thumbnail = await db.CanvasThumbnails.FindAsync(canvasID);
        if (thumbnail is null)
            db.CanvasThumbnails.Add(thumbnail = new CanvasThumbnail { CanvasID = canvasID, ContentType = contentType, Data = data });
        else
        {
            thumbnail.ContentType = contentType;
            thumbnail.Data = data;
        }
        thumbnail.UpdatedAt = time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();
    }

    public Task<bool> HasThumbnailAsync(int canvasID) => db.CanvasThumbnails.AnyAsync(t => t.CanvasID == canvasID);

    public Task<CanvasThumbnail?> FindThumbnailAsync(int canvasID) =>
        db.CanvasThumbnails.AsNoTracking().FirstOrDefaultAsync(t => t.CanvasID == canvasID);

    /// <returns>When each canvas that has a picture last had it taken, without loading the pictures.</returns>
    public Task<Dictionary<int, DateTime>> ThumbnailTimesAsync() =>
        db.CanvasThumbnails.AsNoTracking().ToDictionaryAsync(t => t.CanvasID, t => t.UpdatedAt);

    /// <returns>How many canvases are put away, for the "Archived" link.</returns>
    public Task<int> CountArchivedAsync() => db.Canvases.CountAsync(c => c.ArchivedAt != null);

    private Task TouchAsync(int canvasID) =>
        db.Canvases.Where(c => c.ID == canvasID)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.UpdatedAt, time.GetUtcNow().UtcDateTime));
}
