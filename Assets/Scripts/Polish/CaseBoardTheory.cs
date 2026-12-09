using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The case file's THEORY page: the chapter's theory (CaseTheory) as typed sentences with blanks, over a bank of
// words the pinned evidence unlocks (CaseNotes). Click a blank to choose it (the first empty one is chosen
// otherwise), click a word to write it in, click a filled blank to take its word back out. CHECK THEORY works once
// every blank is filled: a wrong theory gets the detective's count of what doesn't add up, and from the second try
// his hint too; a right one is ticked off in pen and stamped CONFIRMED.
public partial class CaseBoard
{
    const string SolvedLine = "That's it. Time to tell the Supervisor.";
    static readonly string[] Counts = { "No", "One", "Two", "Three", "Four", "Five" };

    const float TheoryTitleY = 292f;
    const float SentenceLeft = -690f;      // room on the left for the ticks
    const float FirstLineY = 190f;
    const float LineSpacing = 82f;
    const float SentenceSize = 30f;
    const float WordGap = 10f;              // the space either side of a blank
    const float MaxLineWidth = 1420f;       // a longer sentence or row of words is scaled down to fit
    const float BlankMinWidth = 200f;
    const float BlankPadding = 24f;
    const float BlankHeight = 52f;
    const float BlankLine = 2f;
    const float ChosenBlankLine = 4f;
    const float ChosenBlankAlpha = 0.25f;
    const float TickSize = 26f;
    const float TickGap = 12f;              // from the tick to the sentence

    const float FeedbackY = -60f;
    const float FeedbackWidth = 1060f;
    static readonly Vector2 CheckCentre = new Vector2(580, -60);
    static readonly Vector2 CheckSize = new Vector2(300, 64);
    const float DisabledAlpha = 0.6f;

    // On the paper right of the title, clear of the sentences even when turned.
    static readonly Vector2 StampCentre = new Vector2(540, 300);
    static readonly Vector2 StampSize = new Vector2(300, 72);
    const float StampTilt = -7f;
    const float StampBorder = 4f;
    const float StampAlpha = 0.92f;
    const float StampWearAlpha = 0.35f;

    // The word bank: a rule, its label, then rows of chips from BankTop down to BankBottom.
    const float BankRuleY = -118f;
    const float BankLabelY = -146f;
    const float BankTop = -170f;
    const float BankBottom = -400f;
    const float ChipHeight = 46f;
    const float ChipPadding = 18f;
    const float ChipGap = 14f;
    const float ChipFontSize = 22f;
    const float UsedChipAlpha = 0.35f;

    const float TickSeconds = 0.15f;
    const float TickStagger = 0.12f;
    const float SlamSeconds = 0.16f;
    const float SlamScale = 1.7f;
    const float SettleSeconds = 0.12f;      // the file shakes over the same time
    const float SettlePeak = 1.04f;
    const float ShakeDistance = 5f;
    const float ShakeSwings = 4f;           // half-turns of the shake
    const float TypeSpeed = 60f;            // letters per second

    static string feedback = "";    // the detective's last word on the theory, kept while the file is closed

    readonly List<Image> ticks = new List<Image>();
    int chosenClaim = -1;
    CanvasGroup stamp;
    TextMeshProUGUI feedbackText;
    Coroutine solving;

    void LayOutTheory(CaseTheory.Theory theory)
    {
        bool solved = theory.solved;
        if (chosenClaim < 0 || chosenClaim >= theory.claims.Length || theory.placed[chosenClaim] != null)
        {
            chosenClaim = System.Array.IndexOf(theory.placed, null);
        }

        var label = Label("Label", content, "THEORY", 18f, UIBuild.FadedInk);
        PlaceLeft(label.rectTransform, -ContentRight, TopRowY, new Vector2(ContentRight, 36));
        var title = UIBuild.Typed("Title", content, theory.title, 38f, UIBuild.Ink, true);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(title.rectTransform, -ContentRight, TheoryTitleY, new Vector2(ContentRight, 56));

        ticks.Clear();
        for (int i = 0; i < theory.claims.Length; i++) Sentence(theory, i, FirstLineY - i * LineSpacing);

        feedbackText = Handwriting("Feedback", content, solved ? SolvedLine : feedback, 26f);
        feedbackText.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(feedbackText.rectTransform, -ContentRight, FeedbackY, new Vector2(FeedbackWidth, CheckSize.y));

        if (solved) stamp = Stamp(content);
        else CheckButton(theory.Filled);

        WordBank(theory);
    }

