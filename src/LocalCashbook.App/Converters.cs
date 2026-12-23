using Avalonia.Data.Converters;
using LocalCashbook.Core.Contracts;

namespace LocalCashbook.App;

internal static class Converters
{
    public static readonly FuncValueConverter<WalletKind, string> WalletKindText = new(CommonStrings.WalletKind);
}
