using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The case file's MAP page, only in The Logbooks: the detective's pen sketch of the street, with Joe's garage at the
// far west, the Supervisor near where the chapter starts, the restaurant in the middle and Murphy's and Sal's
// garages to the east. Each garage is crossed off once its logbook is on the board.
public partial class CaseBoard
{
    // Places along the street by their x in Level_1_5, drawn MapScale px per unit either side of MapMiddle.
    const float MapMiddle = 8.4f;
    const float MapScale = 26f;
    const float JoesX = -13.55f;          // Joe's door
    const float SupervisorX = -2.2f;
    const float RestaurantX = 13.3f;      // the middle of the tables
    const float MurphysX = 20.51f;
    const float SalsX = 30.34f;

    const float SketchTitleY = 300f;
    const float StreetLeft = -700f;
    const float StreetRight = 700f;
    const float NorthCurbY = 20f;
    const float SouthCurbY = -100f;
    static readonly float[] CurbWobble = { 0f, 3f, -2f, 1f };   // the curb's y at even steps along it, for a hand-drawn line
    const float DashLength = 34f;
    const float DashStep = 60f;
    const float PenWidth = 3f;
    const float CrossWidth = 4f;
    const float CrossOverhang = 10f;      // past each corner of the door

    static readonly Vector2 GarageSize = new Vector2(200, 150);
    const float GarageBottom = 40f;
    static readonly Vector2 DoorSize = new Vector2(44, 56);
    static readonly Vector2 RestaurantSize = new Vector2(300, 130);
    const float RestaurantTop = -120f;
    const float SupervisorDotY = 60f;
    const float SupervisorDot = 16f;
    const float SupervisorLabelY = 92f;
    const float MapNoteY = -330f;

    void LayOutMap()
    {
        var label = Label("Label", content, "SKETCH, NOT TO SCALE", 16f, UIBuild.FadedInk);
        PlaceLeft(label.rectTransform, -ContentRight, TopRowY, new Vector2(ContentRight, 36));
        var title = Handwriting("Title", content, "Main Street", 44f);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(title.rectTransform, -ContentRight, SketchTitleY, new Vector2(ContentRight, 60));

        Curb(NorthCurbY);
        Curb(SouthCurbY);
        float middle = (NorthCurbY + SouthCurbY) / 2f;
        for (float x = StreetLeft + DashStep / 2f; x + DashLength < StreetRight; x += DashStep)
        {
            Stroke(content, new Vector2(x, middle), new Vector2(x + DashLength, middle), PenWidth - 1f, UIBuild.PenInk);
        }

        Garage("Joe's Mechanic Shop", JoesX, "Level1_5_JoesLogbook");
        Garage("Murphy's Motor Repair", MurphysX, "Level1_5_MurphysLogbook");
        Garage("Sal's Garage", SalsX, "Level1_5_SalsLogbook");

        float restaurant = MapX(RestaurantX);
        var building = Outline("Restaurant", content, new Vector2(restaurant, RestaurantTop - RestaurantSize.y / 2f), RestaurantSize);
        UIBuild.Stretch(Handwriting("Name", building, "Restaurant", 26f).rectTransform);

        float supervisor = MapX(SupervisorX);
        var dot = UIBuild.Panel("Supervisor", content, UIBuild.PenInk, raycast: false);
        dot.GetComponent<Image>().sprite = UITextures.Dot;
        UIBuild.Place(dot, new Vector2(supervisor, SupervisorDotY), Vector2.one * SupervisorDot);
        var who = Handwriting("Name", content, "Supervisor", 22f);
        UIBuild.Place(who.rectTransform, new Vector2(supervisor, SupervisorLabelY), new Vector2(GarageSize.x, 30));

        var note = Handwriting("Note", content, "Three garages, three logbooks. One of them worked on that car.", 26f);
        note.alignment = TextAlignmentOptions.MidlineLeft;
        PlaceLeft(note.rectTransform, -ContentRight, MapNoteY, new Vector2(2f * ContentRight, 40));
    }

    static float MapX(float sceneX) => (sceneX - MapMiddle) * MapScale;

    /// <summary>One curb of the street, a pen line that wanders a little.</summary>
    void Curb(float y)
    {
        float step = (StreetRight - StreetLeft) / (CurbWobble.Length - 1);
        for (int i = 0; i < CurbWobble.Length - 1; i++)
        {
            var from = new Vector2(StreetLeft + i * step, y + CurbWobble[i]);
            var to = new Vector2(StreetLeft + (i + 1) * step, y + CurbWobble[i + 1]);
            Stroke(content, from, to, PenWidth, UIBuild.PenInk);
        }
    }

    /// <summary>A garage on the north side of the street, with its door and name. Once its logbook is pinned the name is
    /// struck through and the door crossed, so the name stays readable.</summary>
    void Garage(string name, float sceneX, string logbook)
    {
        var centre = new Vector2(MapX(sceneX), GarageBottom + GarageSize.y / 2f);
        var garage = Outline("Garage", content, centre, GarageSize);
        var door = Outline("Door", garage, Vector2.zero, DoorSize);
        door.anchorMin = door.anchorMax = door.pivot = new Vector2(0.5f, 0f);
        bool checkedOff = IsPinned(logbook);
        var label = Handwriting("Name", garage, checkedOff ? "<s>" + name + "</s>" : name, 22f);
        UIBuild.Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(0f, DoorSize.y);

        if (!checkedOff) return;
        var doorCentre = new Vector2(centre.x, GarageBottom + DoorSize.y / 2f);
        var corner = DoorSize / 2f + Vector2.one * CrossOverhang;
        Stroke(content, doorCentre - corner, doorCentre + corner, CrossWidth, UIBuild.PenInk);
        Stroke(content, doorCentre + new Vector2(-corner.x, corner.y), doorCentre + new Vector2(corner.x, -corner.y), CrossWidth, UIBuild.PenInk);
    }

    /// <summary>An empty box drawn in pen.</summary>
    static RectTransform Outline(string name, Transform parent, Vector2 centre, Vector2 size)
    {
        var box = UIBuild.Panel(name, parent, Color.clear, raycast: false);
        UIBuild.Place(box, centre, size);
        UIBuild.Border(box, UIBuild.PenInk, PenWidth);
        return box;
    }
}
