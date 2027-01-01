import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { PNG } from 'pngjs';
import { transform } from 'esbuild';
import { webcrypto } from 'node:crypto';
import { bankIntent, decimalInput, entryIntent, expenseIntent, loanIntent, spendingQuestion, transferIntent, walletIntent } from './src/intent.js';

import { receiptTotal } from './src/receipt-total.js';

test('receipt drafts require a single labelled positive total and explicit currency', () => {
  assert.deepEqual(receiptTotal('Товар 55,00\nДо сплати: 45,50 грн.\nРешта 4,50 грн'),
    { amount: '45.50', currency: 'UAH' });
  assert.deepEqual(receiptTotal('SUBTOTAL 10.00 USD\nTOTAL 9.00 USD'),
    { amount: '9.00', currency: 'USD' });
  assert.deepEqual(entryIntent('Витрата Чек 45.50 UAH'),
    { kind: 'expense', name: 'Чек', amount: '45.50', currency: 'UAH' });
  for (const text of ['TOTAL 12.30', 'СУМА 0,00 ₴', 'SUBTOTAL 95.00 EUR', 'TOTAL -1.00 USD',
    'TOTAL 9.00 CAD', 'TOTAL 9.00 EUR\nTOTAL 8.00 EUR', 'СУМА 9,00 грн\nРАЗОМ 9,00 грн',
    'TOTAL 1,000 USD', 'TOTAL 49.00 USD card', 'TOTAL 99.0O UAH']) {
    assert.equal(receiptTotal(text), null);
  }
});

test('spending questions are read-only and short follow-ups require context', () => {
  for (const text of ['Скільки я витратила сьогодні?', 'Скільки витрачено за сьогодні?', 'Витрати сьогодні',
    'How much did I spend today?', 'How much have we spent today?', 'My spending today']) {
    assert.equal(spendingQuestion(text), 'today');
    assert.equal(entryIntent(text), null);
  }
  for (const text of ['Скільки я витратив за тиждень?', 'Витрати за останні 7 днів',
    'How much have I spent in the last seven days?', 'Spending over the previous 7 full days']) {
    assert.equal(spendingQuestion(text), 'week');
  }
  for (const text of ['А за тиждень?', 'And the last 7 days?', 'What about the previous seven days?']) {
    assert.equal(spendingQuestion(text), null);
    assert.equal(spendingQuestion(text, true), 'week');
  }
  assert.equal(spendingQuestion('А сьогодні?', true), 'today');
  for (const text of ['Витрати 30', 'Кава 85', 'Кава сьогодні', 'How much did I spend today in USD?',
    'How much did I spend yesterday?', 'monobank', 'Income 200', 'Transfer 10', 'today 20']) {
    assert.equal(spendingQuestion(text, true), null);
  }
});

test('voice drafts require installed local support, never install or start a remote recognizer', async () => {
  const source = await readFile(new URL('./src/voice.ts', import.meta.url), 'utf8');
  const { code } = await transform(source, { loader: 'ts', format: 'esm' });
  const { dictate } = await import('data:text/javascript,' + encodeURIComponent(code));
  const tick = () => new Promise(resolve => setImmediate(resolve));
  let availability = 'downloadable', instance, starts = 0, aborts = 0, options;
  class Recognition {
    static available(value) { options = value; return availability; }
    get processLocally() { return this.local; }
    set processLocally(value) { this.local = value; }
    start() { instance = this; starts++; }
    abort() { aborts++; this.onend(); }
  }
  const host = { isSecureContext: true, SpeechRecognition: Recognition };
  const drafts = [];
  const finish = value => drafts.push(value);
  for (const api of [{}, { ...host, isSecureContext: false }, host]) {
    dictate(api, 'uk', finish);
    await tick();
  }
  assert.deepEqual(drafts, [null, null, null]);
  assert.deepEqual(options, { langs: ['uk-UA'], processLocally: true });
  assert.equal(starts, 0);
  let ready;
  availability = new Promise(resolve => { ready = resolve; });
  const stop = dictate(host, 'uk', finish);
  await tick();
  stop();
  ready('available');
  await tick();
  assert.equal(starts, 0);
  availability = 'available';
  const result = (transcript, isFinal = true) => instance.onresult({ results: [{ isFinal, 0: { transcript } }] });
  const cancel = dictate(host, 'en', finish);
  await tick();
  assert.equal(instance.lang, 'en-US');
  assert.equal(instance.processLocally, true);
  cancel();
  result('Coffee 12');
  assert.equal(drafts.length, 3);
  dictate(host, 'uk', finish);
  await tick();
  result('Кава 8', false);
  result(' Кава 85 грн ');
  result('Кава 850 грн');
  assert.deepEqual(drafts.slice(3), ['Кава 85 грн']);
  assert.equal(aborts, 2);
  dictate(host, 'uk', finish);
  await tick();
  result('а'.repeat(101));
  assert.equal(drafts.at(-1), null);
  dictate(host, 'uk', finish);
  await tick();
  instance.onerror();
  assert.equal(drafts.length, 6);
  assert.equal(drafts.at(-1), null);
});

