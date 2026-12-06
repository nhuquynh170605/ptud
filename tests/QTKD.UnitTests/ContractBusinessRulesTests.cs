using QTKD.Api.Domain;
using QTKD.Api.DTOs.Contracts;
using QTKD.Api.Entities;
using QTKD.Api.Exceptions;
using QTKD.Api.Services;
using QTKD.UnitTests.Fakes;

namespace QTKD.UnitTests;

public class ContractBusinessRulesTests
{
    private static readonly DateTime DefaultStart = new(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DefaultEnd = new(2027, 12, 10, 0, 0, 0, DateTimeKind.Utc);

    private static (ContractService Service, FakeContractRepository ContractRepo, FakeCustomerRepository CustomerRepo) CreateSut()
    {
        var customerRepo = new FakeCustomerRepository();
        var contractRepo = new FakeContractRepository();
        var service = new ContractService(contractRepo, customerRepo);
        return (service, contractRepo, customerRepo);
    }

    private static Customer CreateActiveCustomer(int id = 1, string name = "Công ty Minh Phát") =>
        new()
        {
            Id = id,
            Name = name,
            Status = CustomerStatuses.Active,
            CreatedAt = DateTime.UtcNow
        };

    private static Contract CreateContract(
        int id,
        Customer customer,
        string status = ContractStatuses.Draft,
        string? contentSummary = "Hợp đồng phần mềm QTKD",
        string? attachmentPath = "/docs/hd-018.pdf",
        decimal totalValue = 120_000_000m) =>
        new()
        {
            Id = id,
            ContractNo = $"HD-2026-{id:000}",
            CustomerId = customer.Id,
            Customer = customer,
            StartDate = DefaultStart,
            EndDate = DefaultEnd,
            Status = status,
            ContentSummary = contentSummary,
            AttachmentPath = attachmentPath,
            TotalValue = totalValue,
            CreatedAt = DateTime.UtcNow,
            SubmittedAt = status == ContractStatuses.PendingApproval ? DateTime.UtcNow : null
        };

    // ==================== CTR-01: Only Draft or Revision Requested can be edited ====================

    [Fact]
    public async Task CTR01_UpdateContractInDraft_Succeeds()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft, contentSummary: null, attachmentPath: null, totalValue: 0);
        contractRepo.Seed(contract);

        var request = new UpdateContractRequestDto(
            "HD-2026-018",
            customer.Id,
            DefaultStart,
            DefaultEnd,
            "Nội dung hợp đồng đầy đủ",
            "/docs/contracts/hd-2026-018.pdf",
            150_000_000m);

        var result = await service.UpdateAsync(1, request);

