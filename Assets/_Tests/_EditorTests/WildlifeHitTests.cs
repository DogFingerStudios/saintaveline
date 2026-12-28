// AI: Verify shared firearm hits, independent muzzle ranges, impact direction, terrain support, shared mortality, herd and flock cleanup, goat hit regions, wildlife range, physical cover, first hits and versioned entity bindings in an isolated test world.
using SaintAveline.Shared;
using SaintAveline.Combat;
using SaintAveline.Birds;
using Unity.Mathematics;
using Unity.Transforms;
using NUnit.Framework;
using SaintAveline.Wildlife;
using Unity.Entities;
using UnityEditor;
using UnityEngine;

public sealed class WildlifeHitTests
{
    private World _world;
    private GameObject _root;
    private Entity _first;
    private Entity _second;
    private AnimalHitbox _body;
    private Vector3 _origin;
    private EntityManager Manager => _world.EntityManager;

    [SetUp]
    public void SetUp()
    {
        _world = new World("Wildlife hits");
        _root = new GameObject("Test muzzle");
        _origin = _root.transform.position = Vector3.up * 5000;
        _first = Manager.CreateEntity(typeof(AnimalDamage));
        _second = Manager.CreateEntity(typeof(AnimalDamage));
        _body = AnimalHitbox.Create(_root.transform, _origin + Vector3.forward * 3, 0.25f);
        _body.Bind(_world, _first);
    }

    [TearDown]
    public void TearDown()
    {
        HitboxRange.Unregister(_root.transform);
        Object.DestroyImmediate(_root);
        _world.Dispose();
    }

    [Test]
    public void LethalShotControlsRollInAnimalSpace()
    {
        Manager.SetComponentData(_first, new AnimalDamage { MaxHealth = 40 });
        _body.TakeDamage(20, new ShotDirection(-1, 0, 0));
        _body.TakeDamage(20, new ShotDirection(1, 0, 0));
        var shot = Manager.GetComponentData<AnimalDamage>(_first).Direction;
        var right = new DeathImpact(shot, quaternion.identity, 0);
        var left = new DeathImpact(shot, quaternion.RotateY(math.PI), 0);
        Assert.AreEqual(-1, right.Roll);
        Assert.AreEqual(1, left.Roll);
        Assert.AreEqual(1, new DeathImpact(math.forward(), quaternion.identity, 0).Pitch);
    }

    private void Surface(Vector3 position, Vector3 size, float incline = 0, int layer = 0)
    {
        var box = new GameObject("Support").AddComponent<BoxCollider>();
        box.transform.SetParent(_root.transform, false);
        box.transform.localPosition = position;
        box.transform.localRotation = Quaternion.Euler(incline, 0, 0);
        box.size = size;
        box.gameObject.layer = layer;
        Physics.SyncTransforms();
    }

    [Test]
    public void SupportFollowsSlopeAndIgnoresWater()
    {
        Surface(Vector3.down * 0.05f, new Vector3(2, 0.1f, 2), 20);
        Surface(Vector3.up * 0.18f, new Vector3(2, 0.02f, 2), 0, 4);
        Assert.IsTrue(DeathSurface.Sample(Physics.defaultPhysicsScene, _origin, Vector3.forward,
            0.36f, 0.2f, 0.45f, ~0, out var center, out var normal));
        Assert.Less(Vector3.Angle(normal, Quaternion.Euler(20, 0, 0) * Vector3.up), 1);
        Assert.AreEqual(_origin.y, center.y, 0.01f);
    }

