import { randomUUID } from 'node:crypto';
import { writeSync } from 'node:fs';
import { createInterface } from 'node:readline/promises';
import { setTimeout as wait } from 'node:timers/promises';
import { chromium } from 'playwright-core';

let stage = 'launch';

// Playwright route callbacks can fail outside run(). Keep Node's fatal exit and
// emit only the stage understood by the host, never the error or request data.
process.once('uncaughtExceptionMonitor', () => writeSync(1, 'failed:' + stage + '\n'));

// The host owns Docker. The browser never gets container IDs or a Docker socket.
async function restart() {
  const input = createInterface({ input: process.stdin, output: process.stdout, terminal: false });
  try {
    const ready = await input.question('restart\n', { signal: AbortSignal.timeout(60000) });
    if (ready !== 'ready') throw new Error('Expense did not restart');
  } finally {
    input.close();
  }
}

async function run() {
  const origin = process.argv[2];
  if (!/^https:\/\/localhost:\d{1,5}$/.test(origin) || !process.env.NODE_EXTRA_CA_CERTS) {
    throw new Error('Expected the private Pulso edge');
  }
  const browser = await chromium.launch({
    channel: process.platform === 'win32' ? 'msedge' : 'chrome',
    chromiumSandbox: true
  });
  let releasePreview;
  const previewGate = new Promise(resolve => { releasePreview = resolve; });
  try {
    // Keep the actual renderer and interactions without continuous GPU work during rate-limit waits.
    const page = await browser.newPage({
      viewport: { width: 390, height: 844 }, locale: 'uk-UA', reducedMotion: 'reduce'
    });
    page.setDefaultTimeout(12000);
    // Use Playwright's validating Node transport for the disposable CA only.
    // Forward real requests and responses, never trust the root system-wide.
    await page.route('**/*', async route => {
      const request = route.request();
      const url = new URL(request.url());
      if (url.origin !== origin) return route.abort();
      // Allow one connection reset on reads only. Never replay a write or HTTP error.
      const readOnly = request.method() === 'GET' || (request.method() === 'POST' &&
        /^\/wallets\/v1\/(expense|income|transfer|loan)-preview$/.test(url.pathname));
      const response = await route.fetch({ maxRedirects: 0, maxRetries: readOnly ? 1 : 0, timeout: 10000 });
      // Keep the real bank response pending until local drafts have been exercised.
      if (route.request().url() === origin + '/wallets/v1/monobank') await previewGate;
      await route.fulfill({ response });
    });
    stage = 'registration';
    await page.goto(origin);
    await page.locator('.account .switch button').last().click();
    await page.fill('#email', randomUUID() + '@example.test');
    await page.fill('#password', randomUUID() + 'Ab3!');
    await Promise.all([
      page.waitForRequest(origin + '/wallets/v1/monobank'),
      page.click('.account form button[type=submit]')
    ]);
    await verifyCapture(page, restart, releasePreview);
    await verifyIncome(page, origin);
    await verifySavings(page, origin);
    // Wallet previews authenticate both the wallet and its underlying totals.
    await wait(61_000);
    await verifyTransfer(page, origin);
    await verifyCurrencyView(page, origin);
  } finally {
    releasePreview();
    await browser.close();
  }
}

