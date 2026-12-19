namespace MiniErp.Api.Models;

public class ItemOrdemServico
{
    public int Id { get; set; }
    public int OrdemServicoId { get; set; }
    public int ItemCatalogoId { get; set; }
    public ItemCatalogo? ItemCatalogo { get; set; }

    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal Desconto { get; set; }
    public decimal TotalLinha { get; set; }

    // Snapshot fiscal/operacional do momento da OS
    public string? CfopAplicado { get; set; }
    public bool EstoqueBaixado { get; set; }
}