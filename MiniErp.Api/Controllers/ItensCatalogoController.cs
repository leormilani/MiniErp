using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;

namespace MiniErp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItensCatalogoController : ControllerBase
{
    private readonly AppDbContext _context;

    public ItensCatalogoController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ItemCatalogo>>> GetAll(
        [FromQuery] bool? apenasAtivos = true,
        [FromQuery] TipoItem? tipo = null)
    {
        var query = _context.ItensCatalogo.AsQueryable();

        if (apenasAtivos == true)
            query = query.Where(i => i.Ativo);

        if (tipo.HasValue)
            query = query.Where(i => i.Tipo == tipo.Value);

        var itens = await query
            .OrderBy(i => i.Codigo)
            .ToListAsync();

        return Ok(itens);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ItemCatalogo>> GetById(int id)
    {
        var item = await _context.ItensCatalogo.FindAsync(id);
        if (item is null)
            return NotFound();

        return Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<ItemCatalogo>> Create([FromBody] ItemCatalogo item)
    {
        if (string.IsNullOrWhiteSpace(item.Codigo))
            return BadRequest("Codigo é obrigatório.");

        if (string.IsNullOrWhiteSpace(item.Descricao))
            return BadRequest("Descricao é obrigatória.");

        if (item.PrecoVenda < 0)
            return BadRequest("PrecoVenda não pode ser negativo.");

        var codigoLimpo = item.Codigo.Trim().ToUpperInvariant();
        var jaExiste = await _context.ItensCatalogo.AnyAsync(i => i.Codigo == codigoLimpo);
        if (jaExiste)
            return Conflict("Já existe um item cadastrado com este código.");

        item.Id = 0;
        item.Codigo = codigoLimpo;
        item.Unidade = string.IsNullOrWhiteSpace(item.Unidade)
            ? "UN"
            : item.Unidade.Trim().ToUpperInvariant();
        item.CriadoEm = DateTime.UtcNow;

        _context.ItensCatalogo.Add(item);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ItemCatalogo input)
    {
        var item = await _context.ItensCatalogo.FindAsync(id);
        if (item is null)
            return NotFound();

        if (input.PrecoVenda < 0)
            return BadRequest("PrecoVenda não pode ser negativo.");

        var codigoLimpo = input.Codigo.Trim().ToUpperInvariant();
        var duplicado = await _context.ItensCatalogo
            .AnyAsync(i => i.Codigo == codigoLimpo && i.Id != id);
        if (duplicado)
            return Conflict("Outro item já utiliza este código.");

        item.Codigo = codigoLimpo;
        item.Descricao = input.Descricao;
        item.Tipo = input.Tipo;
        item.Unidade = string.IsNullOrWhiteSpace(input.Unidade)
            ? "UN"
            : input.Unidade.Trim().ToUpperInvariant();
        item.PrecoVenda = input.PrecoVenda;
        item.EstoqueAtual = input.EstoqueAtual;
        item.Ncm = input.Ncm;
        item.Cfop = input.Cfop;
        item.CsosnCst = input.CsosnCst;
        item.Ativo = input.Ativo;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.ItensCatalogo.FindAsync(id);
        if (item is null)
            return NotFound();

        item.Ativo = false;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}