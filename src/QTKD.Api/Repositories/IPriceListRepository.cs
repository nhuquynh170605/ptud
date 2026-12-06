using QTKD.Api.Entities;

namespace QTKD.Api.Repositories;

public interface IPriceListRepository
{
    Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PriceList?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<PriceList> AddPriceListAsync(PriceList priceList, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PriceItem>> GetItemsByPriceListIdAsync(int priceListId, CancellationToken cancellationToken = default);
    Task<bool> ServiceCodeExistsAsync(int priceListId, string serviceCode, CancellationToken cancellationToken = default);
    Task<PriceItem> AddPriceItemAsync(PriceItem item, CancellationToken cancellationToken = default);
}
