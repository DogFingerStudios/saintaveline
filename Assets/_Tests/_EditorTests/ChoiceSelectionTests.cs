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

    [Test]
    public void OpeningInputAndDuplicateConfirmationsAreIgnored()
    {
        var selection = new ChoiceSelection();
        int calls = 0;
        selection.Bind(2, _ => true, index =>
        {
            calls++;
            Assert.AreEqual(1, index);
            selection.Confirm(0, 11);
        }, 10);
        selection.Confirm(0, 10);
        selection.Select(1);
        selection.Confirm(selection.Index, 11);
        selection.Confirm(0, 11);
        selection.Confirm(0, 12);
        Assert.AreEqual(1, calls);
    }

    [Test]
    public void ReboundMenuRequiresFreshInput()
    {
        var selection = new ChoiceSelection();
        int reply = -1;
        selection.Bind(1, _ => true, _ =>
        {
            selection.Bind(2, i => true, i => reply = i, 21);
        }, 20);
        selection.Confirm(0, 21);
        selection.Confirm(0, 21);
        Assert.AreEqual(-1, reply);
        selection.Confirm(1, 22);
        Assert.AreEqual(1, reply);
    }

    [Test]
    public void DisabledAndClosedRowsCannotDispatch()
    {
        var selection = new ChoiceSelection();
        bool enabled = true;
        int calls = 0;
        selection.Bind(2, index => index == 1 || enabled, _ => calls++, 10);
        enabled = false;
        selection.Confirm(0, 11);
        Assert.AreEqual(0, calls);
        selection.Move(1);
        selection.Confirm(selection.Index, 12);
        Assert.AreEqual(1, calls);
        selection.Bind(1, _ => true, _ => calls++, 13);
        selection.Bind(0, null);
        selection.Confirm(0, 14);
        Assert.AreEqual(1, calls);
    }
}
