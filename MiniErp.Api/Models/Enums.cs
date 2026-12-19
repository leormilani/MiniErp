namespace MiniErp.Api.Models;

public enum TipoPessoa
{
    Fisica = 1,
    Juridica = 2
}

public enum RegimeTributario
{
    Isento = 0,
    SimplesNacional = 1,
    LucroPresumido = 2,
    LucroReal = 3
}

public enum TipoItem
{
    Produto = 1,
    Servico = 2
}

public enum StatusOrdemServico
{
    Orcamento = 1,
    Aprovada = 2,
    EmExecucao = 3,
    Concluida = 4,
    Cancelada = 5
}