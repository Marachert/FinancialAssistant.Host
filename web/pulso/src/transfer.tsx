import { useEffect, useRef, useState } from 'react';
import { ArrowRight, Check, RefreshCw, X } from 'lucide-react';
import type { EntryOutcome, Session, TransferPreview, WalletBook } from './access';
import { decimalInput, transferIntent } from './intent.js';
import { entryLabels } from './purchase';

export type TransferDraft = NonNullable<ReturnType<typeof transferIntent>>;
const labels = {
  uk: {
    title: 'Між гаманцями', from: 'Звідки', to: 'Куди', choose: 'Оберіть гаманець',
    missing: 'Потрібні два гаманці в одній валюті.', confirm: 'Записати переказ',
    rejected: 'Перевірте суму та гаманці.', note: 'Лише запис у Pulso. Без банківського платежу.'
  },
  en: {
    title: 'Between wallets', from: 'From', to: 'To', choose: 'Choose a wallet',
    missing: 'Two wallets in the same currency are required.', confirm: 'Record transfer',
    rejected: 'Check the amount and wallets.', note: 'Pulso record only. No bank payment.'
  }
};

export function Transfer({ locale, session, book, draft, close, onExpired, onSaved }: {
  locale: keyof typeof labels; session: Session; book: WalletBook; draft: TransferDraft;
  close: () => void; onExpired: () => void; onSaved: () => void;
}) {
  const t = { ...entryLabels[locale], ...labels[locale] };
  const dialog = useRef<HTMLDialogElement>(null);
  const primary = book.items.find(item => item.id === book.defaultWalletId);
  const currency = draft.currency ?? primary?.currency ?? '';
  const candidates = book.items.filter(item => item.currency === currency);
  const order = session.pendingEntry();
  const pending = order?.kind === 'transfer' ? order : null;
  const [sourceId, setSource] = useState(pending?.sourceId ?? (primary?.currency === currency ? primary.id : ''));
  const [destinationId, setDestination] = useState(pending?.destinationId ?? '');
  const [text, setText] = useState(draft.amount);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<Exclude<EntryOutcome, 'saved' | 'expired'> | null>(null);
  const [retry, setRetry] = useState(0);
  const [result, setResult] = useState<TransferPreview | 'unavailable' | null>(null);
  const amount = decimalInput(text);
  const valid = !!amount && /[1-9]/.test(amount);
  const pair = !!sourceId && !!destinationId && sourceId !== destinationId;
  const locked = busy || !!order || error === 'conflict';

  useEffect(() => { dialog.current?.showModal(); }, []);
  useEffect(() => {
    if (locked || !valid || !pair) return;
    let current = true;
    const timer = setTimeout(async () => {
      const preview = await session.previewTransfer({ sourceId, destinationId, currency, amount });
      if (!current) return;
      if (preview === 'expired') onExpired();
      else setResult(preview);
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [locked, valid, pair, sourceId, destinationId, text, amount, currency, session, retry, onExpired]);

  function resetPreview() {
    setResult(null);
    setError(null);
    setRetry(n => n + 1);
  }

  const preview = valid && pair && result && result !== 'unavailable' ? result : null;
  const canSave = !busy && (!!pending || (!order && !error && !!preview && preview.source.state !== 'insufficient'));
  async function save() {
    if (!canSave) return;
    setBusy(true);
    const response = await session.confirmEntry(pending ?? {
      kind: 'transfer', confirmationId: crypto.randomUUID(), sourceId, destinationId, currency, amount: preview!.amount
    });
    if (!dialog.current) return;
    setBusy(false);
    if (response === 'expired') return onExpired();
    if (response === 'saved') return onSaved();
    setResult(null);
    setError(response);
  }

  const money = (value: string) => (locale === 'uk' ? value.replace('.', ',') : value) + ' ' + currency;
  function options(exclude?: string) {
    return <>
      <option value="" disabled>{t.choose}</option>
      {candidates.filter(item => item.id !== exclude).map(item =>
        <option key={item.id} value={item.id}>
          {item.name}{item.id === book.defaultWalletId ? ' · ' + t.primary : ''} · {money(item.balance)}
        </option>)}
    </>;
  }
  function balances(label: string, leg: TransferPreview['source'] | TransferPreview['destination']) {
    return <p>{label}<span>{money(leg.balanceBefore)} <ArrowRight size={14} aria-hidden="true" /> <strong>
      {money(leg.balanceAfter)}</strong></span></p>;
  }

  return <dialog className="wallet-editor purchase" ref={dialog} onClose={close} aria-labelledby="transfer-title"
    onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="transfer-title">{t.title}</h2>
      <button aria-label={t.close} disabled={busy} onClick={close}><X /></button></header>
    <fieldset disabled={locked}>
      <label>{t.from}
        <select value={sourceId} onChange={e => {
          resetPreview();
          setSource(e.target.value);
          if (e.target.value === destinationId) setDestination('');
        }}>{options()}</select></label>
      <label className="source">{t.to}
        <select value={destinationId} disabled={!sourceId || candidates.length < 2}
          onChange={e => { resetPreview(); setDestination(e.target.value); }}>{options(sourceId)}</select></label>
      <label>{t.amount} · {currency}
        <input inputMode="decimal" autoComplete="off" value={text}
          onChange={e => { resetPreview(); setText(e.target.value); }} /></label>
    </fieldset>
    <div role="status">
      {pending ? t.uncertain : error === 'conflict' ? null : candidates.length < 2 ? t.missing
        : !valid ? t.invalid : !pair ? t.choose : result === 'unavailable'
          ? <button onClick={resetPreview}><RefreshCw />{t.retry}</button>
          : !preview ? t.loading : <>
            {balances(t.from, preview.source)}
            {balances(t.to, preview.destination)}
            {preview.source.additionalDebt !== '0.00' && <p>{t.borrowed}<span>{money(preview.source.additionalDebt)}</span></p>}
            {preview.destination.debtRepaid !== '0.00' && <p>{t.repaid}<span>{money(preview.destination.debtRepaid)}</span></p>}
            <span className={preview.source.state === 'own' ? 'covered' : 'warning'}>{t[preview.source.state]}</span>
          </>}
    </div>
    {error && !pending && <div role="alert">{t[error === 'invalid' ? 'rejected' : error]}</div>}
    <small>{t.note}</small>
    <button className="primary" disabled={!canSave} onClick={save}>
      {pending ? <RefreshCw /> : <Check />}{busy ? t.sending : pending ? t.repeat : t.confirm}
    </button>
  </dialog>;
}
