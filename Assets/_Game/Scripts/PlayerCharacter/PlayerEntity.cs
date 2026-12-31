// AI: Provide player inventory labels and track health, wildlife proximity and camera-based weapon aim.
using SaintAveline.Combat;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerEntity : CharacterEntity
{
    internal MapDiscoveryTracker Discoveries { get; set; }

    public override string InventoryTitle => "Inventory";
    public override string TransferName => "Player";

    internal override IAmmunition AmmunitionFor(IAmmunition magazine) => magazine;

    internal Dictionary<string, WaypointOptions> WaypointSettings { get; } = new();
    internal WaypointOptions OptionsFor(string label) =>
        WaypointSettings.TryGetValue(label, out var options) ? options : default;

    private Dictionary<string, Vector3> _labeledPoints = new Dictionary<string, Vector3>();
    public Dictionary<string, Vector3> LabeledPoints { get => _labeledPoints; set => _labeledPoints = value; }

    private void OnEnable()
    {
        SaintAveline.Wildlife.WildlifeSignals.Player = transform;
    }

    private void OnDisable()
    {
        if (SaintAveline.Wildlife.WildlifeSignals.Player == transform)
        {
            SaintAveline.Wildlife.WildlifeSignals.Player = null;
        }
    }

    protected override void Update()
    {
        if (Health > 0 && !SceneLoader.IsLoading)
        {
            Discoveries?.Visit(transform.position);
        }
        if (Health <= 0)
        {
            SceneManager.LoadScene("GameOver");
        }
    }

    public override ShotAim Aim(Vector3 muzzle, float range)
    {
        var camera = Camera.main;
        var target = Ballistics.CrosshairTarget(camera, muzzle, range, transform);
        return new ShotAim(GetComponent<PlayerAnimation>().ViewPivot.position, target, camera.transform.forward);
    }

    public override Vector3 DirectionToTarget(bool addFuzziness = false)
    {
        return Camera.main.transform.forward;
    }
}
