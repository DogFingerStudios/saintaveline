// AI: Manage NPC movement, hearing, composure and aim. Resume saved behavior after movement initializes.
#nullable enable
using SaintAveline.Combat;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;

public class BaseNPC : CharacterEntity, IHearingSensor
{
    [SerializeField, Tooltip("Unique 32-digit hexadecimal save ID for this scene instance.")]
    private string _persistentId = string.Empty;
    public string PersistentId => _persistentId;

    private static WaitForSeconds _waitForSeconds0_4 = new WaitForSeconds(0.4f);

    // TODO: Come back in here and clean up these ugly variable names
    [SerializeField]
    [Tooltip("The AudioSource component for playing NPC sounds")]
    private AudioSource _audioSource = null!;
    public AudioSource AudioSource { get => _audioSource; }

    [SerializeField]
    private EntityProfile _entityProfile = new();
    public EntityProfile Profile
    {
        get => _entityProfile;
        set => _entityProfile = value;
    }

    private Animator _animator = null!;
    public Animator Animator
    {
        get => _animator;
        set => _animator = value;
    }

    public bool IsAggro
    {
        get
        {
            return this.Profile.MentalState.Composure <= 0f;
        }
    }

    [SerializeField]
    [Tooltip("The rate at which the NPC rotates towards the target")]
    public float rotationSpeed = 90f;

    [SerializeField]
    [Tooltip("The speed at which the NPC moves")]
    public float moveSpeed = 3.5f;

    [SerializeField]
    [Tooltip("The distance at which the NPC will detect the target")]
    public float DetectionDistance = 5f;

    [SerializeField]
    [Tooltip("The distance at which the NPC will stop moving towards the target")]
    public float stopDistance = 1f;

    // The target the NPC is interested in (e.g., the NPC this object is attacking)
    public Transform Target = null!;

    [HideInInspector]
    public Group Group = null!;
    
    [SerializeField]
    public List<BaseNPC> GroupMembers = new();

    #region Interactable Interface Implementation

    public virtual string HelpText => $"{this.name}";
    public virtual void OnFocus() { }
    public virtual void OnDefocus() { }
    public List<InteractionData> Interactions { get; } = new();

    protected virtual string InteractionName => string.IsNullOrWhiteSpace(Name) ? name : Name;
    public string HoverText => IsAlive ? $"[Q] Interact with {InteractionName}" : $"{InteractionName} is dead";

    public virtual void Interact(GameEntity? interactor = null)
    {
        if (!IsAlive || Interactions.Count == 0)
        {
            return;
        }

        var menu = InteractionManager.Instance;
        var actions = Interactions;
#if UNITY_EDITOR
        actions = menu.MentalOverlay.MenuFor(this);
#endif
        menu.OpenMenu(this, InteractionName, actions, DoInteraction);
    }

#if UNITY_EDITOR
    [ItemAction(NPCMentalOverlay.ActionKey)]
    private void ToggleMentalState()
    {
        InteractionManager.Instance.MentalOverlay.Toggle(this);
    }
#endif

#endregion

#region State Management
    public void setState(NPCState state)
    {
        stateMachine.SetState(state);
    }

    public void PushState(NPCState state)
    {
        stateMachine.StateStack.Push(state);
    }

    public NPCState? PopState()
    {
        if (stateMachine.StateStack.Count > 0)
        {
            return stateMachine.StateStack.Pop();
        }

        return null;
    }
#endregion

    public override float TakeDamage(float damage)
    {
        base.TakeDamage(damage);
        if (Health <= 0) onDeath();
        return Health;
    }

    private readonly NPCStateMachine _movement = new();
    private NPCWalkingState? _walking;
    public NPCMovementState? Movement => _movement.CurrentState as NPCMovementState;
    public bool IsTraversing => Movement?.IsTraversing == true;

    internal void ChangeMovementState(NPCMovementState state)
    {
        _movement.SetState(state);
    }

