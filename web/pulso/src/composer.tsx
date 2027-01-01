import { useContext, useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowUp, ChartNoAxesColumn, ExternalLink, Landmark, Mic, RefreshCw, Square, Unlink, X } from 'lucide-react';
import { dictate } from './voice';
import { Picker, Receipt } from './receipt';
import { Spending, type Period, type Total } from './spending';
import type { BankAction, BankMapping, BankPreview, Session, WalletBook } from './access';
import { bankIntent, entryIntent, loanIntent, spendingQuestion, transferIntent, walletIntent } from './intent.js';

const labels = {
  uk: {
    command: 'Підключити monobank', wallet: 'Готівка 1200 грн', example: 'Кава 85 або бонус 500',
    send: 'Надіслати', close: 'Закрити', check: 'Перевірити',
    consent: 'Особисті рахунки, залишки та виписки. Лише перегляд, без платежів.',
    open: 'Відкрити monobank', refresh: 'Оновити', forget: 'Від’єднати від Pulso',
    disconnected: 'Зв’язок видалено з Pulso. Дозвіл у банку відкликається окремо.',
    disabled: 'Підключення ще не активовано для Pulso. Не вводьте банківські ключі.',
    failed: 'Не вдалося отримати дані. Спробуйте пізніше.',
    expired: 'Дозвіл недоступний. Від’єднайте банк і підключіть знову.',
    demo: 'Демо · вигадані дані', partial: 'Показано не всі рахунки.',
    recent: 'Останні операції · 7 днів', balance: 'Баланс банку', limit: 'Кредитний ліміт',
    empty: 'Немає рахунків для перегляду.', loading: 'Перевіряємо…', preview: 'Перегляд · не додано до бюджету',
    choose: 'Виберіть картку', map: 'Підтвердити прив’язку', unmap: 'Відв’язати картку',
    linked: 'Прив’язано', noCard: 'Немає вільної картки в цій валюті.',
    mapFailed: 'Не вдалося підтвердити прив’язку. Оновіть дані.',
    mic: 'Диктувати на пристрої', cancelVoice: 'Скасувати диктування', listening: 'Слухаю…',
    voiceError: 'Диктування на пристрої не вдалося. Введіть текст.',
    scan: 'Читаю чек…', photoError: 'Не вдалося визначити підсумок і валюту. Введіть витрату вручну.',
    unknown: 'Команду не розпізнано.'
  },
  en: {
    command: 'Connect monobank', wallet: 'Cash 1200 UAH', example: 'Coffee 85 or bonus 500',
    send: 'Send', close: 'Close', check: 'Check status',
    consent: 'Personal accounts, balances and statements. Read only, no payments.',
    open: 'Open monobank', refresh: 'Refresh', forget: 'Disconnect from Pulso',
    disconnected: 'Removed from Pulso. Revoke access separately in the bank app.',
    disabled: 'Bank access is not enabled for Pulso yet. Do not enter banking credentials.',
    failed: 'Could not retrieve data. Please try later.',
    expired: 'Access unavailable. Disconnect and link the bank again.',
    demo: 'Demo · sample data', partial: 'Some accounts are not shown.',
    recent: 'Latest transactions · 7 days', balance: 'Bank balance', limit: 'Credit limit',
    empty: 'No accounts available.', loading: 'Checking…', preview: 'Preview · not added to your budget',
    choose: 'Choose a card', map: 'Confirm link', unmap: 'Unlink card',
    linked: 'Linked', noCard: 'No available card in this currency.',
    mapFailed: 'Could not confirm the link. Refresh the preview.',
    mic: 'Dictate on device', cancelVoice: 'Cancel dictation', listening: 'Listening…',
    voiceError: 'On-device dictation failed. Enter text instead.',
    scan: 'Reading receipt…', photoError: 'Could not identify the total and currency. Enter the expense manually.',
    unknown: 'Command not recognised.'
  }
};

