using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-150)]
[RequireComponent(typeof(Ladder)), DisallowMultipleComponent]
public sealed class LadderNavigation : MonoBehaviour, INPCTraversalLink
{
    [SerializeField] private Vector2 _baseSize = new(5f, 5f);
    [SerializeField] private Vector2 _deckSize = new(3.6f, 2.85f);
#if UNITY_EDITOR
    [SerializeField] private bool _debugFastClimb;
    public bool DebugFastClimb
    {
        get => _debugFastClimb;
        set => _debugFastClimb = value;
    }

    [ContextMenu("Test/Bring SonNPC to ladder base")]
    private void BringFollower()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
        {
            return;
        }
        var son = FindFirstObjectByType<SonNPC>();
        if (!son || !son.IsAlive || son.IsTraversing || !son.TryGetComponent<NavMeshAgent>(out var agent) ||
            !agent.isActiveAndEnabled || agent.isOnOffMeshLink)
        {
            Debug.LogWarning("An active SonNPC with an available NavMeshAgent is required.", this);
            return;
        }
        if (agent.Warp(Lower - Rail.Forward * 2f + Vector3.up * agent.baseOffset))
        {
            son.setState(new NPCFollowState(son));
        }
        else
        {
            Debug.LogWarning("SonNPC could not reach the ladder base.", this);
        }
    }
#else
    internal bool DebugFastClimb => false;
#endif
    private readonly List<NavMeshDataInstance> _instances = new();
    private readonly List<NavMeshData> _surfaces = new();
    private NavMeshLinkInstance _link;
    public Ladder Rail { get; private set; }
    public Vector3 Lower { get; private set; }
    public Vector3 Upper { get; private set; }

    public NPCMovementState CreateTraversal(NPCWalkingState walking, Transform target)
    {
        LadderClimber leader = null;
        if (target && target.TryGetComponent<FPSMovement>(out var movement) && movement.Climber?.Rail == Rail)
        {
            leader = movement.Climber;
        }
        return new NPCClimbLadderState(walking, this, leader);
    }

    private void OnEnable()
    {
        Rail = GetComponent<Ladder>();
        Vector3 foot = Rail.Bottom - Rail.Forward * 0.38f;
        if (!Landing(foot, Rail.Bottom, _baseSize, -1f, out var lower) ||
            !Landing(Rail.Deck, Rail.Deck, _deckSize, 1f, out var upper))
        {
            Debug.LogWarning("Cannot connect both ladder landings.", this);
            enabled = false;
            return;
        }
        Lower = lower;
        Upper = upper;
        _link = NavMesh.AddLink(new NavMeshLinkData
        {
            startPosition = Lower,
            endPosition = Upper,
            bidirectional = true,
            costModifier = -1f
        });
        NavMesh.SetLinkOwner(_link, this);
    }

    private bool Landing(Vector3 point, Vector3 anchor, Vector2 size, float sign, out Vector3 result)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (NavMesh.SamplePosition(point, out var hit, 0.25f, filter))
        {
            result = hit.position;
            return true;
        }
        // AI: Build only the clear floor beside the ladder when the scene bake misses it.
        var settings = NavMesh.GetSettingsByID(0);
        settings.minRegionArea = 0f;
        Quaternion rotation = Quaternion.LookRotation(Rail.Forward);
        Vector3 center = anchor + Rail.Forward * (sign * (size.y * 0.5f - 0.68f));
        var sources = new List<NavMeshBuildSource>
        {
            new()
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(size.x, 0.2f, size.y),
                transform = Matrix4x4.TRS(center - Vector3.up * 0.1f, rotation, Vector3.one)
            }
        };
        var bounds = new Bounds(Vector3.zero, new Vector3(size.x + 2f, 6f, size.y + 2f));
        var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, center, rotation);
        if (data)
        {
            _surfaces.Add(data);
            _instances.Add(NavMesh.AddNavMeshData(data));
        }
        bool found = NavMesh.SamplePosition(point, out hit, 0.25f, filter);
        result = hit.position;
        return found;
    }

    private void OnDisable()
    {
        if (NavMesh.IsLinkValid(_link))
        {
            NavMesh.RemoveLink(_link);
        }
        foreach (var instance in _instances)
        {
            instance.Remove();
        }
        foreach (var data in _surfaces)
        {
            Destroy(data);
        }
        _instances.Clear();
        _surfaces.Clear();
    }
}
