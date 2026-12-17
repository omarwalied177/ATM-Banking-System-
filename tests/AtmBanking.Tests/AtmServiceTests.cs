using AtmBanking.Services;
using AtmBanking.Storage;
using Xunit;

namespace AtmBanking.Tests;

public sealed class AtmServiceTests : IDisposable
{
    private readonly string _path;
    private readonly AccountStore _store;
    private readonly AtmService _atm;

    public AtmServiceTests()
    {
        _path = Path.Combine(Path.GetTempPath(), $"atm-test-{Guid.NewGuid():N}.json");
        _store = new AccountStore(_path);
        _store.Save(SeedData.Create());
        _atm = new AtmService(_store);
    }

    public void Dispose()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    [Fact]
    public void SignIn_WithCorrectPin_Succeeds()
    {
        Assert.Equal(LoginStatus.Success, _atm.SignIn("11111", "121212"));
        Assert.Equal("11111", _atm.Current!.CardNumber);
    }

    [Fact]
    public void SignIn_WithUnknownCard_IsRejected()
    {
        Assert.Equal(LoginStatus.CardNotFound, _atm.SignIn("99999", "121212"));
    }

    [Fact]
    public void SignIn_WithWrongPin_IsRejected()
    {
        Assert.Equal(LoginStatus.WrongPin, _atm.SignIn("11111", "000000"));
        Assert.Null(_atm.Current);
    }

    [Fact]
    public void SignIn_LocksAfterThreeWrongPins()
    {
        _atm.SignIn("11111", "000000");
        _atm.SignIn("11111", "000000");

        Assert.Equal(LoginStatus.Locked, _atm.SignIn("11111", "000000"));

        // Even the right PIN is refused once the card is locked.
        Assert.Equal(LoginStatus.Locked, _atm.SignIn("11111", "121212"));
    }

    [Fact]
    public void Deposit_IncreasesTheBalance()
    {
        _atm.SignIn("11111", "121212");

        var record = _atm.Deposit(500m);

        Assert.Equal(20_500.32m, _atm.Balance);
        Assert.Equal(20_500.32m, record.BalanceAfter);
    }

    [Fact]
    public void Withdraw_DecreasesTheBalance()
    {
        _atm.SignIn("11111", "121212");

        _atm.Withdraw(200m);

        Assert.Equal(19_800.32m, _atm.Balance);
    }

    [Fact]
    public void Withdraw_MoreThanTheBalance_IsRefused()
    {
        _atm.SignIn("55555", "231233");

        var error = Assert.Throws<InvalidOperationException>(() => _atm.Withdraw(10_000.33m));

        Assert.Contains("Insufficient funds", error.Message);
        Assert.Equal(10_000.32m, _atm.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-25)]
    public void AmountsMustBePositive(decimal amount)
    {
        _atm.SignIn("11111", "121212");

        Assert.Throws<ArgumentOutOfRangeException>(() => _atm.Deposit(amount));
        Assert.Throws<ArgumentOutOfRangeException>(() => _atm.Withdraw(amount));
    }

    [Fact]
    public void UsingTheAccountWithoutSigningIn_IsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => _atm.Deposit(10m));
    }

    [Fact]
    public void BalanceSurvivesARestart()
    {
        _atm.SignIn("11111", "121212");
        _atm.Withdraw(1_000m);

        var reopened = new AtmService(new AccountStore(_path));
        reopened.SignIn("11111", "121212");

        Assert.Equal(19_000.32m, reopened.Balance);
    }

    [Fact]
    public void Statement_ShowsOnlyThisCardsMovements_NewestFirst()
    {
        _atm.SignIn("11111", "121212");
        _atm.Deposit(100m);
        _atm.Withdraw(50m);

        var history = _atm.History();

        Assert.Equal(2, history.Count);
        Assert.Equal(Models.TransactionType.Withdrawal, history[0].Type);
        Assert.All(history, t => Assert.Equal("11111", t.CardNumber));
    }

    [Fact]
    public void PinHasher_VerifiesOnlyTheRightPin()
    {
        string stored = PinHasher.Create("121212");

        Assert.DoesNotContain("121212", stored);
        Assert.True(PinHasher.Verify("121212", stored));
        Assert.False(PinHasher.Verify("121213", stored));
    }
}
