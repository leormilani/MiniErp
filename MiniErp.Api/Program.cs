using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Data;
using MiniErp.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddScoped<MiniErp.Api.Services.OrdemServicoService>();

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=minierp.db";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "https://minierp-web-nine.vercel.app"
            )
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!await db.Clientes.AnyAsync())
    {
        db.Clientes.Add(new Cliente
        {
            NomeOuRazaoSocial = "Cliente Padrão",
            TipoPessoa = TipoPessoa.Fisica,
            Documento = "00000000000",
            Ativo = true,
            CriadoEm = DateTime.UtcNow
        });
    }

    if (!await db.ItensCatalogo.AnyAsync())
    {
        db.ItensCatalogo.AddRange(
            new ItemCatalogo
            {
                Codigo = "SRV-001",
                Descricao = "Serviço Técnico Padrão",
                Tipo = TipoItem.Servico,
                PrecoVenda = 150.00m,
                EstoqueAtual = 0m,
                Cfop = "5933",
                Ativo = true
            },
            new ItemCatalogo
            {
                Codigo = "PRD-001",
                Descricao = "Peça / Insumo Padrão",
                Tipo = TipoItem.Produto,
                PrecoVenda = 80.00m,
                EstoqueAtual = 50m,
                Cfop = "5102",
                Ativo = true
            }
        );
    }

    await db.SaveChangesAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("FrontendPolicy");

app.UseAuthorization();
app.MapControllers();

app.Run();