    /// <summary>One typed sentence with its blank, left-aligned on the page; a word in the blank is in pen. A proven
    /// theory has a pen tick before each sentence.</summary>
    void Sentence(CaseTheory.Theory theory, int index, float y)
    {
        string text = theory.claims[index].text;
        int cut = text.IndexOf(CaseTheory.Blank, System.StringComparison.Ordinal);
        string before = text.Substring(0, cut);
        string after = text.Substring(cut + CaseTheory.Blank.Length);

        var line = Container("Sentence", content, new Vector2(SentenceLeft, y));
        float x = 0f;
        if (before.Length > 0) x = Typed(line, before.Trim(), x) + (before.EndsWith(" ") ? WordGap : 0f);
        x = Blank(line, theory, index, x);
        if (after.Length > 0) x = Typed(line, after.Trim(), x + (after.StartsWith(" ") ? WordGap : 0f));
        line.localScale = Vector3.one * Mathf.Min(1f, MaxLineWidth / x);

        if (!theory.solved) return;
        var tick = UIBuild.Panel("Tick", line, UIBuild.PenInk, raycast: false);
        PlaceLeft(tick, -TickGap - TickSize, 0f, Vector2.one * TickSize);
        var image = tick.GetComponent<Image>();
        image.sprite = UITextures.Tick;
        image.type = Image.Type.Filled;   // so the solve sequence can draw it in from the left
        image.fillMethod = Image.FillMethod.Horizontal;
        ticks.Add(image);
    }

    /// <summary>Types a piece of a sentence at x on the line and returns where it ends.</summary>
    static float Typed(RectTransform line, string text, float x)
    {
        var piece = UIBuild.Typed("Text", line, text, SentenceSize, UIBuild.Ink, false);
        piece.textWrappingMode = TextWrappingModes.NoWrap;
        piece.alignment = TextAlignmentOptions.MidlineLeft;
        float width = piece.preferredWidth;
        PlaceLeft(piece.rectTransform, x, 0f, new Vector2(width, BlankHeight));
        return x + width;
    }

    /// <summary>A claim's blank at x on the line, as wide as its word; returns where it ends. The chosen blank is
    /// brass. Until the theory is proven, a click chooses an empty blank or takes a filled one's word back out.</summary>
    float Blank(RectTransform line, CaseTheory.Theory theory, int index, float x)
    {
        string word = theory.placed[index];
        bool chosen = index == chosenClaim && !theory.solved;
        var blank = UIBuild.Panel("Blank", line, chosen ? UIBuild.WithAlpha(UIBuild.Brass, ChosenBlankAlpha) : Color.clear, !theory.solved);
        var written = Handwriting("Word", blank, word ?? "", SentenceSize);
        written.textWrappingMode = TextWrappingModes.NoWrap;
        float width = Mathf.Max(BlankMinWidth, written.preferredWidth + 2f * BlankPadding);
        PlaceLeft(blank, x, 0f, new Vector2(width, BlankHeight));
        UIBuild.Stretch(written.rectTransform);

        var underline = UIBuild.Panel("Line", blank, chosen ? UIBuild.Brass : UIBuild.Ink, raycast: false);
        underline.anchorMin = new Vector2(0f, 0f);
        underline.anchorMax = new Vector2(1f, 0f);
        underline.pivot = new Vector2(0.5f, 0f);
        underline.anchoredPosition = Vector2.zero;
        underline.sizeDelta = new Vector2(0f, chosen ? ChosenBlankLine : BlankLine);

        if (!theory.solved) AddButton(blank, () => BlankClicked(index));
        return x + width;
    }

