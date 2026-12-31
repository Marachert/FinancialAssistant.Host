import { useEffect, useRef, useState } from 'react';
import { Archive, Check, Plus, RefreshCw, X } from 'lucide-react';
import type { Bill, Session } from './access';
import { decimalInput } from './intent.js';

const labels = {
  uk: {
    title: 'Планові платежі', add: 'Додати платіж', close: 'Закрити', cancel: 'Скасувати',
    name: 'Назва платежу', amount: 'Сума', due: 'Сплатити до', save: 'Запланувати',
    release: 'Прибрати з плану', empty: 'Немає запланованих платежів.',
    note: 'Орієнтир враховує всю суму до видалення з плану. Не дублюйте борги й накопичення.',
    separate: 'Баланс не зміниться. Фактичну витрату запишіть окремо.',
    invalid: 'Перевірте дані. У плані може бути до 50 платежів у всіх валютах.',
    conflict: 'План змінився. Закрийте вікно, щоб оновити дані.',
    retry: 'Повторити', uncertain: 'Немає підтвердження. Повторіть запит або закрийте вікно, щоб оновити дані.'
  },
  en: {
    title: 'Planned bills', add: 'Add bill', close: 'Close', cancel: 'Cancel',
    name: 'Bill name', amount: 'Amount', due: 'Due date', save: 'Plan bill',
    release: 'Remove from plan', empty: 'No planned bills.',
    note: 'The reference includes the full amount until removed. Exclude debts and savings already counted.',
    separate: 'Your balance will not change. Record the actual expense separately.',
    invalid: 'Check the details. You can plan up to 50 bills across all currencies.',
    conflict: 'The plan has changed. Close to refresh.',
    retry: 'Retry', uncertain: 'No receipt yet. Retry the request or close to refresh.'
  }
};

export function Bills({ locale, currency, bills, session, close, onExpired }: {
  locale: keyof typeof labels; currency: string; bills: Bill[]; session: Session;
  close: (refresh: boolean) => void; onExpired: () => void;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const [draft, setDraft] = useState<Bill | null>(null);
  const [release, setRelease] = useState<Bill | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<'uncertain' | 'conflict' | 'invalid' | null>(null);
  const amount = decimalInput(draft?.amount ?? '');
  const valid = !!draft?.name.trim() && !!amount && /[1-9]/.test(amount) && /^\d{4}-\d{2}-\d{2}$/.test(draft.due);
  const locked = error === 'uncertain' || error === 'conflict';
  const display = (bill: Bill) => (locale === 'uk' ? bill.amount.replace('.', ',') : bill.amount) + ' ' + currency;

  useEffect(() => { dialog.current?.showModal(); }, []);

  async function submit() {
    const change = release ? { id: release.id } : draft && valid && amount
      ? { ...draft, currency, name: draft.name.trim(), amount } : null;
    if (!change || busy) return;
    setBusy(true);
    const result = await session.changeBill(change);
    if (result === 'expired') return onExpired();
    if (result === 'saved') return close(true);
    setBusy(false);
    setError(result);
  }

  return <dialog className="wallet-editor savings bills" ref={dialog} aria-labelledby="bill-title"
    onClose={() => close(locked)} onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="bill-title">{draft ? t.add : release ? t.release : t.title} · {currency}</h2>
      <button aria-label={t.close} disabled={busy} onClick={() => close(locked)}><X /></button></header>
    {draft ? <fieldset disabled={busy || locked} onChange={() => setError(null)}>
      <label>{t.name}<input autoComplete="off" maxLength={64} value={draft.name}
        onChange={e => setDraft({ ...draft, name: e.target.value })} /></label>
      <label>{t.amount} · {currency}<input autoComplete="off" inputMode="decimal" value={draft.amount}
        onChange={e => setDraft({ ...draft, amount: e.target.value })} /></label>
      <label>{t.due}<input type="date" max="9999-12-31" value={draft.due}
        onChange={e => setDraft({ ...draft, due: e.target.value })} /></label>
      <small>{t.note}</small>
    </fieldset> : release ? <p>{release.name} · {display(release)} · {release.due}<br />{t.separate}</p> : <>
      {!bills.length && <p>{t.empty}</p>}
      {bills.map(bill => <section key={bill.id}><header>
        <div><strong>{bill.name}</strong><small>{bill.due} · {display(bill)}</small></div>
        <button title={t.release} aria-label={t.release + ': ' + bill.name}
          onClick={() => setRelease(bill)}><Archive /></button>
      </header></section>)}
      <button className="primary" onClick={() => setDraft({
        id: crypto.randomUUID(), name: '', amount: '', due: ''
      })}><Plus />{t.add}</button>
    </>}
    {error && <p role="alert">{t[error]}</p>}
    {(draft || release) && error !== 'conflict' && <>
      <button className="primary" disabled={busy || (!!draft && !valid)} onClick={submit}>
        {locked ? <RefreshCw /> : <Check />}{locked ? t.retry : release ? t.release : t.save}
      </button>
      {!locked && <button disabled={busy} onClick={() => {
        setDraft(null); setRelease(null); setError(null);
      }}>{t.cancel}</button>}
    </>}
  </dialog>;
}
