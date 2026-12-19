namespace NeaLotoBingo.Api;

public sealed record RespostaSaude(
    string Estado,
    string Aplicacao,
    string Versao);

public sealed record RespostaProntidao(
    string Estado,
    string Detalhe);
