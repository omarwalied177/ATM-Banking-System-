using System.Globalization;
using AtmBanking.Services;
using AtmBanking.Storage;

namespace AtmBanking;

internal static class Program
{
    private static readonly CultureInfo Money = CultureInfo.GetCultureInfo("en-US");

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        string path = Environment.GetEnvironmentVariable("ATM_DATA_PATH")
                      ?? Path.Combine(AppContext.BaseDirectory, "data", "atm.json");

        var store = new AccountStore(path);
        AtmData data = store.Load();

        if (data.Accounts.Count == 0)
        {
            data = SeedData.Create();
            store.Save(data);
            Console.WriteLine("Created the demo accounts in " + path);
        }

        var atm = new AtmService(store);
        Console.WriteLine();
        Console.WriteLine("=== ATM ===");

        if (!SignIn(atm))
        {
            return;
        }

        RunMenu(atm);
    }

    private static bool SignIn(AtmService atm)
    {
        for (int attempt = 1; attempt <= AtmService.MaxPinAttempts; attempt++)
        {
            Console.Write("Card number: ");
            string card = (Console.ReadLine() ?? string.Empty).Trim();

            Console.Write("PIN: ");
            string pin = (Console.ReadLine() ?? string.Empty).Trim();

            switch (atm.SignIn(card, pin))
            {
                case LoginStatus.Success:
                    Console.WriteLine($"Welcome, {atm.Current!.FullName}.");
                    return true;

                case LoginStatus.CardNotFound:
                    Console.WriteLine("That card number is not known. Try again.");
                    break;

                case LoginStatus.WrongPin:
                    Console.WriteLine($"Wrong PIN. {AtmService.MaxPinAttempts - attempt} attempt(s) left.");
                    break;

                case LoginStatus.Locked:
                    Console.WriteLine("Too many wrong PINs. The card is locked for this session.");
                    return false;
            }
        }

        return false;
    }

    private static void RunMenu(AtmService atm)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1 - Deposit");
            Console.WriteLine("2 - Withdraw");
            Console.WriteLine("3 - Balance");
            Console.WriteLine("4 - Statement");
            Console.WriteLine("5 - Exit");
            Console.Write("Choice: ");

            switch ((Console.ReadLine() ?? string.Empty).Trim())
            {
                case "1":
                    TryMoney(() => atm.Deposit(ReadAmount("Amount to deposit: ")), "Deposit");
                    break;

                case "2":
                    TryMoney(() => atm.Withdraw(ReadAmount("Amount to withdraw: ")), "Withdrawal");
                    break;

                case "3":
                    Console.WriteLine($"Balance: {atm.Balance.ToString("C", Money)}");
                    break;

                case "4":
                    PrintStatement(atm);
                    break;

                case "5":
                    atm.SignOut();
                    Console.WriteLine("Card returned. Goodbye.");
                    return;

                default:
                    Console.WriteLine("Choose a number from 1 to 5.");
                    break;
            }
        }
    }

    private static decimal ReadAmount(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (decimal.TryParse((Console.ReadLine() ?? string.Empty).Trim(), out decimal amount))
            {
                return amount;
            }

            Console.WriteLine("That is not an amount. Try again.");
        }
    }

    private static void TryMoney(Func<AtmBanking.Models.TransactionRecord> action, string label)
    {
        try
        {
            AtmBanking.Models.TransactionRecord record = action();
            Console.WriteLine($"{label} of {record.Amount.ToString("C", Money)} done. Balance: {record.BalanceAfter.ToString("C", Money)}");
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentOutOfRangeException)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private static void PrintStatement(AtmService atm)
    {
        IReadOnlyList<AtmBanking.Models.TransactionRecord> history = atm.History();

        if (history.Count == 0)
        {
            Console.WriteLine("No movements yet on this card.");
            return;
        }

        Console.WriteLine("Date                 Type        Amount        Balance");
        foreach (AtmBanking.Models.TransactionRecord t in history)
        {
            Console.WriteLine($"{t.At:yyyy-MM-dd HH:mm}  {t.Type,-10}  {t.Amount.ToString("C", Money),10}  {t.BalanceAfter.ToString("C", Money),12}");
        }
    }
}
