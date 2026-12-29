// AI: Preview the gameplay loading screen at any percentage without starting a scene transition.
using SaintAveline.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class LoadingScreenPreview : EditorWindow
{
    [MenuItem("Tools/Saint Aveline/Preview Loading Screen")]
    private static void Open()
    {
        var window = GetWindow<LoadingScreenPreview>("Loading Screen");
        window.minSize = new Vector2(360, 300);
    }

    private void CreateGUI()
    {
        var viewport = new VisualElement();
        viewport.style.flexGrow = 1;
        rootVisualElement.Add(viewport);
        var screen = new LoadingScreen();
        viewport.Add(screen);

        var slider = new SliderInt("Preview progress (%)", 0, 100) { showInputField = true };
        slider.RegisterValueChangedCallback(evt => screen.SetProgress(evt.newValue));
        rootVisualElement.Add(slider);

        var nameField = new TextField("Save name") { maxLength = SaintAveline.Persistence.SaveMetadata.MaxNameLength };
        nameField.RegisterValueChangedCallback(evt => screen.SaveName = evt.newValue);
        rootVisualElement.Add(nameField);
    }
}