    private void StopMovement()
    {
        _movement.Clear();
        _walking?.RestoreNavigation();
    }

    private void onDeath()
    {
        StopMovement();
        this.setState(new NPCDeathState(this));
    }

    protected NPCStateMachine stateMachine = new NPCStateMachine();
    public NPCStateMachine StateMachine => stateMachine;

    private void validateGroup()
    {
        var members = this.Group.Members;
        if (members.Count == 0) return;

        if (members.Contains(this)) return;

        if (members.Any(p => !p.Group.Members.Contains(this)))
        {
            throw new Exception("Group validation failed: NPC is not included in member's group  list.");
        }
    }

    protected override void Awake()
    {
        base.Awake();
        validateGroup();
        GroupManager.Instance.RegisterGroup(this, GroupMembers);
    }

    protected virtual void Start()
    {
        _animator = GetComponent<Animator>();
        _audioSource = GetComponent<AudioSource>();
        if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent))
        {
            _walking = new NPCWalkingState(this, agent);
            _movement.SetState(_walking);
        }
        stateMachine.Resume();
    }

    public void Panic()
    {
        StopCoroutine(BlinkTwiceCoroutine());
        StartCoroutine(BlinkTwiceCoroutine());
    }

    private IEnumerator BlinkTwiceCoroutine()
    {
        if (_animator == null)
        {
            yield break;
        }

        _animator.SetTrigger("RefuseBlink");
        yield return _waitForSeconds0_4; // Match animation clip duration
        _animator.SetTrigger("RefuseBlink");
        yield return _waitForSeconds0_4;
        
        // Optional: force back to Idle (if needed)
        _animator.Play("Idle");
    }

    protected override void Update()
    {
        // AI: Unity still calls Update while the loading screen or pause menu holds time.
        if (Time.timeScale == 0f)
        {
            return;
        }
        _entityProfile.MentalState.Tick();
        _movement.Update();
        stateMachine.Update();
    }

    private void LateUpdate()
    {
        Movement?.ApplyPose();
    }

    private void OnEnable()
    {
        if (_walking != null && IsAlive)
        {
            _movement.SetState(_walking);
        }
        if (didStart)
        {
            stateMachine.Resume();
        }
        StimulusBus.Register(this);
        StimulusBus.OnSoundEmitted += HandleSound;
    }

    private void OnDisable()
    {
        StopMovement();
        StimulusBus.OnSoundEmitted -= HandleSound;
        StimulusBus.Unregister(this);
    }

    public Vector3 Position => transform.position;
    public virtual void HandleSound(SoundStimulus stim)
    {
        if (stim.Kind == StimulusKind.WildlifeAlarm)
        {
            return;
        }
        Profile.MentalState.Agitate();
    }

    public override ShotAim Aim(Vector3 muzzle, float range)
    {
        var direction = TargetDirection(muzzle, true);
        var origin = transform.position;
        origin.y = muzzle.y;
        return new ShotAim(origin, muzzle + direction * range, direction);
    }

    public override Vector3 DirectionToTarget(bool addFuzziness = false)
    {
        return TargetDirection(transform.position, addFuzziness);
    }

    private Vector3 TargetDirection(Vector3 origin, bool addFuzziness)
    {
        if (!Target)
        {
            return Vector3.zero;
        }
        Vector3 direction = (Target.position - origin).normalized;
        if (!addFuzziness)
        {
            return direction;
        }
        Assert.IsNotNull(_entityProfile, "BaseNPC.DirectionToTarget: EntityProfile is null.");
        float fuzziness = Mathf.Lerp(0.7f, 0f, (_entityProfile.MentalState.Calmness + 1f) / 2f);
        
        if (fuzziness > 0f)
        {
            direction += new Vector3(
                UnityEngine.Random.Range(-fuzziness, fuzziness),
                UnityEngine.Random.Range(-fuzziness, fuzziness),
                UnityEngine.Random.Range(-fuzziness, fuzziness)
            );

            direction.Normalize();
        }

        return direction;
    }
}
