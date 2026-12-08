using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public class LegalEntity : Person
{
    public string LegalName { get; private set; } = null!;
    public string Ruc { get; private set; } = null!;

    public override string DisplayName => LegalName;

    private LegalEntity() { }

    public LegalEntity(string legalName, string ruc)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(legalName),
            "La razón social es obligatoria."
        );
        ApplyRuc(ruc);
        LegalName = legalName.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public void Update(string legalName, string ruc)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(legalName),
            "La razón social es obligatoria."
        );
        ApplyRuc(ruc);
        LegalName = legalName.Trim();
        TouchUpdatedAt();
    }

    private void ApplyRuc(string ruc)
    {
        var digits = new string((ruc ?? string.Empty).Where(char.IsDigit).ToArray());
        DomainException.ThrowIf(digits.Length != 11, "El RUC debe tener 11 dígitos.");
        Ruc = digits;
    }
}
