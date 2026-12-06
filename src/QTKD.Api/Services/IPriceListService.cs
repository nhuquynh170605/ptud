using QTKD.Api.DTOs.Pricing;

namespace QTKD.Api.Services;

public interface IPriceListService
{
    Task<IReadOnlyList<PriceListResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PriceListDetailResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PriceListResponseDto> CreatePriceListAsync(CreatePriceListRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PriceItemResponseDto>> GetItemsAsync(int priceListId, CancellationToken cancellationToken = default);
    Task<PriceItemResponseDto> AddItemAsync(int priceListId, CreatePriceItemRequestDto request, CancellationToken cancellationToken = default);
}
