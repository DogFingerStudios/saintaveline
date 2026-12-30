// AI: LoadingScreen animates a stable caption above the progress bar for a new game or a saved session.
using UnityEngine;
using UnityEngine.UIElements;

namespace SaintAveline.UI
{
    public sealed class LoadingScreen : VisualElement
    {
        private readonly VisualElement _fill = new();
        private readonly Label _percentage = new();
        private int _progress = -1;

        public string SaveName { get; }

        // AI: Slide nested highlights over stationary text without parsing markup or rebuilding strings each frame.
        private sealed class Caption : VisualElement
        {
            private readonly Label _text;
            private readonly VisualElement _sweep = new();
            private readonly double _start = Time.realtimeSinceStartupAsDouble;

            public Caption(string text)
            {
                AddToClassList("loading-caption-frame");
                _text = new Label(text)
                {
                    enableRichText = false
                };
                _text.AddToClassList("loading-caption");
                Add(_text);

                _sweep.AddToClassList("loading-sweep");
                Add(_sweep);
                for (int i = 1; i <= 5; i++)
                {
                    AddBand(text, 108f - i * 17f, Color.Lerp(HudPanelStyle.Mint, Color.white, i / 5f));
                }
                schedule.Execute(UpdateSweep).Every(16);
            }

            private void AddBand(string text, float width, Color color)
            {
                var clip = new VisualElement();
                clip.AddToClassList("loading-band");
                clip.style.width = width;
                clip.style.left = -width * .5f;
                var highlight = new Label(text)
                {
                    enableRichText = false
                };
                highlight.AddToClassList("loading-caption");
                highlight.style.color = color;
                highlight.style.position = Position.Absolute;
                highlight.style.left = width * .5f;
                highlight.style.top = 0;
                clip.Add(highlight);
                _sweep.Add(clip);
                _text.RegisterCallback<GeometryChangedEvent>(evt => highlight.style.width = evt.newRect.width);
            }

            private void UpdateSweep()
            {
                float elapsed = (float)(Time.realtimeSinceStartupAsDouble - _start);
                float x = SweepPosition(elapsed) * _text.layout.width;
                _sweep.style.translate = new Translate(x, 0);
                for (int i = 0; i < _sweep.childCount; i++)
                {
                    _sweep[i][0].style.translate = new Translate(-x, 0);
                }
            }
        }

        internal static float SweepPosition(float seconds)
        {
            return .5f - .5f * Mathf.Cos(seconds * Mathf.PI / 1.8f);
        }

        public LoadingScreen(string saveName = null)
        {
            styleSheets.Add(Resources.Load<StyleSheet>("SaveGameDialog"));
            styleSheets.Add(Resources.Load<StyleSheet>("LoadingScreen"));
            AddToClassList("loading-screen");

            var title = new Label("SAINT AVELINE");
            title.AddToClassList("loading-title");
            Add(title);

            var card = new VisualElement();
            card.AddToClassList("save-card");
            card.AddToClassList("loading-card");
            Add(card);

            var line = new VisualElement();
            line.AddToClassList("save-line");
            card.Add(line);
            SaveName = saveName ?? string.Empty;
            string name = string.IsNullOrWhiteSpace(SaveName) ? "Saint Aveline" : SaveName;
            line.Add(new Caption($"Loading... {name}"));
            _percentage.AddToClassList("loading-percent");
            line.Add(_percentage);

            var track = new VisualElement();
            track.AddToClassList("loading-track");
            _fill.AddToClassList("loading-fill");
            track.Add(_fill);
            card.Add(track);
            SetProgress(0);
        }

        public void SetProgress(int percent)
        {
            int value = Mathf.Clamp(percent, 0, 100);
            if (value <= _progress)
            {
                return;
            }
            _progress = value;
            _fill.style.width = Length.Percent(_progress);
            _percentage.text = $"{_progress}%";
        }
    }
}
