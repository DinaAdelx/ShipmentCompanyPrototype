namespace ShipmentERP.Domain.ValueObjects;

public sealed record Address(
    string Street,
    string City,
    string State,
    string Country,
    string PostalCode)
{
    public override string ToString() => $"{Street}, {City}, {State}, {Country} {PostalCode}".Trim();
}

public sealed record Money(decimal Amount, string Currency = "USD")
{
    public static Money Zero(string currency = "USD") => new(0m, currency);
    public Money Add(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Cannot add {Currency} and {other.Currency}.");
        return new Money(Amount + other.Amount, Currency);
    }
}
