import { useEffect, useRef, useState } from 'react';
import { RefreshCw, X } from 'lucide-react';
import type { Projection, Session, WalletBook } from './access';
import { decimalInput, expenseIntent } from './intent.js';

export type ExpenseDraft = NonNullable<ReturnType<typeof expenseIntent>>;

const labels = {
  uk: {
    title: 'Попередній розрахунок', close: 'Закрити', amount: 'Сума', wallet: 'Гаманець', primary: 'основний',
    before: 'Зараз', after: 'Після витрати', borrowed: 'З кредитних коштів', loading: 'Розрахунок…',
    own: 'Вистачає власних коштів.', credit: 'Частину або всю суму покриє кредит.',
    unknownLimit: 'Ліміт невідомий. Доступність кредиту не підтверджено.',
    overLimit: 'Сума перевищує кредитний ліміт.', insufficient: 'Недостатньо коштів.',
    unmatched: 'Виберіть гаманець у валюті витрати.', missing: 'Немає гаманця в цій валюті.',
    invalid: 'Введіть додатну суму до двох знаків після коми.', retry: 'Повторити розрахунок',
    note: 'Витрату не записано. Баланс не змінено.'
  },
  en: {
    title: 'Expense preview', close: 'Close', amount: 'Amount', wallet: 'Wallet', primary: 'default',
    before: 'Now', after: 'After expense', borrowed: 'New borrowing', loading: 'Calculating…',
    own: 'Covered by your funds.', credit: 'Uses your credit line.',
    unknownLimit: 'Unknown limit. Available credit is not verified.',
    overLimit: 'Exceeds the credit limit.', insufficient: 'Insufficient funds.',
    unmatched: 'Choose a wallet in the expense currency.', missing: 'No wallet in this currency.',
    invalid: 'Enter a positive amount with up to two decimal places.', retry: 'Retry preview',
    note: 'Expense not recorded. Balance unchanged.'
  }
};

export function Purchase({ locale, session, book, draft, close, onExpired }: {
  locale: keyof typeof labels; session: Session; book: WalletBook; draft: ExpenseDraft;
  close: () => void; onExpired: () => void;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const primary = book.items.find(item => item.id === book.defaultWalletId);
  const currency = draft.currency ?? primary?.currency ?? '';
  const candidates = book.items.filter(item => item.currency === currency);
  const [wallet, setWallet] = useState(primary?.currency === currency ? primary.id : '');
  const [text, setText] = useState(draft.amount);
  const [retry, setRetry] = useState(0);
  const amount = decimalInput(text);
  const valid = amount && /[1-9]/.test(amount);
  const [result, setResult] = useState<Projection | 'unavailable' | null>(null);

  useEffect(() => { dialog.current?.showModal(); }, []);
  useEffect(() => {
    if (!wallet || !amount || !valid) return;
    let current = true;
    const timer = setTimeout(async () => {
      const preview = await session.previewExpense(wallet, amount, currency);
      if (!current) return;
      if (preview === 'expired') onExpired();
      else setResult(preview);
    }, 250);
    return () => { current = false; clearTimeout(timer); };
  }, [wallet, text, amount, valid, currency, session, retry, onExpired]);

  const money = (value: string) => (locale === 'uk' ? value.replace('.', ',') : value) + ' ' + currency;
  return <dialog className="wallet-editor purchase" ref={dialog} onClose={close} aria-labelledby="expense-title">
    <header><h2 id="expense-title">{t.title}</h2>
      <button aria-label={t.close} onClick={close}><X /></button></header>
    <h3>{draft.name}</h3>
    <fieldset>
      <label>{t.amount} · {currency}
        <input inputMode="decimal" autoComplete="off" value={text}
          onChange={e => { setText(e.target.value); setResult(null); }} /></label>
      {candidates.length > 0 && <label>{t.wallet}
        <select value={wallet} onChange={e => { setWallet(e.target.value); setResult(null); }}>
          {!wallet && <option value="">{t.unmatched}</option>}
          {candidates.map(item => <option key={item.id} value={item.id}>
            {item.name}{item.id === book.defaultWalletId ? ' · ' + t.primary : ''}
          </option>)}
        </select></label>}
    </fieldset>
    <div role="status">
      {!valid ? t.invalid : !wallet ? (candidates.length ? t.unmatched : t.missing)
        : !result ? t.loading : result === 'unavailable'
          ? <button onClick={() => { setRetry(n => n + 1); setResult(null); }}><RefreshCw />{t.retry}</button>
          : <>
            <p>{t.before}<span>{money(result.balanceBefore)}</span></p>
            <p>{t.after}<strong>{money(result.balanceAfter)}</strong></p>
            <p>{t.borrowed}<span>{money(result.additionalDebt)}</span></p>
            <span className={result.state === 'own' ? 'covered' : 'warning'}>{t[result.state]}</span>
          </>}
    </div>
    <small>{t.note}</small>
  </dialog>;
}
