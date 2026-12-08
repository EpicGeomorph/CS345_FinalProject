using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The case file's EVIDENCE page, the evidence locker: filter tabs over a grid of manila luggage tags on the left,
// one per piece of evidence in the order it was pinned, and the chosen tag's details on the right: its picture,
// title, kind and where it was found, its description, the detective's note in pen and the people it points to
// (CaseNotes). Clicking a tag chooses it; a tag pinned since the file last closed wears a brass NEW chip.
public partial class CaseBoard
{
    static readonly string[] FilterNames = { "ALL", "OBJECTS", "DOCUMENTS", "STATEMENTS" };
    const float FilterGap = 36f;
    const float FilterHeight = 36f;
    const float FilterUnderlineY = 4f;      // from the label's bottom

    // The tags fill a grid from its top-left corner, shrinking until every row fits above the grid's bottom.
    const float GridLeft = -730f;
    const float GridTop = 318f;
    const float GridWidth = 820f;
    const float GridBottom = -400f;
    static readonly Vector2 CellSize = new Vector2(164, 200);
    const float ScaleStep = 0.01f;

    // A tag, from its centre.
    static readonly Vector2 TagSize = new Vector2(144, 184);
    const float TagCut = 18f;               // the cut-off top corners
    const float TagShadow = 8f;
    const float SelectedEdge = 5f;          // the brass outline round the chosen tag
    const float SelectedGrow = 1.04f;
    static readonly Vector2 EyeletPosition = new Vector2(0, 70);
    const float EyeletRing = 22f;
    const float EyeletHole = 10f;
    static readonly Vector2 WellPosition = new Vector2(0, 4);
    static readonly Vector2 WellSize = new Vector2(124, 92);
    const float PictureInset = 4f;
    static readonly Vector2 NamePosition = new Vector2(0, -64);
    static readonly Vector2 NameSize = new Vector2(132, 44);
    static readonly Vector2 NewChipSize = new Vector2(48, 20);
    static readonly Vector2 NewChipPosition = new Vector2(38, 70);   // clear of the cut corner even when turned
    const float NewChipTilt = 8f;
    static readonly float[] TagTilt = { -1.5f, 1f, -0.5f, 1.5f, -1f, 0.5f, 1.2f, -1.2f };
    static readonly Color EyeletColor = Color.Lerp(UIBuild.AgedPaper, UIBuild.FadedInk, 0.3f);

    // The detail panel, right of a faint rule. Positions are from the file's centre; text runs from DetailLeft.
    const float RuleX = 112f;
    const float DetailLeft = 136f;
    const float DetailWidth = 594f;
    static readonly Vector2 PictureCentre = new Vector2(433, 180);
    static readonly Vector2 PictureSize = new Vector2(594, 300);
    const float BigPictureInset = 8f;
    static readonly Vector2 PlaySize = new Vector2(96, 32);
    const float PlayInset = 12f;            // from the picture's bottom-right corner
    const float TitleY = -6f;
    const float TypeLineY = -42f;
    const float DescriptionTop = -62f;
    const float DescriptionHeight = 84f;
    const float NoteTop = -158f;
    const float NoteHeight = 68f;
    const float NoteTilt = -1f;
    const float LinkedLabelY = -244f;
    const float PortraitY = -300f;
    const float PortraitSize = 72f;
    const float PortraitSpacing = 104f;
    const float PortraitNameY = -352f;
    const float RuleAlpha = 0.35f;

    static int filter;        // the filter tab chosen: 0 is ALL, then one per CaseNotes.Kind
    static string selected;   // the key of the chosen tag
    static Sprite tagShape;

    /// <summary>Opens the evidence page on this tag, with every kind showing so it is in view.</summary>
    static void ShowNewEvidence(string key)
    {
        selected = key;
        filter = 0;
    }

    static bool Shows(int filterTab, Evidence evidence) => filterTab == 0 || (int)evidence.notes.kind == filterTab - 1;

