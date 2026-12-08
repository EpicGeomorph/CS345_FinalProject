using UnityEngine.Events;

// The theory the player proves in the case file each chapter: a few typed sentences, each with one blank, filled
// from a bank of words that the pinned evidence unlocks (CaseNotes). Checking it only says how many blanks are
// wrong; from the second wrong check on, the detective also gives the hint for the first wrong one. The level's
// report to the Supervisor only unlocks once the theory is proven (Level1_Chat checks Solved; Level2Handler and
// Level3_Handler hand their report to WhenSolved).
// Level 1.5 has no theory: a theory that turned CONFIRMED would tell the player which garage was right.
public static class CaseTheory
{
    public const string Prompt = "Connect the clues on the case board (TAB)";
    public const string Blank = "___";   // where a claim's word goes in its sentence
    const int ChecksBeforeHints = 1;     // wrong checks that only count the mistakes

    public readonly struct Claim
    {
        public readonly string text;          // the sentence, with Blank where the word goes
        public readonly string hint;          // the detective's nudge from the second wrong check on
        readonly string answer;
        readonly string evidence;             // the key of the clue that proves it, which unlocks the answer
        readonly string wrongManAnswer;       // the answer once Sal is accused (null: the same word)
        readonly string wrongManEvidence;     // the clue that proves it then (null: the same clue)

        public Claim(string text, string answer, string evidence, string hint,
            string wrongManAnswer = null, string wrongManEvidence = null)
        {
            this.text = text;
            this.answer = answer;
            this.evidence = evidence;
            this.hint = hint;
            this.wrongManAnswer = wrongManAnswer;
            this.wrongManEvidence = wrongManEvidence;
        }

        /// <summary>The word that belongs in the blank on the path the player is on.</summary>
        public string Answer => Accusation.WrongMan && wrongManAnswer != null ? wrongManAnswer : answer;

        /// <summary>The key of the clue that proves the claim on the path the player is on.</summary>
        public string Evidence => Accusation.WrongMan && wrongManEvidence != null ? wrongManEvidence : evidence;
    }

    public sealed class Theory
    {
        public readonly string scene;
        public readonly string title;
        public readonly Claim[] claims;
        public readonly string[] placed;   // the word in each claim's blank, or null
        public int wrongChecks;
        public bool solved;

        public Theory(string scene, string title, params Claim[] claims)
        {
            this.scene = scene;
            this.title = title;
            this.claims = claims;
            placed = new string[claims.Length];
        }

        /// <summary>True once every blank has a word.</summary>
        public bool Filled => System.Array.IndexOf(placed, null) < 0;
    }

    static readonly Theory[] Theories =
    {
        new Theory("Level_1", "This was no accident.",
            new Claim("Leonardo Divil was a ___.", "journalist", "Level1_PressPass",
                "Something he carried says what he did for a living."),
            new Claim("On Main Street that night he never ___.", "slowed down", CctvTape.Title,
                "The street camera caught how he drove."),
            new Claim("Someone had ___.", "cut his brake lines", "Level1_Picture",
                "I took a picture under that car.")),
        // The claims below hold on both paths; only the mechanic changes (Accusation).
        new Theory("Level_2", "Someone paid for this.",
            new Claim("Two men in suits at ___ said their boss wanted him dead.", "the restaurant", Testimony.WaiterTip,
                "Someone overheard the men who ordered it."),
            new Claim("___ was offered money to cut his brakes.", CaseNotes.Joe, Testimony.JoeConfession,
                "The mechanic had plenty to say.", CaseNotes.Sal, Testimony.SalStatement),
            new Claim("The money leads back to ___.", "the old factory", "Level2_Address",
                "I need somewhere to look for them.")),
        new Theory("Level_3", "Lombardi had him killed.",
            new Claim("Leonardo was about to expose ___.", "the crime family", "PrivateFiles",
                "His name is on papers somewhere in this factory."),
            new Claim("Lombardi paid ___ to cut the brakes.", CaseNotes.Joe, Testimony.JoeConfession,
                "The mechanic told me who was paying.", CaseNotes.Sal, Testimony.SalStatement),
            new Claim("His men got to the wreck first and took plate ___.", "4KL 792", "Level3_RealPlate",
                "Something from that car ended up in this factory.")),
    };

    static UnityAction report;

    /// <summary>The theory for the level being played, or null if it has none.</summary>
    public static Theory Current { get; private set; }

    /// <summary>Called by the case board as each level loads.</summary>
    public static void LevelLoaded(string scene)
    {
        Current = null;
        report = null;
        foreach (var theory in Theories)
        {
            if (theory.scene == scene) Current = theory;
        }
    }

    public static bool Solved => Current == null || Current.solved;

    /// <summary>Runs the level's report now if the theory is already proven, otherwise as soon as it is.</summary>
    public static void WhenSolved(UnityAction then)
    {
        if (Solved) then();
        else report = then;
    }

    /// <summary>Puts a word in a claim's blank (not once the theory is proven).</summary>
    public static void Place(int claim, string word)
    {
        var theory = Current;
        if (theory != null && !theory.solved) theory.placed[claim] = word;
    }

    /// <summary>Takes the word back out of a claim's blank (not once the theory is proven).</summary>
    public static void Remove(int claim)
    {
        var theory = Current;
        if (theory != null && !theory.solved) theory.placed[claim] = null;
    }

    /// <summary>Checks the current theory, once every blank is filled. Returns how many words are wrong and, from the
    /// second wrong check on, the hint for the first wrong one (otherwise null); the words stay where they are. All
    /// right: the theory is proven and the level's report runs.</summary>
    public static (int wrong, string hint) Check()
    {
        var theory = Current;
        int wrong = 0;
        string hint = null;
        for (int i = 0; i < theory.claims.Length; i++)
        {
            if (theory.placed[i] == theory.claims[i].Answer) continue;
            wrong++;
            hint ??= theory.claims[i].hint;
        }
        if (wrong > 0)
        {
            theory.wrongChecks++;
            return (wrong, theory.wrongChecks > ChecksBeforeHints ? hint : null);
        }

        theory.solved = true;
        report?.Invoke();
        report = null;
        return (0, null);
    }

    /// <summary>A new case: every theory starts empty and unproven.</summary>
    public static void Reset()
    {
        foreach (var theory in Theories)
        {
            System.Array.Clear(theory.placed, 0, theory.placed.Length);
            theory.wrongChecks = 0;
            theory.solved = false;
        }
    }
}
