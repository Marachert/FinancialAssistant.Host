import { useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowUp, ExternalLink, Landmark, RefreshCw, Unlink, X } from 'lucide-react';
import type { BankAction, BankPreview, Session } from './access';
import { bankIntent, walletIntent } from './intent.js';

const labels = {
  uk: {
    command: 'Підключити monobank', wallet: 'Готівка 1200 грн', send: 'Надіслати', close: 'Закрити', check: 'Перевірити',
    consent: 'Особисті рахунки, залишки та виписки. Лише перегляд, без платежів.',
    open: 'Відкрити monobank', refresh: 'Оновити', forget: 'Від’єднати від Pulso',
    disconnected: 'Зв’язок видалено з Pulso. Дозвіл у банку відкликається окремо.',
    disabled: 'Підключення ще не активовано для Pulso. Не вводьте банківські ключі.',
    failed: 'Не вдалося отримати дані. Спробуйте пізніше.',
    expired: 'Дозвіл недоступний. Від’єднайте банк і підключіть знову.',
    demo: 'Демо · вигадані дані', partial: 'Показано не всі рахунки.',
    recent: 'Останні операції · 7 днів', balance: 'Баланс банку', limit: 'Кредитний ліміт',
    empty: 'Немає рахунків для перегляду.', loading: 'Перевіряємо…', preview: 'Перегляд · не додано до бюджету',
    unknown: 'Команду не розпізнано. Спробуйте «Підключити monobank».'
  },
  en: {
    command: 'Connect monobank', wallet: 'Cash 1200 UAH', send: 'Send', close: 'Close', check: 'Check status',
    consent: 'Personal accounts, balances and statements. Read only, no payments.',
    open: 'Open monobank', refresh: 'Refresh', forget: 'Disconnect from Pulso',
    disconnected: 'Removed from Pulso. Revoke access separately in the bank app.',
    disabled: 'Bank access is not enabled for Pulso yet. Do not enter banking credentials.',
    failed: 'Could not retrieve data. Please try later.',
    expired: 'Access unavailable. Disconnect and link the bank again.',
    demo: 'Demo · sample data', partial: 'Some accounts are not shown.',
    recent: 'Latest transactions · 7 days', balance: 'Bank balance', limit: 'Credit limit',
    empty: 'No accounts available.', loading: 'Checking…', preview: 'Preview · not added to your budget',
    unknown: 'Command not recognised. Try “Connect monobank”.'
  }
};

export function Composer({ locale, session, onWallet }: {
  locale: keyof typeof labels;
  session?: Session;
  onWallet?: (draft: NonNullable<ReturnType<typeof walletIntent>>) => void;
}) {
  const t = labels[locale];
  const [result, setResult] = useState<BankPreview>({ state: 'idle' });
  const [notice, setNotice] = useState<'unknown' | 'disconnected' | null>(null);
  const [busy, setBusy] = useState(false);
  const input = useRef<HTMLInputElement>(null);
  const modal = useRef<HTMLDialogElement>(null);
  const version = useRef(0);

  async function run(action: BankAction, automatic = false) {
    const current = ++version.current;
    setBusy(true);
    setNotice(null);
    const next: BankPreview = session ? await session.bank(action) : {
      state: 'ready', accounts: [{ currency: 'UAH', balance: '3400.50', creditLimit: '0.00',
        entries: [{ description: locale === 'uk' ? 'Кава' : 'Coffee', amount: '-85.00', time: Date.now() / 1000 }] }]
    };
    if (current !== version.current) return;
    setBusy(false);
    setResult(next);
    if (action === 'forget' && next.state === 'idle') {
      modal.current?.close();
      setNotice('disconnected');
    } else if (!automatic || next.state === 'approval') {
      if (!modal.current?.open) modal.current?.showModal();
    }
  }

  useEffect(() => {
    if (session) void run('preview', true);
    return () => { version.current++; };
  }, [session]);

  function submit(e: FormEvent) {
    e.preventDefault();
    if (busy) return;
    const text = input.current!.value;
    const draft = walletIntent(text);
    const bank = bankIntent(text);
    input.current!.value = '';
    if (draft && onWallet) {
      setNotice(null);
      onWallet(draft);
      return;
    }
    if (!bank) {
      setNotice('unknown');
      return;
    }
    if (result.state === 'idle' || result.state === 'disabled' || result.state === 'failed') {
      void run('connect');
    } else modal.current?.showModal();
  }

  const url = result.approvalUrl;
  const hasLink = result.state === 'ready' || result.state === 'approval' || result.state === 'expired';
  return <div className="bank">
    {notice && <p role="status">{t[notice]}</p>}
    {session && hasLink && <button className="bank-link" onClick={() => modal.current?.showModal()}>
      <Landmark />monobank · {result.state === 'ready' ? t.recent : t.check}
    </button>}
    <form className="composer" onSubmit={submit} autoComplete="off">
      <Landmark aria-hidden="true" />
      <input ref={input} aria-label="Pulso" maxLength={100} placeholder={busy ? t.loading : onWallet ? t.wallet : t.command} />
      <button disabled={busy} aria-label={t.send} title={t.send}><ArrowUp /></button>
    </form>
    <dialog ref={modal} aria-labelledby="bank-title">
      <header><h2 id="bank-title">monobank</h2>
        <button aria-label={t.close} onClick={() => modal.current?.close()}><X /></button>
      </header>
      {result.state === 'approval' && <>
        <p>{t.consent}</p>
        {url && /^https:\/\/mbnk\.app\/auth\/[\w-]+$/.test(url)
          ? <a href={url} target="_blank" rel="noopener noreferrer">{t.open}<ExternalLink /></a>
          : <p role="alert">{t.failed}</p>}
      </>}
      {result.state === 'ready' && <>
        <small>{session ? t.preview : t.demo}</small>
        {result.partial && <p>{t.partial}</p>}
        {!result.accounts?.length && <p>{t.empty}</p>}
        {result.accounts?.map((account, index) => <section key={index}>
          <small>{t.balance} · {index + 1}</small>
          <b>{account.balance} {account.currency}</b>
          <p>{t.limit}: {account.creditLimit} {account.currency}</p>
          {account.entries.length > 0 && <small>{t.recent}</small>}
          {account.entries.map((row, i) => <div className="movement" key={i}>
            <span>{row.description}<small>{new Date(row.time * 1000).toLocaleDateString(locale)}</small></span>
            <span>{row.amount} {account.currency}</span>
          </div>)}
        </section>)}
      </>}
      {(result.state === 'failed' || result.state === 'expired' || result.state === 'disabled') &&
        <p role="alert">{t[result.state]}</p>}
      {session && (hasLink || result.state === 'failed') && <>
        <button disabled={busy} onClick={() => run('preview')}><RefreshCw />{busy ? t.loading : t.refresh}</button>
        <button disabled={busy} onClick={() => run('forget')}><Unlink />{t.forget}</button>
      </>}
    </dialog>
  </div>;
}
