using QTKD.Api.Domain;
using QTKD.Api.DTOs.Customers;
using QTKD.Api.DTOs.Pricing;
using QTKD.Api.Exceptions;
using QTKD.Api.Services;
using QTKD.UnitTests.Fakes;

namespace QTKD.UnitTests;

public class CustomerAndPricingTests
{
    [Fact]
    public async Task CreateCustomer_ValidRequest_ReturnsActiveCustomer()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        var result = await service.CreateAsync(new CreateCustomerRequestDto(
            "Công ty Minh Phát",
            "0311223344",
            "contact@minhphat.vn",
            "0283999888",
            "789 Điện Biên Phủ, TP.HCM"));

        Assert.Equal("Công ty Minh Phát", result.Name);
        Assert.Equal(CustomerStatuses.Active, result.Status);
        Assert.True(result.Id > 0);
    }

    [Fact]
    public async Task CreateCustomer_MissingName_ThrowsBusinessRuleException()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateCustomerRequestDto(
                "   ",
                "0311223344",
                "contact@minhphat.vn",
                null,
                null)));

        Assert.Equal("CUSTOMER_NAME_REQUIRED", ex.ErrorCode);
    }

    [Fact]
    public async Task CreateCustomer_InvalidEmail_ThrowsBusinessRuleException()
    {
        var repo = new FakeCustomerRepository();
        var service = new CustomerService(repo);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateAsync(new CreateCustomerRequestDto(
                "Công ty Minh Phát",
                null,
                "invalid-email",
                null,
                null)));

        Assert.Equal("CUSTOMER_EMAIL_INVALID", ex.ErrorCode);
    }

    [Fact]
    public async Task AddPriceItem_NonPositiveUnitPrice_ThrowsBusinessRuleException()
    {
        var repo = new FakePriceListRepository();
        var service = new PriceListService(repo);
        var priceList = await service.CreatePriceListAsync(new CreatePriceListRequestDto(
            "Bảng giá 2026",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            true));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AddItemAsync(priceList.Id, new CreatePriceItemRequestDto(
                "SRV-01",
                "Dịch vụ tư vấn",
                0m,
                "Gói")));

        Assert.Equal("PRICEITEM_UNITPRICE_INVALID", ex.ErrorCode);
    }

    [Fact]
    public async Task AddPriceItem_DuplicateServiceCode_ThrowsConflictException()
    {
        var repo = new FakePriceListRepository();
        var service = new PriceListService(repo);
        var priceList = await service.CreatePriceListAsync(new CreatePriceListRequestDto(
            "Bảng giá 2026",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            true));

        await service.AddItemAsync(priceList.Id, new CreatePriceItemRequestDto(
            "SRV-01",
            "Dịch vụ tư vấn",
            10_000_000m,
            "Gói"));

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            service.AddItemAsync(priceList.Id, new CreatePriceItemRequestDto(
                "SRV-01",
                "Dịch vụ khác",
                20_000_000m,
                "Gói")));

        Assert.Equal("PRICEITEM_DUPLICATE_SERVICECODE", ex.ErrorCode);
    }
}
