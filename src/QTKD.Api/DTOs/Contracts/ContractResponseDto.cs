namespace QTKD.Api.DTOs.Contracts;

public record ContractResponseDto(
    int Id,
    string ContractNo,
    int CustomerId,
    string CustomerName,
    DateTime StartDate,
    DateTime EndDate,
    string Status,
    string? ContentSummary,
    string? AttachmentPath,
    decimal TotalValue,
    DateTime CreatedAt,
    DateTime? SubmittedAt);
