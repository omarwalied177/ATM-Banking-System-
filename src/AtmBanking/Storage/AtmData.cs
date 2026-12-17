using AtmBanking.Models;

namespace AtmBanking.Storage;

/// <summary>Everything the ATM keeps on disk.</summary>
public sealed class AtmData
{
    public List<CardHolder> Accounts { get; set; } = new();
    public List<TransactionRecord> Transactions { get; set; } = new();
}