    [Test]
    public void StepSupportsChestWithoutPullingBodyIntoMissingGround()
    {
        Surface(new Vector3(0, -0.05f, 0), new Vector3(1, 0.1f, 0.4f));
        Surface(new Vector3(0, 0.15f, 0.4f), new Vector3(1, 0.1f, 0.4f));
        Assert.IsTrue(DeathSurface.Sample(Physics.defaultPhysicsScene, _origin, Vector3.forward,
            0.36f, 0.2f, 0.45f, ~0, out var center, out var normal));
        Assert.AreEqual(_origin.y + 0.1f, center.y, 0.002f);
        Assert.Less(normal.z, 0);
        Assert.IsFalse(DeathSurface.Sample(Physics.defaultPhysicsScene, _origin + Vector3.back, Vector3.forward,
            0.36f, 0.2f, 0.45f, ~0, out _, out _));
    }

    [Test]
    public void CleanupStartsAfterSettlingAndBoundsUnsupportedFalls()
    {
        var remains = new AnimalRemains { TimeLeft = 8 };
        Assert.IsFalse(remains.Expired(false, 10));
        Assert.IsFalse(remains.Expired(true, 7));
        Assert.IsTrue(remains.Expired(true, 1));
        remains = new AnimalRemains { TimeLeft = 8 };
        Assert.IsTrue(remains.Expired(false, 20));
    }

