using QTKD.Api.DTOs.Pricing;
using QTKD.Api.Entities;
using QTKD.Api.Exceptions;
using QTKD.Api.Repositories;

namespace QTKD.Api.Services;

public class PriceListService(IPriceListRepository priceListRepository) : IPriceListService
{
    public async Task<IReadOnlyList<PriceListResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var lists = await priceListRepository.GetAllAsync(cancellationToken);
        return lists.Select(MapToDto).ToList();
    }

    public async Task<PriceListDetailResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var priceList = await priceListRepository.GetByIdWithItemsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"PriceList with id {id} was not found.");

        return new PriceListDetailResponseDto(
            priceList.Id,
            priceList.Name,
            priceList.EffectiveDate,
            priceList.IsActive,
            priceList.Items.Select(MapItemToDto).ToList());
    }

    public async Task<PriceListResponseDto> CreatePriceListAsync(
        CreatePriceListRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new BusinessRuleException("PriceList Name is required.", "PRICELIST_NAME_REQUIRED");
        }

        if (request.Name.Trim().Length > 200)
        {
            throw new BusinessRuleException("PriceList Name must not exceed 200 characters.", "PRICELIST_NAME_TOO_LONG");
        }

        if (request.EffectiveDate == default)
        {
            throw new BusinessRuleException("PriceList EffectiveDate is required.", "PRICELIST_EFFECTIVE_DATE_REQUIRED");
        }

        var priceList = new PriceList
        {
            Name = request.Name.Trim(),
            EffectiveDate = NormalizeUtc(request.EffectiveDate),
            IsActive = request.IsActive
        };

        var created = await priceListRepository.AddPriceListAsync(priceList, cancellationToken);
        return MapToDto(created);
    }

    public async Task<IReadOnlyList<PriceItemResponseDto>> GetItemsAsync(
        int priceListId,
        CancellationToken cancellationToken = default)
    {
        if (!await priceListRepository.ExistsAsync(priceListId, cancellationToken))
        {
            throw new NotFoundException($"PriceList with id {priceListId} was not found.");
        }

        var items = await priceListRepository.GetItemsByPriceListIdAsync(priceListId, cancellationToken);
        return items.Select(MapItemToDto).ToList();
    }

    public async Task<PriceItemResponseDto> AddItemAsync(
        int priceListId,
        CreatePriceItemRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!await priceListRepository.ExistsAsync(priceListId, cancellationToken))
        {
            throw new NotFoundException($"PriceList with id {priceListId} was not found.");
        }

        if (string.IsNullOrWhiteSpace(request.ServiceCode))
        {
            throw new BusinessRuleException("ServiceCode is required.", "PRICEITEM_SERVICECODE_REQUIRED");
        }

        var serviceCode = request.ServiceCode.Trim();
        if (serviceCode.Length > 50)
        {
            throw new BusinessRuleException("ServiceCode must not exceed 50 characters.", "PRICEITEM_SERVICECODE_TOO_LONG");
        }

        if (string.IsNullOrWhiteSpace(request.ServiceName))
        {
            throw new BusinessRuleException("ServiceName is required.", "PRICEITEM_SERVICENAME_REQUIRED");
        }

        if (request.ServiceName.Trim().Length > 200)
        {
            throw new BusinessRuleException("ServiceName must not exceed 200 characters.", "PRICEITEM_SERVICENAME_TOO_LONG");
        }

        if (string.IsNullOrWhiteSpace(request.Unit))
        {
            throw new BusinessRuleException("Unit is required.", "PRICEITEM_UNIT_REQUIRED");
        }

        if (request.Unit.Trim().Length > 50)
        {
            throw new BusinessRuleException("Unit must not exceed 50 characters.", "PRICEITEM_UNIT_TOO_LONG");
        }

        if (request.UnitPrice <= 0)
        {
            throw new BusinessRuleException("UnitPrice must be greater than 0.", "PRICEITEM_UNITPRICE_INVALID");
        }

        if (await priceListRepository.ServiceCodeExistsAsync(priceListId, serviceCode, cancellationToken))
        {
            throw new ConflictException(
                $"ServiceCode '{serviceCode}' already exists in PriceList {priceListId}.",
                "PRICEITEM_DUPLICATE_SERVICECODE");
        }

        var item = new PriceItem
        {
            PriceListId = priceListId,
            ServiceCode = serviceCode,
            ServiceName = request.ServiceName.Trim(),
            UnitPrice = request.UnitPrice,
            Unit = request.Unit.Trim()
        };

        var created = await priceListRepository.AddPriceItemAsync(item, cancellationToken);
        return MapItemToDto(created);
    }

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static PriceListResponseDto MapToDto(PriceList p) =>
        new(p.Id, p.Name, p.EffectiveDate, p.IsActive);

    private static PriceItemResponseDto MapItemToDto(PriceItem i) =>
        new(i.Id, i.PriceListId, i.ServiceCode, i.ServiceName, i.UnitPrice, i.Unit);
}
