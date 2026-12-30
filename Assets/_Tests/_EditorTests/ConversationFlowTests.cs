// AI: Verify speech completion, branching, terminal lines and reply labels without a Unity scene.
using NUnit.Framework;

public sealed class ConversationFlowTests
{
    [Test]
    public void FlavaPopOpeningWaitsUntilAdvanceBeforeRevealingReplies()
    {
        Assert.AreEqual(LineOutcome.Wait, ConversationFlow.Resolve(3, false, false));
        Assert.AreEqual(LineOutcome.Choose, ConversationFlow.Resolve(3, false, true));
    }

    [Test]
    public void SingleContinuationsAndTerminalLinesAlsoWaitForAdvance()
    {
        Assert.AreEqual(LineOutcome.Wait, ConversationFlow.Resolve(1, true, false));
        Assert.AreEqual(LineOutcome.Wait, ConversationFlow.Resolve(0, false, false));
    }

    [Test]
    public void OnlyAnExplicitSingleLinkCanBypassChoice()
    {
        Assert.AreEqual(LineOutcome.Continue, ConversationFlow.Resolve(1, true, true));
        Assert.AreEqual(LineOutcome.Choose, ConversationFlow.Resolve(1, false, true));
        Assert.AreEqual(LineOutcome.Choose, ConversationFlow.Resolve(2, true, true));
        Assert.AreEqual(LineOutcome.Choose, ConversationFlow.Resolve(5, false, true));
    }

    [Test]
    public void CompletedTerminalLinesEndRegardlessOfAutoAdvance()
    {
        Assert.AreEqual(LineOutcome.End, ConversationFlow.Resolve(0, false, true));
        Assert.AreEqual(LineOutcome.End, ConversationFlow.Resolve(0, true, true));
    }

    [Test]
    public void OnlyBlankTitlesUseContinue()
    {
        Assert.AreEqual("Respond Respectfully", ConversationFlow.Label("Respond Respectfully"));
        Assert.AreEqual("Continue", ConversationFlow.Label("  "));
        Assert.AreEqual("Continue", ConversationFlow.Label(null));
    }
}