test('expense previews accept only bounded positive purchases and never infer exchange rates', () => {
  assert.deepEqual(expenseIntent('Кава 85,50 грн'), { name: 'Кава', amount: '85.50', currency: 'UAH' });
  assert.deepEqual(expenseIntent('Expense Train 12 EUR'), { name: 'Train', amount: '12', currency: 'EUR' });
  assert.deepEqual(expenseIntent('Taxi 20'), { name: 'Taxi', amount: '20', currency: null });
  for (const text of ['Кава -5', 'Кава 0.00', 'Coffee 10.002', 'Coffee 1,000', 'Таксі 10 CAD',
    'Coffee 85 USD change', 'Cash 1200', 'Зарплата 5000', 'mono 250', 'Refund coffee 25']) {
    assert.equal(expenseIntent(text), null);
  }
});

test('income commands distinguish received money from purchases, transfers and debt', () => {
  assert.deepEqual(entryIntent('Зарплата 20 000,05 грн'),
    { kind: 'income', name: 'Зарплата', amount: '20000.05', currency: 'UAH' });
  assert.deepEqual(entryIntent('Income Project 12.50 EUR'),
    { kind: 'income', name: 'Project', amount: '12.50', currency: 'EUR' });
  assert.equal(entryIntent('Salary 1200').currency, null);
  assert.equal(entryIntent('Премія 1 000 ₴').kind, 'income');
  assert.equal(entryIntent('Кава 35').kind, 'expense');
  for (const text of ['Salary -5', 'Bonus 0', 'Income 1 22', 'Зарплата 12.345', 'Salary 1,000',
    'Salary 1 000 000 000 000', 'Salary 10 CAD', 'Зарплата 100 грн завтра', 'Loan 500', 'Повернув борг 500',
    'Переказ 500', 'Cash 10', 'Bonus 10\nCoffee 5', 'monobank']) assert.equal(entryIntent(text), null);
});

test('transfers require a complete positive amount and never infer the counterparty', () => {
  assert.deepEqual(transferIntent('Переказ 1 250,50 грн'), { kind: 'transfer', amount: '1250.50', currency: 'UAH' });
  assert.deepEqual(transferIntent('Transfer 10.99 EUR'), { kind: 'transfer', amount: '10.99', currency: 'EUR' });
  assert.equal(transferIntent('Переказати 5').currency, null);
  for (const phrase of ['Transfer 0', 'Transfer -10', 'Переказ 12,345', 'Transfer 10 CAD', 'Transfer 10 to Alex',
    'Transfer 1000000000000', 'Transfer 10\nCoffee 5', 'Дохід 100', 'monobank', 'Loan 100']) {
    assert.equal(transferIntent(phrase), null);
  }
});

