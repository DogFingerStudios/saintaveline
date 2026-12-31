// AI: Display the baked atlas in the HUD and keep a disabled orthographic camera for marker projection.
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-10)]
public class MinimapLighting : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private RawImage _terrain;
    [SerializeField] private Transform _target;
    [SerializeField] private float _heightOffset = 50f;
    [SerializeField] private float _minSize = 10f;
    [SerializeField] private float _maxSize = 500f;
    [SerializeField] private float _zoomSpeed = 10f;
    public bool RotateWithPlayerDirection;

    private RawImage _detail;
    private CodexOverlayController _atlas;


    private void Awake()
    {
        _camera.enabled = false;
        _camera.aspect = 1f;
    }

    private void Start()
    {
        _atlas = CodexOverlayController.Instance;
        _detail = _atlas.BindMinimap(_terrain);
        _detail.transform.SetAsFirstSibling();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            _camera.orthographicSize = Mathf.Min(_maxSize, _camera.orthographicSize + _zoomSpeed);
        }
        else if (Input.GetKeyDown(KeyCode.Equals))
        {
            _camera.orthographicSize = Mathf.Max(_minSize, _camera.orthographicSize - _zoomSpeed);
        }
    }

    private void LateUpdate()
    {
        Vector3 point = _target.position;
        float heading = RotateWithPlayerDirection ? _target.eulerAngles.y : 0f;
        transform.SetPositionAndRotation(new Vector3(point.x, _heightOffset, point.z),
            Quaternion.Euler(90f, heading, 0f));
        _terrain.rectTransform.localRotation = Quaternion.Euler(0f, 0f, heading);
        float span = 2f * _camera.orthographicSize;
        _atlas.PositionMap(_terrain, _detail, new Vector2(point.x, point.z),
            Vector2.one * span, _terrain.rectTransform.rect.width / span);
    }

    internal Image CreateMarker(Sprite sprite, string label, float fraction)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(Image));
        obj.layer = _terrain.gameObject.layer;
        obj.transform.SetParent(_terrain.transform, false);
        var marker = obj.GetComponent<Image>();
        marker.sprite = sprite;
        marker.raycastTarget = false;
        marker.preserveAspect = true;
        marker.rectTransform.sizeDelta = Vector2.one * (_terrain.rectTransform.rect.width * fraction);
        return marker;
    }

    internal void PositionMarker(Image marker, Transform source)
    {
        Vector3 offset = source.position - transform.position;
        Vector2 relative = new Vector2(offset.x, offset.z) / (2f * _camera.orthographicSize);
        marker.enabled = relative.sqrMagnitude <= .25f;
        if (marker.enabled)
        {
            marker.rectTransform.anchoredPosition = relative * _terrain.rectTransform.rect.width;
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -source.eulerAngles.y);
        }
    }
}
