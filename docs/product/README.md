# Pulso

Pulso is a personal finance assistant, not a bookkeeping form. The first client
is a mobile-first React/TypeScript PWA for Android and iPhone home screens.
Default to Ukrainian (uk-UA) with English as the second language. The existing
React Native workspace and Windows installer are retained, not release targets.
Keep technical repository, service, event and storage identifiers stable.

## A day with Pulso

1. Sign in and describe accounts conversationally. Skip optional questions.
   Confirm proposed wallets and pick a default. Goals are optional and multiple.
2. Home opens on the Pulse design: savings, debts and notifications above three
   rounded, luminous concentric gauges. Tap or swipe the center to cycle between
   free money, all funds and net worth. Each arc opens its detail. Preserve
   legibility and a reduced-motion alternative. No permanent bottom tab bar.
3. One composer takes text, a photo, audio or a question. For example,
   "Кава 85 грн" proposes a purchase using the default wallet unless another
   was specified. Show the source, amount, category, date, projected balance
   and credit impact. Allow correction, wallet selection and cancellation.
   Ask about ambiguities. Never execute a proposed change without confirmation.
4. Distinguish pending confirmation from a persisted financial record. Retrying
   or reconnecting cannot double-post. Answer follow-up questions with history,
   explanations and charts, also accessible outside the conversation.
5. Explain the suggested daily spend using expected income, bills, savings,
   reserves, habits and upcoming events. A recommendation is not a spending ban.
   Weight discipline above wealth. Show insufficient history honestly.

## Financial boundaries

- Keep signed balances per wallet and currency. Unused credit is not income or
  free cash. Do not subtract a negative card balance again as a separate debt.
  Transfers between owned wallets are not spending. Track lending/borrowing
  and repayment separately from income and purchases.
- Show exchange-rate source and timestamp. Do not silently sum currencies or
  invent rates. Never treat a period's net flow as a wallet balance.
- Keep shared wallets permission-scoped and distinct from personal funds.
  Never expose private conversations, balances or memories to other members.
- The backend validates mutations and calculates results. AI, OCR and speech
  generate suggestions only. No real financial data in fixtures or logs.

## Scope and sequence

Start with email sign-in, private wallets, a reviewed expense, restart and
readback. Then complete the [acceptance checklist](../agent/POC_PROGRESS.md).
Use opt-in, quiet coaching adapted to experience. Personalization has defaults;
memory must be inspectable, editable and erasable. Users can decline reminders.
Start bank connections with monobank through the same composer. Use provider
consent in the bank app, never personal tokens in conversation. Keep bank
previews separate from confirmed financial records.
Plan shared wallets, other banks, Google, Apple and phone sign-in, complex
documents and richer personalization separately. Paid providers stay off.

The [native mobile flows](mobile-poc-ux.md) and [UI kit](mobile-ui-kit.md)
document the earlier client. They do not override this target.
