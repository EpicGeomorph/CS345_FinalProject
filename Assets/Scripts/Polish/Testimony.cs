using UnityEngine;

// What people admit in conversation, pinned to the case board as evidence alongside the items.
// Level2Handler pins these when the conversations reach them; the speaker's sprite is the card's picture.
public static class Testimony
{
    public const string JoeConfession = "JoeConfession";
    public const string SalStatement = "SalStatement";
    public const string WaiterTip = "WaiterTip";

    // Key, card title, the speaker's sprite in the scene.
    static readonly (string key, string title, string portrait)[] Statements =
    {
        (JoeConfession, "Joe's Confession", "Mechanic_0"),
        (SalStatement, "Sal's Statement", "captainimage_0"),
        (WaiterTip, "Waiter's Tip", "Waiter_0"),
    };

    public static void Pin(string key)
    {
        foreach (var statement in Statements)
        {
            if (statement.key != key) continue;
            CaseBoard.Pin(key, statement.title, Portrait(statement.portrait), null);
            return;
        }
        throw new System.ArgumentException($"No testimony called '{key}'.", nameof(key));
    }

    static Sprite Portrait(string spriteName)
    {
        foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer.sprite != null && renderer.sprite.name == spriteName) return renderer.sprite;
        }
        return null; // the card shows a blank photo
    }
}
