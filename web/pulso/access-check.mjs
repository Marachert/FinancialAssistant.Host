// Runs only in the disposable edge network namespace. The browser normally
// supplies location and resolves relative URLs for the very same client module.
import { authenticate } from './src/access.ts';
import { randomUUID } from 'node:crypto';
import { setTimeout as wait } from 'node:timers/promises';

const origin = new URL('https://localhost:8443');
globalThis.location = origin;
const send = globalThis.fetch;
let currentHeaders;
globalThis.fetch = async (path, options) => {
  const url = new URL(path, origin);
  if (url.origin !== origin.origin) throw new Error('Unexpected origin');
  if (path === '/auth/v1/me') currentHeaders = options.headers;
  return send(url, options);
};

function account() {
  return { email: randomUUID() + '@example.test', password: randomUUID() + 'A!3' };
}

async function current(headers, expected = 200, requestedUser) {
  const url = new URL('/auth/v1/me', origin);
  if (requestedUser) url.searchParams.set('userId', requestedUser);
  const response = await send(url, {
    headers, redirect: 'error', signal: AbortSignal.timeout(12000)
  });
  if (response.status !== expected) throw new Error('Unexpected current identity status');
  if (expected === 200) return response.json();
}

async function enter(operation, credentials) {
  currentHeaders = undefined;
  const session = await authenticate(operation, credentials.email, credentials.password);
  if (typeof session === 'string' || !currentHeaders) throw new Error(operation + ' failed');
  const headers = currentHeaders;
  const identity = await current(headers);
  return { session, headers, identity };
}

async function leave({ session, headers }) {
  if (!await session.logout()) throw new Error('Logout not confirmed');
  await current(headers, 401);
  if (await session.verify() !== 'expired') throw new Error('Session restored after logout');
}

async function walletRequest(account, status, body, path = '') {
  const headers = new Headers(account?.headers);
  if (body) headers.set('Content-Type', 'application/json');
  const response = await send(new URL('/wallets/v1' + path, origin), {
    method: body ? 'POST' : 'GET', body: JSON.stringify(body), headers,
    redirect: 'error', signal: AbortSignal.timeout(12000)
  });
  if (response.status !== status || !response.headers.get('cache-control')?.includes('no-store')) {
    throw new Error('Unexpected wallet response: expected ' + status + ', received ' + response.status);
  }
  if (response.ok) return response.json();
}

const owner = account();
const first = await enter('register', owner);
const second = await enter('register', account());
if (first.identity.userId === second.identity.userId || first.identity.sessionId === second.identity.sessionId) {
  throw new Error('Distinct accounts must have separate identities and sessions');
}
// The current account belongs to the authenticated session, not a client-supplied ID.
const scoped = await current(second.headers, 200, first.identity.userId);
if (scoped.userId !== second.identity.userId || scoped.sessionId !== second.identity.sessionId) {
  throw new Error('Current identity was not scoped to the caller');
}
if (await first.session.verify() || await second.session.verify()) throw new Error('Concurrent return failed');
const cash = { id: randomUUID(), name: 'Cash', kind: 'cash', currency: 'UAH', balance: '150.01' };
const card = { id: randomUUID(), name: 'Card', kind: 'credit', currency: 'UAH', balance: '-25.10', creditLimit: '300' };
await walletRequest(null, 401);
await walletRequest(null, 401, { action: 'connect' }, '/monobank');
const bank = await walletRequest(first, 200, { action: 'connect' }, '/monobank');
if (bank.state !== 'disabled' || bank.approvalUrl) throw new Error('Test stack must not contact a bank');
await walletRequest(first, 400, { action: 'connect', ownerId: 'other' }, '/monobank');
const mapping = { action: 'map', reference: 'A'.repeat(64), walletId: card.id };
await walletRequest(null, 401, mapping, '/monobank');
await walletRequest(first, 400, { ...mapping, action: 'preview' }, '/monobank');
await walletRequest(first, 400, { ...mapping, reference: 'unknown' }, '/monobank');
if ((await walletRequest(first, 200, mapping, '/monobank')).state !== 'disabled') {
  throw new Error('Bank mapping must be disabled on the test stack');
}
await walletRequest(first, 400, { ...cash, ownerId: second.identity.userId });
await walletRequest(first, 400, { ...cash, balance: '0.001' });
const opened = await walletRequest(first, 201, cash);
if (opened.defaultWalletId !== cash.id || opened.items.length !== 1) throw new Error('Initial wallet missing');
await walletRequest(first, 409, cash);
await walletRequest(first, 201, card);
const chosen = await walletRequest(first, 200, { id: card.id }, '/default');
const totals = chosen.totals[0];
if (chosen.defaultWalletId !== card.id || chosen.items.length !== 2 || chosen.totals.length !== 1 ||
    totals.currency !== 'UAH' || totals.ownFunds !== '150.01' || totals.creditDebt !== '25.10' ||
    totals.netBalance !== '124.91' || chosen.items.find(item => item.id === card.id)?.unusedCredit !== '274.90' ||
    JSON.stringify(chosen).includes(first.identity.userId)) throw new Error('Wallet reconciliation failed');
