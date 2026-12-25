using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Metadata;

namespace LocalCashbook.App.Controls;

/// <summary>
/// Makes a new view for every screen. The standard template keeps the old view for the next screen of the same kind, and
/// that one would still have the texts of another language.
/// </summary>
public sealed class ViewTemplate : ITypedDataTemplate
{
    [DataType]
    public Type? DataType { get; set; }

    [Content]
    [TemplateContent]
    public object? Content { get; set; }

    public bool Match(object? data) => DataType?.IsInstanceOfType(data) == true;

    public Control? Build(object? param) => TemplateContent.Load(Content)?.Result;
}
