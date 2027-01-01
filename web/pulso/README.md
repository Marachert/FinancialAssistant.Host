# Pulso mobile web

In `web/pulso`, with Node 22 and npm, run `npm ci`, `npm test` and
`npm run dev`. Open the loopback URL printed by esbuild. Serve only the
built `dist/` directory over HTTPS for future phone testing, never the dev server.
Icons are generated at build time. The locale preference is the only stored value.

HTTP is demo-only. The [private Linux stack](../../infra/pulso/README.md)
serves the PWA and account API on one HTTPS origin. Use synthetic accounts only.
Register or sign in with email and password. The client verifies the user and
session via /me before opening the account screen. When backgrounded, the PWA
hides account content and verifies the same user and session again on return.
When a confirmation has no receipt and session verification is unavailable,
the wallet stays hidden. Reconnect or retry the session check, then explicitly
retry the same confirmation. Only the original verified user and session can
resume. No automatic writes. Closing, reloading, signing out or expiring ends
this in-memory recovery; reconcile before re-entering a transaction.
Other failed checks require a new sign-in. Access and refresh values
stay in memory; re-enter credentials after reload or access expiry. Sign out
before closing to revoke the session. A failed sign-out still clears local
state and warns when server revocation is unconfirmed. Closing the tab alone
does not revoke a server session. No automatic renewal or persistent login.

The separate demo uses synthetic data. No live balances, camera, audio,
provider calls or offline transaction queue. No service worker caches private
responses. The installation metadata is not evidence
of installation on a real device. Validate standalone launch, relaunch,
locales, touch targets and reduced motion on both Android and iPhone before
claiming PWA acceptance.

## Personal wallets

On HTTPS, sign in and add cash, a debit card or a credit card. Alternatively,
enter "Готівка 1200 грн", "Кредитка -350,50 грн" or "Debit card 20 EUR".
Only complete wallet commands prefill an editable draft. Confirm to save;
closing before confirmation discards it. Amounts accept a decimal comma or
point. A negative credit balance is debt, not the available bank limit.
Use the star to choose the default. The first wallet starts as default.

Balances, credit and totals come from the [wallet API](../../backend/services/wallet/README.md),
separately per currency. A lost response can be retried with the same draft
ID. After leaving the screen, refresh the list before recreating an uncertain
entry. Drafts are not persisted. Bank previews do not create wallets.

### Signed-in Pulse

The selected currency starts with the primary wallet. Switching currencies
only changes the view, not the default wallet used for entry. The outer,
middle and inner rings compare the magnitudes of wallet balance, own funds
and card debt. The largest fills one turn; zero leaves the track empty.
These are relative sizes, not a budget, net worth or credit utilization.
A negative balance turns the outer arc coral. The center shows the exact
signed amount in one currency. Tap a ring, select
a breakdown, or tap, swipe or use the arrow keys on the center to change it.
No demo score, daily allowance or unused credit contributes to these totals.

Open the dated daily reference below the rings to inspect the server's
[calculation](../../backend/services/wallet/README.md). Sparse history is
distinct from zero. The UTC snapshot is not a forecast of future bills or
income. After a goal change the wallet overview refreshes on close.

## Receipt photos

With an empty signed-in wallet composer, select the camera and choose a JPEG
or PNG up to 10 MiB. The browser runs Tesseract.js Core with Ukrainian and
English models from the same HTTPS origin. The isolated worker alone needs
WebAssembly. Loading the app does not download the models. No external OCR,
image upload, persistent receipt storage or automatic confirmation. The phone
gallery can background Pulso: the picker stays mounted while wallets are hidden.
A returned file waits in memory for at most 30 seconds for the same verified
session and loaded wallets. Signing out, a failed identity check or typing
discards it. A running scan stops on page hide, cancellation or its own
30-second timeout. This does not recover a closed or reloaded tab.

Only a single labelled positive total with two decimal places and a supported
currency can prefill the composer. Review the text, edit it if needed, then
send it for the usual wallet and balance preview. Enter text manually for
blurry images, unsupported formats or ambiguous totals. The receipt date,
items and store are not inferred. OCR is not authoritative.

## On-device voice drafts

