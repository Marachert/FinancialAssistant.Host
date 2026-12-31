# Pulso private wallets

The private Linux stack uses a versioned, encrypted opening portfolio per owner
in fa_wallet with separate runtime and migration roles. Changes acquire an
owner lock and use revision checks. Limit: 100 wallets, 100 characters per
name. The [PWA](../../../web/pulso/README.md) supports personal wallets only.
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

Stored balances are openings. List, create, select and preview add confirmed
income, apply signed transfers and loan movements and subtract active purchases
per wallet and currency. Never persist a projection as an opening. Income checks
its upper bound via /wallets/v1/openings (opening plus positive net movements);
Expense uses /wallets/v1/funded (opening plus income and signed movements).
These session-verified paths and
/incomes/v1/totals and /purchases/v1/totals are not exposed by the edge.
Unavailable totals fail closed. Expense rechecks remaining cash or debit
under the owner lock and returns 422 for a shortfall. Existing confirmation
IDs are reconciled first. Credit limits inform previews, not payment
authorization; recording a past expense is not a bank transaction.

Each transfer is one immutable encrypted receipt in fa_wallet, keyed by owner
and confirmation ID. Both legs come from the same receipt. Readback pages
the owner's receipts in batches of 100. There are no income or expense
records for transfers. The credit ceiling also applies before subtracting
purchases, so a future archive cannot cause overflow.

Personal loans are principal only. Each draw or repayment has one immutable,
encrypted receipt per owner and loan confirmation ID in fa_wallet. A loan's
outstanding amount is its principal less confirmed repayments. Resolve openings
before repayments across all pages, independent of storage order. Reconcile
signed wallet movements separately from income and expense history. A credit
card's own debt is distinct from the principal owed to or by another person.
A wallet balance is not a calculation of net worth.

The private stack uses one PostgreSQL database. A transaction-level advisory
lock shared by the three services serializes portfolio reads and confirmed
writes per owner before any service-local lock. Internal opening, funding
and totals reads do not reacquire that lock. Do not split these services
across databases without replacing the coordination protocol. No role
receives access to another service's business tables.

## Private Pulso HTTPS API

All operations require a bearer session. Identity /auth/v1/me supplies
the owner at request time; client owner fields are not accepted. The gateway
checks the access token, and the wallet service checks active session state.

- GET /wallets/v1 returns 200 with defaultWalletId (null if empty), items
  and totals by currency. No conversion, owner identifiers or session data.
  Each currency total includes a read-only `daily` reference (also returned
  after creation or default selection). The internal Expense totals include
  at most eight active daily sums per wallet, not merchant or receipt data.
  A missing or stale time window gives a null reference, not a zero balance.
  - `asOf` is the UTC date. `week` and `activeDays` cover the seven preceding
    calendar dates. At least three distinct purchase dates in that window
    and a first active purchase on or before its start (`coversWeek`) are required.
    Otherwise `state=insufficient_history`, `average` and `remaining` are null.
  - When ready, `average` is the week divided by seven, rounded down to cents.
    `available` is net balance less saved goal amounts and outstanding borrowed
    principal and all active bills (`committed`), floored at zero. Net already
    reflects credit debt and purchases.
    `remaining` is the smaller of available and average minus spentToday,
    never below zero. Transfers and loan events do not count as spending.
    This describes recorded pace, not a spending restriction or a forecast
    of unrecorded bills and income. No money is moved or reserved.
- POST /wallets/v1/reminder takes the latest wallet overview reminder
  version, asOf (UTC date) and action: enable, dismiss or disable. Initially
  off. When enabled, the bell shows an in-app check-in on wallet load until
  dismissed for the UTC day. No background delivery. Wrong date or version
  returns 409; refresh the overview after any uncertain write.
- POST /wallets/v1/weekly-plan takes currency, version and target (positive
  decimal string, explicit null to clear). Send the plan version from the
  wallet total, initially 0. A successful write returns currency and the next
  version; identical immediate retry returns that version, stale changes 409.
  Each currency total includes plan {version, target, score}. With a target
  and a ready week, score is 100 if within target, otherwise floor(100 times
  target / week). Otherwise null. This retrospective comparison uses today's
  chosen target, not past settings. It is neither a credit rating nor the
  legacy 90-day financial score. It never changes the daily reference.
- POST /wallets/v1/bills accepts a new UUID id, name (1-64 characters),
  currency matching a wallet, positive amount as a decimal string and due
  (YYYY-MM-DD). Up to 50 active bills per owner. Creation returns 201,
  identical retries 200, reused IDs with different data or after release 409.
  Each currency total lists its bills by due date, even without spending history.