// Client-only fixture, after all live stack checks. Switching views must not write a default.
async function verifyCurrencyView(page, origin) {
  stage = 'currency-view';
  const usd = { id: randomUUID(), name: 'USD card', currency: 'USD', kind: 'credit', balance: '-7.50', unusedCredit: '92.50' };
  const uah = { id: randomUUID(), name: 'UAH cash', currency: 'UAH', kind: 'cash', balance: '15.02', unusedCredit: null };
  const daily = { asOf: '2026-12-29', state: 'ready', coversWeek: true, activeDays: 3,
    week: '70.06', average: '10.00', spentToday: '2.75', saved: '0.00', borrowed: '0.00' };
  const book = { defaultWalletId: uah.id, items: [usd, uah],
    reminder: { asOf: '2026-12-31', version: 0, enabled: false, visible: false }, totals: [
    { currency: 'USD', netBalance: '-7.50', ownFunds: '0.00', creditDebt: '7.50',
      daily: { ...daily, available: '0.00', remaining: '0.00' } },
    { currency: 'UAH', netBalance: '15.02', ownFunds: '15.02', creditDebt: '0.00',
      plan: { version: 0, target: null, score: null },
      bills: [], daily: { ...daily, committed: '0.00', available: '15.02', remaining: '7.25' } }
  ] };
  let writes = 0;
  await page.route(origin + '/wallets/v1**', route => {
    if (route.request().method() !== 'GET') {
      writes++;
      const item = route.request().postDataJSON();
      const total = book.totals[1];
      if (route.request().url() === origin + '/wallets/v1/reminder' && item.version === book.reminder.version &&
          item.asOf === book.reminder.asOf && item.action === ['enable', 'dismiss', 'disable'][item.version]) {
        book.reminder.enabled = item.action !== 'disable';
        book.reminder.visible = item.action === 'enable';
        return route.fulfill({ json: { version: ++book.reminder.version } });
      }
      if (route.request().url() === origin + '/wallets/v1/weekly-plan' && item.currency === 'UAH' &&
          item.version === total.plan.version && item.target === (item.version ? null : '56.05')) {
        total.plan = { version: item.version + 1, target: item.target, score: item.target ? 80 : null };
        return route.fulfill({ json: { version: total.plan.version, currency: item.currency } });
      }
      if (route.request().url() === origin + '/wallets/v1/bills' && item.id && item.amount === '10.05' &&
          item.due === '2026-12-31' && item.currency === 'UAH' && item.name === 'Water') {
        total.bills = [item];
        Object.assign(total.daily, { committed: '10.05', available: '4.97', remaining: '4.97' });
      } else if (route.request().url() === origin + '/wallets/v1/bills/release' && item.id === total.bills[0]?.id) {
        total.bills = [];
        Object.assign(total.daily, { committed: '0.00', available: '15.02', remaining: '7.25' });
      } else return route.abort();
      return route.fulfill({ json: { id: item.id } });
    }
    return route.fulfill({ json: book });
  });
  await page.setViewportSize({ width: 320, height: 720 });
  await page.locator('.wallets > header button').first().click();
  const tabs = page.locator('.wallets > .switch');
  const net = page.locator('.currency-group .center b');
  await tabs.locator('[aria-pressed=true]').filter({ hasText: 'UAH' }).waitFor();
  if (await net.innerText() !== '15,02') throw new Error('Default currency mismatch');
  const reference = page.locator('.daily summary');
  await reference.filter({ hasText: '7,25 UAH' }).click();
  await page.locator('.daily dd').filter({ hasText: '70,06 UAH' }).waitFor();
  await reference.click();
  await tabs.getByText('USD').click();
  if (await net.innerText() !== '-7,50' || await page.locator('.wallet-row').count() !== 1 ||
      await page.locator('.wallet-row').filter({ hasText: 'UAH cash' }).count()) throw new Error('Currencies mixed');
  await reference.filter({ hasText: '0,00 USD' }).waitFor();
  const center = page.locator('.currency-group .center');
  if (await page.locator('.graph[data-negative=true]').count() !== 1) throw new Error('Negative balance not marked');
  if (!(await center.innerText()).includes('USD')) throw new Error('Currency absent');
  await center.click();
  if (await net.innerText() !== '0,00') throw new Error('Credit counted as own funds');
  await center.press('ArrowRight');
  if (await net.innerText() !== '7,50') throw new Error('Credit debt mismatch');
  await page.locator('.currency-group canvas').click({ position: { x: 144, y: 18 } });
  if (await net.innerText() !== '-7,50') throw new Error('Balance sign lost');
  await page.locator('.wallet-summary button').last().click();
  if (await net.innerText() !== '7,50') throw new Error('Debt selection failed');
  await tabs.getByText('UAH').click();
  await page.locator('.wallet-row button[aria-pressed=true]').waitFor();
  if (await page.locator('.graph[data-negative=true]').count()) throw new Error('Stale currency state');
  if (writes || await net.innerText() !== '15,02') throw new Error('Currency switch changed default');

  await page.locator('.bill-list').click();
  const plan = page.locator('dialog.bills');
  await plan.getByText('Додати платіж').click();
  await plan.getByLabel('Назва платежу').fill('Water');
  await plan.getByLabel('Сума').fill('10,05');
  await plan.getByLabel('Сплатити до').fill('2026-12-31');
  if (await plan.evaluate(e => e.scrollWidth > e.clientWidth)) throw new Error('Bill editor overflow');
  await plan.locator('button.primary').click();
  await reference.filter({ hasText: '4,97 UAH' }).waitFor();
  if (writes !== 1 || await net.innerText() !== '15,02') throw new Error('Bill changed balance');
  await page.locator('.bill-list').click();
  await plan.getByRole('button', { name: 'Прибрати з плану: Water' }).click();
  await plan.locator('button.primary').click();
  await reference.filter({ hasText: '7,25 UAH' }).waitFor();
  if (writes !== 2 || await net.innerText() !== '15,02') throw new Error('Bill release changed balance');

  const discipline = page.locator('.discipline');
  const weekly = page.locator('dialog.weekly');
  await discipline.filter({ hasText: 'Задати ціль' }).click();
  await weekly.locator('input').fill('56,05');
  await weekly.locator('button.primary').click();
  await discipline.filter({ hasText: '80 / 100' }).click();
  await weekly.getByText(/70,06 UAH/).waitFor();
  if (await weekly.evaluate(e => e.scrollWidth > e.clientWidth)) throw new Error('Score overflow');
  await weekly.getByRole('button', { name: 'Прибрати ціль' }).click();
  await weekly.locator('button.primary').click();
  await discipline.filter({ hasText: 'Задати ціль' }).waitFor();
  await reference.filter({ hasText: '7,25 UAH' }).waitFor();
  if (writes !== 4 || await net.innerText() !== '15,02') throw new Error('Score changed balance');

  const bell = page.locator('.bell:enabled');
  const reminder = page.locator('dialog.reminder');
  await bell.click();
  if (await reminder.getByRole('checkbox').isChecked()) throw new Error('Reminder not opt-in');
  await reminder.getByRole('checkbox').click();
  await page.locator('.bell:enabled[data-active=true]').click();
  await reminder.getByText(/Чи все записано/).waitFor();
  if (await reminder.evaluate(e => e.scrollWidth > e.clientWidth)) throw new Error('Reminder overflow');
  await reminder.locator('button.primary').click();
  await page.locator('.bell:enabled[data-active=false]').click();
  await reminder.getByText(/На сьогодні приховано/).waitFor();
  await reminder.getByRole('checkbox').click();
  await bell.click();
  if (await reminder.getByRole('checkbox').isChecked() || writes !== 7) throw new Error('Reminder opt-out failed');
  await reminder.getByText('Закрити').click();

  usd.balance = '-999999999999.99';
  book.totals[0].daily = { ...daily, state: 'insufficient_history', coversWeek: false,
    activeDays: 0, week: '0.00', spentToday: '0.00', available: '0.00', average: null, remaining: null };
  usd.unusedCredit = '0.00';
  Object.assign(book.totals[0], { netBalance: usd.balance, creditDebt: '999999999999.99' });
  await page.locator('.wallets > header button').first().click();
  await tabs.getByText('USD').click();
  await net.filter({ hasText: /-999\s999\s999\s999,99/ }).waitFor();
  await reference.filter({ hasText: 'Замало даних' }).waitFor();
  const debt = page.locator('.wallet-summary button:last-child b');
  const amount = await debt.boundingBox();
  const input = await page.locator('.bank').boundingBox();
  if (!amount || !input || amount.y + amount.height > input.y || amount.height > 23) {
    throw new Error('Compact debt amount clipped');
  }
  await tabs.getByText('UAH').click();
}

