// The garage the player names at the end of Level 1.5. Nothing tells them whether they were right until the
// newspaper at the end: Level 2 opens the garage they named, and the theories, the chapter title and the
// verdict all follow their choice.
public static class Accusation
{
    public const string JoesGarage = "Joe's Mechanic Shop";
    public const string SalsGarage = "Sal's Garage";

    /// <summary>True once the player has named Sal's Garage, an innocent man's. False for Joe's, which is
    /// also how a later level plays when it is started on its own in the editor.</summary>
    public static bool WrongMan { get; private set; }

    /// <summary>The name of the garage the player accused.</summary>
    public static string Garage => WrongMan ? SalsGarage : JoesGarage;

    public static void AccuseJoe() => WrongMan = false;

    public static void AccuseSal() => WrongMan = true;

    /// <summary>Forgets the accusation when a new case starts, so the chapter list and Level 2 don't follow the last game's choice.</summary>
    public static void Reset() => WrongMan = false;
}
