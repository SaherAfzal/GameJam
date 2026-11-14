using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// HIDDEN presenter shortcuts - a safety net for live demos. Players never see these.
///
///   F1 = solve the current puzzle and move 2D Kip past it
///        (bridge -> wall -> door -> Star, one step per press)
///   F2 = restart the whole game
/// </summary>
public class DemoShortcuts : MonoBehaviour
{
    [SerializeField] private PixelKipController kip2D;
    [SerializeField] private Animator drawbridge;
    [SerializeField] private BreakableWall crackedWall;
    [SerializeField] private FinalDoor finalDoor;
    [SerializeField] private Transform doorCenter;
    [SerializeField] private Transform star;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f2Key.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            Physics2D.gravity = new Vector2(0f, -9.81f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (kb.f1Key.wasPressedThisFrame) SkipStep();
    }

    void SkipStep()
    {
        if (drawbridge != null && !drawbridge.GetBool("Lowered"))
        {
            drawbridge.SetBool("Lowered", true);
            Teleport(drawbridge.transform.position + new Vector3(1.5f, 0.5f, 0f));
        }
        else if (crackedWall != null && !crackedWall.IsBroken)
        {
            Bounds wall = crackedWall.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().bounds;   // read before it disappears
            crackedWall.ForceBreak();
            Teleport(new Vector3(wall.max.x + 1.5f, wall.min.y + 0.5f, 0f));
        }
        else if (finalDoor != null && !finalDoor.IsOpen)
        {
            if (GameState.Instance != null) GameState.Instance.SetFinalZone(true);
            finalDoor.ForceOpen();
            Teleport(doorCenter.position + new Vector3(-1.8f, -1f, 0f));
        }
        else if (star != null)
        {
            Teleport(star.position);
        }
    }

    void Teleport(Vector3 pos)
    {
        if (kip2D == null) return;
        var rb = kip2D.GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.position = pos;
        kip2D.transform.position = pos;
        kip2D.SetCheckpoint(pos);
    }
}
