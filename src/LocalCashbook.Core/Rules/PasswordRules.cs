namespace LocalCashbook.Core.Rules;

public static class PasswordRules
{
    public const int MinimumLength = 10;

    public static bool IsLongEnough(string? password) => password is { Length: >= MinimumLength };
}
