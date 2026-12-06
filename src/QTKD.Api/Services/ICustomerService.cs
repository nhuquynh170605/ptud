using QTKD.Api.DTOs.Customers;

namespace QTKD.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> CreateAsync(CreateCustomerRequestDto request, CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> UpdateAsync(int id, UpdateCustomerRequestDto request, CancellationToken cancellationToken = default);
}