async function verifyCapture(page, restartExpense, releasePreview) {
  const origin = new URL(page.url());
  if (origin.protocol !== 'https:' || origin.hostname !== 'localhost' || typeof restartExpense !== 'function') {
    throw new Error('Disposable local HTTPS stack required');
  }
  const compose = async text => {
    const input = page.locator('.composer input');
    await input.fill(text);
    await input.press('Enter');
  };
  stage = 'wallet';
  await page.locator('.empty-wallet').waitFor();
  const input = page.locator('.composer input');
  await input.fill('Підключити monobank');
  await page.locator('.composer button:disabled').waitFor();
  await compose('Готівка 100 грн');
  await page.locator('.wallet-editor input[maxlength="64"]').fill('Test');
  await page.locator('.wallet-editor button[type=submit]').click();
  await page.locator('.wallet-row').waitFor();

  const endpoint = new URL('/purchases/v1', origin).href;
  const dialog = page.locator('dialog.purchase');
  const open = async () => {
    await compose('Кава 85 грн');
    await dialog.locator('.primary:enabled').waitFor();
  };
  let writes = 0;
  const count = request => {
    if (request.url() === endpoint && request.method() === 'POST') writes++;
  };
  page.on('request', count);
  try {
    stage = 'discard';
    await open();
    await dialog.locator('header button').click();
    await dialog.waitFor({ state: 'detached' });
    if (writes !== 0) throw new Error('Discarded draft was posted');

    releasePreview();
    stage = 'edit';
    await open();
    await dialog.locator('[inputmode=decimal]').fill('12,30');
    await dialog.locator('.primary:enabled').waitFor();
    let body;
    let receipt;
    await page.route(endpoint, async route => {
      body = route.request().postData();
      const committed = await route.fetch({ maxRedirects: 0 });
      if (committed.status() === 201) receipt = await committed.json();
      await route.abort();
    }, { times: 1 });
    stage = 'receipt';
    await dialog.locator('.primary').click();
    // The fieldset also disables during submission. Wait for the retry state, not just the click.
    await dialog.locator('fieldset:disabled ~ .primary:enabled').waitFor();
    if (!receipt?.transactionId || receipt.amount !== '12.30' || receipt.currency !== 'UAH' || writes !== 1) {
      throw new Error('Edited purchase was not confirmed before restart');
    }

    stage = 'restart';
    await restartExpense();
    stage = 'replay';
    const [response] = await Promise.all([
      page.waitForResponse(reply => reply.url() === endpoint && reply.request().method() === 'POST'),
      dialog.locator('.primary:enabled').click()
    ]);
    if (response.status() !== 200 || response.request().postData() !== body ||
        (await response.json()).transactionId !== receipt.transactionId || writes !== 2) {
      throw new Error('Retry did not recover the original receipt');
    }
    stage = 'readback';
    await page.locator('.wallets p[role=status]').waitFor();
    await page.locator('.wallet-value').filter({ hasText: /87[.,]70/ }).waitFor();
    const history = await page.request.get(endpoint, {
      headers: { Authorization: await response.request().headerValue('authorization') },
      maxRedirects: 0
    });
    if (history.status() !== 200) throw new Error('Purchase history unavailable');
    const records = await history.json();
    if (records.count !== 1 || records.items[0]?.transactionId !== receipt.transactionId) {
      throw new Error('Purchase history did not reconcile');
    }
  } finally {
    page.off('request', count);
  }
}