const purchase = { amount: '15.05', currency: 'UAH' };
const previewPath = '/expense-preview';
await walletRequest(null, 401, purchase, previewPath);
await walletRequest(second, 404, { ...purchase, walletId: card.id }, previewPath);
await walletRequest(first, 400, { ...purchase, currency: 'EUR' }, previewPath);
await walletRequest(first, 400, { ...purchase, amount: '0.001' }, previewPath);
await walletRequest(first, 400, { ...purchase, ownerId: second.identity.userId }, previewPath);
const estimate = await walletRequest(first, 200, purchase, previewPath);
const fromCash = await first.session.previewEntry('expense', cash.id, '150.02', 'UAH');
const afterPreview = await walletRequest(first, 200);
if (estimate.walletId !== card.id || estimate.balanceBefore !== '-25.10' || estimate.balanceAfter !== '-40.15' ||
    estimate.additionalDebt !== '15.05' || estimate.state !== 'credit' || fromCash.state !== 'insufficient' ||
    fromCash.balanceAfter !== '-0.01' || fromCash.additionalDebt !== '0.00' ||
    afterPreview.defaultWalletId !== card.id || afterPreview.totals[0].netBalance !== '124.91') {
  throw new Error('Expense preview did not reconcile');
}
console.log('Pulso: expense preview, credit impact, isolation and unchanged wallets verified.');
const isolated = await walletRequest(second, 200, undefined, '?ownerId=' + encodeURIComponent(first.identity.userId));
if (isolated.items.length || isolated.totals.length || isolated.defaultWalletId !== null) {
  throw new Error('Wallet owner isolation failed');
}
await walletRequest(second, 404, { id: card.id }, '/default');
await leave(first);
await walletRequest(first, 401);
await walletRequest(first, 401, { id: cash.id }, '/default');
if (await second.session.verify()) throw new Error('Logout affected a different account');
const back = await enter('sign-in', owner);
if (back.identity.userId !== first.identity.userId || back.identity.sessionId === first.identity.sessionId) {
  throw new Error('Re-entry must preserve the owner but issue a separate session');
}
await current(first.headers, 401);
const returned = await walletRequest(back, 200);
if (returned.defaultWalletId !== card.id || returned.items.length !== 2 || returned.totals[0].netBalance !== '124.91') {
  throw new Error('Wallet readback failed');
}
console.log('Pulso: wallet API amounts, default, duplicates, isolation, revocation and re-entry verified.');

