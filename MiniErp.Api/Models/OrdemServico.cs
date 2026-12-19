namespace MiniErp.Api.Models;

public class OrdemServico
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public StatusOrdemServico Status { get; set; } = StatusOrdemServico.Orcamento;
    public string? Observacoes { get; set; }

    public decimal DescontoTotal { get; set; }
    public decimal ValorSubtotal { get; set; }
    public decimal ValorTotal { get; set; }

    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
    public DateTime? AprovadaEm { get; set; }
    public DateTime? ConcluidaEm { get; set; }

    public List<ItemOrdemServico> Itens { get; set; } = new();
}