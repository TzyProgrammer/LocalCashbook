namespace LocalCashbook.Core.Reporting;

/// <summary>Whether a change is good news for the owner. More income is, and more expenses are not.</summary>
public enum Trend
{
    None,
    Better,
    Worse,
}

/// <summary>A part of a sentence. News gets a colour of its own, on the screen as well as on paper.</summary>
public sealed record Phrase(string Text, Trend Trend = Trend.None);