async function verifyIncome(page, origin) {
  stage = 'income';
  const endpoint = origin + '/incomes/v1';
  const input = page.locator('.composer input');
  const dialog = page.locator('dialog.purchase');
  const open = async () => {
    await input.fill('Зарплата 20 000 грн');
    await input.press('Enter');
    await dialog.locator('.primary:enabled').waitFor();
    if (await dialog.locator('h2').innerText() !== 'Дохід' ||
        await dialog.locator('[inputmode=decimal]').inputValue() !== '20000') throw new Error('Wrong income draft');
  };
  const writes = [];
  const count = request => {
    if (request.url() === endpoint && request.method() === 'POST') writes.push(request.postData());
  };
  page.on('request', count);
  try {
    await open();
    await dialog.locator('header button').click();
    await dialog.waitFor({ state: 'detached' });
    await open();
    await dialog.locator('[inputmode=decimal]').fill('20,00');
    await dialog.locator('[role=status] strong').filter({ hasText: '107,70' }).waitFor();
    if (writes.length) throw new Error('Unconfirmed income written');
    let receipt;
    await page.route(endpoint, async route => {
      const committed = await route.fetch({ maxRedirects: 0 });
      if (committed.status() === 201) receipt = await committed.json();
      await route.abort();
    }, { times: 1 });
    await dialog.locator('.primary').click();
    await dialog.locator('fieldset:disabled ~ .primary:enabled').waitFor();
    if (!receipt?.transactionId || receipt.categoryId !== 'income.salary' || receipt.amount !== '20.00') {
      throw new Error('Income not confirmed');
    }
    await dialog.locator('header button').click();
    await page.getByRole('button', { name: 'Перевірити дохід' }).click();
    const [reply] = await Promise.all([
      page.waitForResponse(response => response.url() === endpoint && response.request().method() === 'POST'),
      dialog.locator('fieldset:disabled ~ .primary:enabled').click()
    ]);
    if (reply.status() !== 200 || writes.length !== 2 || writes[0] !== writes[1] ||
        (await reply.json()).transactionId !== receipt.transactionId) throw new Error('Income retry changed');
    await page.locator('.wallets p[role=status]').filter({ hasText: 'Дохід збережено' }).waitFor();
    await page.locator('.wallet-value').filter({ hasText: /107[.,]70/ }).waitFor();
    const history = await page.request.get(endpoint, {
      headers: { Authorization: await reply.request().headerValue('authorization') }, maxRedirects: 0
    });
    if (history.status() !== 200) throw new Error('Income history unavailable');
    const records = await history.json();
    if (records.count !== 1 || records.items[0]?.transactionId !== receipt.transactionId) {
      throw new Error('Income history did not reconcile');
    }
  } finally {
    page.off('request', count);
  }
}

