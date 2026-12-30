// AI: Verify HUD choice navigation, disabled commands and selection reset between menus.
using NUnit.Framework;

public sealed class ChoiceSelectionTests
{
    [Test]
    public void NavigationSkipsDisabledRowsAndWraps()
    {
        var selection = new ChoiceSelection();
        selection.Bind(5, index => index == 1 || index == 4);
        Assert.AreEqual(1, selection.Index);
        selection.Move(-1);
        Assert.AreEqual(4, selection.Index);
        selection.Move(1);
        Assert.AreEqual(1, selection.Index);
    }

    [Test]
    public void InvalidPointerTargetsKeepTheCurrentChoice()
    {
        var selection = new ChoiceSelection();
        selection.Bind(6, index => index != 2);
        Assert.IsTrue(selection.Select(5));
        Assert.IsFalse(selection.Select(2));
        Assert.IsFalse(selection.Select(-1));
        Assert.IsFalse(selection.Select(6));
        Assert.AreEqual(5, selection.Index);
    }

    [Test]
    public void RebindingClearsTheOldChoice()
    {
        var selection = new ChoiceSelection();
        selection.Bind(5, _ => true);
        selection.Select(4);
        selection.Bind(1, _ => true);
        Assert.AreEqual(0, selection.Index);
        selection.Bind(0, _ => throw new System.IndexOutOfRangeException());
        selection.Move(-1);
        Assert.AreEqual(-1, selection.Index);
    }

    [Test]
    public void AllDisabledRowsCanBecomeAvailable()
    {
        int available = -1;
        var selection = new ChoiceSelection();
        selection.Bind(3, index => index == available);
        selection.Move(1);
        Assert.AreEqual(-1, selection.Index);
        available = 2;
        selection.Move(-1);
        Assert.AreEqual(2, selection.Index);
    }
}
