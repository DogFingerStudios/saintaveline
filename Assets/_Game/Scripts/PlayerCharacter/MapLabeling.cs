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
    private readonly List<GameObject> _markers = new();
    private GameObject _circleInstance;
    private GameObject _dialogInstance;

    private Camera _mainCamera;
    private Vector3 _lastHitPoint;
    private Vector3 _savedPosition;
    private MapLabelingState _currentState = MapLabelingState.Idle;
    private PlayerEntity _playerStats;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        _mainCamera = Camera.main;
        _playerStats = GetComponent<PlayerEntity>();
        if (_playerStats == null)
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
        if (string.IsNullOrEmpty(labelName)) return;

        _currentState = MapLabelingState.Idle;
        RestoreUI();
        CleanupInstances();

        _playerStats.LabeledPoints[labelName] = _savedPosition;
        SyncMarkers(_playerStats.LabeledPoints);
    }

    // AI: Markers are identical. Reuse them by index and keep them in the player's scene, independent of player movement.
    internal void SyncMarkers(IReadOnlyDictionary<string, Vector3> points)
    {
        if (!_circlePrefab && points.Count > 0)
        {
            Debug.LogWarning("No waypoint marker prefab assigned. Named destinations remain available.", this);
            return;
        }

        int index = 0;
        foreach (var point in points.Values)
        {
            if (index == _markers.Count)
            {
                _markers.Add(null);
            }
            if (!_markers[index])
            {
                var marker = (GameObject)Instantiate(_circlePrefab, gameObject.scene);
                marker.transform.localScale = _markerScale;
                _markers[index] = marker;
            }
            _markers[index].transform.position = point;
            index++;
        }
        while (_markers.Count > index)
        {
            var marker = _markers[^1];
            _markers.RemoveAt(_markers.Count - 1);
            if (Application.isPlaying)
            {
                Destroy(marker);
            }
            else
            {
                DestroyImmediate(marker);
            }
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
