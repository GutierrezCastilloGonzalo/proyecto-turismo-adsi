namespace IdentityLookup.Domain.Entities;

/// <summary>
/// Cache de consultas por DNI a RENIEC/API Peru.
/// Almacena el resultado para que consultas repetidas no golpeen la API externa.
/// </summary>
public class NaturalPersonCache : IdentityLookupEntity
{
    public string Dni { get; private set; } = null!;
    public string Names { get; private set; } = null!;
    public string PaternalSurname { get; private set; } = null!;
    public string MaternalSurname { get; private set; } = null!;
    public string Name { get; private set; } = null!; // NombreCompleto

    private NaturalPersonCache() { }

    public NaturalPersonCache(
        string dni,
        string names,
        string paternalSurname,
        string maternalSurname,
        string name
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dni);
        ArgumentException.ThrowIfNullOrWhiteSpace(names);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Dni = dni.Trim();
        Names = names.Trim();
        PaternalSurname = paternalSurname.Trim();
        MaternalSurname = maternalSurname.Trim();
        Name = name.Trim();
    }

    public void UpdateData(
        string names,
        string paternalSurname,
        string maternalSurname,
        string name
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Names = names.Trim();
        PaternalSurname = paternalSurname.Trim();
        MaternalSurname = maternalSurname.Trim();
        Name = name.Trim();
    }

    /// <summary>
    /// Merge field-by-field desde un cache fresco (recién traído de RENIEC). Solo pisa los
    /// campos cuyo valor fresco es no-vacío — si la fuente externa devuelve vacío, se preserva
    /// el cache actual (defensa contra fallas parciales del scraping).
    /// </summary>
    public void MergeFromFresh(NaturalPersonCache fresh)
    {
        if (!string.IsNullOrWhiteSpace(fresh.Names))
            Names = fresh.Names.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.PaternalSurname))
            PaternalSurname = fresh.PaternalSurname.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.MaternalSurname))
            MaternalSurname = fresh.MaternalSurname.Trim();
        if (!string.IsNullOrWhiteSpace(fresh.Name))
            Name = fresh.Name.Trim();
    }
}
