namespace MiniErp.Api.Models;

public class ItemCatalogo
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public TipoItem Tipo { get; set; } = TipoItem.Produto;
    public string Unidade { get; set; } = "UN"; // UN, HR, KG, etc.
    public decimal PrecoVenda { get; set; }
    public decimal EstoqueAtual { get; set; } = 0;

    // Campos fiscais básicos (opcionais)
    public string? Ncm { get; set; }
    public string? Cfop { get; set; }
    public string? CsosnCst { get; set; }

    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}