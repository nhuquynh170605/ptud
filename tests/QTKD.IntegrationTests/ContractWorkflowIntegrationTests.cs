using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.DTOs.Contracts;
using QTKD.Api.DTOs.Customers;

namespace QTKD.IntegrationTests;

public class ContractWorkflowIntegrationTests
{
    private static readonly DateTime StartDate = new(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EndDate = new(2027, 12, 10, 0, 0, 0, DateTimeKind.Utc);

    private static async Task<(int Status, string? Detail, string? ErrorCode)> ReadProblemAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        int status = json.TryGetProperty("status", out var s) ? s.GetInt32() : (int)response.StatusCode;
        string? detail = json.TryGetProperty("detail", out var d) ? d.GetString() : null;
        string? errorCode = json.TryGetProperty("errorCode", out var e) ? e.GetString() : null;
        return (status, detail, errorCode);
    }

    [Fact]
    public async Task TC01_CreateValidCustomer_Returns201AndPersistsInDatabase()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new CreateCustomerRequestDto(
            "Công ty Minh Phát",
            "0311223344",
            "contact@minhphat.vn",
            "0283999888",
            "789 Điện Biên Phủ, TP.HCM");

        var createResponse = await client.PostAsJsonAsync("/api/customers", request);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<CustomerResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("Công ty Minh Phát", created.Name);
        Assert.Equal(CustomerStatuses.Active, created.Status);

