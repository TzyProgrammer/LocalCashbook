using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using LocalCashbook.Core.Reporting;

namespace LocalCashbook.App.Controls;

/// <summary>Writes a sentence in a text block, in which good and bad news have a colour of their own.</summary>
public static class Phrases
{
    public static readonly AttachedProperty<IReadOnlyList<Phrase>?> TextProperty =
        AvaloniaProperty.RegisterAttached<TextBlock, IReadOnlyList<Phrase>?>("Text", typeof(Phrases));

    static Phrases() => TextProperty.Changed.AddClassHandler<TextBlock>((block, _) => Write(block));

    public static IReadOnlyList<Phrase>? GetText(TextBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return block.GetValue(TextProperty);
    }

    public static void SetText(TextBlock block, IReadOnlyList<Phrase>? text)
    {
        ArgumentNullException.ThrowIfNull(block);
        block.SetValue(TextProperty, text);
    }

    private static void Write(TextBlock block)
    {
        var words = new InlineCollection();
        var phrases = GetText(block) ?? [];
        foreach (var phrase in phrases)
        {
            var run = new Run(phrase.Text);
            run.Classes.Set("better", phrase.Trend == Trend.Better);
            run.Classes.Set("worse", phrase.Trend == Trend.Worse);
            words.Add(run);
        }

        // A screen reader only knows the text of a block that has no parts.
        block.Inlines = words;
        AutomationProperties.SetName(block, string.Concat(phrases.Select(phrase => phrase.Text)));
    }
}
