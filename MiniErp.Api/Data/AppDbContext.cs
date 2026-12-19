using Microsoft.EntityFrameworkCore;
using MiniErp.Api.Models;

namespace MiniErp.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<ItemCatalogo> ItensCatalogo => Set<ItemCatalogo>();
    public DbSet<OrdemServico> OrdensServico => Set<OrdemServico>();
    public DbSet<ItemOrdemServico> ItensOrdemServico => Set<ItemOrdemServico>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("Clientes");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Documento).IsRequired();
            entity.HasIndex(c => c.Documento).IsUnique();
        });

        modelBuilder.Entity<ItemCatalogo>(entity =>
        {
            entity.ToTable("ItensCatalogo");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Codigo).IsRequired();
            entity.HasIndex(i => i.Codigo).IsUnique();
            entity.Property(i => i.PrecoVenda).HasConversion<string>();
            entity.Property(i => i.EstoqueAtual).HasConversion<string>();
        });

        modelBuilder.Entity<OrdemServico>(entity =>
        {
            entity.ToTable("OrdensServico");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Numero).IsRequired().HasMaxLength(30);
            entity.HasIndex(o => o.Numero).IsUnique();

            entity.Property(o => o.DescontoTotal).HasConversion<string>();
            entity.Property(o => o.ValorSubtotal).HasConversion<string>();
            entity.Property(o => o.ValorTotal).HasConversion<string>();

            entity.HasOne(o => o.Cliente)
                .WithMany()
                .HasForeignKey(o => o.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(o => o.Itens)
                .WithOne()
                .HasForeignKey(i => i.OrdemServicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ItemOrdemServico>(entity =>
        {
            entity.ToTable("ItensOrdemServico");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.CfopAplicado).HasMaxLength(10);

            entity.Property(i => i.Quantidade).HasConversion<string>();
            entity.Property(i => i.PrecoUnitario).HasConversion<string>();
            entity.Property(i => i.Desconto).HasConversion<string>();
            entity.Property(i => i.TotalLinha).HasConversion<string>();

            entity.HasOne(i => i.ItemCatalogo)
                .WithMany()
                .HasForeignKey(i => i.ItemCatalogoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}