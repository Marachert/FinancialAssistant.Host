# Pulso private wallets

The private Linux stack uses a single versioned, encrypted record per owner
in fa_wallet with separate runtime and migration roles. Changes acquire an
owner lock and use revision checks. Limit: 100 wallets, 100 characters per
name. No HTTP endpoint, shared ownership or PWA wiring yet.
Use the verified account ID, never a user-supplied owner. Load only that
owner's wallets; the domain guard does not replace authorization in storage.
The first wallet is the initial default. Restore the saved default explicitly
after loading. An override selects one wallet without changing the default.
An unknown ID fails rather than charging a different wallet.

Balances are signed decimal amounts with at most two fractional digits,
in UAH, USD, EUR or GBP. Cash and debit are nonnegative. A card with credit
uses CreditCard, even if it currently holds positive funds. A negative balance
is the debt, including any amount beyond an optional limit. Unknown credit
capacity stays unknown. Never add unused credit to funds.

For each currency separately, own funds sum positive balances, credit debt
sums the magnitude of negative balances, and net balance is their difference.
This is the sum of signed wallet balances, not period cash flow, an allowance,
or total net worth. Never deduct the same card debt again.
