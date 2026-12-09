using UnityEngine;
using UnityEngine.SceneManagement;

// A gentle bob on the detective while he walks: his picture rises a little on every step and settles when he stops.
// Only the picture moves. It is drawn by a child copy of the player's SpriteRenderer, so the player's own transform
// (which the camera follows and talking distance is measured from) and his collider never move. The Animator keeps
// animating the original renderer, which is hidden and copied every frame.
public class WalkBob : MonoBehaviour
{
    const float Height = 0.05f;            // world units at the top of a step
    const float StepsPerSecond = 3f;       // one rise per loop of the walk animation (4 frames at 12 fps)
    const float MovingSpeed = 0.2f;        // world units per second; slower than this counts as standing still
    const float SettleSeconds = 0.15f;     // how quickly the bob fades in when he sets off, and out when he stops

    SpriteRenderer source;
    SpriteRenderer picture;
    Rigidbody2D body;
    float phase;
    float amount;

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
        if (player == null || player.GetComponent<WalkBob>() != null) return;
        if (player.GetComponent<SpriteRenderer>() == null || player.GetComponent<Rigidbody2D>() == null) return;
        player.gameObject.AddComponent<WalkBob>();
    }

    void Start()
    {
        source = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();

        picture = new GameObject("Picture").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(transform, false);
        picture.sharedMaterial = source.sharedMaterial;
        picture.sortingLayerID = source.sortingLayerID;
        picture.sortingOrder = source.sortingOrder;
        source.enabled = false;
        CopyLook();
    }

    void LateUpdate()
    {
        CopyLook();

        bool moving = body.linearVelocity.sqrMagnitude > MovingSpeed * MovingSpeed;
        amount = Mathf.MoveTowards(amount, moving ? 1f : 0f, Time.deltaTime / SettleSeconds);
        if (moving) phase = Mathf.Repeat(phase + Time.deltaTime * StepsPerSecond * Mathf.PI, Mathf.PI);
        picture.transform.localPosition = new Vector3(0f, Height * amount * Mathf.Sin(phase), 0f);
    }

    /// <summary>The frame, facing and tint the Animator and PlayerHandler gave the hidden renderer.</summary>
    void CopyLook()
    {
        picture.sprite = source.sprite;
        picture.flipX = source.flipX;
        picture.color = source.color;
    }
}
