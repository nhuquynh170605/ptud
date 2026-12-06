using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Entities;

namespace QTKD.Api.Repositories;

public class ContractRepository(QtkdDbContext dbContext) : IContractRepository
{
    public async Task<IReadOnlyList<Contract>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Contract?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Contract?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ContractNoExistsAsync(
        string contractNo,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts.AnyAsync(
            c => c.ContractNo == contractNo && (!excludeId.HasValue || c.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task<Contract> AddAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        dbContext.Contracts.Add(contract);
        await dbContext.SaveChangesAsync(cancellationToken);
        return contract;
    }

    public async Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        dbContext.Contracts.Update(contract);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