    void LayOutEvidence()
    {
        var shown = new List<Evidence>();
        foreach (var evidence in pinned)
        {
            if (Shows(filter, evidence)) shown.Add(evidence);
        }
        if (shown.FindIndex(evidence => evidence.key == selected) < 0)
        {
            selected = shown.Count > 0 ? shown[shown.Count - 1].key : null;
        }

        LayOutFilters();
        var rule = UIBuild.Panel("Rule", content, UIBuild.WithAlpha(UIBuild.FadedInk, RuleAlpha), raycast: false);
        UIBuild.Place(rule, new Vector2(RuleX, (TopRowY + GridBottom) / 2f), new Vector2(2f, TopRowY - GridBottom));

        if (shown.Count == 0)
        {
            string empty = pinned.Count == 0
                ? "No evidence yet. Search the scene and talk to people."
                : "Nothing filed under " + FilterNames[filter].ToLowerInvariant() + " yet.";
            var note = Handwriting("Empty", content, empty, 26f);
            UIBuild.Place(note.rectTransform, new Vector2(GridLeft + GridWidth / 2f, (GridTop + GridBottom) / 2f), new Vector2(GridWidth, 80));
            return;
        }

        var (scale, columns) = GridFit(shown.Count);
        var cell = CellSize * scale;
        for (int i = 0; i < shown.Count; i++)
        {
            var centre = new Vector2(GridLeft + (i % columns + 0.5f) * cell.x, GridTop - (i / columns + 0.5f) * cell.y);
            Tag(shown[i], centre, TagTilt[i % TagTilt.Length], scale);
        }
        Detail(pinned[IndexOf(selected)]);
        tagsShown = pinned.Count;
    }

    /// <summary>ALL, OBJECTS, DOCUMENTS and STATEMENTS along the top row, each with its count; the chosen one is ink
    /// with a brass underline.</summary>
    void LayOutFilters()
    {
        float left = GridLeft;
        for (int i = 0; i < FilterNames.Length; i++)
        {
            int count = 0;
            foreach (var evidence in pinned)
            {
                if (Shows(i, evidence)) count++;
            }
            bool active = i == filter;
            var label = Label("Filter", content, $"{FilterNames[i]} ({count})", 18f, active ? UIBuild.Ink : UIBuild.FadedInk);
            float width = label.preferredWidth;
            PlaceLeft(label.rectTransform, left, TopRowY, new Vector2(width, FilterHeight));
            if (active)
            {
                var underline = UIBuild.Panel("Underline", label.rectTransform, UIBuild.Brass, raycast: false);
                underline.anchorMin = underline.anchorMax = underline.pivot = new Vector2(0.5f, 0f);
                underline.anchoredPosition = new Vector2(0f, FilterUnderlineY);
                underline.sizeDelta = new Vector2(width, UnderlineHeight);
            }
            else
            {
                label.raycastTarget = true;
                int tab = i;
                AddButton(label.rectTransform, () => FilterClicked(tab));
            }
            left += width + FilterGap;
        }
    }

    void FilterClicked(int tab)
    {
        filter = tab;
        audioSource.PlayOneShot(clickSound);
        LayOut();
    }

    void TagClicked(string key)
    {
        selected = key;
        audioSource.PlayOneShot(clickSound);
        LayOut();
    }

    /// <summary>The largest tag scale, up to 1, at which the rows fit in the grid, and the columns at that scale.</summary>
    static (float scale, int columns) GridFit(int count)
    {
        for (float scale = 1f; ; scale -= ScaleStep)
        {
            int columns = Mathf.FloorToInt(GridWidth / (CellSize.x * scale));
            int rows = Mathf.CeilToInt((float)count / columns);
            if (rows * CellSize.y * scale <= GridTop - GridBottom) return (scale, columns);
        }
    }

