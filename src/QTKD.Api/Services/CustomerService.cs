using QTKD.Api.Domain;
using QTKD.Api.DTOs.Customers;
using QTKD.Api.Entities;
using QTKD.Api.Exceptions;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class CustomerService(ICustomerRepository customerRepository) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var customers = await customerRepository.GetAllAsync(cancellationToken);
        return customers.Select(MapToDto).ToList();
    }

    public async Task<CustomerResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer with id {id} was not found.");

        return MapToDto(customer);
    }

    public async Task<CustomerResponseDto> CreateAsync(
        CreateCustomerRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateCustomerFields(request.Name, request.TaxCode, request.Email, request.Phone, request.Address, request.Status);

        var status = string.IsNullOrWhiteSpace(request.Status)
            ? CustomerStatuses.Active
            : request.Status.Trim();

        var customer = new Customer
        {
            Name = request.Name.Trim(),
            TaxCode = request.TaxCode?.Trim(),
            Email = request.Email?.Trim(),
            Phone = request.Phone?.Trim(),
            Address = request.Address?.Trim(),
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        var created = await customerRepository.AddAsync(customer, cancellationToken);
        return MapToDto(created);
    }

    public async Task<CustomerResponseDto> UpdateAsync(
        int id,
        UpdateCustomerRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer with id {id} was not found.");

        ValidateCustomerFields(request.Name, request.TaxCode, request.Email, request.Phone, request.Address, request.Status);

        customer.Name = request.Name.Trim();
        customer.TaxCode = request.TaxCode?.Trim();
        customer.Email = request.Email?.Trim();
        customer.Phone = request.Phone?.Trim();
        customer.Address = request.Address?.Trim();

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            customer.Status = request.Status.Trim();
        }

        await customerRepository.UpdateAsync(customer, cancellationToken);
        return MapToDto(customer);
    }

    private static void ValidateCustomerFields(
        string? name,
        string? taxCode,
        string? email,
        string? phone,
        string? address,
        string? status)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new BusinessRuleException("Customer Name is required.", "CUSTOMER_NAME_REQUIRED");
        }

        if (name.Trim().Length > 200)
        {
            throw new BusinessRuleException("Customer Name must not exceed 200 characters.", "CUSTOMER_NAME_TOO_LONG");
        }

        if (taxCode is not null && taxCode.Trim().Length > 50)
        {
            throw new BusinessRuleException("TaxCode must not exceed 50 characters.", "CUSTOMER_TAXCODE_TOO_LONG");
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            var trimmedEmail = email.Trim();
            if (trimmedEmail.Length > 200 || !trimmedEmail.Contains('@') || !trimmedEmail.Contains('.'))
            {
                throw new BusinessRuleException("Customer Email is invalid.", "CUSTOMER_EMAIL_INVALID");
            }
        }

        if (phone is not null && phone.Trim().Length > 50)
        {
            throw new BusinessRuleException("Phone must not exceed 50 characters.", "CUSTOMER_PHONE_TOO_LONG");
        }

        if (address is not null && address.Trim().Length > 500)
        {
            throw new BusinessRuleException("Address must not exceed 500 characters.", "CUSTOMER_ADDRESS_TOO_LONG");
        }

        if (!string.IsNullOrWhiteSpace(status) && !CustomerStatuses.Allowed.Contains(status.Trim()))
        {
            throw new BusinessRuleException(
                $"Invalid customer status '{status}'. Allowed values: {string.Join(", ", CustomerStatuses.Allowed)}.",
                "CUSTOMER_STATUS_INVALID");
        }
    }

    private static CustomerResponseDto MapToDto(Customer c) =>
        new(c.Id, c.Name, c.TaxCode, c.Email, c.Phone, c.Address, c.Status, c.CreatedAt);
}
