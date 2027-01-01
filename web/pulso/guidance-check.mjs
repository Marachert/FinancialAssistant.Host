import { readFileSync } from 'node:fs';
import { chromium } from 'playwright-core';

async function run() {
  const [, , origin, historyDate] = process.argv;
  if (!/^https:\/\/localhost:\d{1,5}$/.test(origin) || !process.env.NODE_EXTRA_CA_CERTS) {
    throw new Error('Expected the private Pulso edge');
  }
  const account = JSON.parse(readFileSync(0, 'utf8').replace(/^\uFEFF/, ''));
  if (!account.email.endsWith('@example.test')) throw new Error('Synthetic account required');
  const browser = await chromium.launch({
    channel: process.platform === 'win32' ? 'msedge' : 'chrome', chromiumSandbox: true
  });
  try {
    const page = await browser.newPage({
      viewport: { width: 390, height: 844 }, locale: 'uk-UA', reducedMotion: 'reduce'
    });
    page.setDefaultTimeout(8000);
    // Forward to the real HTTPS edge using only its disposable CA. Never supply wallet fixtures.
    await page.route('**/*', async route => {
      if (new URL(route.request().url()).origin !== origin) return route.abort();
      return route.fulfill({ response: await route.fetch({ maxRedirects: 0, timeout: 8000 }) });
    });
    await page.goto(origin);
    await page.fill('#email', account.email);
    await page.fill('#password', account.password);
    await page.click('.account form button[type=submit]');

    const daily = page.locator('.daily');
    await daily.locator('summary strong').filter({ hasText: /^0,00 UAH$/ }).waitFor();
    await daily.locator('summary').click();
    const tomorrow = new Date(Date.parse(historyDate) + 86400000).toISOString().slice(0, 10);
    const date = (await daily.locator('summary small').innerText()).split(' ')[0];
    if (date !== historyDate && date !== tomorrow) throw new Error('Unexpected reference date');
    const [week, average, score] = date === historyDate ? ['135,26', '19,32', 73] : ['122,96', '17,56', 81];
    for (const value of [week, average, '-10,26', '10,05']) {
      await daily.getByText(value + ' UAH', { exact: true }).waitFor();
    }
    await daily.getByText(/Від середнього віднімаємо/).waitFor();
    await page.locator('.discipline').filter({ hasText: score + ' / 100' }).click();
    const details = page.locator('dialog.weekly');
    await details.getByText('Поточна ціль: 100,00 UAH').waitFor();
    await details.getByText('За 7 повних днів (UTC): ' + week + ' UAH').waitFor();
    await details.getByText(/ділимо ціль на витрати/).waitFor();
    await details.getByRole('button', { name: 'Закрити' }).click();
    await page.locator('.bell:enabled[data-active=true]').click();
    const reminder = page.locator('dialog.reminder');
    await reminder.getByText(/У плані є платежі/).waitFor();
    if (!await reminder.getByRole('checkbox').isChecked()) throw new Error('Reminder not enabled');
    await reminder.getByRole('button', { name: 'Приховати до завтра' }).waitFor();
    await reminder.getByRole('button', { name: 'Закрити' }).click();
    await verifySpending(page, week, average);
    const sample = await verifyPhotoDraft(page);
    await verifyPickerReturn(page, origin, sample, false);
    await verifyTypedOverride(page, sample);
    await verifyVoiceDraft(page);
    await verifyReconnect(page, origin);

    // A repeated question must not reuse yesterday's answer even if the period stays the same.
    const askToday = async () => {
      const input = page.locator('.composer input');
      await input.fill('Скільки я витратила сьогодні?');
      await input.press('Enter');
    };
    await askToday();
    await page.locator('.spending-row').first().waitFor();
    await page.clock.setFixedTime(new Date(Date.now() + 86400000));
    await askToday();
    await page.locator('.spending p').filter({ hasText: 'Оновіть дані' }).waitFor();
    if (await page.locator('.spending-row').count()) throw new Error('Stale spending shown');
    await page.clock.setFixedTime(new Date());
    await verifyPickerReturn(page, origin, sample, true);
  } finally {
    await browser.close();
  }
}