test('loan commands separate lending, borrowing and both directions of repayment', () => {
  assert.deepEqual(loanIntent('Позичив у Олени 1 200,05 грн'),
    { kind: 'loan', action: 'borrow', counterparty: 'Олени', amount: '1200.05', currency: 'UAH' });
  assert.equal(loanIntent('Дала у борг Олені 500').action, 'lend');
  assert.equal(loanIntent('Позичила Олені 500').action, 'lend');
  assert.equal(loanIntent('Позичила в Олени 500').action, 'borrow');
  assert.equal(loanIntent('Мені повернули 100').action, 'collect');
  assert.equal(loanIntent('Повернув борг 100').action, 'repay');
  assert.equal(loanIntent('Lent Alex 20 EUR').action, 'lend');
  assert.equal(loanIntent('Borrowed from Alex 20').counterparty, 'Alex');
  assert.equal(loanIntent('Collect 20').action, 'collect');
  assert.equal(loanIntent('Repaid 12.50 GBP').currency, 'GBP');
  for (const text of ['Позичив 20', 'Позичила у 20', 'Borrowed from 20', 'Loan 500', 'Повернув 100', 'Lend 0',
    'Lend Alex -30', 'Borrow 20.009', 'Lend Alex 400 CAD', 'Lend 10\nRepay 10', 'Transfer 500']) {
    assert.equal(loanIntent(text), null);
  }
});

test('wallet drafts preserve signed decimals and require a complete command', () => {
  assert.deepEqual(walletIntent(' Кредитка −350,01 грн '), { kind: 'credit', currency: 'UAH', balance: '-350.01' });
  assert.deepEqual(walletIntent('Debit card 10 EUR'), { kind: 'debit', currency: 'EUR', balance: '10' });
  assert.deepEqual(walletIntent('Готівка 0'), { kind: 'cash', currency: 'UAH', balance: '0' });
  for (const input of ['Готівка -5', 'credit card 1.123', 'debit 2 CAD', 'cash 5 rent', 'refund cash 5',
    'Готівка 100 грн\nКава 25', 'cash 1234567890123', 'credit 5', 'debit -3']) {
    assert.equal(walletIntent(input), null);
  }
  assert.equal(decimalInput('999999999999,99'), '999999999999.99');
  for (const input of ['1e6', '', '1.0,4', '-1', '1 200', '+100']) assert.equal(decimalInput(input), null);
});

test('bank commands must match in full, never receipts, credentials or payment instructions', () => {
  for (const value of ['Підключити monobank', 'Під’єднати моно', ' Connect MonoBank! ', 'Подключить монобанк']) {
    assert.equal(bankIntent(value), 'monobank');
  }
  for (const value of ['payment mono 10', 'mono 100', 'monobank: private', 'не підключи mono', 'mono\\nextra', '']) {
    assert.equal(bankIntent(value), null);
  }
});

const output = file => readFile(new URL('./dist/' + file, import.meta.url));

test('Pulso installs as a standalone, Ukrainian-first web app', async () => {
  const html = (await output('index.html')).toString();
  assert.match(html, /<html lang="uk">/);
  assert.match(html, /rel="manifest" href=".\/manifest.webmanifest"/);
  assert.match(html, /rel="apple-touch-icon" href=".\/icon-180.png"/);
  const manifest = JSON.parse(await output('manifest.webmanifest'));
  assert.equal(manifest.name, 'Pulso');
  assert.equal(manifest.display, 'standalone');
  assert.equal(manifest.start_url, './');
  assert.equal(manifest.scope, './');
  assert.deepEqual(manifest.icons.map(i => i.sizes), ['192x192', '512x512']);
  for (const {src, sizes} of [...manifest.icons, {src:'icon-180.png', sizes:'180x180'}]) {
    const png = PNG.sync.read(await output(src));
    assert.equal(png.width + 'x' + png.height, sizes);
    assert.ok(png.data.some((value, i) => i % 4 !== 3 && value > 200));
  }
  for (const file of ['app.js', 'app.css']) assert.ok((await output(file)).length);
});

