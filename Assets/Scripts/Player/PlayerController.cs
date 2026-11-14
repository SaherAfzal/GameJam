using UnityEngine;
using UnityEngine.InputSystem; // new Input System (the project only allows this one)

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float jumpHeight = 2.5f;
    public float gravity = -20f;

    [Header("Interaction")]
    public float interactRange = 2f;
    public LayerMask interactLayer;

    private CharacterController _cc;
    private Vector3 _velocity;
    private bool _grounded;
    private Camera _cam;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _cam = Camera.main;
    }

    void Update()
    {
        HandleMove();
        HandleInteract();
    }

    void HandleMove()
    {
        _grounded = _cc.isGrounded;
        if (_grounded && _velocity.y < 0)
            _velocity.y = -2f;

        var kb = Keyboard.current;
        if (kb == null) return;
        float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

        // Move relative to camera facing (ignore vertical tilt)
        Vector3 camForward = _cam.transform.forward;
        camForward.y = 0;
        camForward.Normalize();
        Vector3 camRight = _cam.transform.right;
        camRight.y = 0;
        camRight.Normalize();

        Vector3 move = camForward * v + camRight * h;
        _cc.Move(move * moveSpeed * Time.deltaTime);

        if (move != Vector3.zero)
            transform.forward = Vector3.Slerp(transform.forward, move, 10f * Time.deltaTime);

        if (kb.spaceKey.wasPressedThisFrame && _grounded)
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _velocity.y += gravity * Time.deltaTime;
        _cc.Move(_velocity * Time.deltaTime);
    }

    void HandleInteract()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, interactRange, interactLayer);
        float bestDist = Mathf.Infinity;
        IInteractable best = null;

        foreach (var col in hits)
        {
            var interactable = col.GetComponent<IInteractable>();
            if (interactable == null) continue;
            float d = Vector3.Distance(transform.position, col.transform.position);
            if (d < bestDist) { bestDist = d; best = interactable; }
        }

        best?.Interact();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}

public interface IInteractable
{
    void Interact();
}
