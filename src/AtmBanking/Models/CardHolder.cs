namespace AtmBanking.Models;

/// <summary>One bank card and the account behind it.</summary>
public sealed class CardHolder
{
    public string CardNumber { get; init; } = string.Empty;

    /// <summary>Salted PBKDF2 hash of the PIN. The PIN itself is never stored.</summary>
    public string PinHash { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public decimal Balance { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}