test('access requires HTTPS, verified identity and matching session; errors are bounded', async () => {
  const source = await readFile(new URL('./src/access.ts', import.meta.url), 'utf8');
  const { code } = await transform(source, { loader: 'ts', format: 'esm' });
  const { authenticate } = await import('data:text/javascript,' + encodeURIComponent(code));
  const original = globalThis.fetch;
  globalThis.crypto ??= webcrypto;
  globalThis.location = new URL('http://localhost/');
  const calls = [];
  const responses = [];
  const user = { userId: 'one', sessionId: 'session' };
  const data = { tokenType: 'Bearer', accessToken: crypto.randomUUID(), refreshToken: crypto.randomUUID(),
    accessTokenExpiresAtUtc: new Date(Date.now() + 60000).toISOString(), user };
  const signIn = () => authenticate('sign-in', 'synthetic@example.test', crypto.randomUUID());
  globalThis.fetch = async (path, options) => {
    calls.push({ path, options });
    if (!responses.length) throw new TypeError('offline');
    return responses.shift();
  };
  try {
    assert.equal(await signIn(), 'unavailable');
    assert.equal(calls.length, 0);
    globalThis.location = new URL('https://localhost/');
    for (const [status, expected] of [[401, 'invalid'], [429, 'limited'], [500, 'unavailable']]) {
      responses.push(new Response('private server diagnostics', { status }));
      assert.equal(await signIn(), expected);
    }
    responses.push(Response.json({ ...data, accessTokenExpiresAtUtc: new Date(0).toISOString() }));
    assert.equal(await signIn(), 'expired');
    for (const other of [{ ...user, userId: 'two' }, { ...user, sessionId: 'other' }, null]) {
      responses.push(Response.json(data), Response.json(other));
      assert.equal(await signIn(), 'unavailable');
    }
    responses.push(Response.json(data), Response.json(user), new Response(null, { status: 503 }));
    const session = await signIn();
    assert.equal(typeof session, 'object');
    assert.equal(await session.logout(), false);
    const [login, me, logout] = calls.slice(-3);
    assert.deepEqual([login.path, me.path, logout.path], ['/auth/v1/sign-in', '/auth/v1/me', '/auth/v1/logout']);
    assert.equal(me.options.headers.get('Authorization'), 'Bearer ' + data.accessToken);
    assert.equal(logout.options.headers.get('Authorization'), me.options.headers.get('Authorization'));
    assert.deepEqual(JSON.parse(logout.options.body), {
      refreshToken: data.refreshToken, client: JSON.parse(login.options.body).client
    });
    responses.push(Response.json(data), Response.json(user));
    const returning = await signIn();
    const card = { id: crypto.randomUUID(), name: 'Card', kind: 'credit', balance: '-25.10', currency: 'UAH' };
    for (const action of ['map', 'unmap']) {
      const link = { action, reference: 'A'.repeat(64), walletId: card.id };
      responses.push(Response.json({ state: 'mapped' }));
      assert.equal((await returning.bank(link)).state, 'mapped');
      assert.equal(calls.at(-1).path, '/wallets/v1/monobank');
      assert.deepEqual(JSON.parse(calls.at(-1).options.body), link);
    }
    responses.push(Response.json({ walletId: 'another', currency: 'UAH', state: 'own' }));
    assert.equal(await returning.previewEntry('expense', card.id, '10', 'UAH'), 'unavailable');
    assert.equal(calls.at(-1).path, '/wallets/v1/expense-preview');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), { walletId: card.id, amount: '10', currency: 'UAH' });
    const order = { kind: 'expense', confirmationId: crypto.randomUUID(), walletId: card.id, currency: 'UAH', amount: '10.00',
      merchant: 'Coffee', date: '2026-11-25', categoryId: 'expense.food' };
    const receipt = { ...order, transactionId: crypto.randomUUID(), status: 'active' };
    assert.equal(await returning.confirmEntry(order), 'uncertain');
    const uncertain = returning.pendingEntry();
    assert.ok(Object.isFrozen(uncertain));
    const before = calls.length;
    assert.equal(await returning.confirmEntry({ ...order, amount: '11.00' }), 'uncertain');
    assert.equal(calls.length, before);
    responses.push(Response.json(receipt));
    assert.equal(await returning.confirmEntry(uncertain), 'saved');
    assert.equal(returning.pendingEntry(), null);
    assert.equal(calls.at(-1).path, '/purchases/v1');
    assert.equal(calls.at(-1).options.body, calls.at(-2).options.body);
    assert.equal(calls.at(-1).options.headers.get('Authorization'), me.options.headers.get('Authorization'));
    for (const [status, expected] of [[400, 'invalid'], [422, 'shortfall'], [409, 'conflict']]) {
      responses.push(new Response(null, { status }));
      assert.equal(await returning.confirmEntry(order), expected);
      assert.equal(returning.pendingEntry(), null);
    }
    responses.push(Response.json({ ...receipt, walletId: 'other' }, { status: 201 }));
    assert.equal(await returning.confirmEntry(order), 'uncertain');
    responses.push(Response.json(receipt, { status: 201 }));
    assert.equal(await returning.confirmEntry(returning.pendingEntry()), 'saved');
    const salary = { ...order, kind: 'income', categoryId: 'income.salary', merchant: 'Salary', confirmationId: crypto.randomUUID() };
    responses.push(Response.json({ ...salary, state: 'own', balanceBefore: '-25.10', balanceAfter: '-35.10' }));
    assert.equal(await returning.previewEntry('income', card.id, '10', 'UAH'), 'unavailable');
    assert.equal(calls.at(-1).path, '/wallets/v1/income-preview');
    assert.equal(await returning.confirmEntry(salary), 'uncertain');
    const lost = returning.pendingEntry();
    assert.equal(lost.kind, 'income');
    const previous = calls.at(-1);
    assert.equal(previous.path, '/incomes/v1');
    assert.equal('kind' in JSON.parse(previous.options.body), false);
    assert.equal(await returning.confirmEntry(order), 'uncertain');
    assert.equal(calls.at(-1), previous);
    responses.push(Response.json({ ...salary, transactionId: crypto.randomUUID(), status: 'active' }));
    assert.equal(await returning.confirmEntry(lost), 'saved');
    assert.equal(calls.at(-1).path, previous.path);
    assert.equal(calls.at(-1).options.body, previous.options.body);
    assert.equal(returning.pendingEntry(), null);
    const terms = { sourceId: crypto.randomUUID(), destinationId: card.id, currency: 'UAH', amount: '0007.5' };
    const projected = { amount: '7.50', currency: 'UAH',
      source: { walletId: terms.sourceId, balanceBefore: '25.00', balanceAfter: '17.50', additionalDebt: '0.00', state: 'own' },
      destination: { walletId: card.id, balanceBefore: '-5.00', balanceAfter: '2.50', debtRepaid: '5.00' } };
    responses.push(Response.json(projected));
    assert.deepEqual(await returning.previewTransfer(terms), projected);
    assert.equal(calls.at(-1).path, '/wallets/v1/transfer-preview');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), terms);
    for (const mismatch of [{ source: null }, { amount: '7.51' }, { currency: 'EUR' },
      { source: { ...projected.source, state: 'income' } }, { destination: { ...projected.destination, walletId: terms.sourceId } },
      { destination: { ...projected.destination, debtRepaid: 5 } }]) {
      responses.push(Response.json({ ...projected, ...mismatch }));
      assert.equal(await returning.previewTransfer(terms), 'unavailable');
    }
    responses.push(new Response(null, { status: 401 }));
    assert.equal(await returning.previewTransfer(terms), 'expired');
    const move = { ...terms, kind: 'transfer', confirmationId: crypto.randomUUID(), amount: '7.50' };
    const moved = { ...move, transactionId: crypto.randomUUID() };
    assert.equal(await returning.confirmEntry(move), 'uncertain');
    const blocked = returning.pendingEntry();
    const originalMove = calls.at(-1);
    assert.equal(originalMove.path, '/wallets/v1/transfers');
    assert.equal('kind' in JSON.parse(originalMove.options.body), false);
    assert.ok(Object.isFrozen(blocked));
    assert.equal(await returning.confirmEntry(salary), 'uncertain');
    assert.equal(calls.at(-1), originalMove);
    for (const mismatch of [{ confirmationId: 'other' }, { destinationId: terms.sourceId }, { sourceId: card.id },
      { amount: '7.25' }, { currency: 'GBP' }]) {
      responses.push(Response.json({ ...moved, ...mismatch }));
      assert.equal(await returning.confirmEntry(blocked), 'uncertain');
      assert.equal(returning.pendingEntry(), blocked);
    }
    responses.push(Response.json(moved));
    assert.equal(await returning.confirmEntry(blocked), 'saved');
    assert.equal(calls.at(-1).options.body, originalMove.options.body);
    assert.equal(returning.pendingEntry(), null);
    responses.push(new Response(null, { status: 422 }));
    assert.equal(await returning.confirmEntry({ ...move, confirmationId: crypto.randomUUID() }), 'shortfall');
    assert.equal(returning.pendingEntry(), null);
    const reminder = { version: 0, asOf: '2026-12-31', enabled: false, visible: false };
    responses.push(Response.json({ version: 1 }), new Response(null, { status: 409 }), Response.json({ version: 2 }));
    assert.equal(await returning.changeReminder(reminder, 'enable'), 'saved');
    assert.equal(calls.at(-1).path, '/wallets/v1/reminder');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), { version: 0, asOf: reminder.asOf, action: 'enable' });
    assert.equal(await returning.changeReminder(reminder, 'enable'), 'refresh');
    assert.equal(await returning.changeReminder(reminder, 'enable'), 'refresh');
    const plan = { version: 0, target: '56.05', currency: 'UAH' };
    responses.push(Response.json({ version: 1, currency: 'USD' }), Response.json({ version: 0, currency: 'UAH' }),
      Response.json({ version: 1, currency: 'UAH' }), new Response(null, { status: 409 }),
      Response.json({ version: 2, currency: 'UAH' }));
    assert.equal(await returning.setWeeklyPlan(plan), 'uncertain');
    assert.equal(await returning.setWeeklyPlan(plan), 'uncertain');
    assert.equal(await returning.setWeeklyPlan(plan), 'saved');
    assert.equal(calls.at(-1).path, '/wallets/v1/weekly-plan');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), plan);
    assert.equal(await returning.setWeeklyPlan(plan), 'conflict');
    const clearPlan = { ...plan, version: 1, target: null };
    assert.equal(await returning.setWeeklyPlan(clearPlan), 'saved');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), clearPlan);
    const bill = { id: crypto.randomUUID(), name: 'Water', due: '2026-12-31', amount: '10.05', currency: 'UAH' };
    responses.push(Response.json({ id: 'other' }), Response.json({ id: bill.id }), new Response(null, { status: 409 }));
    assert.equal(await returning.changeBill(bill), 'uncertain');
    const sentBill = calls.at(-1).options.body;
    assert.equal(await returning.changeBill(bill), 'saved');
    assert.equal(calls.at(-1).options.body, sentBill);
    assert.equal(calls.at(-1).path, '/wallets/v1/bills');
    assert.equal(await returning.changeBill(bill), 'conflict');
    responses.push(Response.json({ id: bill.id }));
    assert.equal(await returning.changeBill({ id: bill.id }), 'saved');
    assert.equal(calls.at(-1).path, '/wallets/v1/bills/release');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), { id: bill.id });
    const goal = { id: crypto.randomUUID(), name: 'Reserve', walletId: card.id, target: '100.00', currency: 'UAH' };
    const progress = { ...goal, saved: '99.99', remaining: '0.01', percent: 99 };
    responses.push(Response.json({ items: [progress] }), Response.json({ items: [{ ...progress, percent: 101 }] }));
    assert.deepEqual(await returning.goals(), [progress]);
    assert.equal(calls.at(-1).path, '/wallets/v1/goals');
    assert.equal(await returning.goals(), 'unavailable');
    assert.equal(await returning.changeGoal(goal), 'uncertain');
    const createBody = calls.at(-1).options.body;
    responses.push(Response.json({ id: goal.id }), new Response(null, { status: 409 }));
    assert.equal(await returning.changeGoal(goal), 'saved');
    assert.equal(calls.at(-1).options.body, createBody);
    assert.equal(await returning.changeGoal(goal), 'conflict');
    responses.push(Response.json({ id: 'other' }), Response.json({ id: goal.id }));
    assert.equal(await returning.changeGoal({ id: goal.id }), 'uncertain');
    assert.equal(await returning.changeGoal({ id: goal.id }), 'saved');
    assert.equal(calls.at(-1).path, '/wallets/v1/goals/retire');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), { id: goal.id });
    const debt = { id: crypto.randomUUID(), direction: 'borrow', counterparty: 'Peer', currency: 'UAH',
      principal: '50.00', outstanding: '25.00' };
    responses.push(Response.json({ items: [debt] }), Response.json({ items: [{ ...debt, outstanding: -1 }] }));
    assert.deepEqual(await returning.loans(), [debt]);
    assert.equal(calls.at(-1).path, '/wallets/v1/loans');
    assert.equal(await returning.loans(), 'unavailable');
    const termsLoan = { walletId: card.id, currency: 'UAH', counterparty: null, amount: '10', loanId: debt.id, action: 'repay' };
    const projection = { ...termsLoan, amount: '10.00', state: 'own', balanceBefore: '20.00', balanceAfter: '10.00',
      outstandingBefore: '25.00', outstandingAfter: '15.00', additionalDebt: '0.00', debtRepaid: '0.00' };
    responses.push(Response.json(projection));
    assert.deepEqual(await returning.previewLoan(termsLoan), projection);
    assert.equal(calls.at(-1).path, '/wallets/v1/loan-preview');
    for (const change of [{ loanId: 'other' }, { walletId: 'other' }, { state: 'received' }, { outstandingAfter: 5 },
      { action: 'collect' }, { currency: 'EUR' }, { amount: '1.00' }]) {
      responses.push(Response.json({ ...projection, ...change }));
      assert.equal(await returning.previewLoan(termsLoan), 'unavailable');
    }
    const repayment = { kind: 'loan', ...termsLoan, amount: '10.00', confirmationId: crypto.randomUUID() };
    const paid = { ...repayment, transactionId: crypto.randomUUID() };
    assert.equal(await returning.confirmEntry(repayment), 'uncertain');
    const frozenLoan = returning.pendingEntry();
    const lastLoan = calls.at(-1);
    assert.ok(Object.isFrozen(frozenLoan));
    assert.equal(lastLoan.path, '/wallets/v1/loans');
    assert.equal('kind' in JSON.parse(lastLoan.options.body), false);
    assert.equal(await returning.confirmEntry(move), 'uncertain');
    assert.equal(calls.at(-1), lastLoan);
    for (const change of [{ loanId: 'wrong' }, { confirmationId: 'wrong' }, { amount: '9.99' }, { action: 'collect' }]) {
      responses.push(Response.json({ ...paid, ...change }));
      assert.equal(await returning.confirmEntry(frozenLoan), 'uncertain');
    }
    responses.push(Response.json(paid));
    assert.equal(await returning.confirmEntry(frozenLoan), 'saved');
    assert.equal(calls.at(-1).options.body, lastLoan.options.body);
    assert.equal(returning.pendingEntry(), null);
    const book = { items: [card], totals: [], defaultWalletId: card.id };
    assert.equal(await returning.wallets(card), 'uncertain');
    responses.push(new Response(null, { status: 409 }), Response.json(book));
    assert.deepEqual(await returning.wallets(card), book);
    const [first, retry, read] = calls.slice(-3);
    assert.equal(first.options.body, retry.options.body);
    assert.deepEqual(JSON.parse(retry.options.body), card);
    assert.equal(read.path, '/wallets/v1');
    assert.equal(read.options.method, 'GET');
    assert.equal(read.options.headers.get('Authorization'), me.options.headers.get('Authorization'));
    responses.push(new Response(null, { status: 409 }), Response.json({ items: [], totals: [] }));
    assert.equal(await returning.wallets(card), 'uncertain');
    responses.push(Response.json(book));
    assert.deepEqual(await returning.wallets({ id: card.id }), book);
    assert.equal(calls.at(-1).path, '/wallets/v1/default');
    assert.deepEqual(JSON.parse(calls.at(-1).options.body), { id: card.id });
    responses.push(new Response(null, { status: 401 }));
    assert.equal(await returning.wallets(), 'expired');
    responses.push(Response.json(user), Response.json({ ...user, userId: 'two' }),
      Response.json({ ...user, sessionId: 'other' }), new Response(null, { status: 401 }));
    assert.equal(await returning.verify(), null);
    assert.equal(await returning.verify(), 'unavailable');
    assert.equal(await returning.verify(), 'unavailable');
    assert.equal(await returning.verify(), 'expired');
    assert.equal(await returning.verify(), 'unavailable'); // network failure
    assert.ok(calls.every(({options: o}) => o.mode === 'same-origin' && o.redirect === 'error'
      && o.cache === 'no-store' && o.credentials === 'omit'));
    assert.equal(responses.length, 0);
  } finally {
    globalThis.fetch = original;
    delete globalThis.location;
  }
});
