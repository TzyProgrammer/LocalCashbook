using CommunityToolkit.Mvvm.ComponentModel;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.App.ViewModels;

/// <summary>A line on the page with wallets and categories. It is yellow while it is being written or changed.</summary>
public abstract partial class CatalogLineViewModel(string name) : ObservableObject
{
    public string Name { get; } = name;

    public string EditLabel => CatalogStrings.EditLabel(Name);

    /// <summary>Whether this line is not in the ledger yet.</summary>
    public abstract bool IsNew { get; }

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial string NameInput { get; set; } = name;

    /// <summary>Forgets what was typed.</summary>
    public virtual void Reset()
    {
        IsEditing = false;
        NameInput = Name;
    }
}

public sealed partial class WalletLineViewModel(Wallet? wallet) : CatalogLineViewModel(wallet?.Name ?? string.Empty)
{
    public Wallet? Wallet { get; } = wallet;

    public override bool IsNew => Wallet is null;

    public string Kind { get; } = wallet is null ? string.Empty : CommonStrings.WalletKind(wallet.Kind);

    public string OpeningBalance { get; } = AmountText.Format(wallet?.OpeningBalance ?? 0);

    public string Balance { get; } = AmountText.Format(wallet?.Balance ?? 0);

    public string CheckedOn { get; } = wallet?.CheckedOn is { } date ? DateText.DayAndMonth(date) : CatalogStrings.NeverChecked;

    [ObservableProperty]
    public partial WalletKind KindInput { get; set; } = wallet?.Kind ?? WalletKind.Bank;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BalancePreview))]
    public partial string OpeningInput { get; set; } = wallet is null ? string.Empty : AmountText.Format(wallet.OpeningBalance);

    /// <summary>Whole rupiah, zero when empty, or <see langword="null"/> when the text cannot be read.</summary>
    public long? Opening => AmountText.Parse(OpeningInput);

    /// <summary>The balance as it would be after saving.</summary>
    public string BalancePreview => AmountText.Format((Wallet?.Balance ?? 0) - (Wallet?.OpeningBalance ?? 0) + (Opening ?? 0));

    public override void Reset()
    {
        base.Reset();
        KindInput = Wallet?.Kind ?? WalletKind.Bank;
        OpeningInput = OpeningBalance;
    }

    public NewWallet ToWallet() => new(NameInput, KindInput, Opening ?? 0);
}

public sealed class CategoryLineViewModel(Category? category, EntryType type) : CatalogLineViewModel(category?.Name ?? string.Empty)
{
    public Category? Category { get; } = category;

    public EntryType Type { get; } = type;

    public override bool IsNew => Category is null;

    public bool IsArchived => Category is { Archived: true };

    public bool IsSystem => Category is { IsSystem: true };

    public bool CanEdit => Category is { IsSystem: false, Archived: false };

    public string Usage { get; } = category switch
    {
        null => string.Empty,
        { Archived: true } => CatalogStrings.Archived,
        _ => CatalogStrings.Used(category.UseCount),
    };
}
