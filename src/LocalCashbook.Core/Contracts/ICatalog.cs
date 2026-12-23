namespace LocalCashbook.Core.Contracts;

/// <summary>Wallets and categories.</summary>
public interface ICatalog
{
    Task<IReadOnlyList<Wallet>> GetWalletsAsync();

    Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived);
}
