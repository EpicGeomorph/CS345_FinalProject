using UnityEngine;

// What the case file says about every piece of evidence the case board can pin, kept in this one table so it can be
// edited in one place: its kind (the evidence page's filter tabs), where and when it was found, the detective's
// handwritten note, the people it points to (portraits on the page) and the words it adds to the theory's word bank
// (CaseTheory), decoys included. Keys are the case board's (see MainCase). Portraits come from sprite sheets in
// Resources; someone without a sheet there shows their initial instead.
public static class CaseNotes
{
    public enum Kind { Object, Document, Statement }

    public readonly struct Entry
    {
        public readonly Kind kind;
        public readonly string found;      // where and when, after the kind on the page's type line
        public readonly string note;       // the detective's own words, in pen
        public readonly string[] people;   // names from People
        public readonly string[] words;    // added to the word bank while this is pinned

        public Entry(Kind kind, string found, string note, string[] people, string[] words)
        {
            this.kind = kind;
            this.found = found;
            this.note = note;
            this.people = people;
            this.words = words;
        }
    }

    // The people evidence can point to, by the name shown under their portrait.
    public const string Divil = "Divil";
    public const string Supervisor = "Supervisor";
    public const string Joe = "Joe";
    public const string Sal = "Sal";
    public const string Murphy = "Murphy";
    public const string Waiter = "Waiter";
    public const string Lombardi = "Lombardi";

    // Each person, and their portrait's sheet (in Resources) and sprite, or nulls for someone without one.
    static readonly (string name, string sheet, string sprite)[] People =
    {
        (Divil, null, null),
        (Supervisor, null, null),
        (Joe, "Sprites/Mechanic", "Mechanic_0"),
        (Sal, "Sprites/captainimage", "captainimage_0"),
        (Murphy, null, null),
        (Waiter, "Sprites/Waiter", "Waiter_0"),
        (Lombardi, null, null),
    };

    static readonly (string key, Entry entry)[] Entries =
    {
        // The prologue's case. It has no theory, so it adds no words.
        ("TutorialWallet", new Entry(Kind.Object, "Found on the victim, Prologue",
            "Ragatha Doll. Now the victim has a name.",
            new string[0], new string[0])),

        // Chapter 1, The Crash.
        (CctvTape.Title, new Entry(Kind.Object, "Pulled from the Main St. camera, Chapter 1",
            "Straight into the lamp post. No brake lights, not once.",
            new[] { Divil }, new[] { "slowed down" })),
        ("Level1_Wallet", new Entry(Kind.Object, "Found on the driver at the crash site, Chapter 1",
            "Still in his pocket. Whoever did this wasn't after his money.",
            new[] { Divil }, new[] { "robbed him" })),
        ("Level1_PressPass", new Entry(Kind.Document, "Found on the driver at the crash site, Chapter 1",
            "So that's where I knew the name. The papers ran his stories.",
            new[] { Divil }, new[] { "journalist", "photographer" })),
        ("Level1_Picture", new Entry(Kind.Document, "Taken under the wreck at the crash site, Chapter 1",
            "A clean cut, not a tear. Somebody wanted this to look like an accident.",
            new[] { Divil }, new[] { "cut his brake lines" })),

        // Chapter 2, The Logbooks.
        ("Level1_5_PoliceReport", new Entry(Kind.Document, "Handed over by the Supervisor, Chapter 2",
            "Plate 5RT 403. Find the garage that worked on it.",
            new[] { Divil, Supervisor }, new[] { "5RT 403" })),
        ("Level1_5_JoesLogbook", new Entry(Kind.Document, "Left in the box at Joe's Mechanic Shop, Chapter 2",
            "Shop shut. The kid's at the hospital with his ma.",
            new[] { Joe }, new[] { Joe })),
        ("Level1_5_SalsLogbook", new Entry(Kind.Document, "Bought at Sal's Garage, Chapter 2",
            "Five bucks for a look at his books. Sal sells everything.",
            new[] { Sal }, new[] { Sal, "4KL 7S2" })),
        ("Level1_5_MurphysLogbook", new Entry(Kind.Document, "Handed over at Murphy's Motor Repair, Chapter 2",
            "Murphy pointed me at Sal before I'd asked. Funny, that.",
            new[] { Murphy, Sal }, new[] { Murphy })),
        (CctvTape.PlateStill, new Entry(Kind.Document, "Frozen and enhanced off the CCTV tape",
            "Read it right off the bumper. Not the plate in the police report.",
            new[] { Divil }, new[] { "4KL 792" })),

        // Chapter 3, the garage the player named.
        (Testimony.WaiterTip, new Entry(Kind.Statement, "Told to me at the restaurant, Chapter 3",
            "Two suits took his table after he left. Somebody's boss wanted him gone.",
            new[] { Waiter, Divil }, new[] { "the restaurant" })),
        (Testimony.JoeConfession, new Entry(Kind.Statement, "Taken at Joe's Mechanic Shop, Chapter 3",
            "Did it for his ma's medicine. The money came from a man called Lombardi.",
            new[] { Joe, Lombardi }, new[] { Joe, Lombardi })),
        (Testimony.SalStatement, new Entry(Kind.Statement, "Taken at Sal's Garage, Chapter 3",
            "Haggled with the suits over the price. Lombardi's crew, he says.",
            new[] { Sal, Lombardi }, new[] { Sal, Lombardi })),
        ("Level2_Address", new Entry(Kind.Document, "Handed over by the mechanic, Chapter 3",
            "The old factory by the docks. That's where the money came from.",
            new[] { Lombardi }, new[] { "the old factory" })),

        // Chapter 4, The Factory.
        ("SearchWarrant", new Entry(Kind.Document, "From the Supervisor, Chapter 4",
            "Signed by a judge. Every drawer in that factory is mine to open.",
            new[] { Supervisor, Lombardi }, new[] { "the judge" })),
        ("PrivateFiles", new Entry(Kind.Document, "In a cabinet at the old factory, Chapter 4",
            "Divil's name on every page, and blood on the cover. He'd found something on them.",
            new[] { Divil, Lombardi }, new[] { "the crime family" })),
        ("Level3_RealPlate", new Entry(Kind.Object, "Under old newspapers at the old factory, Chapter 4",
            "The real plate off his car. Somebody swapped it before the officers wrote their report.",
            new[] { Divil, Lombardi }, new[] { "4KL 792" })),
    };

    /// <summary>The case file's entry for a piece of evidence. Evidence missing from the table is still filed, as an
    /// object with nothing written about it, so a new item never drops off the board; it warns so it gets an entry.</summary>
    public static Entry For(string key)
    {
        foreach (var (entryKey, entry) in Entries)
        {
            if (entryKey == key) return entry;
        }
        Debug.LogWarning($"The case file has no entry for '{key}'; add one to CaseNotes.Entries.");
        return new Entry(Kind.Object, "", "", new string[0], new string[0]);
    }

    /// <summary>A person's portrait, or null for someone without one.</summary>
    public static Sprite Portrait(string person)
    {
        foreach (var (name, sheet, sprite) in People)
        {
            if (name == person) return sheet == null ? null : UIBuild.SheetSprite(sheet, sprite);
        }
        throw new System.ArgumentException($"No one called '{person}' in CaseNotes.People.", nameof(person));
    }
}
