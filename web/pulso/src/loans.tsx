import { useEffect, useRef, useState } from 'react';
import { ArrowDownLeft, ArrowUpRight, ChevronRight, RefreshCw, X } from 'lucide-react';
import type { EntryOutcome, Loan, LoanPreview, LoanTerms, Session, WalletBook } from './access';
import { decimalInput, loanIntent } from './intent.js';
import { entryLabels } from './purchase';

export type LoanDraft = NonNullable<ReturnType<typeof loanIntent>> & { loanId?: string | null };
const labels = {
  uk: {
    title: 'Борги', lend: 'Дати в борг', borrow: 'Взяти в борг', collect: 'Мені повернули', repay: 'Повернути борг',
    due: 'Мені винні', owe: 'Мої борги', alias: 'Ім’я або псевдонім', choose: 'Оберіть позику',
    none: 'Немає відкритих позик.', unavailable: 'Не вдалося завантажити позики.',
    rejected: 'Перевірте суму та дані позики.', remaining: 'Залишок боргу', save: 'Записати',
    note: 'Запис у Pulso без банківського платежу.', full: 'Погашено', history: 'Погашені',
    original: 'Початкова сума', pick: 'Оберіть гаманець', cardDebt: 'Погашення кредиту'
  },
  en: {
    title: 'Debts', lend: 'Lend', borrow: 'Borrow', collect: 'Collect repayment', repay: 'Repay',
    due: 'Owed to me', owe: 'I owe', alias: 'Name or alias', choose: 'Select a loan',
    none: 'No open loans.', unavailable: 'Could not load loans.',
    rejected: 'Check the amount and loan details.', remaining: 'Outstanding', save: 'Record',
    note: 'Pulso record only. No bank payment.', full: 'Settled', history: 'Settled loans',
    original: 'Principal', pick: 'Select a wallet', cardDebt: 'Card debt repaid'
  }
};

type Props = {
  locale: keyof typeof labels; session: Session; book: WalletBook; draft: LoanDraft | null;
  close: () => void; onExpired: () => void; onSaved: () => void;
};

