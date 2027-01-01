// AI: Check notification timing and result priority without constructing a canvas.
using NUnit.Framework;

public sealed class NoticeTimingTests
{
    private static NoticeClock Clock()
    {
        return new NoticeClock(new NoticeTiming
        {
            FadeIn = .5f,
            FadeOut = .5f,
            PageCrossfade = .5f,
            CharactersPerSecond = 10
        });
    }

    [Test]
    public void CrossfadeKeepsHeadingVisibleAndPausesBetweenPages()
    {
        var clock = Clock();
        clock.Start(new[] { "One", "Two" }, 1f, 0);
        clock.Advance(1.75f);
        Assert.AreEqual(1f, clock.Alpha);
        Assert.AreEqual(.5f, clock.Blend);
        clock.Advance(0);
        Assert.AreEqual(.5f, clock.Blend);
        Assert.AreEqual(0, clock.Page);
        clock.Advance(.25f);
        Assert.AreEqual(1, clock.Page);
        Assert.AreEqual(0f, clock.Blend);
        Assert.AreEqual(1f, clock.Alpha);
        clock.Advance(1.25f);
        Assert.AreEqual(.5f, clock.Alpha);
        clock.Advance(.25f);
        Assert.IsFalse(clock.Active);
    }

    [Test]
    public void EmptyMessageUsesMinimumHoldAndLongTextExtendsIt()
    {
        var clock = Clock();
        clock.Start(new[] { string.Empty }, 1f, 4);
        clock.Advance(1.5f);
        Assert.AreEqual(1f, clock.Alpha);
        clock.Advance(.5f);
        Assert.IsFalse(clock.Active);
        clock.Start(new[] { new string('a', 36) }, 1f, 4);
        clock.Advance(4.5f);
        Assert.AreEqual(1f, clock.Alpha);
        clock.Advance(.5f);
        Assert.IsFalse(clock.Active);
    }

    [Test]
    public void CancellationDiscardsPagesAndResetsTheNextNotice()
    {
        var clock = Clock();
        clock.Start(new[] { "Old", "Later" }, 1f, 0);
        clock.Advance(2.5f);
        clock.Cancel();
        clock.Advance(1);
        Assert.IsFalse(clock.Active);
        clock.Start(new[] { "New" }, 1f, 0);
        clock.Advance(.25f);
        Assert.AreEqual(0, clock.Page);
        Assert.AreEqual(.5f, clock.Alpha);
        Assert.AreEqual(6f, clock.Slide);
    }

    [Test]
    public void ZeroTransitionsAdvanceAcrossMultiplePages()
    {
        var clock = new NoticeClock(new NoticeTiming { FadeIn = 0, FadeOut = 0, PageCrossfade = 0 });
        clock.Start(new[] { "One", "Two", "Three" }, 1f, 0);
        clock.Advance(2.25f);
        Assert.AreEqual(2, clock.Page);
        Assert.AreEqual(1f, clock.Alpha);
        clock.Advance(.75f);
        Assert.IsFalse(clock.Active);
    }

    [Test]
    public void OnlyResolvedResultsAreVisibleAndSessionResetDropsBothBatches()
    {
        var results = new TaskResults();
        var first = new Task(null);
        var second = new Task(null);
        var final = new Task(null);
        results.Record(first);
        results.Record(second);
        Assert.IsNull(results.Next());
        results.Resolve();
        Assert.IsFalse(results.Record(first));
        results.Record(final);
        Assert.AreSame(first, results.Next());
        Assert.AreSame(second, results.Next());
        Assert.IsNull(results.Next());
        results.Resolve();
        var pending = new Task(null);
        results.Record(pending);
        results.Clear();
        results.Resolve();
        Assert.IsNull(results.Next());
        Assert.IsTrue(results.Record(pending));
    }
}
