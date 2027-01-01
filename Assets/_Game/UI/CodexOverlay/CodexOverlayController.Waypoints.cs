// AI: Share waypoint creation, validation and appearance between world placement and the chart editor.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class CodexOverlayController
{
    private MapLabeler _labeler;
    private RectTransform _waypointDialog, _deletePoint;
    private TMP_InputField _waypointName;
    private TMP_Text _waypointTitle, _arrivalChoice, _waypointHint;
    private Image _iconPreview;
    private string _editingName;
    private Vector3 _destination;
    private int _iconIndex;
    private bool _clearOnArrival;
    private System.Action _onWaypointClosed;

    private bool EditingWaypoint => _waypointDialog && _waypointDialog.gameObject.activeSelf;

    private void OpenWaypoint(Vector2 point)
    {
        if (!_labeler)
        {
            return;
        }
        ResetPointer();
        var hit = _markers.HitTest(point, MapMarker.MarkerCategory.Waypoint);
        _editingName = hit.Marker is WaypointMapMarker ? hit.Marker.DisplayName : null;
        var player = _labeler.Owner;
        if (_editingName != null)
        {
            _destination = player.LabeledPoints[_editingName];
        }
        else
        {
            var world = WorldMapMarkerRenderer.Unproject(point, _centre, ViewLength / _span);
            if (!_labeler.TryGround(world, out _destination))
            {
                _waypointHint.text = "No ground here. Right-click another point.";
                return;
            }
        }
        _waypointHint.text = "Right-click to place or edit a waypoint";
        ShowWaypointDialog(_root, _editingName == null ? default : player.OptionsFor(_editingName));
    }

    internal void OpenWorldWaypoint(MapLabeler labeler, Transform parent, Vector3 destination, System.Action onClosed)
    {
        _labeler = labeler;
        _editingName = null;
        _destination = destination;
        _onWaypointClosed = onClosed;
        ShowWaypointDialog(parent, default);
    }

    private void ShowWaypointDialog(Transform parent, WaypointOptions options)
    {
        if (!_waypointDialog)
        {
            BuildWaypointDialog(parent);
        }
        _waypointDialog.SetParent(parent, false);
        _waypointDialog.SetAsLastSibling();
        _waypointDialog.gameObject.SetActive(true);
        _waypointTitle.text = _editingName == null ? "New waypoint" : "Edit waypoint";
        _deletePoint.gameObject.SetActive(_editingName != null);
        _waypointName.SetTextWithoutNotify(_editingName ?? "");
        _iconIndex = options.Icon < _labeler.IconCount ? options.Icon : 0;
        _clearOnArrival = options.RemoveOnArrival;
        RefreshWaypointChoices();
        _waypointName.Select();
        _waypointName.ActivateInputField();
    }

    private void RefreshWaypointChoices()
    {
        _iconPreview.sprite = _labeler.IconFor(_iconIndex);
        _arrivalChoice.text = _clearOnArrival ? "Clear on arrival" : "Keep on arrival";
    }

    private void SaveWaypoint()
    {
        string label = _waypointName.text.Trim();
        var points = _labeler.Owner.LabeledPoints;
        if (label.Length == 0 || (label != _editingName && points.ContainsKey(label)))
        {
            _waypointTitle.text = label.Length == 0 ? "Enter a name" : "Name already in use";
            _waypointName.ActivateInputField();
            return;
        }
        _labeler.SavePoint(label, _destination, new WaypointOptions(_iconIndex, _clearOnArrival), _editingName);
        if (_markers != null && !_markers.IsShown(MapMarker.MarkerCategory.Waypoint))
        {
            _markers.Toggle(MapMarker.MarkerCategory.Waypoint);
        }
        DismissWaypoint();
    }

    internal void DismissWaypoint()
    {
        EventSystem.current.SetSelectedGameObject(null);
        _waypointDialog.gameObject.SetActive(false);
        var closed = _onWaypointClosed;
        _onWaypointClosed = null;
        closed?.Invoke();
    }

    private void BuildWaypointDialog(Transform parent)
    {
        _waypointDialog = Box(parent, "Waypoint editor", new Color(0, .04f, .05f, .64f));
        Stretch(_waypointDialog, 0, 0, 0, 0);
        _waypointDialog.GetComponent<Image>().raycastTarget = true;
        var panel = Rounded(_waypointDialog, "Destination");
        Place(panel, .5f, .5f, 0, 0, 440, 284);
        _waypointTitle = Label(panel, "", 25);
        _waypointTitle.color = _mint;
        Place(_waypointTitle.rectTransform, .5f, .5f, 0, 100, 390, 38);
        _waypointName = _labeler.CreateNameField(panel);
        Place((RectTransform)_waypointName.transform, .5f, .5f, 0, 41, 382, 46);
        _waypointName.GetComponent<Image>().color = _ink;
        _waypointName.textComponent.richText = false;
        _waypointName.onSubmit.AddListener(_ =>
        {
            if (EditingWaypoint && !Input.GetKeyDown(KeyCode.Escape))
            {
                SaveWaypoint();
            }
        });

        TMP_Text Choice(string text, float x, float y, float width, UnityEngine.Events.UnityAction action)
        {
            var button = Rounded(panel, text);
            Place(button, .5f, .5f, x, y, width, 46);
            var caption = Label(button, text, 19);
            Stretch(caption.rectTransform, 0, 0, 0, 0);
            Bind(button, action);
            return caption;
        }

        var iconButton = Choice("Icon", -105, -23, 172, () =>
        {
            _iconIndex = (_iconIndex + 1) % Mathf.Max(1, _labeler.IconCount);
            RefreshWaypointChoices();
        });
        iconButton.rectTransform.anchoredPosition = new Vector2(-19, 0);
        _iconPreview = GraphicFor<Image>(iconButton.transform.parent, "Selected icon");
        _iconPreview.preserveAspect = true;
        _iconPreview.color = _mint;
        Place(_iconPreview.rectTransform, .5f, .5f, 39, 0, 26, 26);
        _arrivalChoice = Choice("Arrival", 93, -23, 196, () =>
        {
            _clearOnArrival = !_clearOnArrival;
            RefreshWaypointChoices();
        });
        var delete = Choice("Remove", -132, -92, 118, () =>
        {
            _labeler.RemovePoint(_editingName);
            DismissWaypoint();
        });
        delete.color = _amber;
        _deletePoint = (RectTransform)delete.transform.parent;
        Choice("Cancel", 0, -92, 118, DismissWaypoint);
        Choice("Save", 132, -92, 118, SaveWaypoint).color = _mint;
    }
}
