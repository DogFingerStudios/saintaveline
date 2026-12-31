// AI: Reuse the player arrow as a HUD marker on the baked minimap.
using UnityEngine;
using UnityEngine.UI;

public class MinimapPlayerIcon : MonoBehaviour
{
    [SerializeField] private Camera _minimapCamera;
    private MinimapLighting _map;
    private Image _marker;

    private void Start()
    {
        var arrow = GetComponent<SpriteRenderer>();
        arrow.enabled = false;
        _map = _minimapCamera.GetComponent<MinimapLighting>();
        _marker = _map.CreateMarker(arrow.sprite, "Player heading", .16f);
    }

    private void LateUpdate()
    {
        _map.PositionMarker(_marker, transform.parent);
    }

    private void OnDestroy()
    {
        if (_marker)
        {
            Destroy(_marker.gameObject);
        }
    }
}
