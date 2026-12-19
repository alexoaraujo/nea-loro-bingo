using System.Security.Cryptography;

namespace NeaLotoBingo.Dominio.Sorteio;

/// <summary>Gera uma permutação criptograficamente segura dos números de 1 a 90.</summary>
public static class Loto90
{
    public const int QuantidadeBolas = 90;
    public const int NumeroMinimo = 1;
    public const int NumeroMaximo = 90;

    public static IReadOnlyList<int> CriarSequencia()
    {
        var numeros = Enumerable.Range(NumeroMinimo, QuantidadeBolas).ToArray();

        // Fisher-Yates descendente com amostragem inteira sem viés.
        for (var i = numeros.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (numeros[i], numeros[j]) = (numeros[j], numeros[i]);
        }

        return Array.AsReadOnly(numeros);
    }

    public static void ValidarNumero(int numero)
    {
        if (numero is < NumeroMinimo or > NumeroMaximo)
            throw new ArgumentOutOfRangeException(nameof(numero), numero, "A bola deve estar entre 1 e 90.");
    }
}
