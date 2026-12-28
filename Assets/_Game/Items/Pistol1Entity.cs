// AI: Resolve player and NPC pistol shots, impact direction, cover, recoil and firing effects.
#nullable enable
using SaintAveline.Shared;
using SaintAveline.Wildlife;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Assertions;

public class Pistol1Entity : GunEntity
{
    // TODO: improve the way that NPCs "hear" gunshots
    //public static event Action<Vector3> OnGunFired = null!;

    private Quaternion _defaultRotation;
    private Coroutine? _attackCoroutine;
    private PistolItemData? _pistolItemData;

    [SerializeField]
    private AudioSource? _audioSource;

    [SerializeField] private Transform _magazine = null!;
    private Vector3 _magazineRest;
    private int _shotMask;
    private LineRenderer _lineRenderer = null!;
    
    private Transform? _firePoint;

    private bool _canFire = true;
    private bool _inHand;
    private Vector3 _equippedScale;
    private SoundStimulus _gunshotStimulus = new();

    private readonly WaitForSeconds _fireRayDelay = new(.05f);

    public bool Reloading { get; private set; }
    public float ReloadProgress { get; private set; }
    public Vector3 LocalMuzzle => _pistolItemData!.FirePoint;
    public Vector3 MagazineGrip => _magazine.localPosition + new Vector3(-0.05f, 0f, -0.105f);
    private Vector3 Muzzle => _firePoint!.position;
    public bool IsFiring => !_canFire;
    public bool IsRaised { get; private set; }
    public float Recoil { get; private set; }

    public void BeginReload()
    {
        if (!_canFire || Reloading || !_magazine)
        {
            return;
        }
        IsRaised = false;
        Reloading = true;
        ReloadProgress = 0f;
    }

