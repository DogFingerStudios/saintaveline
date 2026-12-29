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
    public void RepeatedOrLowerProgressKeepsTheCurrentDisplay()
    {
        var screen = new LoadingScreen("Downtown");
        screen.SetProgress(62);
        AssertProgress(screen, 62);
        screen.SetProgress(40);
        AssertProgress(screen, 62);
        screen.SetProgress(62);
        AssertProgress(screen, 62);
        screen.SetProgress(100);
        screen.SetProgress(90);
        AssertProgress(screen, 100);
        Assert.AreEqual("Downtown", screen.SaveName);
    }

    [Test]
    public void TileCountChangesEvenWhenPercentageDoesNot()
    {
        var screen = new LoadingScreen("Pier");
        screen.SetNavigationProgress(0, 144, 40);
        screen.SetNavigationProgress(1, 144, 40);
        Assert.AreEqual("Navigation 1 / 144", screen.Q<Label>(className: "loading-caption").text);
        Assert.AreEqual("Pier", screen.SaveName);
        AssertProgress(screen, 40);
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
