import { useEffect, useRef, useState } from 'react';
import { Check, RefreshCw, X } from 'lucide-react';
import type { Projection, PurchaseOutcome, Session, WalletBook } from './access';
import { decimalInput, expenseIntent } from './intent.js';

export type ExpenseDraft = NonNullable<ReturnType<typeof expenseIntent>>;

const labels = {
  uk: {
    title: 'Витрата', close: 'Закрити', amount: 'Сума', wallet: 'Гаманець', primary: 'основний',
    before: 'Зараз', after: 'Після витрати', borrowed: 'З кредитних коштів', loading: 'Розрахунок…',
    own: 'Вистачає власних коштів.', credit: 'Частину або всю суму покриє кредит.',
    unknownLimit: 'Ліміт невідомий. Доступність кредиту не підтверджено.',
    overLimit: 'Сума перевищує кредитний ліміт.', insufficient: 'Недостатньо коштів.',
    unmatched: 'Виберіть гаманець у валюті витрати.', missing: 'Немає гаманця в цій валюті.',
    invalid: 'Введіть додатну суму до двох знаків після коми.', retry: 'Повторити розрахунок',
    name: 'Опис', category: 'Категорія', date: 'Дата', food: 'Їжа', transport: 'Транспорт', other: 'Інше',
    confirm: 'Підтвердити витрату', sending: 'Зберігаємо…', repeat: 'Повторити підтвердження',
    uncertain: 'Відповіді немає. Повторіть цей самий запит, щоб перевірити запис.',
    conflict: 'Це підтвердження вже використано. Перевірте баланс.',
    shortfall: 'Залишок змінився. Перевірте суму.', rejected: 'Перевірте дані витрати.'
  },
  en: {
    title: 'Expense', close: 'Close', amount: 'Amount', wallet: 'Wallet', primary: 'default',
    before: 'Now', after: 'After expense', borrowed: 'New borrowing', loading: 'Calculating…',
    own: 'Covered by your funds.', credit: 'Uses your credit line.',
    unknownLimit: 'Unknown limit. Available credit is not verified.',
    overLimit: 'Exceeds the credit limit.', insufficient: 'Insufficient funds.',
    unmatched: 'Choose a wallet in the expense currency.', missing: 'No wallet in this currency.',
    invalid: 'Enter a positive amount with up to two decimal places.', retry: 'Retry preview',
    name: 'Description', category: 'Category', date: 'Date', food: 'Food', transport: 'Transport', other: 'Other',
    confirm: 'Confirm expense', sending: 'Saving…', repeat: 'Retry confirmation',
    uncertain: 'No receipt yet. Retry the same request to check the purchase.',
    conflict: 'This confirmation was already used. Check your balance.',
    shortfall: 'The balance changed. Check the amount.', rejected: 'Check the expense details.'
  }
};

