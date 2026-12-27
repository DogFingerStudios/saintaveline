// AI: Track the player for wildlife proximity and handle player death and aiming.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerEntity : CharacterEntity
{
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
        if (Health <= 0)
        {
            SceneManager.LoadScene("GameOver");
        }
    }

    public override Vector3 DirectionToTarget(bool addFuzziness = false)
    {
        return Camera.main.transform.forward;
    }
}
