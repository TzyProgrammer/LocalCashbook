namespace LocalCashbook.App.ViewModels;

public enum LockMode
{
    Password,

    /// <summary>The password is forgotten, so the owner types the recovery key.</summary>
    RecoveryKey,

    /// <summary>The recovery key was right, and a new password has to be chosen.</summary>
    NewPassword,
}
