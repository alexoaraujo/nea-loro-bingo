using System.Security.Cryptography;

namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Política inicial: seleciona 15 números distintos uniformemente no intervalo 1..90,
/// ordena-os e os divide em três grupos consecutivos de cinco.
/// Não presume colunas por dezenas nem reproduz distribuição legada não comprovada.
/// </summary>
public static class GeradorCartela15
{
    public static Cartela15 Gerar()
    {
        var disponiveis = Enumerable.Range(1, 90).ToArray();
        for (var i = 0; i < Cartela15.QuantidadePosicoes; i++)
        {
            var j = RandomNumberGenerator.GetInt32(i, disponiveis.Length);
            (disponiveis[i], disponiveis[j]) = (disponiveis[j], disponiveis[i]);
        }

        var selecionados = disponiveis
            .Take(Cartela15.QuantidadePosicoes)
            .Order()
            .ToArray();

        return new Cartela15(selecionados);
    }
}
