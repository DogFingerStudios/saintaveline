// AI: Display the baked atlas in the HUD and project pooled markers over it.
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

    private MinimapMarkerRenderer _markers;
    private float _initialSize;
    private RawImage _detail;
    private CodexOverlayController _atlas;


    private void Awake()
    {
        _camera.enabled = false;
        _initialSize = _camera.orthographicSize;
    }

    private void Start()
    {
        _atlas = CodexOverlayController.Instance;
        _detail = _atlas.BindMinimap(_terrain);
        _detail.transform.SetAsFirstSibling();
        _markers = new MinimapMarkerRenderer(_terrain.rectTransform);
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
        Vector2 centre = new(point.x, point.z);
        float diameter = _terrain.rectTransform.rect.width;
        _atlas.PositionMap(_terrain, _detail, centre, Vector2.one * span, diameter / span);
        _markers.Render(centre, heading, diameter, span, _initialSize / _camera.orthographicSize);
    }

    private void OnDisable()
    {
        _markers?.Hide();
    }

    private void OnDestroy()
    {
        _markers?.Dispose();
    }
}
