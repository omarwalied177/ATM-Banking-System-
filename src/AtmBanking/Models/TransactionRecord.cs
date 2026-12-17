namespace AtmBanking.Models;

public enum TransactionType
{
    Deposit,
    Withdrawal,
}

/// <summary>One movement on an account, kept so the holder can see their history.</summary>
public sealed class TransactionRecord
{
    public string CardNumber { get; init; } = string.Empty;
    public TransactionType Type { get; init; }
    public decimal Amount { get; init; }
    public decimal BalanceAfter { get; init; }
    public DateTimeOffset At { get; init; }
}
