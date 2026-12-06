namespace QTKD.Api.DTOs.Contracts;

public record CreateContractRequestDto(
    string ContractNo,
    int CustomerId,
    DateTime StartDate,
    DateTime EndDate,
    string? ContentSummary,
    string? AttachmentPath,
    decimal TotalValue,
    string? Status = null);

public record UpdateContractRequestDto(
    string ContractNo,
    int CustomerId,
    DateTime StartDate,
    DateTime EndDate,
    string? ContentSummary,
    string? AttachmentPath,
    decimal TotalValue,
    string? Status = null);
