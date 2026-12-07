using UnityEngine;

// The main case's chapters in story order, each with the evidence a normal playthrough pins in it, in the order
// it is pinned. Chapter select can start a chapter cold, so the case board first puts up the earlier chapters'
// evidence (PinEarlierChapters): quietly, each card under its own chapter and working as after a normal run.
// Keys are the case board's: an item's prefab name (the prefab is in Resources/InvItems), a statement
// (Testimony), or the CCTV tape and its plate (CctvTape). The Tutorial is a case of its own, so it isn't here.
public static class MainCase
{
    const string ItemFolder = "InvItems/";   // in Resources

    // Built on each read, like ChapterCard.Chapters, so Chapter 3's mechanic follows the accusation.
    static (string scene, string[] evidence)[] Chapters => new[]
    {
        ("Level_1", new[] { CctvTape.Title, "Level1_Wallet", "Level1_PressPass", "Level1_Picture" }),
        ("Level_1_5", new[]
        {
            "Level1_5_PoliceReport", "Level1_5_JoesLogbook", "Level1_5_SalsLogbook", "Level1_5_MurphysLogbook", CctvTape.PlateStill,
        }),
        ("Level_2", new[]
        {
            Testimony.WaiterTip, Accusation.WrongMan ? Testimony.SalStatement : Testimony.JoeConfession, "Level2_Address",
        }),
        ("Level_3", System.Array.Empty<string>()),   // the last chapter: no later one carries its evidence
    };

    /// <summary>The main-case chapter played before this scene's, or null if there is none.</summary>
    public static string ChapterBefore(string scene)
    {
        var chapters = Chapters;
        int index = IndexOf(chapters, scene);
        return index > 0 ? chapters[index - 1].scene : null;
    }

    /// <summary>Quietly pins the evidence of every main-case chapter before this scene's, each under its own
    /// chapter. Evidence already on the board is left as it is.</summary>
    public static void PinEarlierChapters(string scene)
    {
        var chapters = Chapters;
        int index = IndexOf(chapters, scene);
        for (int i = 0; i < index; i++)
        {
            foreach (var key in chapters[i].evidence) Pin(key, chapters[i].scene);
        }
    }

    static int IndexOf((string scene, string[] evidence)[] chapters, string scene)
    {
        for (int i = 0; i < chapters.Length; i++)
        {
            if (chapters[i].scene == scene) return i;
        }
        return -1;
    }

    static void Pin(string key, string chapter)
    {
        if (key == CctvTape.Title)
        {
            CctvTape.PinTape(chapter);
        }
        else if (key == CctvTape.PlateStill)
        {
            CctvTape.PinPlate(chapter);
        }
        else if (Testimony.IsStatement(key))
        {
            Testimony.Pin(key, chapter);
        }
        else
        {
            var item = Resources.Load<InspectableItem>(ItemFolder + key);
            if (item == null) throw new MissingReferenceException($"No evidence item at Resources/{ItemFolder}{key}.");
            CaseBoard.Pin(item, chapter);
        }
    }
}
