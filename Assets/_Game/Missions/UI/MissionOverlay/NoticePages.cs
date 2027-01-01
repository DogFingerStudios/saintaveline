// AI: Use TextMeshPro line boundaries and two reusable labels to crossfade body text.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

internal sealed class NoticePages
{
    private readonly TextMeshProUGUI _body;
    private readonly TextMeshProUGUI _next;
    private readonly CanvasGroup _group;
    private readonly NoticeClock _clock;
    private string _source;
    private string[] _pages;
    private float _minimum;
    private int _titleLength;
    private float _width;
    private float _height;
    private int _shown;

    public float Slide => _clock.Slide;
    public bool HasMessage => _body.gameObject.activeSelf;

    public NoticePages(NoticeTiming timing, CanvasGroup group, TextMeshProUGUI body, TextMeshProUGUI next)
    {
        _clock = new NoticeClock(timing);
        _group = group;
        _body = body;
        _next = next;
        _next.gameObject.SetActive(false);
    }

    public void Show(string text, float minimum, string title)
    {
        _source = string.IsNullOrWhiteSpace(text) ? string.Empty : text;
        _minimum = minimum;
        _titleLength = title?.Length ?? 0;
        _width = 0;
        _body.text = _source;
        _body.gameObject.SetActive(_source.Length > 0);
        _next.gameObject.SetActive(false);
        _group.alpha = 0;
    }

    public void Cancel()
    {
        _clock.Cancel();
        _source = string.Empty;
        _pages = Array.Empty<string>();
        _group.gameObject.SetActive(false);
    }

    public float Measure(float width)
    {
        if (_width == width)
        {
            return _height;
        }
        _width = width;
        _height = 0;
        _pages = HasMessage ? Wrap(width) : new[] { string.Empty };
        _clock.Start(_pages, _minimum, _titleLength);
        _shown = -1;
        return _height;
    }

    private string[] Wrap(float width)
    {
        _body.text = _source;
        _body.rectTransform.sizeDelta = new Vector2(width, 1000);
        _body.ForceMeshUpdate();
        var info = _body.textInfo;
        var pages = new List<string>();
        int start = 0;
        for (int line = 4; line < info.lineCount; line += 4)
        {
            int end = info.characterInfo[info.lineInfo[line].firstCharacterIndex].index;
            pages.Add(_source.Substring(start, end - start).TrimEnd());
            start = end;
        }
        pages.Add(_source.Substring(start).TrimEnd());
        foreach (var page in pages)
        {
            _height = Mathf.Max(_height, _body.GetPreferredValues(page, width, Mathf.Infinity).y);
        }
        return pages.ToArray();
    }

    public bool Advance(float delta)
    {
        _clock.Advance(delta);
        if (!_clock.Active)
        {
            return false;
        }
        _group.alpha = _clock.Alpha;
        if (_shown != _clock.Page)
        {
            _shown = _clock.Page;
            _body.text = _pages[_shown];
            _next.gameObject.SetActive(_shown + 1 < _pages.Length);
            if (_next.gameObject.activeSelf)
            {
                _next.text = _pages[_shown + 1];
                var rect = _next.rectTransform;
                var source = _body.rectTransform;
                rect.anchorMin = source.anchorMin;
                rect.anchorMax = source.anchorMax;
                rect.pivot = source.pivot;
                rect.sizeDelta = source.sizeDelta;
                rect.anchoredPosition = source.anchoredPosition;
            }
        }
        _body.alpha = 1f - _clock.Blend;
        _next.alpha = _clock.Blend;
        return true;
    }
}
