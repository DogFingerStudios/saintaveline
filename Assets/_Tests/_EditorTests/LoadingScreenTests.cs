// AI: Verify the loading layout presents bounded progress and a stable, animated plain-text caption.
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
        Assert.AreEqual("Loading... Saint Aveline", screen.Q<Label>(className: "loading-caption").text);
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
    public void ProgressUpdatesKeepTheSaveCaption()
    {
        var screen = new LoadingScreen("Pier");
        foreach (int percent in new[] { 0, 40, 40, 82, 100 })
        {
            screen.SetProgress(percent);
            Assert.AreEqual("Loading... Pier", screen.Q<Label>(className: "loading-caption").text);
            AssertProgress(screen, percent);
        }
    }

    [TestCase(0f, 0f)]
    [TestCase(.9f, .5f)]
    [TestCase(1.8f, 1f)]
    [TestCase(2.7f, .5f)]
    [TestCase(3.6f, 0f)]
    public void HighlightSweepsBothWays(float seconds, float expected)
    {
        Assert.AreEqual(expected, LoadingScreen.SweepPosition(seconds), .001f);
    }

    [Test]
    public void SaveNameIsLiteralText()
    {
        const string name = "<b>West Pier</b>";
        var screen = new LoadingScreen(name);
        var labels = screen.Query<Label>(className: "loading-caption").ToList();
        Assert.Greater(labels.Count, 1);
        foreach (var label in labels)
        {
            Assert.IsFalse(label.enableRichText);
            Assert.AreEqual($"Loading... {name}", label.text);
        }
    }

    private static void AssertProgress(LoadingScreen screen, int expected)
    {
        var fill = screen.Q(className: "loading-fill");
        var percentage = screen.Q<Label>(className: "loading-percent");
        Assert.AreEqual(Length.Percent(expected), fill.style.width.value);
        Assert.AreEqual($"{expected}%", percentage.text);
    }
}
