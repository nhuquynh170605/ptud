using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Entities;

namespace QTKD.Api.Repositories;

public class ContractRepository(QtkdDbContext dbContext) : IContractRepository
{
    public async Task<Contract?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .AsNoTracking()
            .Include(c => c.Customer)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }
}
