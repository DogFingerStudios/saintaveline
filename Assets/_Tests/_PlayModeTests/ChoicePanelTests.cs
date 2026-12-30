// AI: Exercise the production menu and pooled buttons across frames in Editor Play Mode.
#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class ChoicePanelTests
{
    private GameObject _canvas;
    private RectTransform _panel;
    private ChoicePanel _choices;
    private bool _cursorVisible;

    [SetUp]
    public void SetUp()
    {
        _cursorVisible = Cursor.visible;
        _canvas = new GameObject("Test HUD", typeof(RectTransform), typeof(Canvas));
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var menus = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/UI/InteractMenus.prefab");
        var button = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Scripts/Interactions/InteractionButton.prefab");
        _panel = (RectTransform)Object.Instantiate(menus.transform.Find("ButtonPanel"), _canvas.transform, false);
        _choices = new ChoicePanel(_panel.gameObject, button, _ => new Vector2(340, 300), 490f);
    }

    [TearDown]
    public void TearDown()
    {
        Cursor.visible = _cursorVisible;
        Object.Destroy(_canvas);
    }

    private static void Click(Button button)
    {
        var pointer = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left
        };
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    [UnityTest]
    public IEnumerator KeyboardWrapsAndScrollsPastDisabledCommands()
    {
        int selected = -1;
        _choices.Show("An unusually long name for a resident of Saint Aveline", 12,
            i => "Command " + i + "\nSecond line", i => i != 11, i => selected = i);
        _choices.Submit();
        Assert.AreEqual(-1, selected);
        yield return null;
        _choices.Navigate(-1);
        Assert.LessOrEqual(_panel.rect.width, 340f);
        Assert.LessOrEqual(_panel.rect.height, 300f);
        Assert.Greater(_panel.GetComponentInChildren<ScrollRect>().content.anchoredPosition.y, 0f);
        _choices.Submit();
        Assert.AreEqual(10, selected);
    }

    [UnityTest]
    public IEnumerator MouseReusesRowsWithoutStaleCallbacks()
    {
        int selected = -1;
        _choices.Show("Son", 5, i => i.ToString(), _ => true, _ => Assert.Fail("Stale callback"));
        var buttons = _panel.GetComponentsInChildren<Button>();
        _choices.Hide();
        _choices.Show("Item", 2, i => i.ToString(), i => i == 1, i => selected = i);
        yield return null;
        Assert.AreEqual(2, _panel.GetComponentsInChildren<Button>().Length);
        Click(buttons[0]);
        Assert.AreEqual(-1, selected);
        Click(buttons[1]);
        Assert.AreEqual(1, selected);
    }

    [UnityTest]
    public IEnumerator ClickOverridesKeyboardHighlightAndCannotSubmitNewMenu()
    {
        int selected = -1;
        _choices.Show("FlavaPop", 2, i => i.ToString(), _ => true, index =>
        {
            Assert.AreEqual(0, index);
            _choices.Show("Next", 1, _ => "Continue", _ => true, i => selected = i);
        });
        yield return null;
        _choices.Navigate(1);
        Click(_panel.GetComponentsInChildren<Button>()[0]);
        _choices.Submit();
        Assert.AreEqual(-1, selected);
        yield return null;
        _choices.Submit();
        Assert.AreEqual(0, selected);
    }
}
#endif