    /// <summary>One luggage tag: manila with its top corners cut, an eyelet, the picture and the name. The chosen tag
    /// hangs straight in a brass outline.</summary>
    void Tag(Evidence evidence, Vector2 centre, float tilt, float scale)
    {
        bool chosen = evidence.key == selected;
        var holder = Container("Tag", content, centre);
        holder.sizeDelta = TagSize;
        holder.gameObject.AddComponent<Lift>().Init(this, chosen ? 0f : tilt, chosen ? scale * SelectedGrow : scale, hoverSound: true);

        var face = TagPanel("Face", holder, UIBuild.AgedPaper, true);   // catches the pointer, for the hover and the click
        UIBuild.Stretch(face);
        UIBuild.Shadow(face, TagShadow, UIBuild.WithAlpha(UIBuild.Frame, ShadowAlpha));
        if (chosen)
        {
            var edge = TagPanel("Selected", holder, UIBuild.Brass, false);
            UIBuild.Stretch(edge);
            edge.offsetMin = -Vector2.one * SelectedEdge;
            edge.offsetMax = Vector2.one * SelectedEdge;
            edge.SetSiblingIndex(face.GetSiblingIndex());   // over the shadow, under the face
        }
        else
        {
            AddButton(face, () => TagClicked(evidence.key));
        }

        var ring = UIBuild.Panel("Eyelet", face, EyeletColor, raycast: false);
        ring.GetComponent<Image>().sprite = UITextures.Dot;
        UIBuild.Place(ring, EyeletPosition, Vector2.one * EyeletRing);
        var hole = UIBuild.Panel("Hole", ring, UIBuild.Soot, raycast: false);
        hole.GetComponent<Image>().sprite = UITextures.Dot;
        UIBuild.Place(hole, Vector2.zero, Vector2.one * EyeletHole);

        var well = UIBuild.Panel("Well", face, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, WellPosition, WellSize);
        Picture(well, evidence, PictureInset);

        var name = UIBuild.Text("Name", face, evidence.title, UIBuild.Fonts.Label, 15f, UIBuild.Ink, 0f, FontStyles.UpperCase);
        UIBuild.Place(name.rectTransform, NamePosition, NameSize);
        name.enableAutoSizing = true;
        name.fontSizeMin = 11f;
        name.fontSizeMax = 15f;

        if (IndexOf(evidence.key) >= seenCount)
        {
            var chip = UIBuild.Panel("New", face, UIBuild.Brass, raycast: false);
            UIBuild.Place(chip, NewChipPosition, NewChipSize);
            chip.localRotation = Quaternion.Euler(0f, 0f, NewChipTilt);
            UIBuild.Stretch(UIBuild.Text("Text", chip, "NEW", UIBuild.Fonts.Label, 13f, UIBuild.Ink, 4f).rectTransform);
        }
    }

    static RectTransform TagPanel(string name, Transform parent, Color color, bool raycast)
    {
        var panel = UIBuild.Panel(name, parent, color, raycast);
        var image = panel.GetComponent<Image>();
        image.sprite = TagShape;
        image.type = Image.Type.Sliced;
        return panel;
    }

    /// <summary>The evidence's picture inside a well, kept to its shape. People are grey; clue art keeps its colour.</summary>
    static void Picture(RectTransform well, Evidence evidence, float inset)
    {
        if (evidence.picture == null) return;
        var photo = UIBuild.Panel("Photo", well, Color.white, raycast: false);
        UIBuild.Stretch(photo);
        photo.offsetMin = Vector2.one * inset;
        photo.offsetMax = -photo.offsetMin;
        var image = photo.GetComponent<Image>();
        image.sprite = evidence.picture;
        image.preserveAspect = true;
        if (evidence.IsStatement) UIBuild.Desaturate(image);
    }

