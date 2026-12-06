namespace QTKD.Api.DTOs.Pricing;

public record PriceListResponseDto(
    int Id,
    string Name,
    DateTime EffectiveDate,
    bool IsActive);

public record PriceListDetailResponseDto(
    int Id,
    string Name,
    DateTime EffectiveDate,
    bool IsActive,
    IReadOnlyList<PriceItemResponseDto> Items);

public record CreatePriceListRequestDto(
    string Name,
    DateTime EffectiveDate,
    bool IsActive = true);

public record PriceItemResponseDto(
    int Id,
    int PriceListId,
    string ServiceCode,
    string ServiceName,
    decimal UnitPrice,
    string Unit);

public record CreatePriceItemRequestDto(
    string ServiceCode,
    string ServiceName,
    decimal UnitPrice,
    string Unit);
