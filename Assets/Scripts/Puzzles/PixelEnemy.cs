using System.Collections;
using UnityEngine;

// Puzzle 3: A pixel enemy leaks into the real world.
// In the real world it chases the player and hurts them.
// Switching to pixel world makes it retreat to its patrol path.
// Player must lure it onto a pressure switch in pixel world to unlock the fragment.
public class PixelEnemy : MonoBehaviour
{
    [Header("Movement")]
    public float chaseSpeed = 3.5f;
    public float patrolSpeed = 2f;
    public Transform[] patrolPoints;
    public float detectionRange = 6f;

    [Header("Switch Trigger")]
    public PressureSwitch targetSwitch;

    private Transform _player;
    private int _patrolIndex;
    private bool _chasing;
    private bool _defeated;

    void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        WorldSwitchManager.Instance.OnWorldChanged += HandleWorldChanged;
        HandleWorldChanged(WorldSwitchManager.Instance.CurrentWorld);
    }

    void OnDestroy()
    {
        if (WorldSwitchManager.Instance)
            WorldSwitchManager.Instance.OnWorldChanged -= HandleWorldChanged;
    }

    void HandleWorldChanged(World world)
    {
        // In pixel world: return to patrol, can be lured onto switch
        // In real world: chase player
        _chasing = (world == World.Real);
    }

    void Update()
    {
        if (_defeated || _player == null) return;

        if (_chasing)
            ChasePlayer();
        else
            Patrol();
    }

    void ChasePlayer()
    {
        float dist = Vector3.Distance(transform.position, _player.position);
        if (dist > detectionRange * 1.5f) return; // lose the player if too far

        Vector3 dir = (_player.position - transform.position).normalized;
        dir.y = 0;
        transform.position += dir * chaseSpeed * Time.deltaTime;
        if (dir != Vector3.zero) transform.forward = dir;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Transform target = patrolPoints[_patrolIndex];
        Vector3 dir = (target.position - transform.position);
        dir.y = 0;

        if (dir.magnitude < 0.3f)
        {
            _patrolIndex = (_patrolIndex + 1) % patrolPoints.Length;
            return;
        }

        transform.position += dir.normalized * patrolSpeed * Time.deltaTime;
        transform.forward = dir.normalized;
    }

    void OnTriggerEnter(Collider other)
    {
        if (_defeated) return;

        // Stepped on the pressure switch in pixel world
        if (other.GetComponent<PressureSwitch>() != null && WorldSwitchManager.Instance.CurrentWorld == World.Pixel)
        {
            _defeated = true;
            other.GetComponent<PressureSwitch>()?.Activate();
            StartCoroutine(DefeatAnim());
        }

        // Damages player in real world (simple knockback)
        if (other.CompareTag("Player") && WorldSwitchManager.Instance.CurrentWorld == World.Real)
        {
            WorldSwitchManager.Instance.TrySwitch(); // force a switch to save player
        }
    }

    IEnumerator DefeatAnim()
    {
        float t = 0;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t / 0.5f);
            yield return null;
        }
        Destroy(gameObject);
    }
}

public class PressureSwitch : MonoBehaviour
{
    public EnergyFragment fragmentToReveal;
    public GameObject visualIndicator;
    private bool _activated;

    public void Activate()
    {
        if (_activated) return;
        _activated = true;
        if (visualIndicator) visualIndicator.SetActive(true);
        if (fragmentToReveal) fragmentToReveal.gameObject.SetActive(true);
        Debug.Log("[Switch] Activated");
    }
}
