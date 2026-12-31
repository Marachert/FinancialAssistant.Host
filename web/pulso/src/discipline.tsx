import { useEffect, useRef, useState } from 'react';
import { ChartNoAxesColumn, Check, RefreshCw, Trash2, X } from 'lucide-react';
import type { Session, WalletBook, WeeklyPlan } from './access';
import { decimalInput } from './intent.js';

const labels = {
  uk: {
    title: 'Дисципліна', choose: 'Задати ціль', sparse: 'Замало даних', close: 'Закрити',
    target: 'Витрати на тиждень', save: 'Зберегти', remove: 'Прибрати ціль', retry: 'Повторити',
    week: 'За 7 повних днів (UTC)', goal: 'Поточна ціль', clear: 'Прибрати ціль та оцінку?',
    note: 'У межах цілі: 100 балів. Якщо витрати більші, ділимо ціль на витрати, множимо на 100 й округлюємо вниз.',
    missing: 'Потрібен тиждень історії та покупки у 3 різні дні за попередній тиждень.',
    invalid: 'Перевірте суму.', conflict: 'Ціль змінилася. Закрийте вікно, щоб оновити дані.',
    uncertain: 'Немає підтвердження. Повторіть запит або закрийте вікно, щоб оновити дані.'
  },
  en: {
    title: 'Discipline', choose: 'Set target', sparse: 'Not enough data', close: 'Close',
    target: 'Weekly spending target', save: 'Save', remove: 'Remove target', retry: 'Retry',
    week: 'Last 7 full days (UTC)', goal: 'Current target', clear: 'Remove target and score?',
    note: 'Within target scores 100. Above target, we divide the target by spending, multiply by 100 and round down.',
    missing: 'Requires a week of history and purchases on 3 different days in the last 7 full days.',
    invalid: 'Check the amount.', conflict: 'Target changed. Close to refresh.',
    uncertain: 'No receipt yet. Retry or close to refresh.'
  }
};

type Props = {
  locale: keyof typeof labels; plan: WeeklyPlan; total: WalletBook['totals'][number];
  session: Session; refresh: () => void; onExpired: () => void;
};

export function Discipline({ locale, plan, total, session, refresh, onExpired }: Props) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const [open, setOpen] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [value, setValue] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<'conflict' | 'invalid' | 'uncertain' | null>(null);
  const display = (amount: string) => locale === 'uk' ? amount.replace('.', ',') : amount;
  const amount = decimalInput(value);
  const score = plan.score == null ? (plan.target ? t.sparse : t.choose) : plan.score + ' / 100';
  const locked = busy || error === 'uncertain' || error === 'conflict';

  useEffect(() => { if (open) dialog.current?.showModal(); }, [open]);

  function close() {
    setOpen(false);
    if (locked) refresh();
  }

  async function save() {
    if (busy || (!removing && !amount)) return;
    setBusy(true);
    const result = await session.setWeeklyPlan({
      currency: total.currency, version: plan.version, target: removing ? null : amount
    });
    if (result === 'expired') return onExpired();
    setBusy(false);
    if (result === 'saved') { setOpen(false); return refresh(); }
    setError(result);
  }

  return <>
    <button className="discipline" onClick={() => {
      setValue(display(plan.target ?? '')); setRemoving(false); setError(null); setOpen(true);
    }}><ChartNoAxesColumn />{t.title}<strong>{score}</strong></button>
    {open && <dialog ref={dialog} className="wallet-editor savings weekly" aria-labelledby="weekly-title"
      onClose={close} onCancel={event => { if (busy) event.preventDefault(); }}>
      <header><h2 id="weekly-title">{t.title} · {total.currency}</h2>
        <button disabled={busy} onClick={close} aria-label={t.close}><X /></button></header>
      {plan.target && <p>{t.goal}: {display(plan.target)} {total.currency}</p>}
      {plan.score != null && <output>{score}</output>}
      {total.daily?.state === 'ready'
        ? <p>{t.week}: {display(total.daily.week)} {total.currency}</p> : <p>{t.missing}</p>}
      {removing ? <p>{t.clear}</p> : <>
        <p>{t.note}</p>
        <label>{t.target} · {total.currency}<input autoComplete="off" inputMode="decimal" disabled={locked}
          value={value} onChange={e => { setValue(e.target.value); setError(null); }} /></label>
      </>}
      {error && <p role="alert">{t[error]}</p>}
      {error !== 'conflict' && <button className="primary" onClick={save}
        disabled={busy || (!removing && (!amount || !/[1-9]/.test(amount)))}>
        {error === 'uncertain' ? <><RefreshCw />{t.retry}</> : <><Check />{removing ? t.remove : t.save}</>}
      </button>}
      {plan.target && !removing && !locked && <button onClick={() => { setRemoving(true); setError(null); }}>
        <Trash2 />{t.remove}</button>}
    </dialog>}
  </>;
}
