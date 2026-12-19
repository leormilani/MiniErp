using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;
using MiniErp.Api.Services;

namespace MiniErp.Tests;

public class OrdemServicoServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public OrdemServicoServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new AppDbContext(_options);
        context.Database.EnsureCreated();
    }

    private static async Task<(int clienteId, int produtoId, int servicoId)> SeedBaseAsync(
        AppDbContext context,
        decimal estoqueProduto = 10m)
    {
        var cliente = new Cliente
        {
            NomeOuRazaoSocial = "Cliente Teste",
            TipoPessoa = TipoPessoa.Juridica,
            Documento = "11222333000181",
            RegimeTributario = RegimeTributario.SimplesNacional,
            Ativo = true
        };

        var produto = new ItemCatalogo
        {
            Codigo = "PRD-01",
            Descricao = "Peça Teste",
            Tipo = TipoItem.Produto,
            Unidade = "UN",
            PrecoVenda = 50m,
            EstoqueAtual = estoqueProduto,
            Ativo = true
        };

        var servico = new ItemCatalogo
        {
            Codigo = "SRV-01",
            Descricao = "Mão de Obra",
            Tipo = TipoItem.Servico,
            Unidade = "HR",
            PrecoVenda = 120m,
            EstoqueAtual = 0m,
            Ativo = true
        };

        context.Clientes.Add(cliente);
        context.ItensCatalogo.AddRange(produto, servico);
        await context.SaveChangesAsync();

        return (cliente.Id, produto.Id, servico.Id);
    }

    [Fact]
    public async Task Aprovar_DeveBaixarEstoqueDeProduto_EIgnorarServico()
    {
        await using var context = new AppDbContext(_options);
        var (clienteId, produtoId, servicoId) = await SeedBaseAsync(context, estoqueProduto: 10m);
        var service = new OrdemServicoService(context);

        var criada = await service.CriarAsync(new CriarOrdemInput(
            clienteId,
            "OS mista",
            0m,
            [
                new ItemOrdemInput(produtoId, 3m, 0m),
                new ItemOrdemInput(servicoId, 2m, 0m)
            ]));
        Assert.True(criada.Ok);

        var aprovada = await service.AprovarAsync(criada.Ordem!.Id);
        var produtoDb = await context.ItensCatalogo.FindAsync(produtoId);

        Assert.True(aprovada.Ok);
        Assert.Equal(StatusOrdemServico.Aprovada, aprovada.Ordem!.Status);
        Assert.NotNull(aprovada.Ordem.AprovadaEm);
        Assert.Equal(7m, produtoDb!.EstoqueAtual);
        Assert.True(aprovada.Ordem.Itens.First(i => i.ItemCatalogoId == produtoId).EstoqueBaixado);
        Assert.False(aprovada.Ordem.Itens.First(i => i.ItemCatalogoId == servicoId).EstoqueBaixado);
    }

    [Fact]
    public async Task Aprovar_ComSaldoInsuficiente_NaoDeveFazerBaixaParcial()
    {
        await using var context = new AppDbContext(_options);
        var (clienteId, produtoId, _) = await SeedBaseAsync(context, estoqueProduto: 2m);
        var service = new OrdemServicoService(context);

        var criada = await service.CriarAsync(new CriarOrdemInput(
            clienteId,
            "Sem saldo",
            0m,
            [new ItemOrdemInput(produtoId, 5m, 0m)]));
        Assert.True(criada.Ok);

        var aprovacao = await service.AprovarAsync(criada.Ordem!.Id);

        var produtoDb = await context.ItensCatalogo.FindAsync(produtoId);
        var osDb = await context.OrdensServico.FindAsync(criada.Ordem.Id);

        Assert.False(aprovacao.Ok);
        Assert.Equal(2m, produtoDb!.EstoqueAtual);
        Assert.Equal(StatusOrdemServico.Orcamento, osDb!.Status);
    }

    [Fact]
    public async Task CicloExecutarConcluir_BloqueiaCancelamentoAposConclusao()
    {
        await using var context = new AppDbContext(_options);
        var (clienteId, produtoId, _) = await SeedBaseAsync(context, estoqueProduto: 10m);
        var service = new OrdemServicoService(context);

        var criada = await service.CriarAsync(new CriarOrdemInput(
            clienteId,
            "Fluxo completo",
            0m,
            [new ItemOrdemInput(produtoId, 4m, 0m)]));

        var id = criada.Ordem!.Id;
        Assert.True((await service.AprovarAsync(id)).Ok);
        Assert.True((await service.ExecutarAsync(id)).Ok);

        var concluida = await service.ConcluirAsync(id);
        Assert.True(concluida.Ok);
        Assert.Equal(StatusOrdemServico.Concluida, concluida.Ordem!.Status);
        Assert.NotNull(concluida.Ordem.ConcluidaEm);

        var cancelarAposConcluir = await service.CancelarAsync(id);
        Assert.False(cancelarAposConcluir.Ok);
    }

    [Fact]
    public async Task Cancelar_AposAprovar_DeveEstornarEstoque()
    {
        await using var context = new AppDbContext(_options);
        var (clienteId, produtoId, _) = await SeedBaseAsync(context, estoqueProduto: 10m);
        var service = new OrdemServicoService(context);

        var criada = await service.CriarAsync(new CriarOrdemInput(
            clienteId,
            "Cancelamento com estorno",
            0m,
            [new ItemOrdemInput(produtoId, 4m, 0m)]));

        var id = criada.Ordem!.Id;
        Assert.True((await service.AprovarAsync(id)).Ok);

        var cancelada = await service.CancelarAsync(id);
        var produtoDb = await context.ItensCatalogo.FindAsync(produtoId);

        Assert.True(cancelada.Ok);
        Assert.Equal(StatusOrdemServico.Cancelada, cancelada.Ordem!.Status);
        Assert.Equal(10m, produtoDb!.EstoqueAtual);
        Assert.All(cancelada.Ordem.Itens, i => Assert.False(i.EstoqueBaixado));
    }

    public void Dispose() => _connection.Dispose();
}