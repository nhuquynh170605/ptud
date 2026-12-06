namespace QTKD.Api.DTOs.Customers;

public record UpdateCustomerRequestDto(
    string Name,
    string? TaxCode,
    string? Email,
    string? Phone,
    string? Address,
    string? Status = null);
