using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;

namespace MiniErp.Api.Services;

public record ItemOrdemInput(int ItemCatalogoId, decimal Quantidade, decimal Desconto = 0m);

public record CriarOrdemInput(
    int ClienteId,
    string? Observacoes,
    decimal DescontoTotal,
    IReadOnlyList<ItemOrdemInput> Itens);

public class OrdemServicoService
{
    private readonly AppDbContext _context;

    public OrdemServicoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Ok, string? Erro, OrdemServico? Ordem)> CriarAsync(CriarOrdemInput input)
    {
        if (input.Itens.Count == 0)
            return (false, "A ordem de serviço precisa de pelo menos um item.", null);

        var clienteExiste = await _context.Clientes
            .AnyAsync(c => c.Id == input.ClienteId && c.Ativo);
        if (!clienteExiste)
            return (false, "Cliente não encontrado ou inativo.", null);

        var idsCatalogo = input.Itens.Select(i => i.ItemCatalogoId).Distinct().ToList();
        var catalogo = await _context.ItensCatalogo
            .Where(i => idsCatalogo.Contains(i.Id) && i.Ativo)
            .ToDictionaryAsync(i => i.Id);

        if (catalogo.Count != idsCatalogo.Count)
            return (false, "Um ou mais itens do catálogo não existem ou estão inativos.", null);

        var ordem = new OrdemServico
        {
            Numero = $"OS-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}",
            ClienteId = input.ClienteId,
            Status = StatusOrdemServico.Orcamento,
            Observacoes = input.Observacoes,
            DescontoTotal = Math.Max(0m, input.DescontoTotal),
            CriadoEm = DateTime.UtcNow
        };

        decimal subtotal = 0m;

        foreach (var itemInput in input.Itens)
        {
            if (itemInput.Quantidade <= 0)
                return (false, "Quantidade deve ser maior que zero.", null);

            var itemCatalogo = catalogo[itemInput.ItemCatalogoId];
            var bruto = itemInput.Quantidade * itemCatalogo.PrecoVenda;
            var descontoLinha = Math.Clamp(itemInput.Desconto, 0m, bruto);
            var totalLinha = bruto - descontoLinha;

            subtotal += totalLinha;

            ordem.Itens.Add(new ItemOrdemServico
            {
                ItemCatalogoId = itemCatalogo.Id,
                Quantidade = itemInput.Quantidade,
                PrecoUnitario = itemCatalogo.PrecoVenda,
                Desconto = descontoLinha,
                TotalLinha = totalLinha,
                CfopAplicado = itemCatalogo.Cfop,
                EstoqueBaixado = false
            });
        }

        ordem.ValorSubtotal = subtotal;
        ordem.ValorTotal = Math.Max(0m, subtotal - ordem.DescontoTotal);

        _context.OrdensServico.Add(ordem);
        await _context.SaveChangesAsync();

        return (true, null, ordem);
    }

    public async Task<(bool Ok, string? Erro, OrdemServico? Ordem)> AprovarAsync(int id)
    {
        await using var tx = await _context.Database.BeginTransactionAsync();

        var ordem = await _context.OrdensServico
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (ordem is null)
            return (false, "Ordem de serviço não encontrada.", null);

        if (ordem.Status != StatusOrdemServico.Orcamento)
            return (false, $"Apenas orçamentos podem ser aprovados (status atual: {ordem.Status}).", null);

        // Valida saldo antes de baixar qualquer produto
        foreach (var item in ordem.Itens)
        {
            if (item.ItemCatalogo is null)
                return (false, "Item de catálogo associado em falta.", null);

            if (item.ItemCatalogo.Tipo == TipoItem.Produto && !item.EstoqueBaixado)
            {
                if (item.ItemCatalogo.EstoqueAtual < item.Quantidade)
                {
                    return (false,
                        $"Estoque insuficiente para {item.ItemCatalogo.Codigo} (disponível: {item.ItemCatalogo.EstoqueAtual}, necessário: {item.Quantidade}).",
                        null);
                }
            }
        }

        // Baixa atómica apenas para produtos
        foreach (var item in ordem.Itens)
        {
            if (item.ItemCatalogo!.Tipo == TipoItem.Produto && !item.EstoqueBaixado)
            {
                item.ItemCatalogo.EstoqueAtual -= item.Quantidade;
                item.EstoqueBaixado = true;
            }
        }

        ordem.Status = StatusOrdemServico.Aprovada;
        ordem.AprovadaEm = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, null, ordem);
    }
    public async Task<(bool Ok, string? Erro, OrdemServico? Ordem)> ExecutarAsync(int id)
    {
        var os = await _context.OrdensServico
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (os is null)
            return (false, "Ordem de serviço não encontrada.", null);

        if (os.Status != StatusOrdemServico.Aprovada)
            return (false, $"Apenas OS aprovada pode iniciar execução (status atual: {os.Status}).", null);

        os.Status = StatusOrdemServico.EmExecucao;
        await _context.SaveChangesAsync();
        return (true, null, os);
    }

    public async Task<(bool Ok, string? Erro, OrdemServico? Ordem)> ConcluirAsync(int id)
    {
        var os = await _context.OrdensServico
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (os is null)
            return (false, "Ordem de serviço não encontrada.", null);

        if (os.Status != StatusOrdemServico.EmExecucao)
            return (false, $"Apenas OS em execução pode ser concluída (status atual: {os.Status}).", null);

        os.Status = StatusOrdemServico.Concluida;
        os.ConcluidaEm = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return (true, null, os);
    }

    public async Task<(bool Ok, string? Erro, OrdemServico? Ordem)> CancelarAsync(int id)
    {
        var os = await _context.OrdensServico
            .Include(o => o.Itens)
            .ThenInclude(i => i.ItemCatalogo)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (os is null)
            return (false, "Ordem de serviço não encontrada.", null);

        if (os.Status == StatusOrdemServico.Concluida)
            return (false, "OS concluída não pode ser cancelada.", null);

        if (os.Status == StatusOrdemServico.Cancelada)
            return (true, null, os);

        await using var tx = await _context.Database.BeginTransactionAsync();

        foreach (var item in os.Itens.Where(i => i.EstoqueBaixado))
        {
            var catalogo = item.ItemCatalogo ?? await _context.ItensCatalogo.FindAsync(item.ItemCatalogoId);
            if (catalogo is not null && catalogo.Tipo == TipoItem.Produto)
            {
                catalogo.EstoqueAtual += item.Quantidade;
            }
            item.EstoqueBaixado = false;
        }

        os.Status = StatusOrdemServico.Cancelada;
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, null, os);
    }
}
    