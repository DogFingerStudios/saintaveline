// AI: Animate paired door leaves and restore each leaf directly at its requested rotation.
using SaintAveline.Persistence;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Transform))]

// This is attached to doors, drawers and other things that open and close.
public class DoorMech : WorldSwitch, IInteractable
{
    // Cached the transform. Using transform directly always
    // uses GetComponent behind the scenes, so this script was
    // taking up about 50% of the CPU time (at time of change) with the GetComponent call alone.
    private Transform _transform;
    public Vector3 OpenRotation, CloseRotation;
    public float rotSpeed = 1f;
    public float interactionDistance = 3f;
    public DoorMech adjacentDoor;

    private bool _doorBool;

    private readonly WaitForSeconds _doorAnimationDelay = new(0.01f);


    void Awake()
    {
        _transform = this.transform;
    }

    protected override bool IsOn => _doorBool;
    private Quaternion Destination => Quaternion.Euler(_doorBool ? OpenRotation : CloseRotation);

    protected override void RestoreSwitch(bool on)
    {
        StopCoroutine(nameof(AnimateDoor));
        _doorBool = on;
        transform.localRotation = Destination;
    }

    public string HoverText
    {
        get
        {
            if (_doorBool)
            {
                return "Press [Q] to close";
            }

            return "Press [Q] to open";
        }
    }

    public List<InteractionData> Interactions => new List<InteractionData>();

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }

    public void Interact(GameEntity interactor = null)
    {
        _doorBool = !_doorBool;
        if (adjacentDoor != null)
        {
            adjacentDoor._doorBool = _doorBool;
            adjacentDoor.StartAnimatingDoor();
        }

        StartAnimatingDoor();
    }

    public void StartAnimatingDoor()
    {
        // Run coroutine to open door
        StopCoroutine(nameof(AnimateDoor));
        StartCoroutine(nameof(AnimateDoor));
    }

    private IEnumerator AnimateDoor()
    {
        Quaternion targetRotation = Destination;
        while (Quaternion.Angle(_transform.localRotation, targetRotation) > 0.05f)
        {
            _transform.localRotation = Quaternion.Lerp(_transform.localRotation, targetRotation, rotSpeed * Time.deltaTime);
            yield return _doorAnimationDelay;
        }

        _transform.localRotation = targetRotation;
    }
}
