using Microsoft.EntityFrameworkCore;
using People.Domain.Entities;
using People.Domain.Enums;
using People.Domain.Repositories;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings;

/// <summary>
/// Resuelve el cliente de una reserva por XOR: existente o in-situ (persona natural mínima).
/// Compartido por alta y edición para no duplicar la lógica de duplicados ni el documento
/// provisorio. La persona se crea sin documento real (`PENDING-*`, reemplazable después).
/// </summary>
internal static class BookingCustomerResolver
{
    private const string PendingDocumentPrefix = "PENDING-";

    internal static async Task<Customer> ResolveAsync(
        IUnitOfWork uow,
        IPersonRepository persons,
        ICustomerRepository customers,
        Guid? customerId,
        NewCustomerInput? newCustomer,
        Guid languageId,
        CancellationToken ct
    )
    {
        if (customerId.HasValue)
        {
            var existing = await customers.FindByIdAsync(customerId.Value, ct);
            if (existing is null)
                throw new NotFoundException($"Cliente con Id '{customerId}' no encontrado.");
            return existing;
        }

        var input = newCustomer!;
        var email = input.Email?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(email))
        {
            var personId = await uow.Query<ContactEmail>()
                .AsNoTracking()
                .Where(x => x.IsActive && x.Email == email)
                .Select(x => (Guid?)x.PersonId)
                .FirstOrDefaultAsync(ct);
            if (personId is not null)
            {
                var withRole = await customers.FindByPersonIdAsync(personId.Value, ct);
                if (withRole is not null)
                {
                    var who = withRole.Person?.DisplayName ?? "ese cliente";
                    throw new ConflictException(
                        $"Ya existe un cliente con ese correo ({who}). "
                            + "Selecciónalo desde la búsqueda en vez de crearlo."
                    );
                }

                var reused = await persons.FindByIdAsync(personId.Value, ct);
                if (reused is not null)
                {
                    var attached = new Customer(reused.Id, languageId);
                    customers.Add(attached);
                    return attached;
                }
            }
        }

        var person = new NaturalPerson(
            input.FullName.Trim(),
            IdDocumentType.Dni,
            PendingDocumentPrefix + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()
        );
        persons.Add(person);

        PersonContactSync.Apply(
            person,
            string.IsNullOrWhiteSpace(input.Phone)
                ? []
                : [new PhoneInput(input.Phone.Trim(), PhoneType.Mobile, true)],
            string.IsNullOrEmpty(email)
                ? []
                : [new EmailInput(email, ContactEmailType.Personal, true)],
            []
        );

        var entity = new Customer(person.Id, languageId);
        customers.Add(entity);
        return entity;
    }
}
