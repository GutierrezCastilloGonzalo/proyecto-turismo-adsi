using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace People.Domain.Entities;

public abstract class Person : AggregateRoot
{
    public abstract string DisplayName { get; }

    private readonly List<Address> _addresses = [];
    public IReadOnlyCollection<Address> Addresses => _addresses.AsReadOnly();

    private readonly List<Phone> _phones = [];
    public IReadOnlyCollection<Phone> Phones => _phones.AsReadOnly();

    private readonly List<ContactEmail> _contactEmails = [];
    public IReadOnlyCollection<ContactEmail> ContactEmails => _contactEmails.AsReadOnly();

    public Address? DefaultAddress => _addresses.FirstOrDefault(a => a.IsDefault && a.IsActive);
    public Address? DocumentAddress =>
        _addresses.FirstOrDefault(a => a.IsDocumentAddress && a.IsActive);
    public Phone? PrimaryPhone => _phones.FirstOrDefault(p => p.IsPrimary && p.IsActive);
    public ContactEmail? PrimaryEmail =>
        _contactEmails.FirstOrDefault(e => e.IsPrimary && e.IsActive);

    public Address AddAddress(
        string line,
        string? label = null,
        string? reference = null,
        string? postalCode = null,
        string? ubigeoSunat = null,
        bool markAsDefault = false,
        bool markAsDocumentAddress = false
    )
    {
        var isFirst = _addresses.Count == 0;
        var addr = new Address(
            Id,
            line,
            label,
            reference,
            postalCode,
            ubigeoSunat,
            isDefault: isFirst || markAsDefault,
            isDocumentAddress: markAsDocumentAddress
        );
        if (markAsDefault && !isFirst)
        {
            foreach (var a in _addresses)
                a.UnmarkAsDefault();
        }

        if (markAsDocumentAddress)
        {
            foreach (var a in _addresses)
                a.UnmarkAsDocumentAddress();
        }

        _addresses.Add(addr);
        return addr;
    }

    public Phone AddPhone(string number, Enums.PhoneType type, bool isPrimary)
    {
        if (isPrimary)
        {
            foreach (var p in _phones)
                p.UnmarkPrimary();
        }

        var phone = new Phone(Id, number, type, isPrimary || _phones.Count == 0);
        _phones.Add(phone);
        return phone;
    }

    public ContactEmail AddEmail(string email, Enums.ContactEmailType type, bool isPrimary)
    {
        if (isPrimary)
        {
            foreach (var e in _contactEmails)
                e.UnmarkPrimary();
        }

        var item = new ContactEmail(Id, email, type, isPrimary || _contactEmails.Count == 0);
        _contactEmails.Add(item);
        return item;
    }

    /// <summary>
    /// Sincroniza teléfonos, correos y direcciones con la lista entrante, preservando
    /// la identidad (Id, CreatedAt) de los registros que siguen presentes. Solo se
    /// eliminan los que ya no aparecen en la lista entrante y solo se crean los
    /// genuinamente nuevos; el resto se actualiza in-place para no destruir el
    /// historial de auditoría (ver revisión de código sobre `ReplaceContacts`).
    /// </summary>
    public void ReplaceContacts(
        IReadOnlyList<(string Number, Enums.PhoneType Type, bool IsPrimary)> phones,
        IReadOnlyList<(string Email, Enums.ContactEmailType Type, bool IsPrimary)> emails,
        IReadOnlyList<(
            string Line,
            string? Label,
            string? Reference,
            string? PostalCode,
            string? UbigeoSunat,
            bool IsDefault,
            bool IsDocumentAddress
        )> addresses
    )
    {
        SyncPhones(phones);
        SyncEmails(emails);
        SyncAddresses(addresses);
    }

    private void SyncPhones(
        IReadOnlyList<(string Number, Enums.PhoneType Type, bool IsPrimary)> incoming
    )
    {
        var remaining = new List<Phone>(_phones);
        var ordered = new List<Phone>(incoming.Count);

        foreach (var item in incoming)
        {
            var matchIndex = remaining.FindIndex(p => IsSamePhoneNumber(p.Number, item.Number));
            Phone phone;
            if (matchIndex >= 0)
            {
                phone = remaining[matchIndex];
                remaining.RemoveAt(matchIndex);
                phone.UpdateDetails(item.Number, item.Type);
            }
            else
            {
                phone = new Phone(Id, item.Number, item.Type, isPrimary: false);
                _phones.Add(phone);
            }
            ordered.Add(phone);
        }

        foreach (var stale in remaining)
            _phones.Remove(stale);

        ApplyExclusiveFlag(
            ordered,
            incoming.Select(i => i.IsPrimary).ToList(),
            fallbackToFirst: true,
            mark: p => p.MarkPrimary(),
            unmark: p => p.UnmarkPrimary()
        );
    }