async function verifySavings(page, origin) {
  stage = 'goals';
  const dialog = page.locator('dialog.savings');
  await page.getByRole('button', { name: 'Накопичення' }).click();
  await dialog.getByRole('button', { name: 'Нова ціль' }).click();
  await dialog.locator('input[maxlength="64"]').fill('Reserve');
  await dialog.locator('[inputmode=decimal]').fill('200,00');
  await dialog.locator('button.primary').click();
  await dialog.locator('progress[value="53"]').waitFor();
  await dialog.getByText('Ще потрібно: 92,30 UAH').waitFor();
  await dialog.getByRole('button', { name: 'Закрити ціль: Reserve' }).click();
  await dialog.locator('button.primary').click();
  await dialog.getByText('Активних цілей немає.').waitFor();
  stage = 'goals-refresh';
  // The old amount stays on screen while the updated overview is loading.
  const [overview] = await Promise.all([
    page.waitForResponse(reply => reply.url() === origin + '/wallets/v1' && reply.request().method() === 'GET'),
    dialog.locator('header button').click()
  ]);
  if (overview.status() !== 200 || (await overview.json()).totals?.find(t => t.currency === 'UAH')?.netBalance !== '107.70') {
    throw new Error('Wallet refresh after closing savings failed');
  }
  await page.locator('.wallets .debts:enabled').waitFor();
  await page.locator('.wallet-value').filter({ hasText: /107[.,]70/ }).waitFor();
}

