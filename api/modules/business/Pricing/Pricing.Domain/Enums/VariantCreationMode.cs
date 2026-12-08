namespace Pricing.Domain.Enums;

/// <summary>
/// Cómo participa un atributo en la generación de variantes de un tour.
/// </summary>
public enum VariantCreationMode
{
    /// <summary>
    /// La variante se crea recién cuando alguien cotiza o vende esa combinación. Es el modo por
    /// defecto: evita materializar el producto cartesiano de todos los ejes.
    /// </summary>
    Dynamic = 0,

    /// <summary>
    /// Las variantes se pre-crean al configurar los valores. Solo vale la pena cuando hace falta
    /// gestionar algo por combinación desde el día uno (tramos de precio propios, cupos).
    /// </summary>
    Always = 1,

    /// <summary>
    /// El valor nunca entra en la variante: se elige al reservar y viaja como dato de la línea
    /// (restricción alimentaria, punto de recojo). No cambia el precio ni el cupo.
    /// </summary>
    Never = 2,
}