    public void UpdateReload(float dt)
    {
        if (!Reloading)
        {
            return;
        }

        ReloadProgress = Mathf.Min(1f, ReloadProgress + dt / 1.35f);
        float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.21f, 0.46f, ReloadProgress));
        float insert = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.8f, ReloadProgress));
        _magazine.localPosition = _magazineRest + Vector3.down * (0.215f * (pull - insert));
        if (ReloadProgress >= 1f)
        {
            CancelReload();
        }
    }

    public void CancelReload()
    {
        if (Reloading)
        {
            _magazine.localPosition = _magazineRest;
            ReloadProgress = 0f;
            Reloading = false;
        }
    }

    public override void PrimaryAction()
    {
        if (_inHand && !Reloading)
        {
            IsRaised = !IsRaised;
        }
    }

    public void SetInHand(bool inHand)
    {
        CancelReload();
        // AI: The pickup can be enlarged in the scene. Fit the authored grip to the hand only.
        transform.localScale = inHand ? Vector3.one : _equippedScale;
        _inHand = inHand;
        IsRaised = false;
        ApplyRecoil(Recoil);
    }

    private void ApplyRecoil(float amount)
    {
        Recoil = Mathf.Clamp01(amount);
        // AI: Third-person recoil is applied at the wrists so the grip stays fixed.
        transform.localRotation = _inHand ? _defaultRotation
            : _defaultRotation * Quaternion.Euler(-20f * Recoil, 0f, 0f);
    }

    public override void OnUnEquipped(bool resetOwner)
    {
        WeaponTrace.Unequip(_firePoint!);
        CancelReload();
        if (_attackCoroutine != null)
        {
            StopCoroutine(_attackCoroutine);
            _attackCoroutine = null;
            OnEndAttack();
            _lineRenderer.enabled = false;
        }
        _canFire = true;
        if (_inHand)
        {
            transform.localScale = _equippedScale;
        }
        _inHand = false;
        IsRaised = false;
        Recoil = 0f;
        base.OnUnEquipped(resetOwner);
    }

    // this is called AFTER the item is equipped
    public override void OnEquipped()
    {
        _defaultRotation = transform.localRotation;
        _equippedScale = transform.localScale;
        if (OwnerEntity is PlayerEntity)
        {
            WeaponTrace.Equip(_firePoint!, _pistolItemData!.FireRange);
        }
        if (_hitCollider)
        {
            _hitCollider.enabled = false;
        }
    }

    protected override void Awake()
    {
        base.Awake();
        _shotMask = LayerMask.GetMask("Default", "EnemyNPC", "FriendlyNPC", "NavFloor");

        if (this.ItemData == null)
        {
            throw new System.Exception("PistolInteraction: ItemData is null.");
        }

        _pistolItemData = this.ItemData as PistolItemData;
        if (_pistolItemData == null)
        {
            throw new System.Exception($"PistolInteraction: Item '{this.ItemData!.ItemName}' is not a PistolItemData.");
        }

        if (_magazine)
        {
            _magazineRest = _magazine.localPosition;
        }

        _firePoint = new GameObject("FirePoint").transform;
        _firePoint.SetParent(this.transform);
        _firePoint.localPosition = _pistolItemData.FirePoint;
        _firePoint.localRotation = Quaternion.Euler(0f, 0f, 0f);
        _firePoint.localScale = new Vector3(1f, 0.5555556f, 1f);

        _lineRenderer = this.gameObject.GetComponent<LineRenderer>();
        _lineRenderer.enabled = false;
        _lineRenderer.positionCount = 2;
        _lineRenderer.startWidth = 0.05f;
        _lineRenderer.endWidth = 0.05f;
        _lineRenderer.startColor = Color.black;
        _lineRenderer.endColor = Color.black;

        _gunshotStimulus.Kind = StimulusKind.Gunshot;
        _gunshotStimulus.HearingRange = _pistolItemData!.AudioRange;
    }

    public override void Attack()
    {
        if (!_canFire || Reloading)
        {
            return;
        }
        _canFire = false;

        if (_attackCoroutine != null)
        {
            StopCoroutine(_attackCoroutine);
        }

        _attackCoroutine = StartCoroutine(AnimateAttack());
    }

    protected override void OnStartAttack()
    {
        // AI: Hitscan weapons leave their pickup collider disabled while firing.
        Shoot();
        _audioSource?.Play();
    }

    private IEnumerator AnimateAttack()
    {
        OnStartAttack();

        float recoilDuration = _pistolItemData!.RecoilDuration;
        float holdDuration = _pistolItemData!.HoldDuration;
        float returnDuration = _pistolItemData!.ReturnDuration;

        float elapsed = 0f;

        // → Recoil: tilt back
        while (elapsed < recoilDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / recoilDuration;
            ApplyRecoil(t);
            yield return null;
        }

        // ── Hold the recoil 
        yield return new WaitForSeconds(holdDuration);

        // ← Return: rotate back to default
        elapsed = 0f;
        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / returnDuration;
            ApplyRecoil(1f - t);
            yield return null;
        }

        // snap exactly back, end attack
        ApplyRecoil(0f);
        OnEndAttack();
        _canFire = true;
        _attackCoroutine = null;
    }

    public bool MuzzleBlocked(Vector3 origin)
    {
        return Physics.Linecast(origin, Muzzle, _shotMask, QueryTriggerInteraction.Ignore);
    }

    public Vector3 CrosshairTarget(Camera camera)
    {
        Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float distance = _pistolItemData!.FireRange + Vector3.Distance(ray.origin, Muzzle);
        return WeaponTrace.Raycast(ray, out var hit, distance, _shotMask)
            ? hit.point : ray.GetPoint(distance);
    }

    private void Shoot()
    {
        var owner = OwnerEntity as CharacterEntity;
        Assert.IsNotNull(owner);
        float range = _pistolItemData!.FireRange;
        RaycastHit hit;
        bool struck;
        Vector3 traceStart = Muzzle;
        Vector3 end;
        if (owner is PlayerEntity player)
        {
            // AI: Flush animated body transforms once per shot, including frames without a physics tick.
            Physics.SyncTransforms();
            Camera camera = Camera.main;
            Vector3 target = CrosshairTarget(camera);
            Vector3 eye = player.GetComponent<PlayerAnimation>().ViewPivot.position;
            Vector3 direction = (target - Muzzle).normalized;
            // AI: A long barrel may already protrude through cover. Test the path to it first.
            traceStart = eye;
            struck = WeaponTrace.Linecast(eye, Muzzle, out hit, _shotMask);
            if (!struck && Vector3.Dot(direction, camera.transform.forward) <= 0f)
            {
                // AI: At point-blank range the crosshair can hit cover closer than the muzzle.
                // AI: Stop at that cover instead of firing backwards or through it.
                if (Vector3.Dot(target - eye, camera.transform.forward) > 0f)
                {
                    struck = WeaponTrace.Linecast(eye, target + (target - eye).normalized * 0.01f,
                        out hit, _shotMask);
                }
                end = Muzzle;
            }
            else
            {
                if (!struck)
                {
                    traceStart = Muzzle;
                    struck = WeaponTrace.Raycast(new Ray(Muzzle, direction), out hit, range, _shotMask);
                }
                end = Muzzle + direction * range;
            }
        }
        else
        {
            var npc = (BaseNPC)owner!;
            Vector3 direction = npc.DirectionToTarget(true);
            int mask = (1 << npc.Target.gameObject.layer) | (1 << LayerMask.NameToLayer("Default"));
            struck = Physics.Raycast(Muzzle, direction, out hit, range, mask);
            end = Muzzle + direction * range;
        }

        if (struck)
        {
            end = hit.point;
            var entity = hit.collider.GetComponentInParent<IDamageable>();
            if (entity != null && !ReferenceEquals(entity, owner))
            {
                Vector3 direction = (hit.point - traceStart).normalized;
                entity.TakeDamage(_pistolItemData.DamageScore, new ShotDirection(direction.x, direction.y, direction.z));
            }
        }
        StartCoroutine(FireRayEffect(end));
    }

    IEnumerator FireRayEffect(Vector3 hitPoint)
    {
        _lineRenderer.SetPosition(0, _firePoint!.position);
        _lineRenderer.SetPosition(1, hitPoint);
        _lineRenderer.enabled = true;

        // Play gunshot sound
        _gunshotStimulus.Position = this.transform.position;
        StimulusBus.Emit2(_gunshotStimulus);

        yield return _fireRayDelay;

        _lineRenderer.enabled = false;
    }
}
