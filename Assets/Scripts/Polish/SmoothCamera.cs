using UnityEngine;
using UnityEngine.SceneManagement;

// Makes the camera trail the player with a little lag instead of being glued to them.
// In every scene the Main Camera is a child of the Player; this unparents it on load and
// follows the player smoothly from then on. Big jumps (going through a door) snap instantly.
// For a big moment (Cinematic.Focus) it slowly pushes in towards someone, and eases back out on Release.
public class SmoothCamera : MonoBehaviour
{
    const float SmoothSeconds = 0.18f;
    const float SnapDistance = 6f;   // world units; farther than this means the player teleported

    const float FocusSeconds = 2.5f;     // the slow push-in
    const float ReleaseSeconds = 1.2f;   // back to following the player
    const float FocusZoom = 0.82f;       // orthographic size while focused, as a share of the normal size
    const float FocusWeight = 0.7f;      // where the shot centres, from the player (0) to the focus (1)

    Transform target;
    Vector3 offset;
    Vector3 velocity;
    Camera cam;
    float normalSize;
    Transform focus;
    Vector3 focusPoint;
    float focusAmount;               // 0 = following the player, 1 = fully pushed in on the focus

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

    static void Attach()
    {
        var player = FindFirstObjectByType<PlayerHandler>();
        var cam = Camera.main;
        if (player == null || cam == null || cam.GetComponent<SmoothCamera>() != null) return;
        if (cam.transform.parent != player.transform) return; // someone set the camera up differently; leave it alone

        // Interpolated movement keeps the sprite from jittering against a smoothly moving camera.
        var body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.interpolation = RigidbodyInterpolation2D.Interpolate;

        var follow = cam.gameObject.AddComponent<SmoothCamera>();
        follow.target = player.transform;
        follow.offset = cam.transform.localPosition;
        follow.cam = cam;
        follow.normalSize = cam.orthographicSize;
        cam.transform.SetParent(null, true);
    }

    /// <summary>Starts the slow push-in towards a subject; it holds there until Release.</summary>
    public void Focus(Transform subject)
    {
        focus = subject;
    }

    /// <summary>Eases back out to the normal size and to following the player.</summary>
    public void Release()
    {
        focus = null;
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = target.position + offset;
        if (focus != null || focusAmount > 0f) goal = Framed(goal);

        if (((Vector2)(goal - transform.position)).magnitude > SnapDistance)
        {
            transform.position = goal;
            velocity = Vector3.zero;
            return;
        }
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, SmoothSeconds);
    }

    /// <summary>Moves the push-in on a frame, sets the zoom, and returns where the camera should head for.</summary>
    Vector3 Framed(Vector3 followGoal)
    {
        bool focusing = focus != null;
        focusAmount = Mathf.MoveTowards(focusAmount, focusing ? 1f : 0f, Time.deltaTime / (focusing ? FocusSeconds : ReleaseSeconds));
        if (focusing) focusPoint = Vector3.Lerp(target.position, focus.position, FocusWeight) + offset;

        float eased = Mathf.SmoothStep(0f, 1f, focusAmount);
        cam.orthographicSize = normalSize * Mathf.Lerp(1f, FocusZoom, eased);
        return Vector3.Lerp(followGoal, focusPoint, eased);
    }
}
