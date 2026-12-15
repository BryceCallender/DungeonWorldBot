namespace DungeonWorldBot.Data.Entities;

public enum CanvasItemType
{
    Stroke,
    Token,
    Text,
    Image,
    Shape,

    /// <summary>
    /// A patch of fog of war, or a hole cleared in it. Only whoever runs the game can add, change or remove it.
    /// </summary>
    Fog,
}
