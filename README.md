# ATM Banking System

A console ATM in C# on .NET 8: sign in with a card number and PIN, deposit,
withdraw, check the balance and print a statement. Accounts and every movement
are written to a JSON file, so a balance survives closing the program. PINs are
stored as salted PBKDF2 hashes, never as text.

Started as a course task in the Software Engineering module at Ain Shams
University; the original single-file submission is kept at `Task 7.cs` and the
rewritten app lives in `src/`.

## Running it

Needs the .NET 8 SDK.

```bash
dotnet run --project src/AtmBanking
```

The first run creates six demo accounts and prints where it put the file:

| Card | PIN | Balance |
| --- | --- | --- |
| 11111 | 121212 | 20,000.32 |
| 22222 | 131313 | 21,000.32 |
| 33333 | 141414 | 40,000.32 |
| 44444 | 434232 | 50,000.32 |
| 55555 | 231233 | 10,000.32 |
| 66666 | 112222 | 20,000.32 |

Set `ATM_DATA_PATH` to keep the accounts somewhere else, for example
`ATM_DATA_PATH=~/atm.json dotnet run --project src/AtmBanking`.

Three wrong PINs lock the card for the rest of the session. The menu is deposit,
withdraw, balance, statement, exit; anything that is not 1-5 is rejected and the
menu comes back.

## Tests

```bash
dotnet test
```

13 tests over the service and the storage: correct and wrong PINs, the three
attempt lockout, deposit and withdrawal amounts, refusing a withdrawal larger
than the balance, refusing zero and negative amounts, refusing to work without a
signed-in card, the balance surviving a reopen of the store, the statement
containing only that card's movements newest first, and the PIN hash verifying
only the right PIN and never containing it.

## Layout

```
src/AtmBanking/
  Program.cs                 console menu, sign-in flow, input handling
  Models/CardHolder.cs       card, holder and balance
  Models/TransactionRecord.cs  one movement on an account
  Services/AtmService.cs     sign-in rules, deposit, withdraw, history
  Services/PinHasher.cs      PBKDF2-SHA256 hashing and verification
  Storage/AccountStore.cs    JSON load and save
  Storage/AtmData.cs         accounts plus transactions
  Storage/SeedData.cs        the six demo accounts
tests/AtmBanking.Tests/      xUnit tests for the above
Task 7.cs                    the original submission, unchanged
```

## What changed from the original task

The original `Task 7.cs` worked as a single-file exercise but had bugs worth
fixing rather than hiding:

- any menu choice outside 1-3 silently ended the program, including the
  documented "4 - Exit" option
- the PIN was an `int` stored in plain sight next to the card number, and
  compared with `==`
- money was a `double`, so arithmetic on it drifts
- nothing was saved: closing the program threw the balance away
- a withdrawal larger than the balance looped on `Console.ReadLine()` without
  re-checking the new amount against the balance
- there was no statement and no record of what happened

## Known limitations

- The lockout counter lives in memory, so restarting the program clears it.
- The PIN is echoed as you type; a console password field would hide it.
- One account per session and no transfer between accounts.
- The store is a JSON file with no locking, so two copies of the app writing at
  once would overwrite each other. A real system needs a database.
- Amounts are formatted with the en-US culture, so the currency symbol is `$`.