async function verifySpending(page, week, average) {
  const input = page.locator('.composer input');
  const chart = page.locator('.spending');
  const rows = chart.locator('.spending-row strong');
  let requests = 0;
  const count = () => { requests++; };
  page.on('request', count);
  await input.fill('Скільки я витратила сьогодні?');
  await input.press('Enter');
  await rows.first().filter({ hasText: /^0,00 UAH$/ }).waitFor();
  await rows.last().filter({ hasText: average + ' UAH' }).waitFor();
  await input.fill('А за тиждень?');
  await input.press('Enter');
  await rows.first().filter({ hasText: week + ' UAH' }).waitFor();
  await rows.last().filter({ hasText: '100,00 UAH' }).waitFor();
  const widths = await chart.locator('[aria-hidden=true] > div').evaluateAll(bars =>
    bars.map(bar => bar.getBoundingClientRect().width));
  if (widths.length !== 2 || !(widths[0] > widths[1] && widths[1] > 0)) throw new Error('Chart scale');
  await chart.getByRole('button', { name: 'Закрити' }).click();
  await page.getByRole('button', { name: 'Графік витрат' }).click();
  await rows.last().filter({ hasText: average + ' UAH' }).waitFor();
  const currencies = page.locator('.wallets > .switch');
  await currencies.getByRole('button', { name: 'USD' }).click();
  await chart.waitFor({ state: 'detached' });
  await input.fill('А за тиждень?');
  await input.press('Enter');
  await page.locator('.bank > p').filter({ hasText: 'Команду не розпізнано.' }).waitFor();
  await page.getByRole('button', { name: 'Графік витрат' }).click();
  await chart.getByText('Замало даних для середнього.').waitFor();
  await chart.getByRole('button', { name: 'Попередні 7 днів' }).click();
  await rows.filter({ hasText: /^0,00 USD$/ }).waitFor();
  if (await rows.count() !== 1) throw new Error('Cross-currency target');
  await currencies.getByRole('button', { name: 'UAH' }).click();
  await chart.waitFor({ state: 'detached' });
  page.off('request', count);
  if (requests) throw new Error('Unexpected network access during spending questions');
}

// A generated receipt exercises the bundled engine, not a mock OCR response.
async function verifyPhotoDraft(page) {
  const sample = await page.evaluate(() => {
    const canvas = document.createElement('canvas');
    canvas.width = 800;
    canvas.height = 320;
    const ctx = canvas.getContext('2d');
    ctx.fillStyle = 'white';
    ctx.fillRect(0, 0, 800, 320);
    ctx.fillStyle = 'black';
    ctx.font = '48px sans-serif';
    ctx.fillText('SUBTOTAL  5.00 UAH', 50, 80);
    ctx.fillText('DISCOUNT  3.00 UAH', 50, 160);
    ctx.fillText('TOTAL  2.00 UAH', 50, 240);
    return canvas.toDataURL().split(',')[1];
  });
  const input = page.locator('.composer input');
  const unexpected = request => request.method() !== 'GET' || !new URL(request.url()).pathname.startsWith('/ocr/');
  let leaked = false;
  const inspect = request => { if (unexpected(request)) leaked = true; };
  page.on('request', inspect);
  const picker = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Фото чека' }).click();
  await (await picker).setFiles({ name: 'sample.png', mimeType: 'image/png', buffer: Buffer.from(sample, 'base64') });
  await page.waitForFunction(() => document.querySelector('.composer input').value !== '', null, { timeout: 26000 });
  page.off('request', inspect);
  if (leaked || await input.inputValue() !== 'Витрата Чек 2.00 UAH' || await page.locator('dialog[open]').count()) {
    throw new Error('Expected a local editable receipt total');
  }
  await input.fill('Витрата Чек 1.00 UAH');
  await input.press('Enter');
  const review = page.locator('dialog.purchase');
  await review.locator('[role=status] strong').filter({ hasText: '-11,26 UAH' }).waitFor();
  await review.locator('header button').click();
  await review.waitFor({ state: 'detached' });
  return sample;
}

// A delayed file must not replace typing or reappear when the input is cleared.
async function verifyTypedOverride(page, sample) {
  const input = page.locator('.composer input');
  const mic = page.getByRole('button', { name: 'Диктувати на пристрої' });
  const picker = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Фото чека' }).click();
  await input.fill('Кава');
  await (await picker).setFiles({ name: 'late.png', mimeType: 'image/png', buffer: Buffer.from(sample, 'base64') });
  if (await input.inputValue() !== 'Кава') throw new Error('Receipt replaced typing');
  await input.fill('');
  await mic.waitFor();
  await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
  if (await page.locator('.composer [aria-busy=true]').count() || await input.inputValue()) {
    throw new Error('Discarded photo reappeared');
  }
}

// A phone can return a file while the account screen is still locked.
async function verifyPickerReturn(page, origin, sample, mismatch) {
  const picker = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Фото чека' }).click();
  const choice = await picker;
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true })));
  await page.locator('.wallets').waitFor({ state: 'detached' });
  if (!await choice.element().evaluate(element => element.isConnected)) throw new Error('Lost picker');
  const workers = [];
  const record = worker => workers.push(worker);
  page.on('worker', record);
  await choice.setFiles({ name: 'return.png', mimeType: 'image/png', buffer: Buffer.from(sample, 'base64') });
  if (await choice.element().evaluate(element => element.files.length)) throw new Error('Uncleared picker');
  const me = origin + '/auth/v1/me';
  if (mismatch) {
    await page.route(me, route => route.fulfill({ json: { userId: 'other', sessionId: 'other' } }), { times: 1 });
  }
  const requested = page.waitForRequest(me);
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })));
  await requested;
  if (workers.length) throw new Error('Premature receipt scan');
  if (mismatch) {
    await page.locator('#email').waitFor();
    if (workers.length || await page.locator('.wallets, .composer, input[type=file]').count()) {
      throw new Error('Unexpected receipt after session change');
    }
  } else {
    await page.waitForFunction(() => document.querySelector('.composer input')?.value === 'Витрата Чек 2.00 UAH',
      null, { timeout: 18000 });
    if (workers.length !== 1 || await page.locator('dialog[open]').count()) throw new Error('Unexpected replay');
    await page.locator('.composer input').fill('');
  }
  page.off('worker', record);
}

