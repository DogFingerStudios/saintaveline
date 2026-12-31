// AI: Name player waypoints and display a world marker for each confirmed or restored position.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapLabeler : MonoBehaviour
{
    public static MapLabeler Instance { get; private set; }

    private enum MapLabelingState
    {
        Idle,
        MarkingMap,
        Labeling
    }

    [SerializeField] private GameObject _circlePrefab;
    [SerializeField] private LayerMask _groundLayerMask;
    [SerializeField] private GameObject _labelDialogPrefab;
    [SerializeField] private Canvas _uiCanvas;
    [SerializeField] private GameObject _crossHair;

    private static readonly Vector3 _markerScale = new(2f, 1.5f, 2f);
    [SerializeField, Tooltip("Append new icons to preserve existing save indices.")]
    private Sprite[] _waypointIcons = System.Array.Empty<Sprite>();
    [SerializeField, Min(.1f)] private float _arrivalRadius = 5f;
    private readonly Dictionary<string, WaypointMapMarker> _markers = new();
    private readonly List<string> _removed = new();

    internal int IconCount => _waypointIcons.Length;
    internal Sprite IconFor(int index) => IconCount == 0 ? null :
        _waypointIcons[index >= 0 && index < IconCount && _waypointIcons[index] ? index : 0];

    internal TMP_InputField CreateNameField(Transform parent)
    {
        return Instantiate(_labelDialogPrefab.transform.Find("LabelInputField").GetComponent<TMP_InputField>(), parent, false);
    }

    internal bool TryGround(Vector2 point, out Vector3 position)
    {
        var start = new Vector3(point.x, 4096f, point.y);
        bool found = Physics.Raycast(start, Vector3.down, out var hit, 8192f, _groundLayerMask,
            QueryTriggerInteraction.Ignore);
        position = hit.point;
        return found;
    }

    private GameObject _circleInstance;
    private GameObject _dialogInstance;

    private Camera _mainCamera;
    private Vector3 _lastHitPoint;
    private Vector3 _savedPosition;
    private MapLabelingState _currentState = MapLabelingState.Idle;
    private PlayerEntity _playerStats;
    internal PlayerEntity Owner => _playerStats ??= GetComponent<PlayerEntity>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        _mainCamera = Camera.main;
        if (!Owner)
        {
            Debug.LogError("PlayerEntity component not found on the player character.");
            return;
        }

        InputManager.Instance.RegisterInputHandler(InputState.MapLabeling, ProcessInput);
    }

    public void Init()
    {
        _currentState = MapLabelingState.MarkingMap;
        _crossHair.SetActive(false);

        _circleInstance = Instantiate(_circlePrefab);
    }

    private void ProcessInput()
    {
        if (_currentState == MapLabelingState.MarkingMap)
        {
            HandleMarkingMap();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_currentState == MapLabelingState.MarkingMap)
            {
                Destroy(_circleInstance);
                _circleInstance = null;
            }

            CleanupInstances();

            _currentState = MapLabelingState.Idle;
            _crossHair.SetActive(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void HandleMarkingMap()
    {
        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, Mathf.Infinity, _groundLayerMask))
        {
            if (Vector3.Distance(hitInfo.point, _lastHitPoint) > 0.02f)
            {
                _circleInstance.transform.localScale = _markerScale;
                _circleInstance.transform.position = hitInfo.point;
                _circleInstance.transform.position += Vector3.up * 0.01f;
                _lastHitPoint = hitInfo.point;
            }

            if (Input.GetMouseButtonDown(0))
            {
                _savedPosition = hitInfo.point;
                _currentState = MapLabelingState.Labeling;
                ShowLabelNameDialog();
            }
        }
    }

    private void ShowLabelNameDialog()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        _dialogInstance = Instantiate(_labelDialogPrefab, _uiCanvas.transform, worldPositionStays: false);

        Button confirmBtn = _dialogInstance.transform.Find("ButtonContainer/ConfirmButton").GetComponent<Button>();
        confirmBtn.onClick.AddListener(() => ConfirmButtonClicked());

        Button cancelBtn = _dialogInstance.transform.Find("ButtonContainer/CancelButton").GetComponent<Button>();
        cancelBtn.onClick.AddListener(() => CancelButtonClicked());
    }

    private void ConfirmButtonClicked()
    {
        var inputField = _dialogInstance.transform.Find("LabelInputField").GetComponent<TMP_InputField>();
        string labelName = inputField.text.Trim();
        if (string.IsNullOrEmpty(labelName))
        {
            return;
        }

        _currentState = MapLabelingState.Idle;
        RestoreUI();
        CleanupInstances();

        SavePoint(labelName, _savedPosition, Owner.OptionsFor(labelName));
    }

    internal void SavePoint(string label, Vector3 position, WaypointOptions options, string previous = null)
    {
        if (previous != null && previous != label)
        {
            Owner.LabeledPoints.Remove(previous);
            Owner.WaypointSettings.Remove(previous);
        }
        Owner.LabeledPoints[label] = position;
        Owner.WaypointSettings[label] = options;
        SyncMarkers(Owner.LabeledPoints);
    }

    internal void RemovePoint(string label)
    {
        Owner.LabeledPoints.Remove(label);
        Owner.WaypointSettings.Remove(label);
        SyncMarkers(Owner.LabeledPoints);
    }

    private void Update()
    {
        if (!_playerStats || Owner.WaypointSettings.Count == 0 || SceneLoader.IsLoading ||
            Time.timeScale == 0f || (CodexOverlayController.Instance && CodexOverlayController.Instance.IsActive))
        {
            return;
        }

        CheckArrivals(transform.position);
    }

    internal void CheckArrivals(Vector3 player)
    {
        _removed.Clear();
        foreach (var entry in Owner.WaypointSettings)
        {
            if (entry.Value.RemoveOnArrival && Owner.LabeledPoints.TryGetValue(entry.Key, out var point)
                && MapDiscovery.WithinRadius(player, point, _arrivalRadius))
            {
                _removed.Add(entry.Key);
            }
        }
        if (_removed.Count == 0)
        {
            return;
        }
        foreach (string label in _removed)
        {
            Owner.LabeledPoints.Remove(label);
            Owner.WaypointSettings.Remove(label);
        }
        SyncMarkers(Owner.LabeledPoints);
    }

    // AI: Reconcile by name so an edit cannot transfer selection to another destination.
    internal void SyncMarkers(IReadOnlyDictionary<string, Vector3> points)
    {
        _removed.Clear();
        foreach (string name in _markers.Keys)
        {
            if (!points.ContainsKey(name))
            {
                _removed.Add(name);
            }
        }
        foreach (string label in _removed)
        {
            var marker = _markers[label];
            _markers.Remove(label);
            if (!marker)
            {
                continue;
            }
            marker.gameObject.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(marker.gameObject);
            }
            else
            {
                DestroyImmediate(marker.gameObject);
            }
        }

        foreach (var point in points)
        {
            if (!_markers.TryGetValue(point.Key, out var marker) || !marker)
            {
                var obj = _circlePrefab ? (GameObject)Instantiate(_circlePrefab, gameObject.scene)
                    : new GameObject("Waypoint");
                obj.transform.localScale = _markerScale;
                marker = obj.AddComponent<WaypointMapMarker>();
                _markers[point.Key] = marker;
            }
            var options = Owner.OptionsFor(point.Key);
            marker.Place(point.Key, point.Value, IconFor(options.Icon), options.RemoveOnArrival);
        }
    }

    private void CancelButtonClicked()
    {
        _currentState = MapLabelingState.Idle;
        RestoreUI();
        CleanupInstances();
    }

    private void CleanupInstances()
    {
        if (_dialogInstance != null)
        {
            Destroy(_dialogInstance);
            _dialogInstance = null;
        }

        if (_circleInstance != null)
        {
            Destroy(_circleInstance);
            _circleInstance = null;
        }

        InputManager.Instance.SetInputState(InputState.Gameplay);
    }

    private void RestoreUI()
    {
        _crossHair.SetActive(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