export function Composer({ locale, session, onWallet, wallets, onEntry, total }: {
  total?: Total;
  onEntry?: (draft: NonNullable<ReturnType<typeof entryIntent | typeof loanIntent | typeof transferIntent>>) => void;
  wallets?: WalletBook['items'];
  locale: keyof typeof labels;
  session?: Session;
  onWallet?: (draft: NonNullable<ReturnType<typeof walletIntent>>) => void;
}) {
  const t = labels[locale];
  const [answer, setAnswer] = useState<{ period: Period; day: string } | null>(null);
  const period = answer?.period ?? null;
  function setPeriod(next: Period | null) {
    setAnswer(next && { period: next, day: new Date().toISOString().slice(0, 10) });
  }
  useEffect(() => {
    if (!answer || answer.day !== total?.daily?.asOf) return;
    const nextDay = Date.parse(answer.day) + 86_400_000;
    const timer = setTimeout(() => setPeriod(answer.period), Math.max(0, nextDay - Date.now()));
    return () => clearTimeout(timer);
  }, [answer, total]);
  const chartLabel = locale === 'uk' ? 'Графік витрат' : 'Spending chart';
  useEffect(() => setPeriod(null), [total]);
  const [result, setResult] = useState<BankPreview>({ state: 'idle' });
  const [notice, setNotice] = useState<'unknown' | 'disconnected' | 'voiceError' | 'photoError' | null>(null);
  const [busy, setBusy] = useState(false);
  const [text, setText] = useState('');
  const picker = useContext(Picker);
  useEffect(() => {
    if (text && picker?.selected) picker.discard();
  }, [text, picker]);
  const [listening, setListening] = useState(false);
  const [scanning, setScanning] = useState(false);
  const stopVoice = useRef<(() => void) | null>(null);
  const [choice, setChoice] = useState<BankMapping | null>(null);
  const [mapError, setMapError] = useState(false);
  const modal = useRef<HTMLDialogElement>(null);
  const version = useRef(0);
  function cancelVoice() {
    stopVoice.current?.();
    stopVoice.current = null;
    setListening(false);
  }

  useEffect(() => {
    const hide = () => { if (document.hidden) cancelVoice(); };
    const leave = (event: Event) => {
      if (stopVoice.current && event.target instanceof Element && !event.target.closest('.composer')) cancelVoice();
    };
    document.addEventListener('focusin', leave);
    document.addEventListener('pointerdown', leave);
    document.addEventListener('visibilitychange', hide);
    window.addEventListener('pagehide', cancelVoice);
    return () => {
      document.removeEventListener('focusin', leave);
      document.removeEventListener('pointerdown', leave);
      document.removeEventListener('visibilitychange', hide);
      window.removeEventListener('pagehide', cancelVoice);
      cancelVoice();
    };
  }, [locale, total, session]);

  function toggleVoice() {
    if (stopVoice.current) return cancelVoice();
    if (!session || !onEntry || text || document.hidden) return;
    setNotice(null);
    setListening(true);
    stopVoice.current = dictate(window, locale, transcript => {
      stopVoice.current = null;
      setListening(false);
      if (document.hidden || document.querySelector('dialog[open]')) return;
      if (transcript) setText(transcript);
      else setNotice('voiceError');
    });
  }

  async function mapCard(command: BankMapping) {
    if (!session || busy) return;
    const current = ++version.current;
    setBusy(true);
    const response = await session.bank(command);
    if (current !== version.current) return;
    setBusy(false);
    setChoice(null);
    if (response.state !== 'mapped') {
      setMapError(true);
      return;
    }
    setResult({ ...result, accounts: result.accounts?.map(account =>
      account.reference === command.reference
        ? { ...account, walletId: command.action === 'map' ? command.walletId : null }
        : account) });
  }

  function association(reference: string, currency: string, walletId?: string | null) {
    if (!session || !wallets || mapError) return null;
    if (walletId) return <div className="mapping">
      <span>{t.linked}: {wallets.find(item => item.id === walletId)?.name ?? currency}</span>
      <button disabled={busy} onClick={() => mapCard({ action: 'unmap', reference, walletId })}>
        <Unlink />{t.unmap}</button>
    </div>;
    const candidates = wallets.filter(item => item.currency === currency && item.kind !== 'cash' &&
      !result.reservedWalletIds?.includes(item.id) && !result.accounts?.some(other => other.walletId === item.id));
    if (!candidates.length) return <small>{t.noCard}</small>;
    const selected = choice?.reference === reference && candidates.some(item => item.id === choice.walletId);
    return <div className="mapping">
      <select aria-label={t.choose} value={selected ? choice.walletId : ''} disabled={busy}
        onChange={e => setChoice({ action: 'map', reference, walletId: e.target.value })}>
        <option value="">{t.choose}</option>
        {candidates.map(item => <option key={item.id} value={item.id}>{item.name} · {item.balance} {currency}</option>)}
      </select>
      {selected && <button disabled={busy} onClick={() => mapCard(choice)}>{t.map}</button>}
    </div>;
  }

  async function run(action: BankAction, automatic = false) {
    setChoice(null);
    setMapError(false);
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
    } else if (!automatic || (next.state === 'approval' && !document.querySelector('dialog[open]'))) {
      if (!modal.current?.open) modal.current?.showModal();
    }
  }

  useEffect(() => {
    if (session) void run('preview', true);
    return () => { version.current++; };
  }, [session]);

  function submit(e: FormEvent) {
    e.preventDefault();
    if (!text || listening) return;
    const bank = bankIntent(text);
    if (bank && busy) return;
    const draft = walletIntent(text);
    setText('');
    const question = total && spendingQuestion(text, period !== null);
    setPeriod(question ?? null);
    if (question) {
      setNotice(null);
      return;
    }
    if (draft && onWallet) {
      setNotice(null);
      onWallet(draft);
      return;
    }
    const entry = transferIntent(text) ?? loanIntent(text) ?? entryIntent(text);
    if (entry && onEntry) {
      setNotice(null);
      onEntry(entry);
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
    {total && answer && <Spending locale={locale} total={total} period={answer.period} day={answer.day}
      select={setPeriod} close={() => setPeriod(null)} />}
    {session && hasLink && <button className="bank-link" onClick={() => modal.current?.showModal()}>
      <Landmark />monobank · {result.state === 'ready' ? t.recent : t.check}
    </button>}
    <form className="composer" onSubmit={submit} autoComplete="off">
      {total ? <button type="button" title={chartLabel} aria-label={chartLabel}
        aria-expanded={!!period} onClick={() => { setNotice(null); setPeriod(period ? null : 'today'); }}>
        <ChartNoAxesColumn />
      </button> : <Landmark aria-hidden="true" />}
      <input value={text} aria-label="Pulso" maxLength={100}
        onChange={e => {
          if (stopVoice.current) cancelVoice();
          if (notice === 'voiceError' || notice === 'photoError') setNotice(null);
          setText(e.target.value);
        }}
        placeholder={scanning ? t.scan : listening ? t.listening : !session ? locale === 'uk' ? 'Запитайте Pulso…' : 'Ask Pulso…'
          : onEntry ? t.example : onWallet ? t.wallet : busy ? t.loading : t.command} />
      {session && onEntry && !text && !listening && <Receipt key={locale + total?.currency} locale={locale}
        busy={scanning} setBusy={setScanning} complete={draft => {
          setNotice(draft ? null : 'photoError');
          if (draft) setText(current => current || draft);
        }} />}
      {session && onEntry && !text
        ? <button key="voice" type="button" aria-label={listening ? t.cancelVoice : t.mic}
          title={listening ? t.cancelVoice : t.mic} onClick={toggleVoice}>
          {listening ? <Square /> : <Mic />}</button>
        : <button key="send" type="submit" disabled={busy && !!bankIntent(text)}
          aria-label={t.send} title={t.send}><ArrowUp /></button>}
    </form>
    <dialog ref={modal} aria-labelledby="bank-title" onClose={() => setChoice(null)}>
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
        {result.accounts?.map((account, index) => <section key={account.reference ?? index}>
          <small>{t.balance} · {index + 1}</small>
          <b>{account.balance} {account.currency}</b>
          <p>{t.limit}: {account.creditLimit} {account.currency}</p>
          {account.reference && association(account.reference, account.currency, account.walletId)}
          {account.entries.length > 0 && <small>{t.recent}</small>}
          {account.entries.map((row, i) => <div className="movement" key={i}>
            <span>{row.description}<small>{new Date(row.time * 1000).toLocaleDateString(locale)}</small></span>
            <span>{row.amount} {account.currency}</span>
          </div>)}
        </section>)}
      </>}
      {mapError && <p role="alert">{t.mapFailed}</p>}
      {(result.state === 'failed' || result.state === 'expired' || result.state === 'disabled') &&
        <p role="alert">{t[result.state]}</p>}
      {session && (hasLink || result.state === 'failed') && <>
        <button disabled={busy} onClick={() => run('preview')}><RefreshCw />{busy ? t.loading : t.refresh}</button>
        <button disabled={busy} onClick={() => run('forget')}><Unlink />{t.forget}</button>
      </>}
    </dialog>
  </div>;
}
