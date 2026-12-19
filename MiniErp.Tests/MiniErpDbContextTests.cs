using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;

namespace MiniErp.Tests;

public class MiniErpDbContextTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AppDbContext> _options;

    public MiniErpDbContextTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new AppDbContext(_options);
        context.Database.EnsureCreated();
    }

    [Fact]
    public async Task NaoDevePermitir_ClienteComDocumentoDuplicado()
    {
        await using var context = new AppDbContext(_options);

        context.Clientes.Add(new Cliente
        {
            NomeOuRazaoSocial = "Cliente Um",
            TipoPessoa = TipoPessoa.Juridica,
            Documento = "12345678000199",
            RegimeTributario = RegimeTributario.SimplesNacional
        });
        await context.SaveChangesAsync();

        context.Clientes.Add(new Cliente
        {
            NomeOuRazaoSocial = "Cliente Dois",
            TipoPessoa = TipoPessoa.Juridica,
            Documento = "12345678000199",
            RegimeTributario = RegimeTributario.SimplesNacional
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task NaoDevePermitir_ItemCatalogoComCodigoDuplicado()
    {
        await using var context = new AppDbContext(_options);

        context.ItensCatalogo.Add(new ItemCatalogo
        {
            Codigo = "SRV-01",
            Descricao = "Serviço A",
            Tipo = TipoItem.Servico,
            Unidade = "HR",
            PrecoVenda = 120m
        });
        await context.SaveChangesAsync();

        context.ItensCatalogo.Add(new ItemCatalogo
        {
            Codigo = "SRV-01",
            Descricao = "Serviço B",
            Tipo = TipoItem.Servico,
            Unidade = "HR",
            PrecoVenda = 150m
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SoftDelete_DeveManterRegistroNoBancoMasMarcarComoInativo()
    {
        await using var context = new AppDbContext(_options);

        var cliente = new Cliente
        {
            NomeOuRazaoSocial = "Cliente Soft Delete",
            TipoPessoa = TipoPessoa.Fisica,
            Documento = "12345678901",
            RegimeTributario = RegimeTributario.Isento
        };

        context.Clientes.Add(cliente);
        await context.SaveChangesAsync();

        cliente.Ativo = false;
        await context.SaveChangesAsync();

        var persisted = await context.Clientes.FindAsync(cliente.Id);
        Assert.NotNull(persisted);
        Assert.False(persisted.Ativo);
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}