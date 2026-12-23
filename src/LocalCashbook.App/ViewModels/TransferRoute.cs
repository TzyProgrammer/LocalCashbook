using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App.ViewModels;

/// <summary>From one wallet to another, chosen in one go.</summary>
public sealed record TransferRoute(Wallet From, Wallet To)
{
    public string Text => LedgerStrings.Route(From.Name, To.Name);
}
