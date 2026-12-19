namespace MiniErp.Api.Models;

public class Cliente
{
    public int Id { get; set; }
    public string NomeOuRazaoSocial { get; set; } = string.Empty;
    public TipoPessoa TipoPessoa { get; set; } = TipoPessoa.Fisica;
    public string Documento { get; set; } = string.Empty; // CPF ou CNPJ
    public string? Email { get; set; }
    public string? Telefone { get; set; }
    public RegimeTributario RegimeTributario { get; set; } = RegimeTributario.Isento;
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}