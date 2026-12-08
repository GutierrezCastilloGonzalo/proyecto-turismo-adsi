using Auth.Domain.Entities;
using Auth.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using People.Domain.Entities;
using People.Domain.Enums;

namespace Auth.Infrastructure.Seeders;

/// <summary>
/// Da ficha civil a una cuenta sembrada: busca la persona por documento (o la crea), le
/// cuelga el email de la cuenta como principal y enlaza. Lo comparten el seed del Superadmin
/// y el del Asesor para que las dos cuentas arranquen completas.
/// </summary>
internal static class SeedPersonLinker
{
    public static async Task EnsureAsync(
        DbContext db,
        Account account,
        SeedPersonOptions person,
        ILogger logger,
        CancellationToken ct
    )
    {
        if (account.PersonId is not null)
            return;

        if (
            string.IsNullOrWhiteSpace(person.DocumentNumber)
            || string.IsNullOrWhiteSpace(person.FirstName)
        )
        {
            logger.LogInformation(
                "Seed {Email}: sin FirstName/DocumentNumber; la cuenta queda sin ficha civil",
                account.Email
            );
            return;
        }

        var type = person.DocumentType.Trim().ToUpperInvariant() switch
        {
            "PASSPORT" => IdDocumentType.Passport,
            _ => IdDocumentType.Dni,
        };
        var normalized = NaturalPerson.NormalizeDocument(person.DocumentNumber);

        var natural = await db.Set<NaturalPerson>()
            .Include(p => p.ContactEmails)
            .FirstOrDefaultAsync(
                p => p.DocumentType == type && p.NormalizedDocumentNumber == normalized,
                ct
            );

        if (natural is null)
        {
            natural = new NaturalPerson(
                person.FirstName,
                type,
                person.DocumentNumber,
                person.FirstLastName,
                person.SecondLastName
            );
            db.Set<NaturalPerson>().Add(natural);
            logger.LogInformation(
                "Persona {Name} ({Doc}) creada para {Email}",
                natural.DisplayName,
                person.DocumentNumber,
                account.Email
            );
        }

        if (natural.PrimaryEmail is null)
            natural.AddEmail(account.Email, ContactEmailType.Work, isPrimary: true);

        await db.SaveChangesAsync(ct);

        account.LinkToPerson(natural.Id);
        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Cuenta {Email} enlazada a la persona {PersonId}",
            account.Email,
            natural.Id
        );
    }
}