export function Loans({ locale, session, book, draft, close, onExpired, onSaved }: Props) {
  const t = { ...entryLabels[locale], ...labels[locale] };
  const dialog = useRef<HTMLDialogElement>(null);
  const [items, setItems] = useState<Loan[] | null>(null);
  const [reload, setReload] = useState(0);
  const [failed, setFailed] = useState(false);
  const [editing, setEditing] = useState(draft);
  const [busy, setBusy] = useState(false);
  const needsList = !editing || editing.action === 'collect' || editing.action === 'repay';
  useEffect(() => { dialog.current?.showModal(); }, []);
  useEffect(() => {
    if (!needsList) return;
    let current = true;
    session.loans().then(result => {
      if (!current) return;
      if (result === 'expired') onExpired();
      else if (result === 'unavailable') setFailed(true);
      else setItems(result);
    });
    return () => { current = false; };
  }, [session, onExpired, needsList, reload]);

  const value = (amount: string, currency: string) =>
    (locale === 'uk' ? amount.replace('.', ',') : amount) + ' ' + currency;
  function start(action: LoanTerms['action'], loan?: Loan) {
    setText(loan?.outstanding ?? '');
    setEditing({
      kind: 'loan', action, loanId: loan?.id, amount: loan?.outstanding ?? '',
      counterparty: loan?.counterparty ?? '', currency: loan?.currency ?? null
    });
  }
  const active = items?.filter(item => item.outstanding !== '0.00') ?? [];
  const settled = items?.filter(item => item.outstanding === '0.00') ?? [];
  const order = session.pendingEntry();
  const pending = order?.kind === 'loan' ? order : null;
  const primary = book.items.find(item => item.id === book.defaultWalletId);
  const action = editing?.action;
  const incoming = action === 'borrow' || action === 'collect';
  const payment = action === 'collect' || action === 'repay';
  const choices = active.filter(item => item.direction === (action === 'collect' ? 'lend' : 'borrow') &&
    (!editing?.currency || item.currency === editing.currency));
  const [selected, setSelected] = useState('');
  const loanId = pending?.loanId ?? (payment ? selected || editing?.loanId || null : null);
  const loan = items?.find(item => item.id === loanId);
  const currency = pending?.currency ?? loan?.currency ?? editing?.currency ?? primary?.currency ?? '';
  const candidates = book.items.filter(item => item.currency === currency);
  const [wallet, setWallet] = useState('');
  const walletId = pending?.walletId ?? candidates.find(item => item.id === wallet)?.id ??
    (primary?.currency === currency ? primary.id : '');
  const [alias, setAlias] = useState(draft?.counterparty ?? '');
  const [text, setText] = useState(draft?.amount ?? '');
  const amount = decimalInput(text);
  const valid = !!amount && /[1-9]/.test(amount);
  const counterparty = payment ? null : alias.trim();
  const [result, setResult] = useState<LoanPreview | 'invalid' | 'unavailable' | null>(null);
  const [error, setError] = useState<Exclude<EntryOutcome, 'saved' | 'expired' | 'uncertain'> | null>(null);
  const [retry, setRetry] = useState(0);
  const locked = busy || !!pending || error === 'conflict';
  const ready = !!walletId && (payment ? !!loan && loan.outstanding !== '0.00' : !!counterparty);

  function reset() {
    setResult(null);
    setError(null);
    setRetry(n => n + 1);
  }

  useEffect(() => {
    if (!action || !ready || !valid || locked) return;
    let current = true;
    const timer = setTimeout(async () => {
      const preview = await session.previewLoan({ action, amount, currency, counterparty, loanId, walletId });
      if (!current) return;
      if (preview === 'expired') onExpired();
      else setResult(preview);
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [session, onExpired, ready, valid, locked, action, amount, currency, counterparty, loanId, walletId, retry]);

  const preview = typeof result === 'object' ? result : null;
  const canSave = !busy && (!!pending || (ready && valid && !!preview && !error && preview.state !== 'insufficient'));
  async function save() {
    if (!canSave || !action) return;
    setBusy(true);
    const response = await session.confirmEntry(pending ?? {
      kind: 'loan', confirmationId: crypto.randomUUID(), action, currency, amount: preview!.amount,
      counterparty, loanId, walletId
    });
    if (!dialog.current) return;
    setBusy(false);
    if (response === 'expired') return onExpired();
    if (response === 'saved') return onSaved();
    setResult(null);
    if (response !== 'uncertain') setError(response);
  }

  const listProblem = failed ? <div role="alert">{t.unavailable}
    <button onClick={() => { setFailed(false); setReload(n => n + 1); }}><RefreshCw />{t.retry}</button>
  </div> : items ? null : <p role="status">{t.loading}</p>;
  const money = (n: string) => value(n, currency);
  const choiceLabel = draft?.counterparty ? t.choose + ' · ' + draft.counterparty : t.choose;
  return <dialog ref={dialog} className="wallet-editor purchase loans" aria-labelledby="loan-title"
    onClose={close} onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="loan-title">{action ? t[action] : t.title}</h2>
      <button disabled={busy} aria-label={t.close} onClick={close}><X /></button></header>
    {!editing || !action ? <>
      <div className="loan-actions">
        <button onClick={() => start('lend')}><ArrowUpRight />{t.lend}</button>
        <button onClick={() => start('borrow')}><ArrowDownLeft />{t.borrow}</button>
      </div>
      {listProblem}
      {items && !active.length && <p>{t.none}</p>}
      {(['lend', 'borrow'] as const).map(direction => {
        const rows = active.filter(item => item.direction === direction);
        return rows.length > 0 && <section key={direction}>
          <h3>{direction === 'lend' ? t.due : t.owe}</h3>
          {rows.map(item => <button key={item.id} className="loan-row"
            onClick={() => start(direction === 'lend' ? 'collect' : 'repay', item)}>
            <span>{item.counterparty}<small>{t.original}: {value(item.principal, item.currency)} · #{item.id.slice(-6)}</small></span>
            <strong>{value(item.outstanding, item.currency)}</strong><ChevronRight />
          </button>)}
        </section>;
      })}
      {!!settled.length && <details><summary>{t.history} ({settled.length})</summary>
        {settled.map(item => <p key={item.id}>{item.counterparty} · {item.direction === 'lend' ? t.due : t.owe}
          <span>{value(item.principal, item.currency)}</span></p>)}</details>}
    </> : <>
      <fieldset disabled={locked}>
        {payment ? <label>{choiceLabel}
          <select value={loanId ?? ''} onChange={e => { setSelected(e.target.value); reset(); }}>
            <option value="" disabled>{t.choose}</option>
            {pending && <option value={loanId!}>{loan?.counterparty ?? t.title} · #{loanId!.slice(-6)}</option>}
            {!pending && choices.map(item => <option key={item.id} value={item.id}>
              {item.counterparty} · {value(item.id === loanId && preview ? preview.outstandingBefore : item.outstanding,
                item.currency)} · #{item.id.slice(-6)}
            </option>)}
          </select></label> : <label>{t.alias}
          <input autoComplete="off" maxLength={64} value={alias}
            onChange={e => { setAlias(e.target.value); reset(); }} /></label>}
        <label className="source">{t.wallet}
          <select value={walletId} onChange={e => { setWallet(e.target.value); reset(); }}>
            <option value="" disabled>{t.pick}</option>
            {candidates.map(item => <option key={item.id} value={item.id}>
              {item.name}{item.id === book.defaultWalletId ? ' · ' + t.primary : ''} · {money(
                item.id === walletId && preview ? preview.balanceBefore : item.balance)}
            </option>)}
          </select></label>
        <label>{t.amount} · {currency}
          <input inputMode="decimal" autoComplete="off" value={text}
            onChange={e => { setText(e.target.value); reset(); }} /></label>
      </fieldset>
      <div role="status">
        {pending ? t.uncertain : payment && listProblem ? listProblem : payment && !choices.length ? t.none
          : payment && !loan ? t.choose : !walletId ? (candidates.length ? t.pick : t.missing)
          : !valid ? t.invalid : !ready ? t.alias : result === 'unavailable'
            ? <button onClick={reset}><RefreshCw />{t.retry}</button>
            : result === 'invalid' ? t.rejected : !preview ? (error ? null : t.loading) : <>
              <p><span>{t.wallet}</span><span>{money(preview.balanceBefore)} → <strong>{money(preview.balanceAfter)}</strong></span></p>
              <p><span>{t.remaining}</span><span>{money(preview.outstandingBefore)} → <strong>
                {preview.outstandingAfter === '0.00' ? t.full : money(preview.outstandingAfter)}</strong></span></p>
              {preview.additionalDebt !== '0.00' && <p><span>{t.borrowed}</span><span>{money(preview.additionalDebt)}</span></p>}
              {preview.debtRepaid !== '0.00' && <p><span>{t.cardDebt}</span><span>{money(preview.debtRepaid)}</span></p>}
              {preview.state !== 'received' && preview.state !== 'own' && <span className="warning">{t[preview.state]}</span>}
            </>}
      </div>
      {error && <div role="alert">{t[error === 'invalid' ? 'rejected' : error]}</div>}
      <small>{t.note}</small>
      <button className="primary" disabled={!canSave} onClick={save}>
        {pending ? <RefreshCw /> : incoming ? <ArrowDownLeft /> : <ArrowUpRight />}
        {busy ? t.sending : pending ? t.repeat : t.save}
      </button>
    </>}
  </dialog>;
}
