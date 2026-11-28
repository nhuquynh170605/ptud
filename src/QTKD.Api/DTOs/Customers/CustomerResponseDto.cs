namespace QTKD.Api.DTOs.Customers;

public record CustomerResponseDto(
    int Id,
    string Name,
    string? TaxCode,
    string? Email,
    string? Phone,
    string? Address,
    string Status,
    DateTime CreatedAt);