- POST /wallets/v1/bills/release takes just id. Release and retries return 200.
  Overdue bills remain until released. Record an actual expense separately.
  Do not plan amounts already covered by savings goals or outstanding loans.
- POST /wallets/v1 accepts id (new UUID), name, kind (cash, debit or credit),
  currency, balance and optional creditLimit. Money uses decimal strings,
  e.g. "-25.10", never a floating-point JSON number. Success returns 201
  with the updated list. On a retry keep the same UUID; on 409 read back
  and reconcile. A duplicate never replaces an existing wallet.
- POST /wallets/v1/default accepts only id and returns 200 with the updated
  list. An unknown or foreign wallet returns 404.
- GET /wallets/v1/goals returns active targets and server-calculated saved,
  remaining and whole percent (rounded down). Saved is the current balance
  capped at target, never an additional asset. No goal is required. Different
  cash or debit wallets can have separate goals. Credit cards are excluded.
- POST /wallets/v1/goals accepts id (fresh UUID), walletId, name (1-64
  characters), currency and positive target as a decimal string. Returns id,
  201 on creation, 200 on identical retry, 409 for changed terms, retired ID
  or occupied wallet, 404 for an unavailable wallet, 400 for invalid values.
- POST /wallets/v1/goals/retire takes just id. Closing or replay returns
  that id (200), an unknown goal returns 404. The encrypted retirement
  marker prevents stale creation retries. Neither operation moves funds.
- POST /wallets/v1/loan-preview takes walletId, currency, positive decimal
  string amount and action. For "lend" (out) or "borrow" (in) supply a
  counterparty alias (1-64 characters), no loanId. For "collect" (in) or
  "repay" (out) supply an existing loanId, no alias. Repayments may use a
  different owned wallet in the same currency. The response includes wallet
  and outstanding principal before and after, additional card debt, card debt
  repaid and a debit state or "received". No reservation or write.
- POST /wallets/v1/loans confirms the same fields plus a new confirmationId
  UUID. Returns 201 with loanId, transactionId and confirmation details; retry
  unchanged for the same receipt (200), even after full settlement. Changed
  terms return 409. Wrong direction, overpayment or currency mismatch returns
  400, unavailable loan or wallet 404, insufficient non-credit funds 422.
- GET /wallets/v1/loans lists only the session owner's loans with id, direction,
  counterparty, currency, principal and outstanding (zero for settled loans).
  This API records past movements only; it never initiates a payment.
- POST /wallets/v1/transfers accepts the transfer preview fields and a nonempty
  confirmationId UUID. A new receipt returns 201 with transactionId, confirmedAtUtc,
  confirmationId, sourceId, destinationId, currency and fixed-decimal amount.
  Resubmit the identical order to recover the original receipt (200); changed
  terms return 409. A cash or debit shortfall returns 422. An inaccessible
  wallet returns 404. This records an internal movement, not a bank payment.
- POST /wallets/v1/transfer-preview requires distinct sourceId and destinationId,
  a positive decimal string amount and a currency shared by both personal wallets.
  An unknown or foreign wallet returns 404. The response contains amount, currency
  and both source and destination with walletId, balanceBefore and balanceAfter.
  The source includes additionalDebt and the expense preview state; the destination
  includes debtRepaid. No conversion, funds reservation, posting or bank call occurs.
- POST /wallets/v1/income-preview takes the same walletId, amount and currency
  as expense preview. It returns state "income", walletId, currency, amount,
  balanceBefore, balanceAfter and debtRepaid (all monetary values in fixed
  decimals). It does not store a record or change the default wallet.
- POST /wallets/v1/expense-preview accepts a positive decimal string amount,
  currency and optional walletId. An omitted ID selects the current default;
  unknown or foreign wallets return 404. Currency must match. Returns fixed
  decimals for amount, balanceBefore, balanceAfter, additionalDebt and a
  state: own, insufficient (non-credit shortfall), credit, unknownLimit or
  overLimit. Projections never update the wallet, confirm a purchase or
  authorize borrowing. Do not count them as financial records.

Invalid input returns 400. Missing or revoked access returns 401. Temporary
dependency failures return 503. Use only synthetic accounts on the private stack.

POST /wallets/v1/monobank accepts connect, preview and forget actions.
An enabled preview returns an opaque reference for each account and an
optional walletId. Send action map or unmap with that reference and walletId.
The association is local to Pulso, not a bank operation. Only cards belonging
to this owner in the matching currency are eligible. The account must be in
the last recorded preview for this consent. Hidden links remain reserved on
partial previews. The ready response lists these wallet IDs in reservedWalletIds
so they cannot be selected. Refresh after a 409; disconnect to remove all links.
The disabled stack never contacts the provider. No balances are mutated.