    /// <summary>The brass CHECK THEORY button, greyed until every blank has a word.</summary>
    void CheckButton(bool enabled)
    {
        var button = UIBuild.Panel("Check", content, enabled ? UIBuild.Brass : UIBuild.AgedPaper, raycast: enabled);
        UIBuild.Place(button, CheckCentre, CheckSize);
        var label = UIBuild.Text("Label", button, "CHECK THEORY", UIBuild.Fonts.Label, 24f, enabled ? UIBuild.Ink : UIBuild.FadedInk, 6f);
        UIBuild.Stretch(label.rectTransform);
        if (enabled)
        {
            UIBuild.Shadow(button, TagShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
            AddButton(button, CheckClicked);
            button.gameObject.AddComponent<Lift>().Init(this, 0f, 1f, hoverSound: false);
        }
        else
        {
            button.gameObject.AddComponent<CanvasGroup>().alpha = DisabledAlpha;
        }
    }

    /// <summary>Every word the pinned evidence has unlocked, once each, in alphabetical order so their places give
    /// nothing away.</summary>
    static List<string> BankWords()
    {
        var words = new List<string>();
        foreach (var evidence in pinned)
        {
            foreach (var word in evidence.notes.words)
            {
                if (!words.Contains(word)) words.Add(word);
            }
        }
        words.Sort(System.StringComparer.OrdinalIgnoreCase);
        return words;
    }

    /// <summary>The word bank: a chip for each word, in rows that shrink together if they would run off the page.
    /// A word already in a blank is faded; the others drop into the chosen blank when clicked.</summary>
    void WordBank(CaseTheory.Theory theory)
    {
        var rule = UIBuild.Panel("Rule", content, UIBuild.WithAlpha(UIBuild.FadedInk, RuleAlpha), raycast: false);
        UIBuild.Place(rule, new Vector2(0f, BankRuleY), new Vector2(2f * ContentRight, 2f));
        var label = Label("Label", content, "WORD BANK", 16f, UIBuild.FadedInk);
        PlaceLeft(label.rectTransform, -ContentRight, BankLabelY, new Vector2(ContentRight, 28));
        if (!theory.solved)
        {
            var how = UIBuild.Text("How", content, "Click a blank, then a word. Click a filled blank to take its word back.",
                18f, UIBuild.FadedInk, FontStyles.Italic);
            how.alignment = TextAlignmentOptions.MidlineRight;
            PlaceLeft(how.rectTransform, 0f, BankLabelY, new Vector2(ContentRight, 28));
        }

        var bank = Container("Bank", content, new Vector2(-ContentRight, BankTop));
        float x = 0f;
        float top = 0f;
        foreach (var word in BankWords())
        {
            bool used = System.Array.IndexOf(theory.placed, word) >= 0;
            bool placeable = !used && !theory.solved && chosenClaim >= 0;
            var chip = UIBuild.Panel("Word", bank, UIBuild.AgedPaper, placeable);
            UIBuild.Border(chip, UIBuild.FadedInk, 1f);
            var text = UIBuild.Typed("Text", chip, word, ChipFontSize, UIBuild.Ink, false);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            float width = text.preferredWidth + 2f * ChipPadding;
            if (x > 0f && x + width > MaxLineWidth)
            {
                x = 0f;
                top -= ChipHeight + ChipGap;
            }
            // Placed by its centre, so the hover grows it about the middle.
            UIBuild.Place(chip, new Vector2(x + width / 2f, top - ChipHeight / 2f), new Vector2(width, ChipHeight));
            UIBuild.Stretch(text.rectTransform);
            if (used) chip.gameObject.AddComponent<CanvasGroup>().alpha = UsedChipAlpha;
            if (placeable)
            {
                AddButton(chip, () => WordClicked(word));
                chip.gameObject.AddComponent<Lift>().Init(this, 0f, 1f, hoverSound: false);
            }
            x += width + ChipGap;
        }
        float height = ChipHeight - top;
        bank.localScale = Vector3.one * Mathf.Min(1f, (BankTop - BankBottom) / height);
    }

    void BlankClicked(int claim)
    {
        bool held = CaseTheory.Current.placed[claim] != null;
        if (held) CaseTheory.Remove(claim);
        chosenClaim = claim;
        Sfx.Play(held ? Sfx.Cue.WordPlace : Sfx.Cue.TagSelect);
        LayOut();
    }

    void WordClicked(string word)
    {
        CaseTheory.Place(chosenClaim, word);
        chosenClaim = -1;   // the next layout chooses the first empty blank
        Sfx.Play(Sfx.Cue.WordPlace);
        LayOut();
    }

    void CheckClicked()
    {
        var theory = CaseTheory.Current;
        var (wrong, hint) = CaseTheory.Check();
        Sfx.Play(theory.solved ? Sfx.Cue.ChoiceSelect : Sfx.Cue.TheoryWrong);
        if (theory.solved)
        {
            feedback = "";
            LayOut();
            solving = StartCoroutine(Solve());
            return;
        }
        string count = wrong == 1 ? "One of these doesn't add up."
            : wrong == theory.claims.Length ? "None of this adds up."
            : Counts[wrong] + " of these don't add up.";
        feedback = hint == null ? count : count + " " + hint;
        LayOut();
    }

    static CanvasGroup Stamp(RectTransform page)
    {
        var rect = Container("Stamp", page, StampCentre);
        rect.sizeDelta = StampSize;
        rect.localRotation = Quaternion.Euler(0f, 0f, StampTilt);
        UIBuild.Border(rect, UIBuild.Oxblood, StampBorder);
        UIBuild.Stretch(UIBuild.Text("Text", rect, "CONFIRMED", UIBuild.Fonts.Display, 44f, UIBuild.Oxblood, 6f).rectTransform);
        var wear = UIBuild.Panel("Wear", rect, UIBuild.WithAlpha(UIBuild.Paper, StampWearAlpha), raycast: false);
        UIBuild.Stretch(wear);
        var speckle = wear.GetComponent<Image>();
        speckle.sprite = UITextures.Speckle;
        speckle.type = Image.Type.Tiled;
        var stampGroup = rect.gameObject.AddComponent<CanvasGroup>();
        stampGroup.alpha = StampAlpha;
        return stampGroup;
    }

    /// <summary>The proof lands: the ticks draw in, the stamp slams down, the file shakes and the solved line types out.</summary>
    IEnumerator Solve()
    {
        stamp.alpha = 0f;
        feedbackText.maxVisibleCharacters = 0;
        foreach (var tick in ticks) tick.fillAmount = 0f;
        float drawSeconds = TickStagger * (ticks.Count - 1) + TickSeconds;
        yield return UITween.Run(drawSeconds, t => t, k =>
        {
            for (int i = 0; i < ticks.Count; i++)
            {
                ticks[i].fillAmount = UITween.EaseOutCubic(Mathf.Clamp01((k * drawSeconds - i * TickStagger) / TickSeconds));
            }
        });

        var stampRect = stamp.transform;
        yield return UITween.Run(SlamSeconds, UITween.EaseInQuad, k =>
        {
            stampRect.localScale = Vector3.one * Mathf.Lerp(SlamScale, 1f, k);
            stamp.alpha = k * StampAlpha;
        });
        Sfx.Play(Sfx.Cue.TheoryConfirmed);
        yield return UITween.Run(SettleSeconds, t => t, k =>
        {
            stampRect.localScale = Vector3.one * Mathf.Lerp(1f, SettlePeak, Mathf.Sin(k * Mathf.PI));
            board.anchoredPosition = new Vector2(Mathf.Sin(k * Mathf.PI * ShakeSwings) * ShakeDistance, 0f);
        });

        yield return UITween.Run(SolvedLine.Length / TypeSpeed, t => t,
            k => feedbackText.maxVisibleCharacters = Mathf.RoundToInt(k * SolvedLine.Length));
        solving = null;
    }

    /// <summary>Cuts the solve sequence short; the next layout shows the page as the sequence ends.</summary>
    void StopSolve()
    {
        if (solving == null) return;
        StopCoroutine(solving);
        solving = null;
        board.anchoredPosition = Vector2.zero;
    }
}