async function verifyTransfer(page, origin) {
  stage = 'transfer';
  const endpoint = origin + '/wallets/v1/transfers';
  const compose = async text => {
    const input = page.locator('.composer input');
    await input.fill(text);
    await input.press('Enter');
  };
  const dialog = page.locator('dialog.purchase');
  const submit = dialog.locator('.primary');
  const selects = dialog.locator('select');
  const writes = [];
  const count = request => {
    if (request.url() === endpoint && request.method() === 'POST') writes.push(request.postData());
  };
  page.on('request', count);
  try {
    await compose('Переказ 15 грн');
    await dialog.locator('[role=status]').filter({ hasText: 'Потрібні два гаманці' }).waitFor();
    if (await submit.isEnabled()) throw new Error('Missing second wallet');
    await dialog.locator('header button').click();
    stage = 'transfer-wallet';
    await compose('Кредитка -10,25 грн');
    await page.locator('.wallet-editor input[maxlength="64"]').fill('Card');
    await page.locator('.wallet-editor button[type=submit]').click();
    await page.locator('.wallet-value').filter({ hasText: /-10[.,]25/ }).waitFor();
    const net = page.locator('.currency-group .center b');
    const before = await net.innerText();
    if (before !== '97,45') throw new Error('Signed-in Pulse does not match wallet totals');
    stage = 'transfer-shortfall';
    await compose('Transfer 125 UAH');
    const sourceId = await selects.first().inputValue();
    if (!sourceId || await selects.last().inputValue() || await submit.isEnabled()) throw new Error('Wallet defaults');
    const [destinationId] = await selects.last().selectOption({ index: 1 });
    await dialog.locator('.warning').filter({ hasText: 'Недостатньо' }).waitFor();
    if (await submit.isEnabled()) throw new Error('Shortfall accepted');
    await dialog.locator('header button').click();
    stage = 'transfer-edit';
    await compose('Переказ 12 грн');
    await selects.last().selectOption(destinationId);
    await dialog.locator('[role=status] strong').filter({ hasText: '95,70' }).waitFor();
    await dialog.locator('[inputmode=decimal]').fill('15,00');
    for (const value of ['92,70', '4,75']) {
      await dialog.locator('[role=status] strong').filter({ hasText: value }).waitFor();
    }
    await dialog.locator('p').filter({ hasText: 'Погашення боргу' }).filter({ hasText: '10,25' }).waitFor();
    if (writes.length || await dialog.evaluate(el => el.scrollWidth > el.clientWidth)) throw new Error('Transfer review');
    let receipt;
    await page.route(endpoint, async route => {
      const committed = await route.fetch({ maxRedirects: 0 });
      if (committed.status() === 201) receipt = await committed.json();
      await route.abort();
    }, { times: 1 });
    stage = 'transfer-commit';
    await submit.click();
    await dialog.locator('fieldset:disabled ~ .primary:enabled').waitFor();
    if (!receipt?.transactionId || receipt.sourceId !== sourceId || receipt.destinationId !== destinationId ||
        receipt.amount !== '15.00' || writes.length !== 1) throw new Error('Transfer not committed');
    await dialog.locator('header button').click();
    stage = 'transfer-retry';
    await page.getByRole('button', { name: 'Перевірити переказ' }).click();
    const [reply] = await Promise.all([
      page.waitForResponse(r => r.url() === endpoint && r.request().method() === 'POST'),
      dialog.locator('fieldset:disabled ~ .primary:enabled').click()
    ]);
    if (reply.status() !== 200 || writes.length !== 2 || writes[0] !== writes[1] ||
        (await reply.json()).transactionId !== receipt.transactionId) throw new Error('Transfer retry changed');
    stage = 'transfer-readback';
    await page.locator('.wallets p[role=status]').filter({ hasText: 'Переказ записано' }).waitFor();
    await page.locator('.wallet-row').filter({ hasText: 'Test' }).filter({ hasText: /92[.,]70/ }).waitFor();
    await page.locator('.wallet-row').filter({ hasText: 'Card' }).filter({ hasText: /4[.,]75/ }).waitFor();
    if (await net.innerText() !== before) throw new Error('Transfer changed net balance');
    await verifyLoans(page, origin, await reply.request().headerValue('authorization'), sourceId);
  } finally {
    page.off('request', count);
  }
}

