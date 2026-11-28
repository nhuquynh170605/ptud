using QTKD.Api.DTOs.Customers;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class CustomerService(ICustomerRepository customerRepository) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var customers = await customerRepository.GetAllAsync(cancellationToken);
        return customers
            .Select(c => new CustomerResponseDto(
                c.Id,
                c.Name,
                c.TaxCode,
                c.Email,
                c.Phone,
                c.Address,
                c.Status,
                c.CreatedAt))
            .ToList();
    }
}