    /// <summary>The chosen tag's details, right of the rule.</summary>
    void Detail(Evidence evidence)
    {
        var exhibit = Label("Exhibit", content, "EXHIBIT " + ExhibitNumber(evidence.key), 16f, UIBuild.FadedInk);
        PlaceLeft(exhibit.rectTransform, DetailLeft, TopRowY, new Vector2(DetailWidth, FilterHeight));

        var well = UIBuild.Panel("Picture", content, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, PictureCentre, PictureSize);
        Picture(well, evidence, BigPictureInset);
        if (evidence.open != null)
        {
            var play = UIBuild.Panel("Play", well, UIBuild.Paper);
            play.anchorMin = play.anchorMax = play.pivot = new Vector2(1f, 0f);
            play.anchoredPosition = new Vector2(-PlayInset, PlayInset);
            play.sizeDelta = PlaySize;
            AddButton(play, evidence.open);
            UIBuild.Stretch(UIBuild.Text("Text", play, "PLAY", UIBuild.Fonts.Label, 18f, UIBuild.Ink, 4f).rectTransform);
        }

        var title = UIBuild.Text("Title", content, evidence.title, UIBuild.Fonts.Display, 40f, UIBuild.Ink, 2f);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableAutoSizing = true;
        title.fontSizeMin = 26f;
        title.fontSizeMax = 40f;
        PlaceLeft(title.rectTransform, DetailLeft, TitleY, new Vector2(DetailWidth, 52));

        var notes = evidence.notes;
        string kind = notes.kind.ToString();
        var typeLine = Label("Type", content, notes.found.Length > 0 ? kind + Separator + notes.found : kind, 15f, UIBuild.FadedInk);
        typeLine.enableAutoSizing = true;
        typeLine.fontSizeMin = 11f;
        typeLine.fontSizeMax = 15f;
        PlaceLeft(typeLine.rectTransform, DetailLeft, TypeLineY, new Vector2(DetailWidth, 24));

        string detail = evidence.detail ?? "";
        var description = UIBuild.Typed("Description", content, evidence.IsStatement ? "\"" + detail + "\"" : detail, 22f, UIBuild.Ink, false);
        description.alignment = TextAlignmentOptions.TopLeft;
        description.overflowMode = TextOverflowModes.Ellipsis;
        PlaceTopLeft(description.rectTransform, DetailLeft, DescriptionTop, new Vector2(DetailWidth, DescriptionHeight));

        var note = Handwriting("Note", content, notes.note, 24f);
        note.alignment = TextAlignmentOptions.TopLeft;
        PlaceTopLeft(note.rectTransform, DetailLeft, NoteTop, new Vector2(DetailWidth, NoteHeight));
        note.rectTransform.localRotation = Quaternion.Euler(0f, 0f, NoteTilt);

        if (notes.people.Length == 0) return;
        var linked = Label("Linked", content, "LINKED TO", 14f, UIBuild.FadedInk);
        PlaceLeft(linked.rectTransform, DetailLeft, LinkedLabelY, new Vector2(DetailWidth, 24));
        for (int i = 0; i < notes.people.Length; i++)
        {
            float x = DetailLeft + PortraitSize / 2f + i * PortraitSpacing;
            Portrait(notes.people[i], x);
        }
    }

    /// <summary>A small grey portrait with the person's name under it; someone without a portrait shows their initial.</summary>
    void Portrait(string person, float x)
    {
        var well = UIBuild.Panel("Portrait", content, UIBuild.Soot, raycast: false);
        UIBuild.Place(well, new Vector2(x, PortraitY), Vector2.one * PortraitSize);
        var sprite = CaseNotes.Portrait(person);
        if (sprite != null)
        {
            var photo = UIBuild.Panel("Photo", well, Color.white, raycast: false);
            UIBuild.Stretch(photo);
            var image = photo.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            UIBuild.Desaturate(image);
        }
        else
        {
            UIBuild.Stretch(UIBuild.Text("Initial", well, person.Substring(0, 1), UIBuild.Fonts.Display, 36f, UIBuild.AgedPaper).rectTransform);
        }
        var name = UIBuild.Text("Name", content, person, UIBuild.Fonts.Label, 14f, UIBuild.Ink, 2f, FontStyles.UpperCase);
        UIBuild.Place(name.rectTransform, new Vector2(x, PortraitNameY), new Vector2(PortraitSpacing, 24));
    }

    /// <summary>A manila luggage tag's outline as a white mask: a card with its top corners cut off, soft-edged.
    /// 9-slice, so the corners keep their size at any tag size.</summary>
    static Sprite TagShape
    {
        get
        {
            if (tagShape != null) return tagShape;
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    // Distance in from each top corner along its diagonal; the edge of the cut is at TagCut.
                    float fromLeft = (x + 0.5f) + (Size - 0.5f - y);
                    float fromRight = (Size - 0.5f - x) + (Size - 0.5f - y);
                    float alpha = Mathf.Clamp01((Mathf.Min(fromLeft, fromRight) - TagCut) / Mathf.Sqrt(2f) + 0.5f);
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            float border = TagCut + 2f;
            tagShape = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            return tagShape;
        }
    }
}
