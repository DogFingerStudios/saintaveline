#nullable enable

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItemHelper : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public Image? Thumbnail = null;
    public TextMeshProUGUI ShortcutText = null!;
    public TextMeshProUGUI ItemName = null!;
    public GameObject ShortcutObj = null!;

    private ItemEntity? _itemEntity = null;
    public ItemEntity? ItemEntity { get => _itemEntity; set => _itemEntity = value; }

    private RectTransform? _ghost;
    private ScrollRect _scroll = null!;
    private bool _scrolling;

    public void UpdateShortcut()
    {
        int index = transform.GetSiblingIndex();
        ShortcutText.text = index < 10 ? ((index + 1) % 10).ToString() : "";
    }

    public void OnBeginDrag(PointerEventData data)
    {
        _scroll = GetComponentInParent<ScrollRect>();
        _scroll.StopMovement();
        _scrolling = ItemEntity == null;
        if (_scrolling)
        {
            _scroll.OnBeginDrag(data);
            return;
        }

        data.eligibleForClick = false;
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        _ghost = Instantiate((RectTransform)transform, canvas.transform, false);
        _ghost.anchorMin = _ghost.anchorMax = _ghost.pivot = Vector2.one * 0.5f;
        _ghost.sizeDelta = ((RectTransform)transform).rect.size;
        var group = _ghost.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0.8f;
        _ghost.GetComponent<InventoryItemHelper>().ShortcutText.text = "";
        OnDrag(data);
        StartCoroutine(ScrollAtEdge());
    }

    public void OnDrag(PointerEventData data)
    {
        if (_scrolling)
        {
            _scroll.OnDrag(data);
        }
        else if (_ghost != null)
        {
            _ghost.position = data.position;
        }
    }

    private System.Collections.IEnumerator ScrollAtEdge()
    {
        while (_ghost != null)
        {
            ScrollTowardPointer(_ghost.position);
            yield return null;
        }
    }

    private void ScrollTowardPointer(Vector2 pointer)
    {

        // AI: Keep scrolling even if the pointer rests at the viewport edge.
        var view = _scroll.viewport;
        float range = _scroll.content.rect.height - view.rect.height;
        if (range > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(view, pointer, null, out var point))
        {
            int direction = point.y > view.rect.yMax - 34 ? 1 : point.y < view.rect.yMin + 34 ? -1 : 0;
            if (direction != 0)
            {
                _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition + direction * 500f * Time.unscaledDeltaTime / range);
            }
        }
    }

    public void OnDrop(PointerEventData data)
    {
        var source = data.pointerDrag?.GetComponent<InventoryItemHelper>();
        if (source != null && source._ghost != null && source != this && source.transform.parent == transform.parent)
        {
            InventoryUI.Instance.SwapSlots(source, this);
        }
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (_scrolling)
        {
            _scroll.OnEndDrag(data);
            _scrolling = false;
        }
        CancelDrag();
    }

    public void CancelDrag()
    {
        if (_ghost != null)
        {
            Destroy(_ghost.gameObject);
            _ghost = null;
        }
    }
}
