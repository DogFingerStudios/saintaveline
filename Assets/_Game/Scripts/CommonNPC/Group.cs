// AI: Share NPC action deadlines across a group without replaying actions on load.
#nullable enable
using UnityEngine;
using System.Collections.Generic;
using System;


public class GroupAction
{
    public string ID = null!;
    public Action Action = null!;
    public float Cooldown;
    public BaseNPC Initiator = null!;
}

[System.Serializable]
public class Group
{
    [SerializeField]
    public List<BaseNPC> Members = new();

    private readonly Dictionary<string, double> _deadlines = new();

    internal float Remaining(string id)
    {
        return _deadlines.TryGetValue(id, out var deadline)
            ? Mathf.Max(0f, (float)(deadline - Time.realtimeSinceStartupAsDouble)) : 0f;
    }

    internal void RestoreCooldown(string id, float seconds)
    {
        if (seconds > Remaining(id))
        {
            _deadlines[id] = Time.realtimeSinceStartupAsDouble + seconds;
        }
    }

    public BaseNPC? TakeAction(GroupAction action)
    {
        if (Remaining(action.ID) > 0f)
        {
            return null;
        }
        action.Action();
        RestoreCooldown(action.ID, action.Cooldown > 0f ? action.Cooldown : float.PositiveInfinity);
        return action.Initiator;
    }
}
