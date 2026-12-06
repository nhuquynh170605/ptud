using QTKD.Api.Domain;
using QTKD.Api.DTOs.Contracts;
using QTKD.Api.Entities;
using QTKD.Api.Exceptions;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class ContractService(
    IContractRepository contractRepository,
    ICustomerRepository customerRepository) : IContractService
{
    public async Task<IReadOnlyList<ContractResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var contracts = await contractRepository.GetAllAsync(cancellationToken);
        return contracts.Select(MapToDto).ToList();
    }

    public async Task<ContractResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await contractRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Contract with id {id} was not found.");

        return MapToDto(contract);
    }

    public async Task<ContractResponseDto> CreateAsync(
        CreateContractRequestDto request,
        CancellationToken cancellationToken = default)
    {
        // CTR-03: New contracts must start in Draft; cannot be created directly as Approved.
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            !string.Equals(request.Status.Trim(), ContractStatuses.Draft, StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                $"New contract must start in '{ContractStatuses.Draft}' status. Cannot set status to '{request.Status}' (CTR-03).",
                "CTR-03");
        }

        var contractNo = ValidateContractNo(request.ContractNo);
        if (await contractRepository.ContractNoExistsAsync(contractNo, null, cancellationToken))
        {
            throw new ConflictException($"ContractNo '{contractNo}' already exists.", "CONTRACT_NO_DUPLICATE");
        }

        var customer = await ValidateActiveCustomerAsync(request.CustomerId, cancellationToken);
        ValidateDatesAndValue(request.StartDate, request.EndDate, request.TotalValue);
        ValidateOptionalLengths(request.ContentSummary, request.AttachmentPath);

        var contract = new Contract
        {
            ContractNo = contractNo,
            CustomerId = customer.Id,
            Customer = customer,
            StartDate = NormalizeUtc(request.StartDate),
            EndDate = NormalizeUtc(request.EndDate),
            Status = ContractStatuses.Draft,
            ContentSummary = string.IsNullOrWhiteSpace(request.ContentSummary) ? null : request.ContentSummary.Trim(),
            AttachmentPath = string.IsNullOrWhiteSpace(request.AttachmentPath) ? null : request.AttachmentPath.Trim(),
            TotalValue = request.TotalValue,
            CreatedAt = DateTime.UtcNow,
            SubmittedAt = null
        };

        var created = await contractRepository.AddAsync(contract, cancellationToken);
        return MapToDto(created);
    }

    public async Task<ContractResponseDto> UpdateAsync(
        int id,
        UpdateContractRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var contract = await contractRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Contract with id {id} was not found.");

        // CTR-01: Only allow editing contracts in Draft or Revision Requested.
        if (!ContractStatuses.Editable.Contains(contract.Status))
        {
            throw new ConflictException(
                $"Contract in status '{contract.Status}' cannot be edited. Only Draft or Revision Requested contracts can be modified (CTR-01).",
                "CTR-01");
        }

        // CTR-03: Prevent direct transition to Approved (or non-editable status) via update.
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var requestedStatus = request.Status.Trim();
            if (!ContractStatuses.Editable.Contains(requestedStatus))
            {
                throw new BusinessRuleException(
                    $"Cannot change contract status directly to '{requestedStatus}' via update. Use /submit to submit for approval (CTR-03).",
                    "CTR-03");
            }
        }

        var contractNo = ValidateContractNo(request.ContractNo);
        if (await contractRepository.ContractNoExistsAsync(contractNo, id, cancellationToken))
        {
            throw new ConflictException($"ContractNo '{contractNo}' already exists.", "CONTRACT_NO_DUPLICATE");
        }

        var customer = await ValidateActiveCustomerAsync(request.CustomerId, cancellationToken);
        ValidateDatesAndValue(request.StartDate, request.EndDate, request.TotalValue);
        ValidateOptionalLengths(request.ContentSummary, request.AttachmentPath);

        contract.ContractNo = contractNo;
        contract.CustomerId = customer.Id;
        contract.Customer = customer;
        contract.StartDate = NormalizeUtc(request.StartDate);
        contract.EndDate = NormalizeUtc(request.EndDate);
        contract.ContentSummary = string.IsNullOrWhiteSpace(request.ContentSummary) ? null : request.ContentSummary.Trim();
        contract.AttachmentPath = string.IsNullOrWhiteSpace(request.AttachmentPath) ? null : request.AttachmentPath.Trim();
        contract.TotalValue = request.TotalValue;

        await contractRepository.UpdateAsync(contract, cancellationToken);
        return MapToDto(contract);
    }

    public async Task<ContractResponseDto> SubmitAsync(int id, CancellationToken cancellationToken = default)
    {
        var contract = await contractRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Contract with id {id} was not found.");

        // Step 12: Prevent duplicate submission when already PendingApproval.
        if (string.Equals(contract.Status, ContractStatuses.PendingApproval, StringComparison.Ordinal))
        {
            throw new ConflictException(
                "Contract has already been submitted and is currently PendingApproval.",
                "ALREADY_SUBMITTED");
        }

        // Step 10 & CTR-03: Must be in Draft or Revision Requested to submit.
        if (!ContractStatuses.Submittable.Contains(contract.Status))
        {
            throw new ConflictException(
                $"Contract in status '{contract.Status}' cannot be submitted for approval.",
                "INVALID_CONTRACT_STATUS");
        }

        // CTR-02: Validate Customer, effective dates, and required content/attachment/value before mutating.
        if (contract.Customer is null ||
            !string.Equals(contract.Customer.Status, CustomerStatuses.Active, StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                "Referenced Customer must exist and be Active before submitting contract (CTR-02).",
                "CTR-02");
        }

        if (contract.StartDate == default || contract.EndDate == default || contract.StartDate >= contract.EndDate)
        {
            throw new BusinessRuleException(
                "Contract effective dates are invalid: EndDate must be after StartDate (CTR-02).",
                "CTR-02");
        }

        if (string.IsNullOrWhiteSpace(contract.ContentSummary))
        {
            throw new BusinessRuleException(
                "Contract ContentSummary is required before submitting for approval (CTR-02).",
                "CTR-02");
        }

        if (string.IsNullOrWhiteSpace(contract.AttachmentPath))
        {
            throw new BusinessRuleException(
                "Contract AttachmentPath is required before submitting for approval (CTR-02).",
                "CTR-02");
        }

        if (contract.TotalValue <= 0)
        {
            throw new BusinessRuleException(
                "Contract TotalValue must be greater than 0 before submitting for approval (CTR-02).",
                "CTR-02");
        }

        // CTR-03: Transition Draft / Revision Requested -> PendingApproval (never directly to Approved).
        contract.Status = ContractStatuses.PendingApproval;
        contract.SubmittedAt = DateTime.UtcNow;

        await contractRepository.UpdateAsync(contract, cancellationToken);
        return MapToDto(contract);
    }

    private async Task<Customer> ValidateActiveCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(customerId, cancellationToken)
            ?? throw new BusinessRuleException(
                $"Referenced Customer with id {customerId} does not exist.",
                "INVALID_CUSTOMER");

        if (!string.Equals(customer.Status, CustomerStatuses.Active, StringComparison.Ordinal))
        {
            throw new BusinessRuleException(
                $"Referenced Customer with id {customerId} is '{customer.Status}' and not Active.",
                "INVALID_CUSTOMER");
        }

        return customer;
    }

    private static string ValidateContractNo(string? contractNo)
    {
        if (string.IsNullOrWhiteSpace(contractNo))
        {
            throw new BusinessRuleException("ContractNo is required.", "CONTRACT_NO_REQUIRED");
        }

        var trimmed = contractNo.Trim();
        if (trimmed.Length > 50)
        {
            throw new BusinessRuleException("ContractNo must not exceed 50 characters.", "CONTRACT_NO_TOO_LONG");
        }

        return trimmed;
    }

    private static void ValidateDatesAndValue(DateTime startDate, DateTime endDate, decimal totalValue)
    {
        if (startDate == default || endDate == default)
        {
            throw new BusinessRuleException("StartDate and EndDate are required.", "INVALID_DATES");
        }

        if (startDate >= endDate)
        {
            throw new BusinessRuleException("EndDate must be after StartDate.", "INVALID_DATES");
        }

        if (totalValue < 0)
        {
            throw new BusinessRuleException("TotalValue cannot be negative.", "INVALID_TOTAL_VALUE");
        }
    }

    private static void ValidateOptionalLengths(string? contentSummary, string? attachmentPath)
    {
        if (contentSummary is not null && contentSummary.Trim().Length > 2000)
        {
            throw new BusinessRuleException("ContentSummary must not exceed 2000 characters.", "CONTENT_SUMMARY_TOO_LONG");
        }

        if (attachmentPath is not null && attachmentPath.Trim().Length > 500)
        {
            throw new BusinessRuleException("AttachmentPath must not exceed 500 characters.", "ATTACHMENT_PATH_TOO_LONG");
        }
    }

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static ContractResponseDto MapToDto(Contract contract) =>
        new(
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
