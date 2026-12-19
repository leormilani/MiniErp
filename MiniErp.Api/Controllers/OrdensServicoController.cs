using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;
using MiniErp.Api.Services;

namespace MiniErp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdensServicoController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OrdemServicoService _service;

    public OrdensServicoController(AppDbContext context, OrdemServicoService service)
    {
        _context = context;
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrdemServico>>> GetAll()
    {
        var ordens = await _context.OrdensServico
            .Include(o => o.Cliente)
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .OrderByDescending(o => o.CriadoEm)
            .ToListAsync();

        return Ok(ordens);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrdemServico>> GetById(int id)
    {
        var ordem = await _context.OrdensServico
            .Include(o => o.Cliente)
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (ordem is null)
            return NotFound();

        return Ok(ordem);
    }

    [HttpPost]
    public async Task<ActionResult<OrdemServico>> Criar([FromBody] CriarOrdemInput input)
    {
        var resultado = await _service.CriarAsync(input);
        if (!resultado.Ok || resultado.Ordem is null)
            return BadRequest(resultado.Erro);

        return CreatedAtAction(nameof(GetById), new { id = resultado.Ordem.Id }, resultado.Ordem);
    }

    [HttpPost("{id:int}/aprovar")]
    public async Task<ActionResult<OrdemServico>> Aprovar(int id)
    {
        var resultado = await _service.AprovarAsync(id);
        if (!resultado.Ok || resultado.Ordem is null)
            return Conflict(resultado.Erro);

        return Ok(resultado.Ordem);
    }
    [HttpPost("{id:int}/executar")]
    public async Task<ActionResult<OrdemServico>> Executar(int id)
    {
        var resultado = await _service.ExecutarAsync(id);
        if (!resultado.Ok || resultado.Ordem is null)
            return Conflict(resultado.Erro);

        return Ok(resultado.Ordem);
    }

    [HttpPost("{id:int}/concluir")]
    public async Task<ActionResult<OrdemServico>> Concluir(int id)
    {
        var resultado = await _service.ConcluirAsync(id);
        if (!resultado.Ok || resultado.Ordem is null)
            return Conflict(resultado.Erro);

        return Ok(resultado.Ordem);
    }

    [HttpPost("{id:int}/cancelar")]
    public async Task<ActionResult<OrdemServico>> Cancelar(int id)
    {
        var resultado = await _service.CancelarAsync(id);
        if (!resultado.Ok || resultado.Ordem is null)
            return Conflict(resultado.Erro);

        return Ok(resultado.Ordem);
    }

    
}
