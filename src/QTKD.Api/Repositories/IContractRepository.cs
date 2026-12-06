using QTKD.Api.Entities;

namespace QTKD.Api.Repositories;

public interface IContractRepository
{
    Task<IReadOnlyList<Contract>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Contract?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Contract?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ContractNoExistsAsync(string contractNo, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<Contract> AddAsync(Contract contract, CancellationToken cancellationToken = default);
    Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default);
}
