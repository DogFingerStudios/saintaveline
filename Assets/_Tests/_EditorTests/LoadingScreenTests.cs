// AI: Verify the loading layout presents a bounded percentage and treats save names as plain text.
using NUnit.Framework;
using SaintAveline.UI;
using UnityEngine.UIElements;

public sealed class LoadingScreenTests
{
    [Test]
    public void NewGameStartsEmpty()
    {
        var screen = new LoadingScreen();
        Assert.IsEmpty(screen.SaveName);
        AssertProgress(screen, 0);
    }

    [TestCase(-1, 0)]
    [TestCase(50, 50)]
    [TestCase(100, 100)]
    [TestCase(101, 100)]
    public void BarAndLabelShowTheSamePercentage(int input, int expected)
    {
        var screen = new LoadingScreen();
        screen.SetProgress(input);
        AssertProgress(screen, expected);
    }

    [Test]
    public void SceneProgressNeverRegressesOrFinishesBeforeSessionReadiness()
    {
        var screen = new LoadingScreen("Downtown");
        screen.ReportSceneProgress(0.625f);
        AssertProgress(screen, 62);
        screen.ReportSceneProgress(0.4f);
        AssertProgress(screen, 62);
        screen.ReportSceneProgress(1f);
        AssertProgress(screen, 99);
        screen.SetProgress(100);
        screen.ReportSceneProgress(0.9f);
        AssertProgress(screen, 100);
        Assert.AreEqual("Downtown", screen.SaveName);
    }

    [Test]
    public void SaveNameIsLiteralText()
    {
        const string name = "<b>West Pier</b>";
        var screen = new LoadingScreen(name);
        var label = screen.Q<Label>(className: "loading-slot");
        Assert.IsFalse(label.enableRichText);
        Assert.AreEqual(name, label.text);
    }

    private static void AssertProgress(LoadingScreen screen, int expected)
    {
        var fill = screen.Q(className: "loading-fill");
        var percentage = screen.Q<Label>(className: "loading-percent");
        Assert.AreEqual(Length.Percent(expected), fill.style.width.value);
        Assert.AreEqual($"{expected}%", percentage.text);
    }
}
