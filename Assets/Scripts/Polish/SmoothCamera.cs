using UnityEngine;
using UnityEngine.SceneManagement;

// Makes the camera trail the player with a little lag instead of being glued to them.
// In every scene the Main Camera is a child of the Player; this unparents it on load and
// follows the player smoothly from then on. Big jumps (going through a door) snap instantly.
public class SmoothCamera : MonoBehaviour
{
    const float SmoothSeconds = 0.18f;
    const float SnapDistance = 6f;   // world units; farther than this means the player teleported

    Transform target;
    Vector3 offset;
    Vector3 velocity;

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
        cam.transform.SetParent(null, true);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = target.position + offset;
        if (((Vector2)(goal - transform.position)).magnitude > SnapDistance)
        {
            transform.position = goal;
            velocity = Vector3.zero;
            return;
        }
        transform.position = Vector3.SmoothDamp(transform.position, goal, ref velocity, SmoothSeconds);
    }
}