With a signed-in wallet and empty composer, the microphone requests one
utterance in Ukrainian or US English, matching the UI. Uses only the browser's
[local speech mode](https://developer.mozilla.org/en-US/docs/Web/API/SpeechRecognition/processLocally)
after an [installed pack check](https://developer.mozilla.org/en-US/docs/Web/API/SpeechRecognition/available_static).
No pack installation, cloud fallback, persisted transcript or audio upload.
If unsupported or permission is denied, use text. Cancel, type, switch language
or leave the page to stop. A 20-second timeout also stops listening.
Review or edit the text before sending. A financial entry still needs the usual
separate confirmation. Tests simulate speech; real microphone, accuracy and
language support on target phones require owner verification.

## Spending questions

In the demo (synthetic UAH) or with a wallet selected, ask "Скільки я витратила сьогодні?" then
"А за тиждень?" or "How much did I spend today?" then "And the last 7 days?".
The chart button opens the same view. Today compares recorded purchases to the
daily average when available. The previous seven complete UTC days exclude
today and show a target only if one exists. Labels use the current currency's
server snapshot; partial history is flagged. Refresh wallets for stale dates.
Switching currency, closing the chart or submitting a different command clears
the follow-up context. No question is stored, sent to a provider or booked.

## Income and expense confirmation

After sign-in and wallet setup try "Кава 85 грн", "Таксі 120" or
"Expense Train 15 EUR". For income try "Зарплата 20 000 грн", "Bonus 50"
or "Income Project 250 EUR". The parser recognizes salary, bonus, a small
purchase vocabulary and explicit "Дохід"/"Income" or "Витрата"/"Expense"
prefixes. It does not classify transfers or loans as salary. Only wallet ID,
amount and currency go to the preview API. The default wallet supplies a
missing currency. Check the description, category, date, amount and wallet.
The server previews the new balance and the amount that pays down debt
or adds borrowing. Closing before confirmation discards the draft.
Confirm to record income or a purchase
in Pulso, never a payment. The wallet list reloads from the server.
If the receipt is lost, use Check income or Check expense and retry the same immutable request.
Pending data lives only in the active session, including on a background return.
After reload, sign-out or expiry, check balances before entering another record;
there is no persistent offline queue.

## Transfers between personal wallets

Enter "Переказ 50 грн" or "Transfer 50 UAH". Without a currency, the default
wallet sets it. Choose a different destination in the same currency. Review
both server balances and any borrowing or debt repayment, then record or
cancel. A transfer changes the two wallets, not income or spending. It never
initiates a payment. After a lost response use Check transfer in the same
session to recover the original receipt. After a reload, check both balances
before recording anything again.

## Optional savings goals

Choose Накопичення / Savings. A goal tracks one cash or debit wallet in its own
currency. You can use Pulso without goals, or choose different wallets for
different goals. Enter a name and target, then confirm. No money is transferred
or locked. Review the progress after a purchase, deposit or transfer by reopening
Savings. Progress follows the current wallet balance, not lifetime contributions.
Closing a goal releases its wallet for another goal, without changing the balance.

## Personal loans

Open Борги / Debts or enter "Дав у борг Олені 500 грн", "Позичив у Олени 500 грн",
"Lent Alex 20 EUR" or "Borrowed from Alex 20 EUR". Use a short alias. Review
the wallet and principal before recording. "Мені повернули 100" / "Collect 100"
records money coming back; "Повернув борг 100" / "Repay 100" records paying it
back. Choose the exact loan, even when aliases match. Tapping an open loan
prefills the full outstanding amount; edit for a partial payment. Confirm
only after review. These records do not send money or count as income or purchases.
For a lost receipt, retry the same request in the same session. Check debts
and wallet balances after a reload before recording again.

## monobank preview

Enter "Підключити monobank" or "Connect monobank" in the composer.
Demo mode is synthetic. The signed-in PWA sends only an action to
POST /wallets/v1/monobank. The disabled response is expected on the test
stack. No personal token entry. Never paste credentials into Pulso.

Provider setup is an owner task, not part of the disposable test. After
[bank approval](https://api.monobank.ua/docs/corporate.html), a separate
protected deployment needs HTTPS, restricted outbound access from the wallet
runtime to api.monobank.ua:443 (the private test network has no such route),
read-only /run/secrets/monobank_id and /run/secrets/monobank_private mounts
for the provider key ID and secp256k1 PEM, and Pulso__Monobank__Enabled=true
on wallets only. Do not enable on the fixture or expose its database.
Live consent, costs, revocation and device return require owner qualification.

Only scope s is requested. Confirm in the bank app and return to Pulso.
A verified session refreshes the read-only preview on foreground or manual
refresh. Up to five accounts (UAH, USD, EUR, GBP) and five latest posted
entries per account from the last seven days are shown; this is not an
exhaustive statement or background sync. The displayed bank balance and
limit are distinct, never summed or posted into the budget.

Choose an existing personal debit or credit card in the same currency and
confirm the link. One wallet can match one account. Unlink before changing
cards. Linking never copies a balance, imports transactions or changes the
default. Only the consent reference, opaque account references, currency,
preview presence and chosen wallet IDs are stored encrypted per owner.
Disconnect removes these associations and references from Pulso, including
links outside a partial preview. Revoke access separately in monobank.
