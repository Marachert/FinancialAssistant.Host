import { useEffect, useRef, useState } from 'react';
import { Archive, Check, Plus, RefreshCw, X } from 'lucide-react';
import type { Goal, GoalDraft, Session, WalletBook } from './access';
import { decimalInput } from './intent.js';

const labels = {
  uk: {
    title: 'Накопичення', add: 'Нова ціль', close: 'Закрити', cancel: 'Скасувати', save: 'Створити ціль',
    name: 'Назва цілі', target: 'Цільова сума', wallet: 'Гаманець', loading: 'Завантаження…',
    unavailable: 'Не вдалося завантажити цілі.', empty: 'Активних цілей немає.',
    missing: 'Потрібен вільний гаманець: готівка або дебетова картка.',
    note: 'Увесь залишок гаманця враховується для цієї цілі. Гроші не блокуються.',
    retire: 'Закрити ціль', keep: 'Гроші залишаться в гаманці.', reached: 'Цілі досягнуто',
    remaining: 'Ще потрібно', conflict: 'Ціль або гаманець уже змінилися. Оновіть список.',
    invalid: 'Перевірте назву, суму та гаманець.', retry: 'Повторити', refresh: 'Оновити',
    uncertain: 'Відповіді немає. Повторіть цей самий запит.'
  },
  en: {
    title: 'Savings', add: 'New goal', close: 'Close', cancel: 'Cancel', save: 'Create goal',
    name: 'Goal name', target: 'Target amount', wallet: 'Wallet', loading: 'Loading…',
    unavailable: 'Could not load goals.', empty: 'No active goals.',
    missing: 'An available cash or debit wallet is required.',
    note: 'The entire wallet balance counts toward this goal. Funds remain available.',
    retire: 'Close goal', keep: 'Your money stays in the wallet.', reached: 'Goal reached',
    remaining: 'Still needed', conflict: 'The goal or wallet has changed. Refresh the list.',
    invalid: 'Check the name, amount and wallet.', retry: 'Retry', refresh: 'Refresh',
    uncertain: 'No receipt yet. Retry the same request.'
  }
};

type Change = GoalDraft | { id: string };
export function Savings({ locale, book, session, close, onExpired }: {
  locale: keyof typeof labels; book: WalletBook; session: Session; close: (changed: boolean) => void; onExpired: () => void;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const changed = useRef(false);
  const [goals, setGoals] = useState<Goal[] | null>(null);
  const [draft, setDraft] = useState<GoalDraft | null>(null);
  const [retiring, setRetiring] = useState<Goal | null>(null);
  const [pending, setPending] = useState<Change | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<'invalid' | 'unavailable' | 'conflict' | 'uncertain' | null>(null);
  const [version, setVersion] = useState(0);
  const available = book.items.filter(w => w.kind !== 'credit' && !goals?.some(g => g.walletId === w.id));
  const target = decimalInput(draft?.target ?? '');
  const valid = !!draft?.name.trim() && !!target && /[1-9]/.test(target);
  const money = (n: string, currency: string) => (locale === 'uk' ? n.replace('.', ',') : n) + ' ' + currency;

  useEffect(() => { dialog.current?.showModal(); }, []);
  useEffect(() => {
    let current = true;
    session.goals().then(result => {
      if (!current) return;
      if (result === 'expired') onExpired();
      else if (result === 'unavailable') setError(result);
      else setGoals(result);
    });
    return () => { current = false; };
  }, [session, version, onExpired]);

  function refresh() {
    setDraft(null);
    setRetiring(null);
    setPending(null);
    setError(null);
    setGoals(null);
    setVersion(n => n + 1);
  }

  async function submit() {
    if (busy) return;
    const change = pending ?? (retiring ? { id: retiring.id } : draft && valid ?
      { ...draft, target: target!, name: draft.name.trim() } : null);
    if (!change) return;
    setBusy(true);
    const result = await session.changeGoal(change);
    if (!dialog.current) return;
    setBusy(false);
    if (result === 'expired') return onExpired();
    if (result === 'saved' || result === 'uncertain' || result === 'conflict') changed.current = true;
    if (result === 'saved') return refresh();
    setPending(result === 'uncertain' ? change : null);
    setError(result);
  }

  return <dialog className="wallet-editor savings" ref={dialog} aria-labelledby="savings-title"
    onClose={() => close(changed.current)} onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="savings-title">{draft ? t.add : retiring ? t.retire : t.title}</h2>
      <button disabled={busy} aria-label={t.close} onClick={() => close(changed.current)}><X /></button></header>
    {draft ? <fieldset disabled={busy || !!pending || error === 'conflict'} onChange={() => setError(null)}>
      <label>{t.name}<input autoComplete="off" value={draft.name} maxLength={64}
        onChange={e => setDraft({ ...draft, name: e.target.value })} /></label>
      <label>{t.wallet}<select value={draft.walletId} onChange={e => {
        const wallet = available.find(w => w.id === e.target.value)!;
        setDraft({ ...draft, walletId: wallet.id, currency: wallet.currency });
      }}>
        {available.map(w => <option key={w.id} value={w.id}>{w.name} · {money(w.balance, w.currency)}</option>)}
      </select></label>
      <label>{t.target} · {draft.currency}<input inputMode="decimal" autoComplete="off" value={draft.target}
        onChange={e => setDraft({ ...draft, target: e.target.value })} /></label>
      <small>{t.note}</small>
    </fieldset> : retiring ? <p>{retiring.name} · {money(retiring.target, retiring.currency)}<br />{t.keep}</p>
      : goals ? <>
        {!goals.length && <p>{t.empty}</p>}
        {goals.map(goal => <section key={goal.id}>
          <header><div><strong>{goal.name}</strong>
            <small>{book.items.find(w => w.id === goal.walletId)?.name} · {goal.percent}%</small></div>
            <button title={t.retire} aria-label={t.retire + ': ' + goal.name}
              onClick={() => setRetiring(goal)}><Archive /></button></header>
          <progress aria-label={goal.name} max={100} value={goal.percent} />
          <p>{money(goal.saved, goal.currency)} / {money(goal.target, goal.currency)}</p>
          <small>{goal.percent === 100 ? t.reached : t.remaining + ': ' + money(goal.remaining, goal.currency)}</small>
        </section>)}
        {available.length ? <button className="primary" onClick={() => setDraft({
          id: crypto.randomUUID(), name: '', walletId: available[0].id, currency: available[0].currency, target: ''
        })}><Plus />{t.add}</button> : !goals.length && <p>{t.missing}</p>}
      </> : !error && <p role="status">{t.loading}</p>}
    {error && <p role="alert">{t[error]}</p>}
    {error === 'unavailable' || error === 'conflict' ?
      <button onClick={refresh}><RefreshCw />{t.refresh}</button> : (draft || retiring) && <>
        <button className="primary" disabled={busy || (!!draft && !valid)} onClick={submit}>
          {pending ? <RefreshCw /> : <Check />}{pending ? t.retry : retiring ? t.retire : t.save}
        </button>
        {!pending && <button disabled={busy} onClick={() => {
          setDraft(null); setRetiring(null); setError(null);
        }}>{t.cancel}</button>}
      </>}
  </dialog>;
}
