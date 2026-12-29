// AI: LoadingScreen presents a read-only loading bar and percentage for a new game or a saved session.
using UnityEngine;
using UnityEngine.UIElements;

namespace SaintAveline.UI
{
    public sealed class LoadingScreen : VisualElement
    {
        private readonly VisualElement _fill = new();
        private readonly Label _percentage = new();
        private readonly Label _slot = new() { enableRichText = false };

        private int _progress;

        public string SaveName
        {
            get => _slot.text;
            set => _slot.text = value ?? string.Empty;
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
            var caption = new Label("Loading");
            caption.AddToClassList("loading-caption");
            line.Add(caption);
            SaveName = saveName;
            _slot.AddToClassList("loading-slot");
            line.Add(_slot);
            _percentage.AddToClassList("loading-percent");
            line.Add(_percentage);

            var track = new VisualElement();
            track.AddToClassList("loading-track");
            _fill.AddToClassList("loading-fill");
            track.Add(_fill);
            card.Add(track);
            SetProgress(0);
        }

        public void ReportSceneProgress(float progress)
        {
            // AI: Scene activation can finish before the saved session is restored.
            int percent = Mathf.Min(99, Mathf.FloorToInt(progress * 100f));
            if (percent > _progress)
            {
                SetProgress(percent);
            }
        }

        public void SetProgress(int percent)
        {
            _progress = Mathf.Clamp(percent, 0, 100);
            _fill.style.width = Length.Percent(_progress);
            _percentage.text = $"{_progress}%";
        }
    }
}
