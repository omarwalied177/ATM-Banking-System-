using AtmBanking.Models;
using AtmBanking.Services;

namespace AtmBanking.Storage;

/// <summary>
/// The demo accounts from the original course task. Only the hashes are written
/// to disk; the PINs below are printed on screen as a demo hint.
/// </summary>
public static class SeedData
{
    public static readonly (string Card, string Pin, string First, string Last, decimal Balance)[] DemoAccounts =
    {
        ("11111", "121212", "Ziad", "Hassan", 20_000.32m),
        ("22222", "131313", "Ziad", "Hassan", 21_000.32m),
        ("33333", "141414", "Ziad", "Hassan", 40_000.32m),
        ("44444", "434232", "Ziad", "Hassan", 50_000.32m),
        ("55555", "231233", "Ziad", "Hassan", 10_000.32m),
        ("66666", "112222", "Ziad", "Hassan", 20_000.32m),
    };

    /// <summary>Fills an empty store with the demo accounts.</summary>
    public static AtmData Create()
    {
        var data = new AtmData();

        foreach ((string card, string pin, string first, string last, decimal balance) in DemoAccounts)
        {
            data.Accounts.Add(new CardHolder
            {
                CardNumber = card,
                PinHash = PinHasher.Create(pin),
                FirstName = first,
                LastName = last,
                Balance = balance,
            });
        }

        return data;
    }
}
