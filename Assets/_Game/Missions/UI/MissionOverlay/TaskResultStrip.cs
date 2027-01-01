// AI: Display one objective result at a time above active interaction hints.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal sealed class TaskResultStrip : IDisposable
{
    private readonly RectTransform _panel;
    private readonly CanvasGroup _group;
    private readonly TextMeshProUGUI _status;
    private readonly TextMeshProUGUI _name;
    private readonly TextMeshProUGUI _message;
    private readonly RectTransform _check;
    private readonly RectTransform _cross;
    private readonly RectTransform _divider;
    private readonly NoticeTiming _timing;
    private readonly NoticePages _pages;
    private Task _current;
    private float _width;

    public TaskResultStrip(RectTransform canvas, NoticeTiming timing = null)
    {
        var image = HudPanelStyle.Image("Task result", canvas, new Color32(9, 32, 30, 235));
        _panel = image.rectTransform;
        _group = image.gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        _status = MissionOverlayController.CreateLabel(_panel, "Status", 20);
        _status.characterSpacing = 7f;
        _check = TaskLabelController.ResultIcon(_panel, true);
        _cross = TaskLabelController.ResultIcon(_panel, false);
        _divider = HudPanelStyle.Image("Divider", _panel, HudPanelStyle.Border).rectTransform;
        _name = MissionOverlayController.CreateLabel(_panel, "Task name", 25);
        _message = MissionOverlayController.CreateLabel(_panel, "Message", 21);
        var next = MissionOverlayController.CreateLabel(_panel, "Next page", 21);
        _message.fontStyle = next.fontStyle = FontStyles.Normal;
        _timing = timing ?? new NoticeTiming();
        _pages = new NoticePages(_timing, _group, _message, next);
        Hide();
    }

    public void Hide()
    {
        _pages.Cancel();
        _current = null;
    }

    public void Tick(TaskResults results, bool dialogue, RectTransform hint)
    {
        if (dialogue)
        {
            _panel.gameObject.SetActive(false);
            return;
        }

        if (_current == null)
        {
            var task = results.Next();
            if (task == null)
            {
                return;
            }
            Show(task);
        }

        _panel.gameObject.SetActive(true);
        var canvas = (RectTransform)_panel.parent;
        var safe = HudPanelStyle.SafeBounds(canvas);
        float width = Mathf.Min(880, safe.width * .57f);
        if (_width != width)
        {
            Layout(width);
        }

        if (!_pages.Advance(Time.deltaTime))
        {
            Hide();
            return;
        }

        var position = new Vector2(safe.center.x - canvas.rect.center.x, safe.yMin - canvas.rect.yMin + 42 - _pages.Slide);
        if (hint != null)
        {
            var low = canvas.InverseTransformPoint(hint.TransformPoint(hint.rect.min));
            var high = canvas.InverseTransformPoint(hint.TransformPoint(hint.rect.max));
            var bounds = new Rect(safe.center.x - width / 2, safe.yMin + 42 - _pages.Slide, width, _panel.rect.height);
            if (bounds.Overlaps(Rect.MinMaxRect(low.x, low.y, high.x, high.y)))
            {
                position.y = high.y - canvas.rect.yMin + 16;
            }
        }
        if (_panel.anchoredPosition != position)
        {
            _panel.anchoredPosition = position;
        }
    }

    private void Show(Task task)
    {
        bool success = task.State == TaskState.Completed;
        _current = task;
        _width = 0;
        _status.text = success ? "TASK COMPLETE" : "TASK FAILED";
        _status.color = success ? HudPanelStyle.Mint : HudPanelStyle.Coral;
        _check.gameObject.SetActive(success);
        _cross.gameObject.SetActive(!success);
        _name.text = task.Name;
    }

    private void Layout(float width)
    {
        _width = width;
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(.5f, 0);
        float split = 74 + _status.GetPreferredValues(_status.text).x;
        float textWidth = Mathf.Max(1, width - split - 42);
        float nameHeight = _name.GetPreferredValues(_name.text, textWidth, Mathf.Infinity).y;
        bool success = _current.State == TaskState.Completed;
        string message = success ? _current.SuccessMessage : _current.FailureMessage;
        // AI: Exceptionally long names join the paginated text instead of displacing it.
        bool separateName = nameHeight <= 100f;
        _name.gameObject.SetActive(separateName);
        if (!separateName)
        {
            message = (_current.Name + "\n" + message).TrimEnd();
            nameHeight = 0;
        }
        _pages.Show(message, success ? _timing.TaskComplete : _timing.TaskFailed,
            separateName ? _current.Name : string.Empty);
        float messageHeight = _pages.Measure(textWidth) + (_pages.HasMessage ? 4 : 0);
        float height = Mathf.Max(36, nameHeight + messageHeight);
        _panel.sizeDelta = new Vector2(width, height + 28);
        _check.anchoredPosition = _cross.anchoredPosition = new Vector2(31, 0);
        Place(_status.rectTransform, 56, 0, split - 66, height);
        Place(_divider, split, 0, 2, height);
        Place(_name.rectTransform, split + 20, messageHeight / 2, textWidth, nameHeight);
        Place(_message.rectTransform, split + 20, -nameHeight / 2 - 2, textWidth, messageHeight);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public void Dispose()
    {
        if (_panel != null)
        {
            Object.Destroy(_panel.gameObject);
        }
    }
}