// Identity limits session reads per source address. The synthetic clients share
// loopback with the restart suite. Start the next batch in a fresh 60s window.
// The live browser signs in after the first authenticated purchase in this
// same fixed window. Credit only its bounded runtime, never more than 30 s.
const guidanceMs = Number(process.argv[2] ?? 0);
const elapsed = Number.isSafeInteger(guidanceMs) && guidanceMs > 0 && guidanceMs < 45000 ? guidanceMs : 0;
await wait(61_000 - Math.min(elapsed, 30_000));
const debit = { id: randomUUID(), name: 'Debit', kind: 'debit', currency: 'UAH', balance: '10.09' };
const euro = { ...cash, id: randomUUID(), currency: 'EUR', balance: '15.20' };
if (await first.session.wallets() !== 'expired') throw new Error('Revoked wallet session');
const created = await back.session.wallets(debit);
const retried = await back.session.wallets(debit);
if (created.items?.length !== 3 || retried.items?.length !== 3 || retried.defaultWalletId !== card.id) {
  throw new Error('Wallet creation or duplicate recovery failed');
}
const mixed = await back.session.wallets(euro);
const local = mixed.totals?.find(group => group.currency === 'UAH');
if (mixed.totals?.length !== 2 || mixed.totals.find(group => group.currency === 'EUR')?.netBalance !== '15.20' ||
    local?.ownFunds !== '160.10' || local.creditDebt !== '25.10' || local.netBalance !== '135.00') {
  throw new Error('PWA wallet currency reconciliation failed');
}
const selected = await back.session.wallets({ id: debit.id });
if (selected.defaultWalletId !== debit.id) throw new Error('PWA wallet selection failed');
if ((await back.session.wallets()).defaultWalletId !== debit.id) throw new Error('PWA selection readback failed');
if ((await second.session.wallets()).items?.length !== 0) throw new Error('PWA wallet isolation failed');
console.log('Pulso: PWA wallets, credit, currencies, duplicate recovery and default selection verified.');
// Two clients see the same available debit balance. Only one can spend it.
const orders = [randomUUID(), randomUUID()].map(confirmationId => ({
  confirmationId, walletId: debit.id, amount: debit.balance, currency: debit.currency,
  categoryId: 'expense.food', date: new Date().toISOString().slice(0, 10)
}));
const submit = async order => {
  const headers = new Headers(back.headers);
  headers.set('Content-Type', 'application/json');
  const response = await send(new URL('/purchases/v1', origin), {
    method: 'POST', body: JSON.stringify(order), headers, redirect: 'error', signal: AbortSignal.timeout(12000)
  });
  return response.status;
};
const outcomes = await Promise.all(orders.map(submit));
if (!outcomes.includes(201) || !outcomes.includes(422) || await submit(orders[outcomes.indexOf(201)]) !== 200) {
  throw new Error('Concurrent debit purchase or exhausted-balance retry failed');
}
const posted = await back.session.wallets();
if (posted.items?.find(item => item.id === debit.id)?.balance !== '0.00' ||
    posted.totals.find(group => group.currency === 'UAH')?.netBalance !== '124.91' ||
    posted.totals.find(group => group.currency === 'EUR')?.netBalance !== '15.20') {
  throw new Error('Concurrent debit balance or currency isolation failed');
}
console.log('Pulso: concurrent debit confirmations and retry at zero balance verified.');
// Lose the first receipt after the server commits. Retry with the original client session.
const order = { ...orders[0], kind: 'expense', confirmationId: randomUUID(), walletId: cash.id, amount: '4.75', merchant: 'Test' };
const normalFetch = globalThis.fetch;
try {
  globalThis.fetch = async (path, options) => {
    const response = await normalFetch(path, options);
    if (path === '/purchases/v1' && response.status === 201) {
      await response.text();
      throw new TypeError('Synthetic lost receipt');
    }
    return response;
  };
  if (await back.session.confirmEntry(order) !== 'uncertain') throw new Error('Missing uncertain purchase');
} finally {
  globalThis.fetch = normalFetch;
}
const pending = back.session.pendingEntry();
if (pending?.confirmationId !== order.confirmationId || await back.session.confirmEntry(pending) !== 'saved' ||
    back.session.pendingEntry() || (await back.session.wallets()).items?.find(item => item.id === cash.id)?.balance !== '145.26') {
  throw new Error('PWA lost receipt retry did not reconcile');
}
console.log('Pulso: PWA lost receipt retry and single posted balance verified.');
// The same final cash balance cannot fund both a transfer and a purchase.
const move = { sourceId: cash.id, destinationId: debit.id, amount: '145.26', currency: 'UAH', confirmationId: randomUUID() };
const transfer = async () => {
  const headers = new Headers(back.headers);
  headers.set('Content-Type', 'application/json');
  return (await send(new URL('/wallets/v1/transfers', origin), {
    method: 'POST', body: JSON.stringify(move), headers, redirect: 'error', signal: AbortSignal.timeout(12000)
  })).status;
};
const spend = { ...orders[0], confirmationId: randomUUID(), walletId: cash.id, amount: move.amount };
const [moveStatus, purchaseStatus] = await Promise.all([transfer(), submit(spend)]);
if (!((moveStatus === 201 && purchaseStatus === 422 && await transfer() === 200) ||
    (moveStatus === 422 && purchaseStatus === 201 && await submit(spend) === 200))) {
  throw new Error('Transfer and purchase did not serialize');
}
const settled = await back.session.wallets();
if (settled.items?.find(item => item.id === cash.id)?.balance !== '0.00' ||
    settled.items?.find(item => item.id === debit.id)?.balance !== (moveStatus === 201 ? move.amount : '0.00')) {
  throw new Error('Concurrent purchase and transfer balances failed');
}
console.log('Pulso: concurrent transfer and purchase spent the same balance only once.');
await leave(second);
if (await back.session.verify()) throw new Error('Returning account did not remain isolated');
await leave(back);
console.log('Pulso: PWA client registration, current identity, logout, revocation and sign-in verified.');
console.log('Pulso: two distinct identities, independent logout and owner re-entry verified.');
