using People.Domain.Entities;
using People.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application;

internal static class PersonResolver
{
    public static async Task<Person> ResolveAsync(
        IPersonRepository persons,
        string kind,
        string displayName,
        string? documentType,
        string? documentNumber,
        CancellationToken ct,
        bool naturalOnly = false
    )
    {
        if (naturalOnly && kind != "Natural")
            throw new DomainException("El asesor debe ser persona natural.");

        if (kind == "Legal")
        {
            var ruc = new string((documentNumber ?? "").Where(char.IsDigit).ToArray());
            var legal = await persons.FindLegalByRucAsync(ruc, ct);
            if (legal is null)
            {
                legal = new LegalEntity(displayName, ruc);
                persons.Add(legal);
            }
            else
                legal.Update(displayName, ruc);

            return legal;
        }

        var docType = PersonContactSync.ParseNaturalDocument(documentType);
        var normalized = NaturalPerson.NormalizeDocument(documentNumber!);
        var natural = await persons.FindNaturalByDocumentAsync(docType, normalized, ct);
        if (natural is null)
        {
            natural = new NaturalPerson(displayName, docType, documentNumber!);
            persons.Add(natural);
        }
        else
        {
            natural.UpdateName(displayName, natural.FirstLastName, natural.SecondLastName);
            natural.ChangeDocument(docType, documentNumber!);
        }

        return natural;
    }
}
