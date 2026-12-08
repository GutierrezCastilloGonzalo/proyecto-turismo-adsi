namespace IdentityLookup.Domain.ValueObjects;

public interface IEnumValueObject<TEnum>
    where TEnum : struct, Enum
{
    TEnum Value { get; }
    WordForms Label { get; }
    string Code { get; }
}
