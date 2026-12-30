// AI: Decide when a line finishes and whether to end, follow one link or request a reply.
internal enum LineOutcome
{
    Wait,
    End,
    Continue,
    Choose
}

internal static class ConversationFlow
{
    internal static string Label(string title) => string.IsNullOrWhiteSpace(title) ? "Continue" : title;

    internal static LineOutcome Resolve(int options, bool autoAdvance, bool advance)
    {
        if (!advance)
        {
            return LineOutcome.Wait;
        }

        return options switch
        {
            0 => LineOutcome.End,
            1 when autoAdvance => LineOutcome.Continue,
            _ => LineOutcome.Choose
        };
    }
}
