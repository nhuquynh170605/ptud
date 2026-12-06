using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs.Pricing;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PriceListsController(IPriceListService priceListService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PriceListResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PriceListResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var lists = await priceListService.GetAllAsync(cancellationToken);
        return Ok(lists);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PriceListDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceListDetailResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var priceList = await priceListService.GetByIdAsync(id, cancellationToken);
        return Ok(priceList);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PriceListResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PriceListResponseDto>> Create(
        [FromBody] CreatePriceListRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await priceListService.CreatePriceListAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet("{priceListId:int}/items")]
    [ProducesResponseType(typeof(IReadOnlyList<PriceItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<PriceItemResponseDto>>> GetItems(
        int priceListId,
        CancellationToken cancellationToken)
    {
        var items = await priceListService.GetItemsAsync(priceListId, cancellationToken);
        return Ok(items);
    }

    [HttpPost("{priceListId:int}/items")]
    [ProducesResponseType(typeof(PriceItemResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PriceItemResponseDto>> AddItem(
        int priceListId,
        [FromBody] CreatePriceItemRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await priceListService.AddItemAsync(priceListId, request, cancellationToken);
        return CreatedAtAction(nameof(GetItems), new { priceListId }, created);
    }
}
