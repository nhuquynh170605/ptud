using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Entities;

namespace QTKD.Api.Repositories;

public class PriceListRepository(QtkdDbContext dbContext) : IPriceListRepository
{
    public async Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceLists
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PriceList?> GetByIdWithItemsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceLists
            .AsNoTracking()
            .Include(p => p.Items.OrderBy(i => i.Id))
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceLists.AnyAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<PriceList> AddPriceListAsync(PriceList priceList, CancellationToken cancellationToken = default)
    {
        dbContext.PriceLists.Add(priceList);
        await dbContext.SaveChangesAsync(cancellationToken);
        return priceList;
    }

    public async Task<IReadOnlyList<PriceItem>> GetItemsByPriceListIdAsync(
        int priceListId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceItems
            .AsNoTracking()
            .Where(i => i.PriceListId == priceListId)
            .OrderBy(i => i.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ServiceCodeExistsAsync(
        int priceListId,
        string serviceCode,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceItems.AnyAsync(
            i => i.PriceListId == priceListId && i.ServiceCode == serviceCode,
            cancellationToken);
    }

    public async Task<PriceItem> AddPriceItemAsync(PriceItem item, CancellationToken cancellationToken = default)
    {
        dbContext.PriceItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }
}
