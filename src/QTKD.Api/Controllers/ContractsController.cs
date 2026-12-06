using Microsoft.AspNetCore.Mvc;
using QTKD.Api.DTOs.Contracts;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContractsController(IContractService contractService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ContractResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ContractResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var contracts = await contractService.GetAllAsync(cancellationToken);
        return Ok(contracts);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ContractResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var contract = await contractService.GetByIdAsync(id, cancellationToken);
        return Ok(contract);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ContractResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponseDto>> Create(
        [FromBody] CreateContractRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await contractService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ContractResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponseDto>> Update(
        int id,
        [FromBody] UpdateContractRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await contractService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(typeof(ContractResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractResponseDto>> Submit(int id, CancellationToken cancellationToken)
    {
        var submitted = await contractService.SubmitAsync(id, cancellationToken);
        return Ok(submitted);
    }
}
