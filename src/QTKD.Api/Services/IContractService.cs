using QTKD.Api.DTOs.Contracts;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<IReadOnlyList<ContractResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ContractResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ContractResponseDto> CreateAsync(CreateContractRequestDto request, CancellationToken cancellationToken = default);
    Task<ContractResponseDto> UpdateAsync(int id, UpdateContractRequestDto request, CancellationToken cancellationToken = default);
    Task<ContractResponseDto> SubmitAsync(int id, CancellationToken cancellationToken = default);
}
