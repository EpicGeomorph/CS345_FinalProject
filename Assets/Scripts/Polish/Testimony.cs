using UnityEngine;

// What people admit in conversation, pinned to the case board as evidence alongside the items.
// Level2Handler pins these when the conversations reach them (MainCase does when chapter select skips Level 2);
// the speaker's sprite is the card's picture, and their own words are its quote.
public static class Testimony
{
    public const string JoeConfession = "JoeConfession";
    public const string SalStatement = "SalStatement";
    public const string WaiterTip = "WaiterTip";

    // Key, card title, the speaker's sprite (sheet in Resources, then sprite), and the quote, word for word from
    // the conversation.
    static readonly (string key, string title, string sheet, string portrait, string quote)[] Statements =
    {
        (JoeConfession, "Joe's Confession", "Sprites/Mechanic", "Mechanic_0",
            "Ok, Ok, Fine! I was the one who cut the brake lines! They gave me a lot of money. Money I really needed."),
        (SalStatement, "Sal's Statement", "Sprites/captainimage", "captainimage_0",
            "We had a disagreement about the price. That's all I'm saying without a lawyer."),
        (WaiterTip, "Waiter's Tip", "Sprites/Waiter", "Waiter_0",
            "One of them said, \"The rat's been asking too many questions. The boss wanted him squished.\""),
    };

    /// <summary>Pins the statement to the case board. Chapter: as for CaseBoard.Pin.</summary>
    public static void Pin(string key, string chapter = null)
    {
        foreach (var statement in Statements)
        {
            if (statement.key != key) continue;
            var portrait = UIBuild.SheetSprite(statement.sheet, statement.portrait);
            CaseBoard.Pin(key, statement.title, portrait, statement.quote, null, chapter);
            return;
        }
        throw new System.ArgumentException($"No testimony called '{key}'.", nameof(key));
    }

    /// <summary>True for a statement's key, so the case board can show the card as a statement.</summary>
    public static bool IsStatement(string key)
    {
        foreach (var statement in Statements)
        {
            if (statement.key == key) return true;
        }
        return false;
    }
}
