// AI: Present the current mission and manage the lifetime of its objective rows.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// AI: Measure interaction hints after PlayerInteractor updates them at order 150.
[DefaultExecutionOrder(160)]
public class MissionOverlayController : MonoBehaviour
{
    [SerializeField] public TextMeshProUGUI MissionTitle;
    [SerializeField] public TextMeshProUGUI MissionDescription;
    [SerializeField] public TextMeshProUGUI TaskItemPrefab;
    [SerializeField] public RectTransform TaskListParent;
    [SerializeField] public GameObject MissionOverlayPanel;
    [SerializeField] private TMP_FontAsset _titleFont;
    [SerializeField] private NoticeTiming _timing = new();

    private readonly Dictionary<Task, TaskLabelController> _overlayTasks = new();
    private Texture2D _gradient;
    private bool _ended;
    private MissionAnnouncement _announcement;
    private readonly TaskResults _results = new();
    private TaskResultStrip _strip;

    internal void ResolveTaskResults()
    {
        _results.Resolve();
    }

    private CanvasGroup _tracker;
    private TextMeshProUGUI _countdown;
    private float _fadeStart;

    internal void SetCountdown(TextMeshProUGUI countdown)
    {
        _countdown = countdown;
    }

    private void Awake()
    {
        var layout = TaskListParent.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(32, 68, 10, 14);
        layout.spacing = 6f;
        layout.childControlHeight = true;
        MissionOverlayPanel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var panel = new GameObject("Tracker background", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
        panel.layer = MissionOverlayPanel.layer;
        panel.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = (RectTransform)panel.transform;
        rect.SetParent(TaskListParent, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var pine = HudPanelStyle.Ink;
        pine.a = .87f;
        _gradient = HudPanelStyle.FadingPanel(panel.GetComponent<RawImage>(), pine, 8f);

        if (_titleFont != null)
        {
            MissionTitle.font = _titleFont;
        }
        StyleLabel(MissionTitle, 36f);
        StyleLabel(MissionDescription, 21f);
        var divider = HudPanelStyle.Image("Divider", TaskListParent, HudPanelStyle.Border);
        divider.gameObject.AddComponent<LayoutElement>().preferredHeight = 1.5f;
        _tracker = MissionOverlayPanel.AddComponent<CanvasGroup>();
        _tracker.blocksRaycasts = false;
        _announcement = new MissionAnnouncement((RectTransform)TaskListParent.parent, MissionTitle.font, _timing);
        _strip = new TaskResultStrip((RectTransform)TaskListParent.parent, _timing);
        MissionOverlayPanel.SetActive(false);
    }

    internal static TextMeshProUGUI CreateLabel(Transform parent, string name, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.gameObject.layer = parent.gameObject.layer;
        label.rectTransform.SetParent(parent, false);
        StyleLabel(label, size);
        return label;
    }

    internal static void StyleLabel(TextMeshProUGUI label, float size)
    {
        // AI: Let the parent layout measure wrapped text and own the height of each row.
        if (label.TryGetComponent<ContentSizeFitter>(out var fitter))
        {
            fitter.enabled = false;
        }
        HudPanelStyle.Label(label, size, HudPanelStyle.Ivory);
        label.margin = Vector4.zero;
        label.overflowMode = TextOverflowModes.Overflow;
        label.richText = false;
    }

    private void ClearRows()
    {
        foreach (var row in _overlayTasks.Values)
        {
            row.Dismiss();
        }
        _overlayTasks.Clear();
    }

    internal void ResetSession()
    {
        ClearRows();
        _announcement.Hide();
        _results.Clear();
        _strip.Hide();
        _ended = false;
        _tracker.alpha = 1f;
        MissionOverlayPanel.SetActive(false);
    }

    public void AddMission(Mission mission)
    {
        ResetSession();
        _announcement.Show(mission, MissionState.InProgress);
        MissionTitle.text = mission.Name;
        MissionDescription.text = mission.Data.ShortDescription;
        MissionDescription.gameObject.SetActive(!string.IsNullOrWhiteSpace(mission.Data.ShortDescription));
        MissionOverlayPanel.SetActive(true);
        var bounds = HudPanelStyle.Place(TaskListParent, Vector2.up);
        TaskListParent.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(520f, bounds.x * .4f));
    }

    public void AddTask(Task task)
    {
        if (_overlayTasks.ContainsKey(task))
        {
            return;
        }
        var item = Instantiate(TaskItemPrefab, TaskListParent);
        var row = item.GetComponent<TaskLabelController>();
        _overlayTasks.Add(task, row);
        row.Show(item, task.Name, task.StartMessage, _timing);
    }

    public void CompleteTask(Task task)
    {
        if (_overlayTasks.TryGetValue(task, out var row) && _results.Record(task))
        {
            row.Finish(task.State, () => Retire(task));
        }
    }

    public void EndMission(Mission mission)
    {
        _ended = true;
        _announcement.Show(mission, mission.State, _results.FinalMessage(mission.State));
        _results.Clear();
        _strip.Hide();
        _fadeStart = Time.time + _timing.FinalTracker;
        // AI: Concurrent failure cancels siblings without a completion event.
        foreach (var task in new List<Task>(_overlayTasks.Keys))
        {
            if (task.State == TaskState.InProgress)
            {
                Retire(task);
            }
        }
        MissionOverlayPanel.SetActive(_overlayTasks.Count > 0);
    }

    private void Retire(Task task)
    {
        _overlayTasks[task].Dismiss();
        _overlayTasks.Remove(task);
        if (_ended && _overlayTasks.Count == 0)
        {
            MissionOverlayPanel.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        var dialogue = ConversationManager.Instance;
        var player = PlayerInteractor.Instance;
        _strip.Tick(_results, dialogue && dialogue.IsPresenting, player ? player.VisibleHint : null);
        _announcement.Tick(_countdown != null && _countdown.isActiveAndEnabled);
        if (!_ended || !MissionOverlayPanel.activeSelf || Time.time < _fadeStart)
        {
            return;
        }

        _tracker.alpha = 1f - NoticeTiming.Fade(Time.time - _fadeStart, _timing.TrackerFade);
        if (_tracker.alpha <= 0f)
        {
            MissionOverlayPanel.SetActive(false);
            ClearRows();
        }
    }

    private void OnDestroy()
    {
        _results.Clear();
        _strip?.Dispose();
        _announcement?.Dispose();
        Destroy(_gradient);
    }
}