    private void SyncEmails(
        IReadOnlyList<(string Email, Enums.ContactEmailType Type, bool IsPrimary)> incoming
    )
    {
        var remaining = new List<ContactEmail>(_contactEmails);
        var ordered = new List<ContactEmail>(incoming.Count);

        foreach (var item in incoming)
        {
            var matchIndex = remaining.FindIndex(e => IsSameEmail(e.Email, item.Email));
            ContactEmail email;
            if (matchIndex >= 0)
            {
                email = remaining[matchIndex];
                remaining.RemoveAt(matchIndex);
                email.UpdateDetails(item.Email, item.Type);
            }
            else
            {
                email = new ContactEmail(Id, item.Email, item.Type, isPrimary: false);
                _contactEmails.Add(email);
            }
            ordered.Add(email);
        }

        foreach (var stale in remaining)
            _contactEmails.Remove(stale);

        ApplyExclusiveFlag(
            ordered,
            incoming.Select(i => i.IsPrimary).ToList(),
            fallbackToFirst: true,
            mark: e => e.MarkPrimary(),
            unmark: e => e.UnmarkPrimary()
        );
    }

    private void SyncAddresses(
        IReadOnlyList<(
            string Line,
            string? Label,
            string? Reference,
            string? PostalCode,
            string? UbigeoSunat,
            bool IsDefault,
            bool IsDocumentAddress
        )> incoming
    )
    {
        var remaining = new List<Address>(_addresses);
        var ordered = new List<Address>(incoming.Count);

        foreach (var item in incoming)
        {
            var matchIndex = remaining.FindIndex(a => IsSameAddressLine(a.Line, item.Line));
            Address address;
            if (matchIndex >= 0)
            {
                address = remaining[matchIndex];
                remaining.RemoveAt(matchIndex);
                address.UpdateDetails(
                    item.Line,
                    item.Label,
                    item.Reference,
                    item.PostalCode,
                    item.UbigeoSunat
                );
            }
            else
            {
                address = new Address(
                    Id,
                    item.Line,
                    item.Label,
                    item.Reference,
                    item.PostalCode,
                    item.UbigeoSunat,
                    isDefault: false,
                    isDocumentAddress: false
                );
                _addresses.Add(address);
            }
            ordered.Add(address);
        }

        foreach (var stale in remaining)
            _addresses.Remove(stale);

        ApplyExclusiveFlag(
            ordered,
            incoming.Select(i => i.IsDefault).ToList(),
            fallbackToFirst: true,
            mark: a => a.MarkAsDefault(),
            unmark: a => a.UnmarkAsDefault()
        );

        ApplyExclusiveFlag(
            ordered,
            incoming.Select(i => i.IsDocumentAddress).ToList(),
            fallbackToFirst: false,
            mark: a => a.MarkAsDocumentAddress(),
            unmark: a => a.UnmarkAsDocumentAddress()
        );
    }

    /// <summary>
    /// Aplica un invariante de "a lo más uno marcado" sobre <paramref name="ordered"/>,
    /// respetando el mismo criterio que <see cref="AddAddress"/>/<see cref="AddPhone"/>/
    /// <see cref="AddEmail"/> usaban al reconstruir la lista desde cero: el último elemento
    /// entrante marcado como true gana; si ninguno lo está y <paramref name="fallbackToFirst"/>
    /// es true, el primer elemento de la lista queda marcado por defecto.
    /// </summary>
    private static void ApplyExclusiveFlag<T>(
        IReadOnlyList<T> ordered,
        IReadOnlyList<bool> flags,
        bool fallbackToFirst,
        Action<T> mark,
        Action<T> unmark
    )
    {
        var targetIndex = -1;
        for (var i = flags.Count - 1; i >= 0; i--)
        {
            if (flags[i])
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex < 0 && fallbackToFirst && ordered.Count > 0)
            targetIndex = 0;

        for (var i = 0; i < ordered.Count; i++)
        {
            if (i == targetIndex)
                mark(ordered[i]);
            else
                unmark(ordered[i]);
        }
    }

    private static bool IsSamePhoneNumber(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.Ordinal);

    private static bool IsSameEmail(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static bool IsSameAddressLine(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    protected static string? NormalizeOptional(string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        DomainException.ThrowIf(
            trimmed.Length > maxLen,
            $"El valor no puede superar {maxLen} caracteres."
        );
        return trimmed;
    }
}
