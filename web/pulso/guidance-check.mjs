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
  } finally {
    await browser.close();
  }
}

// Playwright errors can include private request information.
run().catch(() => { process.exitCode = 1; });
