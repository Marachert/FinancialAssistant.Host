import { useEffect, useRef, useState } from 'react';
import { Check, RefreshCw, X } from 'lucide-react';
import type { Projection, EntryOutcome, Session, WalletBook } from './access';
import { decimalInput, entryIntent } from './intent.js';

export type EntryDraft = NonNullable<ReturnType<typeof entryIntent>>;

export const entryLabels = {
  uk: {
    salary: 'Зарплата', bonus: 'Бонус', repaid: 'Погашення боргу',
    income: { title: 'Дохід', after: 'Після зарахування', confirm: 'Підтвердити дохід',
      unmatched: 'Виберіть гаманець у валюті доходу.', rejected: 'Перевірте дані доходу.',
      shortfall: 'Сума перевищує ліміт гаманця.' },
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
    salary: 'Salary', bonus: 'Bonus', repaid: 'Debt repaid',
    income: { title: 'Income', after: 'After income', confirm: 'Confirm income',
      unmatched: 'Choose a wallet in the income currency.', rejected: 'Check the income details.',
      shortfall: 'Amount exceeds the wallet limit.' },
    title: 'Expense', close: 'Close', amount: 'Amount', wallet: 'Wallet', primary: 'default',
    before: 'Now', after: 'After expense', borrowed: 'New borrowing', loading: 'Calculating…',
    own: 'Covered by your funds.', credit: 'Uses your credit line.',
    unknownLimit: 'Unknown limit. Available credit is not verified.',
    overLimit: 'Exceeds the credit limit.', insufficient: 'Insufficient funds.',
    unmatched: 'Choose a wallet in the expense currency.', missing: 'No wallet in this currency.',
    invalid: 'Enter a positive amount with up to two decimal places.', retry: 'Retry preview',
    name: 'Description', category: 'Category', date: 'Date', food: 'Food', transport: 'Transport', other: 'Other',
    confirm: 'Confirm expense', sending: 'Saving…', repeat: 'Retry confirmation',
    uncertain: 'No receipt yet. Retry the same request to check the entry.',
    conflict: 'This confirmation was already used. Check your balance.',
    shortfall: 'The balance changed. Check the amount.', rejected: 'Check the expense details.'
  }
};

function today() {
  const now = new Date();
  return new Date(now.getTime() - now.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

function categoryFor({ kind, name }: EntryDraft) {
  if (kind === 'income') {
    if (/^(зарплата|salary)$/iu.test(name)) return 'income.salary';
    if (/^(бонус|премія|bonus)$/iu.test(name)) return 'income.bonus';
    return 'income.other';
  }
  if (/^(таксі|taxi)$/iu.test(name)) return 'expense.transport';
  if (/^(кава|coffee|обід|lunch|продукти|groceries)$/iu.test(name)) return 'expense.food';
  return 'expense.other';
}

export function Entry({ locale, session, book, draft, close, onExpired, onSaved }: {
  locale: keyof typeof entryLabels; session: Session; book: WalletBook; draft: EntryDraft;
  close: () => void; onExpired: () => void; onSaved: () => void;
}) {
  const income = draft.kind === 'income';
  const t = income ? { ...entryLabels[locale], ...entryLabels[locale].income } : entryLabels[locale];
  const categories = income ? ['salary', 'bonus', 'other'] as const : ['food', 'transport', 'other'] as const;
  const dialog = useRef<HTMLDialogElement>(null);
  const primary = book.items.find(item => item.id === book.defaultWalletId);
  const currency = draft.currency ?? primary?.currency ?? '';
  const candidates = book.items.filter(item => item.currency === currency);
  const [pending, setPending] = useState(() => {
    const order = session.pendingEntry();
    return order?.kind === 'transfer' || order?.kind === 'loan' ? null : order;
  });
  const [wallet, setWallet] = useState(pending?.walletId ?? (primary?.currency === currency ? primary.id : ''));
  const [name, setName] = useState(draft.name);
  const [category, setCategory] = useState(pending?.categoryId ?? categoryFor(draft));
  const [date, setDate] = useState(() => pending?.date ?? today());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<Exclude<EntryOutcome, 'saved' | 'expired' | 'uncertain'> | null>(null);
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
      const preview = await session.previewEntry(draft.kind, wallet, amount, currency);
      if (!current) return;
      if (preview === 'expired') onExpired();
      else setResult(preview);
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [draft.kind, wallet, text, amount, valid, currency, session, retry, onExpired, pending]);

  const merchant = name.trim().replace(/\s+/g, ' ');
  const preview = result && result !== 'unavailable' && result.state !== 'insufficient' ? result : null;
  const canSave = !!pending || (!!preview && !!merchant && !!date && !error);
  async function save() {
    if (!canSave || busy) return;
    setBusy(true);
    const response = await session.confirmEntry(pending ?? {
      kind: draft.kind, confirmationId: crypto.randomUUID(), walletId: wallet, currency, amount: preview!.amount,
      merchant, categoryId: category, date
    });
    if (!dialog.current) return;
    setBusy(false);
    if (response === 'expired') return onExpired();
    if (response === 'saved') return onSaved();
    const order = session.pendingEntry();
    if (order?.kind !== 'transfer' && order?.kind !== 'loan') setPending(order);
    if (response !== 'uncertain') setError(response);
    if (response === 'shortfall') {
      setResult(null);
      setRetry(n => n + 1);
    }
  }

  const money = (value: string) => (locale === 'uk' ? value.replace('.', ',') : value) + ' ' + currency;
  return <dialog className="wallet-editor purchase" ref={dialog} onClose={close} aria-labelledby="entry-title"
    onCancel={event => { if (busy) event.preventDefault(); }}>
    <header><h2 id="entry-title">{t.title}</h2>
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
          {categories.map(key =>
            <option key={key} value={draft.kind + '.' + key}>{t[key]}</option>)}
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
            {result.state === 'income'
              ? <p>{t.repaid}<span>{money(result.debtRepaid)}</span></p>
              : <>
                <p>{t.borrowed}<span>{money(result.additionalDebt)}</span></p>
                <span className={result.state === 'own' ? 'covered' : 'warning'}>{t[result.state]}</span>
              </>}
          </>}
    </div>
    {error && <div role="alert">{t[error === 'invalid' ? 'rejected' : error]}</div>}
    <button className="primary" disabled={busy || !canSave} onClick={save}>
      {pending ? <RefreshCw /> : <Check />}{busy ? t.sending : pending ? t.repeat : t.confirm}
    </button>
  </dialog>;
}