function today() {
  const now = new Date();
  return new Date(now.getTime() - now.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

function categoryFor(name: string) {
  if (/^(таксі|taxi)$/iu.test(name)) return 'expense.transport';
  if (/^(кава|coffee|обід|lunch|продукти|groceries)$/iu.test(name)) return 'expense.food';
  return 'expense.other';
}

export function Purchase({ locale, session, book, draft, close, onExpired, onSaved }: {
  locale: keyof typeof labels; session: Session; book: WalletBook; draft: ExpenseDraft;
  close: () => void; onExpired: () => void; onSaved: () => void;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const primary = book.items.find(item => item.id === book.defaultWalletId);
  const currency = draft.currency ?? primary?.currency ?? '';
  const candidates = book.items.filter(item => item.currency === currency);
  const [pending, setPending] = useState(() => session.pendingPurchase());
  const [wallet, setWallet] = useState(pending?.walletId ?? (primary?.currency === currency ? primary.id : ''));
  const [name, setName] = useState(draft.name);
  const [category, setCategory] = useState(pending?.categoryId ?? categoryFor(draft.name));
  const [date, setDate] = useState(() => pending?.date ?? today());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<Exclude<PurchaseOutcome, 'saved' | 'expired' | 'uncertain'> | null>(null);
  const locked = busy || !!pending || error === 'conflict';
  const [text, setText] = useState(draft.amount);
  const [retry, setRetry] = useState(0);
  const amount = decimalInput(text);
  const valid = amount && /[1-9]/.test(amount);
  const [result, setResult] = useState<Projection | 'unavailable' | null>(null);

  useEffect(() => { dialog.current?.showModal(); }, []);
  useEffect(() => {
    if (!wallet || !amount || !valid || pending) return;
    let current = true;
    const timer = setTimeout(async () => {
      const preview = await session.previewExpense(wallet, amount, currency);
      if (!current) return;
      if (preview === 'expired') onExpired();
      else setResult(preview);
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [wallet, text, amount, valid, currency, session, retry, onExpired, pending]);

  const merchant = name.trim().replace(/\s+/g, ' ');
  const preview = result && result !== 'unavailable' && result.state !== 'insufficient' ? result : null;
  const canSave = !!pending || (!!preview && !!merchant && !!date && !error);
  async function save() {
    if (!canSave || busy) return;
    setBusy(true);
    const response = await session.confirmPurchase(pending ?? {
      confirmationId: crypto.randomUUID(), walletId: wallet, currency, amount: preview!.amount,
      merchant, categoryId: category, date
    });
    if (!dialog.current) return;
    setBusy(false);
    if (response === 'expired') return onExpired();
    if (response === 'saved') return onSaved();
    setPending(session.pendingPurchase());
    if (response !== 'uncertain') setError(response);
    if (response === 'shortfall') {
      setResult(null);
      setRetry(n => n + 1);
    }
  }

  const money = (value: string) => (locale === 'uk' ? value.replace('.', ',') : value) + ' ' + currency;
  return <dialog className="wallet-editor purchase" ref={dialog} onClose={close} aria-labelledby="expense-title"
    onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="expense-title">{t.title}</h2>
      <button aria-label={t.close} disabled={busy} onClick={close}><X /></button></header>
    <fieldset disabled={locked} onChange={() => setError(null)}>
      <label>{t.name}<input autoComplete="off" maxLength={120} value={name}
        onChange={e => setName(e.target.value)} /></label>
      {candidates.length > 0 && <label className="source">{t.wallet}
        <select value={wallet} onChange={e => { setWallet(e.target.value); setResult(null); }}>
          {!wallet && <option value="">{t.unmatched}</option>}
          {candidates.map(item => <option key={item.id} value={item.id}>
            {item.name}{item.id === book.defaultWalletId ? ' · ' + t.primary : ''}
          </option>)}
        </select></label>}
      <label>{t.amount} · {currency}
        <input inputMode="decimal" autoComplete="off" value={text}
          onChange={e => { setText(e.target.value); setResult(null); }} /></label>
      <label>{t.category}
        <select value={category} onChange={e => setCategory(e.target.value)}>
          {(['food', 'transport', 'other'] as const).map(key =>
            <option key={key} value={'expense.' + key}>{t[key]}</option>)}
        </select></label>
      <label>{t.date}<input type="date" value={date} onChange={e => setDate(e.target.value)} /></label>
    </fieldset>
    <div role="status">
      {pending ? t.uncertain : !valid ? t.invalid : !wallet ? (candidates.length ? t.unmatched : t.missing)
        : !result ? t.loading : result === 'unavailable'
          ? <button onClick={() => { setRetry(n => n + 1); setResult(null); }}><RefreshCw />{t.retry}</button>
          : <>
            <p>{t.before}<span>{money(result.balanceBefore)}</span></p>
            <p>{t.after}<strong>{money(result.balanceAfter)}</strong></p>
            <p>{t.borrowed}<span>{money(result.additionalDebt)}</span></p>
            <span className={result.state === 'own' ? 'covered' : 'warning'}>{t[result.state]}</span>
          </>}
    </div>
    {error && <div role="alert">{t[error === 'invalid' ? 'rejected' : error]}</div>}
    <button className="primary" disabled={busy || !canSave} onClick={save}>
      {pending ? <RefreshCw /> : <Check />}{busy ? t.sending : pending ? t.repeat : t.confirm}
    </button>
  </dialog>;
}