// Fake only speech. Never request the host microphone in CI.
async function verifyVoiceDraft(page) {
  await page.evaluate(() => {
    class LocalSpeech {
      static available({ processLocally, langs }) {
        return processLocally && langs[0] === 'uk-UA' ? 'available' : 'unavailable';
      }
      get processLocally() { return this.local; }
      set processLocally(value) { this.local = value; }
      start() {
        if (!this.local || this.lang !== 'uk-UA') throw new Error('Local mode required');
        window.finishVoice = () => this.onresult({
          results: [{ isFinal: true, 0: { transcript: 'Кава 2 грн' } }]
        });
      }
      abort() { this.onend(); }
    }
    Object.defineProperty(window, 'SpeechRecognition', { value: LocalSpeech });
  });
  const input = page.locator('.composer input');
  const mic = page.getByRole('button', { name: 'Диктувати на пристрої' });
  let requests = 0;
  const count = () => { requests++; };
  page.on('request', count);
  await mic.click();
  await page.getByRole('button', { name: 'Скасувати диктування' }).click();
  await page.evaluate(() => window.finishVoice());
  if (await input.inputValue()) throw new Error('Cancelled dictation');
  await mic.click();
  await page.locator('.wallets header button').first().focus();
  await page.evaluate(() => window.finishVoice());
  if (await input.inputValue()) throw new Error('Dictation continued outside composer');
  await mic.click();
  await input.fill('Кава');
  await page.evaluate(() => window.finishVoice());
  if (await input.inputValue() !== 'Кава') throw new Error('Overwrote typing');
  await input.fill('');
  await mic.click();
  await page.evaluate(() => window.finishVoice());
  await page.getByRole('button', { name: 'Надіслати' }).waitFor();
  page.off('request', count);
  if (requests || await input.inputValue() !== 'Кава 2 грн' || await page.locator('dialog[open]').count()) {
    throw new Error('Expected editable local transcript only');
  }
  // The next step corrects the spoken amount to 1 before opening financial review.
}

// Commit once, lose the receipt, then restore the page while Identity is unreachable.
async function verifyReconnect(page, origin) {
  const endpoint = origin + '/purchases/v1';
  const me = origin + '/auth/v1/me';
  const dialog = page.locator('dialog.purchase');
  const input = page.locator('.composer input');
  await input.fill('Кава 1 грн');
  await input.press('Enter');
  await dialog.locator('[role=status] strong').filter({ hasText: '-11,26 UAH' }).waitFor();

  const writes = [];
  page.on('request', request => {
    if (request.url() === endpoint && request.method() === 'POST') writes.push(request.postData());
  });
  let receipt;
  await page.route(endpoint, async route => {
    const posted = await route.fetch({ maxRedirects: 0, timeout: 8000 });
    if (posted.status() === 201) receipt = await posted.json();
    await route.abort();
  }, { times: 1 });
  await dialog.locator('button.primary:enabled').click();
  await dialog.locator('fieldset:disabled ~ button.primary:enabled').waitFor();
  if (!receipt?.transactionId || writes.length !== 1) throw new Error('Missing committed expense');

  await page.route(me, route => route.abort('internetdisconnected'), { times: 1 });
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true })));
  await page.locator('.wallets').waitFor({ state: 'detached' });
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })));
  const locked = page.locator('.reconnect');
  await locked.waitFor();
  if (await page.locator('.wallets, .composer, dialog.purchase').count()) throw new Error('Private view not hidden');

  // A mismatched session must not expose the pending entry.
  await page.route(me, route => route.fulfill({ json: { userId: 'other', sessionId: 'other' } }), { times: 1 });
  await Promise.all([page.waitForResponse(me), locked.locator('button.primary').click()]);
  await locked.waitFor();
  if (await page.locator('.wallets').count()) throw new Error('Mismatched session restored');
  await page.evaluate(() => window.dispatchEvent(new Event('online')));
  await page.getByRole('button', { name: 'Перевірити витрату' }).click();
  await dialog.locator('fieldset:disabled').waitFor();
  if (writes.length !== 1) throw new Error('Automatic replay');
  const [retry] = await Promise.all([
    page.waitForResponse(endpoint), dialog.locator('button.primary:enabled').click()
  ]);
  if (retry.status() !== 200 || writes.length !== 2 || writes[0] !== writes[1] ||
      (await retry.json()).transactionId !== receipt.transactionId) throw new Error('Changed confirmation');
  await page.locator('.wallet-value').filter({ hasText: '-11,26' }).waitFor();
  const history = await page.request.get(endpoint, {
    headers: { Authorization: await retry.request().headerValue('authorization') }, maxRedirects: 0, timeout: 8000
  });
  if (history.status() !== 200 ||
      (await history.json()).items.filter(item => item.transactionId === receipt.transactionId).length !== 1) {
    throw new Error('Duplicate or missing expense');
  }
}

// Playwright errors can include private request information.
run().catch(() => { process.exitCode = 1; });