    [Test]
    public void LethalGoatHitReleasesItsPlaceAndPreservesHerdTotalsAfterCleanup()
    {
        var system = _world.CreateSystemManaged<GroundDeathSystem>();
        var species = AssetDatabase.LoadAssetAtPath<GroundSpecies>("Assets/_Game/Environment/Wildlife/Goats/Goat.asset");
        var prefab = AssetDatabase.LoadAssetAtPath<GroundAnimal>("Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab");
        _root.SetActive(false);
        var goat = Object.Instantiate(prefab, _root.transform, false);
        goat.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        _root.SetActive(true);
        _body.Bind(_world, _first);
        var owner = Manager.CreateEntity(typeof(AnimalGroup));
        Manager.AddComponentData(_first, new Animal { Population = owner });
        Manager.AddComponentData(_first, new GroundBody { Visual = goat });
        Manager.AddComponentData(_first, LocalTransform.Identity);
        Manager.AddComponentData(_first, new HabitatReservation { Site = owner, Slots = 1 });
        Manager.SetComponentData(_first, species.CreateDamage());
        Manager.AddComponentData(_second, new Animal { Population = owner, Slot = 1 });
        Manager.SetComponentData(_second, species.CreateDamage());
        _world.SetTime(new Unity.Core.TimeData(1, 0.05f));
        Assert.AreEqual(40, _body.TakeDamage(20));
        Assert.AreEqual(20, _body.TakeDamage(20));
        system.Update();
        Assert.IsTrue(Manager.HasComponent<HabitatReservation>(_first));
        Assert.AreEqual(0, _body.TakeDamage(20));
        system.Update();
        Assert.IsFalse(Manager.HasComponent<HabitatReservation>(_first));
        Assert.IsFalse(Manager.HasComponent<AnimalDamage>(_first));
        Assert.IsTrue(goat.gameObject.activeSelf);
        for (int i = 0; i < 12; i++)
        {
            system.Update();
        }
        Assert.AreEqual(species.CleanupSeconds, Manager.GetComponentData<AnimalRemains>(_first).TimeLeft);
        for (int i = 0; i < 180; i++)
        {
            system.Update();
        }
        Assert.IsFalse(Manager.Exists(_first));
        Assert.IsFalse(goat.gameObject.activeSelf);
        Assert.AreEqual(60, Manager.GetComponentData<AnimalDamage>(_second).Remaining);
        var losses = PopulationLosses.Read(Manager, owner);
        Assert.AreEqual(1, losses.Deaths);
        Assert.AreEqual(3, losses.Damage.Hits);
        Assert.AreEqual(60, losses.Damage.Total);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void LethalHitReleasesOneSlotAndCleansUpOnlyTheVictim(bool perched)
    {
        var system = _world.CreateSystemManaged<BirdDeathSystem>();
        var species = ScriptableObject.CreateInstance<BirdSpecies>();
        try
        {
            var owner = Manager.CreateEntity(typeof(BirdSpawner), typeof(FlockRoute), typeof(HabitatReservation));
            Manager.SetComponentData(owner, new BirdSpawner
            {
                Species = species,
                Population = new AnimalPopulation { Count = 20 }
            });
            Manager.SetComponentData(owner, new FlockRoute { Owner = owner, Count = 20 });
            Manager.SetComponentData(owner, new HabitatReservation { Managed = true, Site = owner, Slots = 20 });
            var floor = new GameObject("Landing surface").AddComponent<BoxCollider>();
            floor.transform.SetParent(_root.transform, false);
            floor.transform.localPosition = Vector3.down * 0.5f;
            floor.size = new Vector3(20, 1, 20);
            Physics.SyncTransforms();
            for (int slot = 0; slot < 20; slot++)
            {
                var id = slot == 0 ? _first : Manager.CreateEntity(typeof(AnimalDamage));
                Manager.AddComponentData(id, new Animal { Population = owner, Slot = slot });
                Manager.AddComponentData(id, LocalTransform.FromPosition(_origin + Vector3.up * (perched ? 0 : 2)));
                Manager.AddComponentData(id, new BirdVisit { TravelVelocity = new float3(2, 0, 0) });
                Manager.AddComponent<BirdVelocity>(id);
                Manager.AddComponent<BirdSteering>(id);
                Manager.AddComponent<BirdPerched>(id);
                Manager.AddComponent<BirdHopping>(id);
                Manager.SetComponentEnabled<BirdSteering>(id, false);
                Manager.SetComponentEnabled<BirdHopping>(id, false);
                Manager.SetComponentEnabled<BirdPerched>(id, perched);
            }
            Manager.SetComponentData(_first, new AnimalDamage { MaxHealth = 40, CleanupSeconds = 8 });
            _world.SetTime(new Unity.Core.TimeData(1, 0.05f));
            Assert.AreEqual(20, _body.TakeDamage(20));
            system.Update();
            Assert.IsTrue(Manager.HasComponent<BirdVelocity>(_first));
            Assert.AreEqual(0, _body.TakeDamage(20));
            Assert.IsFalse(_body.GetComponent<Collider>().enabled);
            system.Update();
            Assert.AreEqual(perched, Manager.GetComponentData<BirdFall>(_first).Contact);
            Assert.IsFalse(Manager.GetComponentData<BirdFall>(_first).Settled);
            Assert.AreEqual(19, Manager.GetComponentData<HabitatReservation>(owner).Slots);
            Assert.AreEqual(19, Manager.GetComponentData<FlockRoute>(owner).Count);
            Assert.AreEqual(20, Manager.GetComponentData<BirdSpawner>(owner).Count);
            Assert.AreEqual(2, Manager.GetComponentData<PopulationLosses>(owner).Damage.Hits);
            using var survivors = Manager.CreateEntityQuery(typeof(BirdVelocity));
            Assert.AreEqual(19, survivors.CalculateEntityCount());
            for (int i = 0; i < 20; i++)
            {
                system.Update();
            }
            Assert.IsTrue(Manager.GetComponentData<BirdFall>(_first).Settled);
            if (!perched)
            {
                Assert.Greater(Manager.GetComponentData<LocalTransform>(_first).Position.x, 1);
            }
            for (int i = 0; i < 180; i++)
            {
                system.Update();
            }
            Assert.IsFalse(Manager.Exists(_first));
            Assert.AreEqual(19, survivors.CalculateEntityCount());
        }
        finally
        {
            Object.DestroyImmediate(species);
        }
    }

    [Test]
    public void GameEntitiesAndAnimalHitboxesShareTheDamageContract()
    {
        Assert.IsTrue(typeof(IDamageable).IsAssignableFrom(typeof(GameEntity)));
        Assert.IsTrue(typeof(IDamageable).IsAssignableFrom(typeof(AnimalHitbox)));
    }

    [Test]
    public void RangeTracksTheEquippedMuzzle()
    {
        HitboxRange.Register(_root.transform, 3);
        Assert.IsTrue(HitboxRange.Contains(_body.transform.position));
        Assert.IsFalse(HitboxRange.Contains(_body.transform.position + Vector3.forward));
        HitboxRange.Unregister(_root.transform);
        Assert.IsFalse(HitboxRange.Contains(_origin));
    }

    [Test]
    public void UnequippingOneWeaponKeepsTheOtherMuzzleActive()
    {
        var other = new GameObject("Other weapon");
        other.transform.SetParent(_root.transform, false);
        other.transform.localPosition = Vector3.forward * 5;
        try
        {
            HitboxRange.Register(_root.transform, 3);
            HitboxRange.Register(other.transform, 2);
            HitboxRange.Unregister(_root.transform);
            Assert.IsTrue(HitboxRange.Contains(_body.transform.position));
            Assert.IsFalse(HitboxRange.Contains(_origin));
            other.SetActive(false);
            Assert.IsFalse(HitboxRange.Contains(_body.transform.position));
        }
        finally
        {
            HitboxRange.Unregister(other.transform);
        }
    }

    [Test]
    public void NpcShotIgnoresShooterButStopsAtCoverOrFirstAnimal()
    {
        var shooter = new GameObject("NPC");
        shooter.transform.SetParent(_root.transform, false);
        var npc = shooter.AddComponent<BaseNPC>();
        npc.Profile = new EntityProfile
        {
            MentalState = new MentalState
            {
                Calmness = 1
            }
        };
        var shoulder = shooter.AddComponent<BoxCollider>();
        shoulder.center = Vector3.forward;
        var target = new GameObject("Intended target");
        target.transform.SetParent(_root.transform, false);
        target.transform.localPosition = Vector3.forward * 6;
        target.layer = LayerMask.NameToLayer("Player");
        target.AddComponent<BoxCollider>();
        npc.Target = target.transform;

        var wall = new GameObject("Cover");
        wall.transform.SetParent(_root.transform, false);
        wall.transform.localPosition = Vector3.forward * 2;
        wall.AddComponent<BoxCollider>();
        var end = Ballistics.Fire(npc, _origin, 10, 20);
        Assert.AreEqual(1.5f, end.z, 0.001f);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_first).Hits);

