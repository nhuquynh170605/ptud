using QTKD.Api.DTOs.Contracts;
using QTKD.Api.Exceptions;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class ContractService(IContractRepository contractRepository) : IContractService
{
    public async Task<ContractResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await contractRepository.GetByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            throw new NotFoundException($"Contract with id {id} was not found.");
        }

        return new ContractResponseDto(
            contract.Id,
            contract.ContractNo,
            contract.CustomerId,
            contract.Customer?.Name ?? string.Empty,
            contract.StartDate,
            contract.EndDate,
            contract.Status,
            contract.ContentSummary,
            contract.AttachmentPath,
            contract.TotalValue,
            contract.CreatedAt,
            contract.SubmittedAt);
    }
}