async function verifyLoans(page, origin, authorization, walletId) {
  stage = 'loans';
  const headers = { Authorization: authorization };
  const loans = '/wallets/v1/loans';
  async function call(path, status, data, auth = headers) {
    const result = await page.request.fetch(origin + path, {
      method: data ? 'POST' : 'GET', data, headers: auth, maxRedirects: 0, timeout: 12000
    });
    if (result.status() !== status) throw new Error('Unexpected loan status');
    return result.ok() ? result.json() : null;
  }
  const input = page.locator('.composer input');
  const dialog = page.locator('dialog.loans');
  const submit = dialog.locator('.primary');
  await input.fill('Дав у борг Peer 20 грн');
  const [response] = await Promise.all([
    page.waitForResponse(origin + '/wallets/v1/loan-preview'),
    input.press('Enter')
  ]);
  const preview = await response.json();
  await dialog.locator('[role=status] strong').filter({ hasText: '72,70' }).waitFor();
  if (preview.balanceBefore !== '92.70' || preview.balanceAfter !== '72.70' ||
      preview.outstandingAfter !== '20.00' || (await call(loans, 200)).items.length) throw new Error('Loan preview');
  let receipt;
  let original;
  await page.route(origin + loans, async route => {
    original = route.request().postData();
    const committed = await route.fetch({ maxRedirects: 0 });
    if (committed.status() === 201) receipt = await committed.json();
    await route.abort();
  }, { times: 1 });
  await submit.click();
  await dialog.locator('fieldset:disabled ~ .primary:enabled').waitFor();
  const lend = JSON.parse(original);
  if (!receipt?.loanId || !receipt.transactionId || receipt.confirmationId !== lend.confirmationId ||
      lend.walletId !== walletId || lend.action !== 'lend' || lend.counterparty !== 'Peer' || lend.amount !== '20.00') {
    throw new Error('Missing loan');
  }
  const [retry] = await Promise.all([page.waitForResponse(origin + loans), submit.click()]);
  if (retry.status() !== 200 || retry.request().postData() !== original ||
      (await retry.json()).transactionId !== receipt.transactionId) throw new Error('Loan retry changed');
  await page.locator('.wallet-value').filter({ hasText: /72[.,]70/ }).waitFor();
  await call(loans, 409, { ...lend, amount: '10' });
  const collect = { action: 'collect', walletId, currency: 'UAH', amount: '7', loanId: receipt.loanId, confirmationId: randomUUID() };
  const other = await call('/auth/v1/register', 201, {
    email: randomUUID() + '@example.test', password: randomUUID() + 'Ab3!',
    client: { clientInstanceId: randomUUID(), platform: 'web', appVersion: '0.1.0' }
  }, {});
  const otherHeaders = { Authorization: 'Bearer ' + other.accessToken };
  if ((await call(loans, 200, undefined, otherHeaders)).items.length) throw new Error('Loan isolation');
  await call(loans, 404, collect, otherHeaders);
  const part = await call(loans, 201, collect);
  const list = (await call(loans, 200)).items;
  if (list.length !== 1 || list[0].outstanding !== '13.00' || list[0].id !== receipt.loanId ||
      (await call('/wallets/v1', 200)).items.find(w => w.id === walletId)?.balance !== '79.70') {
    throw new Error('Partial repayment');
  }
  await call(loans, 400, { ...collect, amount: '13.01', confirmationId: randomUUID() });
  await call(loans, 201, { ...collect, amount: '13.00', confirmationId: randomUUID() });
  if ((await call(loans, 200, collect)).transactionId !== part.transactionId ||
      (await call(loans, 200, lend)).transactionId !== receipt.transactionId) throw new Error('Loan replay');
  const final = (await call(loans, 200)).items;
  if (final.length !== 1 || final.some(item => item.outstanding !== '0.00') ||
      (await call('/wallets/v1', 200)).items.find(w => w.id === walletId)?.balance !== '92.70' ||
      (await call('/incomes/v1', 200)).count !== 1 || (await call('/purchases/v1', 200)).count !== 1) {
    throw new Error('Loan balances or purchase/income history changed');
  }
}

// Do not print Playwright request diagnostics: they may contain session headers.
run().catch(() => {
  console.log('failed:' + stage);
  process.exitCode = 1;
});
