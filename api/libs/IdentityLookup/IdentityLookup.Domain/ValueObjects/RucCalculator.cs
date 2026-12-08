using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Cálculos relacionados al RUC peruano. Reglas SUNAT, algoritmo módulo 11 para el dígito
/// verificador del RUC (publicado por SUNAT; determinístico).
/// </summary>
public static class RucCalculator
{
    private static readonly int[] Factors = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Calcula el dígito verificador para los primeros 10 dígitos de un RUC peruano.
    /// Algoritmo SUNAT módulo 11:
    ///   1. Multiplicar cada uno de los 10 dígitos por el factor correspondiente [5,4,3,2,7,6,5,4,3,2].
    ///   2. Sumar los productos.
    ///   3. resto = suma mod 11.
    ///   4. digito = 11 - resto.
    ///   5. Si digito == 10 → 0; si digito == 11 → 1; en caso contrario → digito.
    /// </summary>
    /// <param name="firstTenDigits">Los 10 primeros dígitos del RUC (11 dígitos totales).</param>
    public static int ComputeRucCheckDigit(string firstTenDigits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstTenDigits);
        if (firstTenDigits.Length != 10)
            throw new ArgumentException(
                "Se esperaban exactamente 10 dígitos.",
                nameof(firstTenDigits)
            );

        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            if (!char.IsDigit(firstTenDigits[i]))
                throw new ArgumentException(
                    "Los dígitos del RUC deben ser numéricos.",
                    nameof(firstTenDigits)
                );
            sum += (firstTenDigits[i] - '0') * Factors[i];
        }

        var remainder = sum % 11;
        var digit = 11 - remainder;
        return digit switch
        {
            10 => 0,
            11 => 1,
            _ => digit,
        };
    }

    /// <summary>
    /// Deriva el RUC 10 ("persona natural con negocio") a partir de un DNI de 8 dígitos:
    ///   RUC = prefijo("10") + DNI + dígito_verificador.
    /// El RUC resultante NO garantiza estar registrado ante SUNAT — solo es el candidato.
    /// El prefijo se toma de <see cref="RucKindInfo"/> para mantener un único SSOT.
    /// </summary>
    public static string ComputeRuc10FromDni(string dni)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);
        var clean = dni.Trim();
        if (clean.Length != 8 || !clean.All(char.IsDigit))
            throw new ArgumentException("DNI debe tener 8 dígitos numéricos.", nameof(dni));

        var firstTen = RucKindInfo.From(RucKind.NaturalFromDni).Code + clean;
        var check = ComputeRucCheckDigit(firstTen);
        return firstTen + check;
    }
}
