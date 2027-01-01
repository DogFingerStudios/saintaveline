// AI: Let gameplay events raise, renew or clear a hazard without disabling its source.
using UnityEngine;

public sealed class HazardMapMarker : MapMarker
{
    [SerializeField, Min(0), Tooltip("Zero keeps the warning active until cleared.")]
    private float _duration = 10f;

    protected override MarkerCategory DefaultCategory => MarkerCategory.Hazard;

    protected override bool HiddenByDefault => true;

    protected override void Awake()
    {
        base.Awake();
        SetHazardActive(Visible);
    }

    public void SetHazardActive(bool active)
    {
        SetAlert(active);
        SetVisible(active);
        if (active && _duration > 0)
        {
            ShowForSeconds(_duration);
        }
    }
}
