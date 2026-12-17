using System.Globalization;
using AtmBanking.Models;
using AtmBanking.Storage;

namespace AtmBanking.Services;

public enum LoginStatus
{
    Success,
    CardNotFound,
    WrongPin,
    Locked,
}

/// <summary>
/// The banking rules: sign in, deposit, withdraw, read the balance and the
/// history. The service owns the data it loaded and writes it back after every
/// movement, so the balance survives a restart.
/// </summary>
public sealed class AtmService
{
    public const int MaxPinAttempts = 3;

    private readonly AccountStore _store;
    private readonly AtmData _data;
    private readonly Dictionary<string, int> _failedAttempts = new(StringComparer.Ordinal);

    public AtmService(AccountStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _data = store.Load();
    }

    public CardHolder? Current { get; private set; }

    public IReadOnlyList<CardHolder> Accounts => _data.Accounts;

    public LoginStatus SignIn(string cardNumber, string pin)
    {
        CardHolder? account = _data.Accounts.FirstOrDefault(a => a.CardNumber == cardNumber);
        if (account is null)
        {
            return LoginStatus.CardNotFound;
        }

        if (_failedAttempts.TryGetValue(cardNumber, out int failures) && failures >= MaxPinAttempts)
        {
            return LoginStatus.Locked;
        }

        if (!PinHasher.Verify(pin, account.PinHash))
        {
            int attempts = _failedAttempts.GetValueOrDefault(cardNumber) + 1;
            _failedAttempts[cardNumber] = attempts;
            return attempts >= MaxPinAttempts ? LoginStatus.Locked : LoginStatus.WrongPin;
        }

        _failedAttempts.Remove(cardNumber);
        Current = account;
        return LoginStatus.Success;
    }

    public void SignOut() => Current = null;

    public decimal Balance => RequireAccount().Balance;

    public TransactionRecord Deposit(decimal amount)
    {
        CardHolder account = RequireAccount();
        EnsurePositive(amount);

        account.Balance += amount;
        return Record(account, TransactionType.Deposit, amount);
    }

    public TransactionRecord Withdraw(decimal amount)
    {
        CardHolder account = RequireAccount();
        EnsurePositive(amount);

        if (amount > account.Balance)
        {
            throw new InvalidOperationException(
                string.Format(CultureInfo.GetCultureInfo("en-US"),
                    "Insufficient funds: the balance is {0:C} and the request was {1:C}.", account.Balance, amount));
        }

        account.Balance -= amount;
        return Record(account, TransactionType.Withdrawal, amount);
    }

    /// <summary>The signed-in card's movements, newest first.</summary>
    public IReadOnlyList<TransactionRecord> History()
    {
        CardHolder account = RequireAccount();
        return _data.Transactions
            .Where(t => t.CardNumber == account.CardNumber)
            .OrderByDescending(t => t.At)
            .ToList();
    }

    private CardHolder RequireAccount() =>
        Current ?? throw new InvalidOperationException("Sign in before using the account.");

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "The amount must be greater than zero.");
        }
    }

    private TransactionRecord Record(CardHolder account, TransactionType type, decimal amount)
    {
        var record = new TransactionRecord
        {
            CardNumber = account.CardNumber,
            Type = type,
            Amount = amount,
            BalanceAfter = account.Balance,
            At = DateTimeOffset.Now,
        };

        _data.Transactions.Add(record);
        _store.Save(_data);
        return record;
    }
}
