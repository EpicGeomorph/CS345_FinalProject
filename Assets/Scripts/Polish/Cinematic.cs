using UnityEngine;

// Film framing for a big moment, such as Joe's confession: black bars slide in at the top and bottom of the screen
// (CinematicBars) and the camera slowly pushes in towards someone (SmoothCamera); Release takes both back and the
// camera eases back to following the player. Safe to call while the dialogue is on screen: the bars sit under it.
public static class Cinematic
{
    /// <summary>Bars in, and a slow push-in towards the target until Release.</summary>
    public static void Focus(Transform target)
    {
        if (target == null) throw new System.ArgumentNullException(nameof(target), "Cinematic.Focus needs someone to focus on");
        CinematicBars.Show(true);
        var follow = FollowCamera();
        if (follow != null) follow.Focus(target);
    }

    /// <summary>Bars out, and the camera eases back to its normal size and to following the player.</summary>
    public static void Release()
    {
        CinematicBars.Show(false);
        var follow = FollowCamera();
        if (follow != null) follow.Release();
    }

    static SmoothCamera FollowCamera()
    {
        var cam = Camera.main;
        return cam != null ? cam.GetComponent<SmoothCamera>() : null;
    }
}
