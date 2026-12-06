using UnityEngine.Events;

// The theory the player proves on the case board in each chapter: a few claims, each backed by one
// piece of evidence. The level's report to the Supervisor only unlocks once the theory is proven
// (Level1_Chat checks Solved; Level2Handler and Level3_Handler hand their report to WhenSolved).
// Level 1.5 has no theory: a theory that turned CONFIRMED would tell the player which garage was right.
public static class CaseTheory
{
    public const string Prompt = "Connect the clues on the case board (TAB)";

    public readonly struct Claim
    {
        public readonly string text;
        public readonly string hint;              // the detective's nudge when the wrong card is on it
        readonly string evidence;                 // the key of the card that proves it
        readonly string wrongManEvidence;         // the card that proves it instead once Sal is accused (null: the same card)

        public Claim(string text, string evidence, string hint, string wrongManEvidence = null)
        {
            this.text = text;
            this.evidence = evidence;
            this.hint = hint;
            this.wrongManEvidence = wrongManEvidence;
        }

        /// <summary>The key of the card that proves the claim on the path the player is on.</summary>
        public string Evidence => Accusation.WrongMan && wrongManEvidence != null ? wrongManEvidence : evidence;
    }

    public sealed class Theory
    {
        public readonly string scene;
        public readonly string title;
        public readonly Claim[] claims;
        public readonly string[] placed;   // the evidence key put on each claim, or null
        public bool solved;

        public Theory(string scene, string title, params Claim[] claims)
        {
            this.scene = scene;
            this.title = title;
            this.claims = claims;
            placed = new string[claims.Length];
        }
    }

    static readonly Theory[] Theories =
    {
        new Theory("Level_1", "This was no accident.",
            new Claim("Leonardo Divil was a journalist.", "Level1_PressPass", "Something he carried says what he did for a living."),
            new Claim("He never slowed down.", CctvTape.Title, "The street camera caught how he drove."),
            new Claim("Someone cut his brake lines.", "Level1_Picture", "I took a picture under that car.")),
        // The claims below hold on both paths; only the mechanic's card changes (Accusation).
        new Theory("Level_2", "Someone paid for this.",
            new Claim("Someone ordered the killing.", Testimony.WaiterTip, "Someone overheard the men who ordered it."),
            new Claim("A mechanic was offered money for the job.", Testimony.JoeConfession, "The mechanic had plenty to say.", Testimony.SalStatement),
            new Claim("The money leads to one address.", "Level2_Address", "I need somewhere to look for them.")),
        new Theory("Level_3", "Lombardi had him killed.",
            new Claim("Leonardo was about to expose the family.", "PrivateFiles", "His name is on papers somewhere in this factory."),
            new Claim("Lombardi paid a mechanic to cut the brakes.", Testimony.JoeConfession, "The mechanic told me who was paying.", Testimony.SalStatement),
            new Claim("His men cleaned up the wreck before we got there.", "Level3_RealPlate", "Something from that car ended up in this factory.")),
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

    /// <summary>Puts a card on the first open claim. Once every claim has a card they are checked: wrong
    /// cards come back off, and the hint for the first wrong one is returned (null when nothing was wrong).</summary>
    public static string Place(string evidence)
    {
        var theory = Current;
        if (theory == null || theory.solved || System.Array.IndexOf(theory.placed, evidence) >= 0) return null;
        int open = System.Array.IndexOf(theory.placed, null);
        if (open < 0) return null;
        theory.placed[open] = evidence;
        if (System.Array.IndexOf(theory.placed, null) >= 0) return null; // claims still open

        string hint = null;
        for (int i = 0; i < theory.claims.Length; i++)
        {
            if (theory.placed[i] == theory.claims[i].Evidence) continue;
            hint ??= theory.claims[i].hint;
            theory.placed[i] = null;
        }
        if (hint != null) return hint;

        theory.solved = true;
        report?.Invoke();
        report = null;
        return null;
    }

    /// <summary>Takes the card back off a claim (not once the theory is proven).</summary>
    public static void Remove(int claim)
    {
        var theory = Current;
        if (theory != null && !theory.solved) theory.placed[claim] = null;
    }

    /// <summary>A new case: every theory starts unproven.</summary>
    public static void Reset()
    {
        foreach (var theory in Theories)
        {
            System.Array.Clear(theory.placed, 0, theory.placed.Length);
            theory.solved = false;
        }
    }
}
