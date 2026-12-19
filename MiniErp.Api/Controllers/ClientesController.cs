using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;

namespace MiniErp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientesController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Cliente>>> GetAll([FromQuery] bool? apenasAtivos = true)
    {
        var query = _context.Clientes.AsQueryable();

        if (apenasAtivos == true)
            query = query.Where(c => c.Ativo);

        var clientes = await query
            .OrderBy(c => c.NomeOuRazaoSocial)
            .ToListAsync();

        return Ok(clientes);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Cliente>> GetById(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();

        return Ok(cliente);
    }

    [HttpPost]
    public async Task<ActionResult<Cliente>> Create([FromBody] Cliente cliente)
    {
        if (string.IsNullOrWhiteSpace(cliente.NomeOuRazaoSocial))
            return BadRequest("NomeOuRazaoSocial é obrigatório.");

        if (string.IsNullOrWhiteSpace(cliente.Documento))
            return BadRequest("Documento é obrigatório.");

        var documentoLimpo = cliente.Documento.Trim();
        var jaExiste = await _context.Clientes.AnyAsync(c => c.Documento == documentoLimpo);
        if (jaExiste)
            return Conflict("Já existe um cliente cadastrado com este documento.");

        cliente.Id = 0;
        cliente.Documento = documentoLimpo;
        cliente.CriadoEm = DateTime.UtcNow;

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = cliente.Id }, cliente);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] Cliente input)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();

        var documentoLimpo = input.Documento.Trim();
        var duplicado = await _context.Clientes
            .AnyAsync(c => c.Documento == documentoLimpo && c.Id != id);
        if (duplicado)
            return Conflict("Outro cliente já utiliza este documento.");

        cliente.NomeOuRazaoSocial = input.NomeOuRazaoSocial;
        cliente.TipoPessoa = input.TipoPessoa;
        cliente.Documento = documentoLimpo;
        cliente.Email = input.Email;
        cliente.Telefone = input.Telefone;
        cliente.RegimeTributario = input.RegimeTributario;
        cliente.Ativo = input.Ativo;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var cliente = await _context.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();

        // Soft delete para preservar histórico fiscal/OS futuramente
        cliente.Ativo = false;
        await _context.SaveChangesAsync();

        return NoContent();
    }
}