        Assert.Equal("HD-2026-018", result.ContractNo);
        Assert.Equal("Nội dung hợp đồng đầy đủ", result.ContentSummary);
        Assert.Equal("/docs/contracts/hd-2026-018.pdf", result.AttachmentPath);
        Assert.Equal(150_000_000m, result.TotalValue);
        Assert.Equal(ContractStatuses.Draft, result.Status);
        Assert.Equal(1, contractRepo.UpdateCallCount);
    }

    [Fact]
    public async Task CTR01_UpdateContractInRevisionRequested_Succeeds()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        contractRepo.Seed(CreateContract(1, customer, ContractStatuses.RevisionRequested));

        var request = new UpdateContractRequestDto(
            "HD-2026-019",
            customer.Id,
            DefaultStart,
            DefaultEnd,
            "Đã chỉnh sửa theo yêu cầu",
            "/docs/contracts/hd-2026-019.pdf",
            200_000_000m);

        var result = await service.UpdateAsync(1, request);

        Assert.Equal("HD-2026-019", result.ContractNo);
        Assert.Equal(ContractStatuses.RevisionRequested, result.Status);
        Assert.Equal(1, contractRepo.UpdateCallCount);
    }

    [Theory]
    [InlineData(ContractStatuses.PendingApproval)]
    [InlineData(ContractStatuses.Approved)]
    [InlineData(ContractStatuses.Rejected)]
    public async Task CTR01_UpdateContractInNonEditableStatus_ThrowsConflictAndPreservesData(string status)
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var original = CreateContract(1, customer, status);
        contractRepo.Seed(original);

        var request = new UpdateContractRequestDto(
            "HD-CHANGED",
            customer.Id,
            DefaultStart,
            DefaultEnd,
            "Nội dung bị sửa trái phép",
            "/docs/hacked.pdf",
            999m);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(1, request));

        Assert.Equal("CTR-01", ex.ErrorCode);
        Assert.Equal("HD-2026-001", original.ContractNo);
        Assert.Equal("Hợp đồng phần mềm QTKD", original.ContentSummary);
        Assert.Equal(0, contractRepo.UpdateCallCount);
    }

    // ==================== CTR-02: Submit requires valid Customer, dates, content, attachment, value ====================

    [Fact]
    public async Task CTR02_SubmitValidDraftContract_TransitionsToPendingApproval()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft);
        contractRepo.Seed(contract);

        var result = await service.SubmitAsync(1);

        Assert.Equal(ContractStatuses.PendingApproval, result.Status);
        Assert.NotNull(result.SubmittedAt);
        Assert.Equal(1, contractRepo.UpdateCallCount);
    }

    [Fact]
    public async Task CTR02_SubmitWithMissingContentSummary_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft, contentSummary: "   ");
        contractRepo.Seed(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(1));

        Assert.Equal("CTR-02", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
        Assert.Null(contract.SubmittedAt);
        Assert.Equal(0, contractRepo.UpdateCallCount);
    }

    [Fact]
    public async Task CTR02_SubmitWithMissingAttachmentPath_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft, attachmentPath: null);
        contractRepo.Seed(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(1));

        Assert.Equal("CTR-02", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
        Assert.Null(contract.SubmittedAt);
    }

    [Fact]
    public async Task CTR02_SubmitWithNonPositiveTotalValue_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft, totalValue: 0m);
        contractRepo.Seed(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(1));

        Assert.Equal("CTR-02", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
    }

    [Fact]
    public async Task CTR02_SubmitWithInactiveCustomer_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var inactiveCustomer = new Customer { Id = 1, Name = "Inactive Co", Status = CustomerStatuses.Inactive };
        customerRepo.Seed(inactiveCustomer);
        var contract = CreateContract(1, inactiveCustomer, ContractStatuses.Draft);
        contractRepo.Seed(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(1));

        Assert.Equal("CTR-02", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
    }

    [Fact]
    public async Task CTR02_SubmitWithInvalidDates_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft);
        contract.StartDate = DefaultEnd;
        contract.EndDate = DefaultStart;
        contractRepo.Seed(contract);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(1));

        Assert.Equal("CTR-02", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
    }

    // ==================== CTR-03: Cannot move Draft directly to Approved; no duplicate submit ====================

    [Fact]
    public async Task CTR03_CreateContractDirectlyAsApproved_ThrowsBusinessRule()
    {
        var (service, _, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);

        var request = new CreateContractRequestDto(
            "HD-2026-999",
            customer.Id,
            DefaultStart,
            DefaultEnd,
            "Summary",
            "/docs/file.pdf",
            100_000m,
            Status: ContractStatuses.Approved);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(request));

        Assert.Equal("CTR-03", ex.ErrorCode);
    }

    [Fact]
    public async Task CTR03_UpdateContractDirectlyToApproved_ThrowsBusinessRuleAndRemainsDraft()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft);
        contractRepo.Seed(contract);

        var request = new UpdateContractRequestDto(
            contract.ContractNo,
            customer.Id,
            DefaultStart,
            DefaultEnd,
            contract.ContentSummary,
            contract.AttachmentPath,
            contract.TotalValue,
            Status: ContractStatuses.Approved);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(1, request));

        Assert.Equal("CTR-03", ex.ErrorCode);
        Assert.Equal(ContractStatuses.Draft, contract.Status);
        Assert.Equal(0, contractRepo.UpdateCallCount);
    }

    [Fact]
    public async Task CTR03_SubmitTwice_SecondCallThrowsConflictWithoutDuplicateProcessing()
    {
        var (service, contractRepo, customerRepo) = CreateSut();
        var customer = CreateActiveCustomer();
        customerRepo.Seed(customer);
        var contract = CreateContract(1, customer, ContractStatuses.Draft);
        contractRepo.Seed(contract);

        var firstSubmit = await service.SubmitAsync(1);
        var firstSubmittedAt = firstSubmit.SubmittedAt;

        var ex = await Assert.ThrowsAsync<ConflictException>(() => service.SubmitAsync(1));

        Assert.Equal("ALREADY_SUBMITTED", ex.ErrorCode);
        Assert.Equal(ContractStatuses.PendingApproval, contract.Status);
        Assert.Equal(firstSubmittedAt, contract.SubmittedAt);
        Assert.Equal(1, contractRepo.UpdateCallCount);
    }
}
