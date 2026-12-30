// AI: Slide a drawer toward its latest requested position and restore saved endpoints immediately.
using SaintAveline.Persistence;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DrawerMech : WorldSwitch, IInteractable
{
    public Vector3 OpenPosition, ClosePosition;
    public bool _drawerBool;

    protected override bool IsOn => _drawerBool;
    private Vector3 Destination => IsOn ? OpenPosition : ClosePosition;

    protected override void RestoreSwitch(bool on)
    {
        StopAllCoroutines();
        _drawerBool = on;
        transform.localPosition = Destination;
    }

    void IInteractable.Interact(GameEntity interactor)
    {
        StopAllCoroutines();
        _drawerBool = !IsOn;
        StartCoroutine(Slide());
    }

    private IEnumerator Slide()
    {
        var drawer = transform;
        var target = Destination;
        float speed = Vector3.Distance(ClosePosition, OpenPosition);
        while (speed > 0f && drawer.localPosition != target)
        {
            drawer.localPosition = Vector3.MoveTowards(drawer.localPosition, target, speed * Time.deltaTime);
            yield return null;
        }
        drawer.localPosition = target;
    }

    private void OnDisable()
    {
        RestoreSwitch(IsOn);
    }

    string IInteractable.HoverText => IsOn ? "Press [Q] to close" : "Press [Q] to open";
    List<InteractionData> IInteractable.Interactions => new List<InteractionData>();

    void IInteractable.OnFocus()
    {
    }

    void IInteractable.OnDefocus()
    {
    }
}
