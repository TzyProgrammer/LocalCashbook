namespace LocalCashbook.Core.Rules;

public static class PasswordRules
{
    public const int MinimumLength = 10;

    /// <summary>For a single file. It can always be made again, and somebody else may have to type this one.</summary>
    public const int MinimumReportLength = 8;

    public static bool IsLongEnough(string? password) => password is { Length: >= MinimumLength };
}