        wall.SetActive(false);
        Ballistics.Fire(npc, _origin, 2, 20);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_first).Hits);
        end = Ballistics.Fire(npc, _origin, 10, 20);
        Assert.AreEqual(2.75f, end.z, 0.001f);
        var damage = Manager.GetComponentData<AnimalDamage>(_first);
        Assert.AreEqual(1, damage.Hits);
        Assert.AreEqual(20, damage.Total);
        Assert.AreEqual(1f, damage.Direction.z, 0.001f);

        _body.Unbind();
        end = Ballistics.Fire(npc, _origin, 10, 20);
        Assert.AreEqual(5.5f, end.z, 0.001f);
    }

    [Test]
    public void CoverBlocksTheNearestBirdAndOrdinaryTriggersDoNot()
    {
        Assert.AreEqual(AnimalHitbox.Layer, LayerMask.NameToLayer("Wildlife"));
        var far = AnimalHitbox.Create(_root.transform, _origin + Vector3.forward * 4, 0.25f);
        far.Bind(_world, _second);
        var cover = new GameObject("Cover").AddComponent<BoxCollider>();
        cover.transform.SetParent(_root.transform, false);
        cover.transform.localPosition = Vector3.forward;
        Physics.SyncTransforms();
        var end = _origin + Vector3.forward * 5;
        Assert.IsTrue(Ballistics.Linecast(_origin, end, out var hit));
        Assert.AreEqual(cover, hit.collider);
        cover.isTrigger = true;
        Physics.SyncTransforms();
        Assert.IsTrue(Ballistics.Linecast(_origin, end, out hit));
        Assert.AreEqual(_body.gameObject, hit.collider.gameObject);
        var target = hit.collider.GetComponentInParent<IDamageable>();
        Assert.IsTrue(float.IsNaN(target.TakeDamage(20)));
        Assert.AreEqual(20, Manager.GetComponentData<AnimalDamage>(_first).Total);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_second).Hits);
        Assert.IsFalse(Ballistics.Linecast(_origin, _origin + Vector3.forward * 2, out _));
    }

    [Test]
    public void GoatRegionsFollowBonesShareOneDamageRecordAndReleaseTogether()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GroundAnimal>(
            "Assets/_Game/Environment/Wildlife/Goats/GrazingGoat.prefab");
        _root.SetActive(false);
        var goat = Object.Instantiate(prefab, _root.transform, false);
        goat.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
        _root.SetActive(true);
        HitboxRange.Register(_root.transform, 10);
        goat.BindHitboxes(_world, _first);
        var regions = goat.GetComponentsInChildren<AnimalHitbox>();
        Assert.AreEqual(5, regions.Length);

        // AI: Trace through overlapping torso regions. One shot must reach just one receiver.
        Physics.SyncTransforms();
        var aim = _origin + new Vector3(0, 0.67f, -0.16f);
        Assert.IsTrue(Ballistics.Linecast(aim + Vector3.left, aim + Vector3.right, out var hit));
        Assert.IsTrue(hit.transform.IsChildOf(goat.transform));
        hit.collider.GetComponent<IDamageable>().TakeDamage(20);
        Assert.AreEqual(1, Manager.GetComponentData<AnimalDamage>(_first).Hits);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(_second).Hits);

        var head = System.Array.Find(regions, part => part.transform.parent.name == "Goat_Neck_TopSHJnt");
        Assert.IsNotNull(head);
        var before = head.transform.position;
        head.transform.parent.position += Vector3.down * 0.3f;
        Assert.AreEqual(before.y - 0.3f, head.transform.position.y, 0.001f);
        head.TakeDamage(20);
        Assert.AreEqual(40, Manager.GetComponentData<AnimalDamage>(_first).Total);

        HitboxRange.Unregister(_root.transform);
        goat.BindHitboxes(_world, _first);
        foreach (var region in regions)
        {
            Assert.IsFalse(region.GetComponent<Collider>().enabled);
            region.TakeDamage(20);
        }
        HitboxRange.Register(_root.transform, 10);
        goat.BindHitboxes(_world, _second);
        Assert.AreEqual(regions.Length, goat.GetComponentsInChildren<AnimalHitbox>().Length);
        head.TakeDamage(20);
        Assert.AreEqual(1, Manager.GetComponentData<AnimalDamage>(_second).Hits);
        Assert.AreEqual(2, Manager.GetComponentData<AnimalDamage>(_first).Hits);
    }

    [Test]
    public void RebindingAndDestroyingAnEntityCannotRedirectDamage()
    {
        _body.TakeDamage(20);
        _body.Unbind();
        Assert.IsFalse(_body.GetComponent<Collider>().enabled);
        _body.TakeDamage(20);
        _body.Bind(_world, _second);
        _body.TakeDamage(12);
        Assert.AreEqual(20, Manager.GetComponentData<AnimalDamage>(_first).Total);
        Assert.AreEqual(12, Manager.GetComponentData<AnimalDamage>(_second).Total);
        Manager.DestroyEntity(_second);
        var replacement = Manager.CreateEntity(typeof(AnimalDamage));
        _body.TakeDamage(20);
        Assert.AreEqual(0, Manager.GetComponentData<AnimalDamage>(replacement).Hits);
        Assert.IsFalse(_body.GetComponent<Collider>().enabled);
    }
}
