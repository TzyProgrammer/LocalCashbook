namespace LocalCashbook.Core.Contracts;

public enum UnlockResult
{
    /// <summary>The password or the recovery key is right.</summary>
    Success,

    /// <summary>The password or the recovery key is wrong.</summary>
    WrongSecret,

    /// <summary>Wait for <see cref="IVault.RetryAfter"/> before trying again.</summary>
    TooManyAttempts,

    /// <summary>The files are damaged, incomplete, or held by another program, whatever the password is.</summary>
    Unreadable,

    /// <summary>The data was written by a newer version of the application.</summary>
    NewerVersion,
}