        // Verify by reading back from API and DB
        var getResponse = await client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var fetched = await getResponse.Content.ReadFromJsonAsync<CustomerResponseDto>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal("Công ty Minh Phát", fetched.Name);
        Assert.Equal("0311223344", fetched.TaxCode);
    }

    [Fact]
    public async Task TC02_CreateCustomerMissingRequiredName_Returns400WithErrorMessage()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var request = new CreateCustomerRequestDto(
            "",
            "0311223344",
            "contact@minhphat.vn",
            "0283999888",
            "789 Điện Biên Phủ, TP.HCM");

        var response = await client.PostAsJsonAsync("/api/customers", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("CUSTOMER_NAME_REQUIRED", problem.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
    }

    [Fact]
    public async Task TC03_UpdateContractInDraft_SucceedsAndPersistsChanges()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");
        var draft = await CreateContractAsync(client, "HD-2026-018", customer.Id, null, null, 0m);

        var updateRequest = new UpdateContractRequestDto(
            "HD-2026-018",
            customer.Id,
            StartDate,
            EndDate,
            "Hợp đồng phần mềm QTKD cho Công ty Minh Phát",
            "/docs/contracts/hd-2026-018.pdf",
            120_000_000m);

        var updateResponse = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var updated = await updateResponse.Content.ReadFromJsonAsync<ContractResponseDto>();
        Assert.NotNull(updated);
        Assert.Equal(ContractStatuses.Draft, updated.Status);
        Assert.Equal(120_000_000m, updated.TotalValue);
        Assert.Equal("/docs/contracts/hd-2026-018.pdf", updated.AttachmentPath);

        // Verify persisted state via GET
        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{draft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal("Hợp đồng phần mềm QTKD cho Công ty Minh Phát", fetched.ContentSummary);
        Assert.Equal(120_000_000m, fetched.TotalValue);
    }

    [Fact]
    public async Task TC04_UpdateContractInPendingApproval_Returns409AndPreservesData()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");
        var draft = await CreateContractAsync(
            client,
            "HD-2026-018",
            customer.Id,
            "Nội dung ban đầu",
            "/docs/contracts/hd-2026-018.pdf",
            120_000_000m);

        var submitResponse = await client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var updateAttempt = new UpdateContractRequestDto(
            "HD-2026-018-MODIFIED",
            customer.Id,
            StartDate,
            EndDate,
            "Nội dung bị sửa sau khi trình duyệt",
            "/docs/contracts/hacked.pdf",
            999_000_000m);

        var updateResponse = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", updateAttempt);
        Assert.Equal(HttpStatusCode.Conflict, updateResponse.StatusCode);

        var problem = await ReadProblemAsync(updateResponse);
        Assert.Equal(409, problem.Status);
        Assert.Equal("CTR-01", problem.ErrorCode);

        // Verify DB data remained unchanged
        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{draft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatuses.PendingApproval, fetched.Status);
        Assert.Equal("HD-2026-018", fetched.ContractNo);
        Assert.Equal("Nội dung ban đầu", fetched.ContentSummary);
        Assert.Equal(120_000_000m, fetched.TotalValue);
    }

    [Fact]
    public async Task TC05_SubmitContractMissingCtr02Condition_Returns400AndRemainsDraft()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");
        var incompleteDraft = await CreateContractAsync(client, "HD-2026-018", customer.Id, null, null, 0m);

        var submitResponse = await client.PostAsync($"/api/contracts/{incompleteDraft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, submitResponse.StatusCode);

        var problem = await ReadProblemAsync(submitResponse);
        Assert.Equal(400, problem.Status);
        Assert.Equal("CTR-02", problem.ErrorCode);

        // Verify status is still Draft in database
        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{incompleteDraft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatuses.Draft, fetched.Status);
        Assert.Null(fetched.SubmittedAt);
    }

    [Fact]
    public async Task TC06_SubmitValidContract_TransitionsToPendingApprovalAndPersists()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");
        var validDraft = await CreateContractAsync(
            client,
            "HD-2026-018",
            customer.Id,
            "Hợp đồng dịch vụ phần mềm QTKD",
            "/docs/contracts/hd-2026-018.pdf",
            120_000_000m);

        var submitResponse = await client.PostAsync($"/api/contracts/{validDraft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var submitted = await submitResponse.Content.ReadFromJsonAsync<ContractResponseDto>();
        Assert.NotNull(submitted);
        Assert.Equal(ContractStatuses.PendingApproval, submitted.Status);
        Assert.NotNull(submitted.SubmittedAt);

        // Verify directly in DB via DbContext
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
        var entity = await db.Contracts.FindAsync(validDraft.Id);
        Assert.NotNull(entity);
        Assert.Equal(ContractStatuses.PendingApproval, entity.Status);
        Assert.NotNull(entity.SubmittedAt);
    }

    [Fact]
    public async Task TC07_AttemptDirectDraftToApproved_Returns400AndDoesNotChangeStatus()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");

        // 1. Try creating directly with Approved status
        var createApproved = new CreateContractRequestDto(
            "HD-2026-999",
            customer.Id,
            StartDate,
            EndDate,
            "Nội dung",
            "/docs/file.pdf",
            100_000_000m,
            Status: ContractStatuses.Approved);

        var createResponse = await client.PostAsJsonAsync("/api/contracts", createApproved);
        Assert.Equal(HttpStatusCode.BadRequest, createResponse.StatusCode);
        var createProblem = await ReadProblemAsync(createResponse);
        Assert.Equal("CTR-03", createProblem.ErrorCode);

        // 2. Create valid Draft, then try updating Status directly to Approved
        var draft = await CreateContractAsync(
            client,
            "HD-2026-018",
            customer.Id,
            "Nội dung",
            "/docs/file.pdf",
            100_000_000m);

        var updateApproved = new UpdateContractRequestDto(
            draft.ContractNo,
            customer.Id,
            StartDate,
            EndDate,
            draft.ContentSummary,
            draft.AttachmentPath,
            draft.TotalValue,
            Status: ContractStatuses.Approved);

        var updateResponse = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", updateApproved);
        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        var updateProblem = await ReadProblemAsync(updateResponse);
        Assert.Equal("CTR-03", updateProblem.ErrorCode);

        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{draft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatuses.Draft, fetched.Status);
    }

    [Fact]
    public async Task TC08_SubmitSameContractTwice_SecondRequestReturns409WithoutDuplicateEffect()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");
        var draft = await CreateContractAsync(
            client,
            "HD-2026-018",
            customer.Id,
            "Hợp đồng dịch vụ phần mềm QTKD",
            "/docs/contracts/hd-2026-018.pdf",
            120_000_000m);

        var firstResponse = await client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var firstDto = await firstResponse.Content.ReadFromJsonAsync<ContractResponseDto>();
        Assert.NotNull(firstDto);

        var secondResponse = await client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        var problem = await ReadProblemAsync(secondResponse);
        Assert.Equal(409, problem.Status);
        Assert.Equal("ALREADY_SUBMITTED", problem.ErrorCode);

        // Verify SubmittedAt and Status were not altered by the duplicate call
        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{draft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatuses.PendingApproval, fetched.Status);
        Assert.Equal(firstDto.SubmittedAt, fetched.SubmittedAt);
    }

    [Fact]
    public async Task EndToEnd_Week6DemoFlow_MinhPhat_HD2026018_FailThenFixThenSubmit()
    {
        using var factory = new QtkdWebApplicationFactory();
        using var client = factory.CreateClient();

        // 1. Tạo khách hàng Công ty Minh Phát
        var customer = await CreateCustomerAsync(client, "Công ty Minh Phát");

        // 2. Tạo hợp đồng HD-2026-018 ở trạng thái Draft (còn thiếu dữ liệu)
        var draft = await CreateContractAsync(client, "HD-2026-018", customer.Id, null, null, 0m);
        Assert.Equal(ContractStatuses.Draft, draft.Status);

        // 3. Gửi khi thiếu dữ liệu -> thất bại (400 CTR-02), vẫn là Draft
        var failedSubmit = await client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, failedSubmit.StatusCode);
        var problem = await ReadProblemAsync(failedSubmit);
        Assert.Equal("CTR-02", problem.ErrorCode);

        // 4. Bổ sung thông tin còn thiếu
        var updateResponse = await client.PutAsJsonAsync($"/api/contracts/{draft.Id}", new UpdateContractRequestDto(
            "HD-2026-018",
            customer.Id,
            StartDate,
            EndDate,
            "Hợp đồng cung cấp giải pháp QTKD cho Công ty Minh Phát",
            "/docs/contracts/hd-2026-018.pdf",
            120_000_000m));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        // 5. Gửi lại -> thành công (PendingApproval)
        var successSubmit = await client.PostAsync($"/api/contracts/{draft.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, successSubmit.StatusCode);
        var submitted = await successSubmit.Content.ReadFromJsonAsync<ContractResponseDto>();
        Assert.NotNull(submitted);
        Assert.Equal(ContractStatuses.PendingApproval, submitted.Status);

        // 6. Đọc lại trạng thái trong DB
        var fetched = await client.GetFromJsonAsync<ContractResponseDto>($"/api/contracts/{draft.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(ContractStatuses.PendingApproval, fetched.Status);
        Assert.NotNull(fetched.SubmittedAt);
    }

    private static async Task<CustomerResponseDto> CreateCustomerAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequestDto(
            name,
            "0311223344",
            "contact@minhphat.vn",
            "0283999888",
            "789 Điện Biên Phủ, TP.HCM"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CustomerResponseDto>())!;
    }

    private static async Task<ContractResponseDto> CreateContractAsync(
        HttpClient client,
        string contractNo,
        int customerId,
        string? contentSummary,
        string? attachmentPath,
        decimal totalValue)
    {
        var response = await client.PostAsJsonAsync("/api/contracts", new CreateContractRequestDto(
            contractNo,
            customerId,
            StartDate,
            EndDate,
            contentSummary,
            attachmentPath,
            totalValue));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ContractResponseDto>())!;
    }
}
