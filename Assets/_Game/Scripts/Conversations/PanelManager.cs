// AI: Present the current voice and subtitle or a bottom-centered list of pooled replies.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PanelManager : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private TextMeshProUGUI _textField;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private GameObject _buttonPrefab;

    private const float _width = 1100f;
    private static readonly Vector2 _anchor = new Vector2(.5f, 0f);
    private RectTransform _rect;
    private ChoicePanel _replies;
    private float _lineWidth;

    private void Awake()
    {
        _rect = (RectTransform)_panel.transform;
        HudPanelStyle.Decorate(_panel.GetComponent<Image>());
        HudPanelStyle.Label(_textField, 34f, HudPanelStyle.Ivory);
        _textField.richText = true;
        var replies = HudPanelStyle.Image("Replies", transform, Color.clear);
        replies.gameObject.SetActive(false);
        _replies = new ChoicePanel(replies.gameObject, _buttonPrefab, rect => HudPanelStyle.Place(rect, _anchor), _width, _width);
        _panel.SetActive(false);
    }

    internal void ShowLine(string speaker, string text, AudioClip clip)
    {
        _panel.SetActive(true);
        // AI: TMP needs its active CanvasRenderer before creating the outline material.
        _textField.outlineColor = new Color32(0, 0, 0, 190);
        _textField.outlineWidth = .11f;
        string mint = ColorUtility.ToHtmlStringRGB(HudPanelStyle.Mint);
        _textField.text = $"<size=90%><color=#{mint}>{speaker.ToUpperInvariant()}</color></size>\n{text}";
        _lineWidth = 0f;
        ResizeLine();
        if (clip && _audioSource)
        {
            _audioSource.clip = clip;
            _audioSource.Play();
        }
    }

    internal void ResizeLine()
    {
        float width = Mathf.Min(_width, HudPanelStyle.Place(_rect, _anchor).x);
        if (Mathf.Approximately(width, _lineWidth))
        {
            return;
        }

        _lineWidth = width;
        float height = _textField.GetPreferredValues(_textField.text, Mathf.Max(1f, width - 60f), Mathf.Infinity).y;
        _rect.sizeDelta = new Vector2(width, Mathf.Ceil(height) + 32f);
    }

    internal void StopLine()
    {
        if (_audioSource)
        {
            _audioSource.Stop();
            _audioSource.clip = null;
        }

        _panel.SetActive(false);
    }

    internal void ShowReplies(IReadOnlyList<DialogNodeSO> options, Action<int> select)
    {
        _replies.Show(string.Empty, options.Count, i => ConversationFlow.Label(options[i].Title), _ => true, select);
    }

    internal void ProcessReplies()
    {
        _replies.ProcessInput();
    }

    internal void Hide()
    {
        StopLine();
        _replies.Hide();
    }
}
