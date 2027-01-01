import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Banknote, CalendarClock, HandCoins, PiggyBank, Check, CreditCard, LogOut, Plus, RefreshCw, Star, Wallet, X } from 'lucide-react';
import type { Session, WalletBook, WalletDraft, WalletResult } from './access';
import { Pulse } from './pulse-view';
import { Composer } from './composer';
import { Entry, type EntryDraft } from './purchase';
import { Transfer, type TransferDraft } from './transfer';
import { Reminder } from './reminder';
import { Discipline } from './discipline';
import { Bills } from './bills';
import { Savings } from './savings';
import { Loans, type LoanDraft } from './loans';
import { decimalInput } from './intent.js';

const labels = {
  uk: {
    title: 'Гаманці', logout: 'Вийти', add: 'Додати гаманець', first: 'Перший гаманець стане основним.',
    primary: 'Основний', select: 'Зробити основним', own: 'Власні кошти', debt: 'Кредитний борг',
    net: 'Баланс', next: 'Змінити показник', unused: 'Доступний кредит', cash: 'Готівка', debit: 'Дебетова', credit: 'Кредитна',
    name: 'Назва', balance: 'Залишок', currency: 'Валюта', limit: 'Кредитний ліміт (необов’язково)',
    negative: 'Борг', positive: 'Власні кошти', save: 'Підтвердити', cancel: 'Скасувати',
    loading: 'Зачекайте…', retry: 'Повторити', refresh: 'Оновити',
    invalid: 'Перевірте назву й суми. До двох цифр після коми. Мінус лише для кредитної картки.',
    uncertain: 'Не вдалося підтвердити збереження. Повторіть запит або оновіть список.',
    savings: 'Накопичення', debts: 'Борги', loanSaved: 'Запис збережено.', loanPending: 'Перевірити позику',
    transferSaved: 'Переказ записано.', transferPending: 'Перевірити переказ',
    incomeSaved: 'Дохід збережено.', incomePending: 'Перевірити дохід',
    saved: 'Витрату збережено.', pending: 'Перевірити витрату', unavailable: 'Не вдалося завантажити гаманці.'
  },
  en: {
    title: 'Wallets', logout: 'Sign out', add: 'Add wallet', first: 'Your first wallet will be the default.',
    primary: 'Default', select: 'Set as default', own: 'Own funds', debt: 'Credit debt',
    net: 'Balance', next: 'Change metric', unused: 'Available credit', cash: 'Cash', debit: 'Debit', credit: 'Credit',
    name: 'Name', balance: 'Balance', currency: 'Currency', limit: 'Credit limit (optional)',
    negative: 'Debt', positive: 'Own funds', save: 'Confirm', cancel: 'Cancel',
    loading: 'Please wait…', retry: 'Retry', refresh: 'Refresh',
    invalid: 'Check the name and amounts. Use up to two decimal places. Only credit cards can be negative.',
    uncertain: 'Save not confirmed. Retry the request or refresh the list.',
    savings: 'Savings', debts: 'Debts', loanSaved: 'Record saved.', loanPending: 'Check loan',
    transferSaved: 'Transfer recorded.', transferPending: 'Check transfer',
    incomeSaved: 'Income saved.', incomePending: 'Check income',
    saved: 'Expense saved.', pending: 'Check expense', unavailable: 'Could not load wallets.'
  }
};

type Locale = keyof typeof labels;
type Proposal = Pick<WalletDraft, 'kind' | 'currency' | 'balance'>;
type Failure = Exclude<WalletResult, WalletBook | 'expired'>;
const kinds = ['cash', 'debit', 'credit'] as const;

function money(value: string, locale: Locale) {
  // Format the server's fixed decimals without converting amounts to floats.
  const [whole, fraction] = value.split('.');
  const grouped = whole.replace(/\B(?=(\d{3})+(?!\d))/g, locale === 'uk' ? '\u00a0' : ',');
  return grouped + (locale === 'uk' ? ',' : '.') + fraction;
}

function DailyReference({ total, locale }: { total: WalletBook['totals'][number]; locale: Locale }) {
  const d = total.daily;
  if (!d) return null;
  const uk = locale === 'uk';
  const value = (amount: string) => money(amount, locale) + ' ' + total.currency;
  const ready = d.state === 'ready' && d.average !== null && d.remaining !== null;
  return <details className="daily">
    <summary>
      <span>{uk ? 'Денний орієнтир' : 'Daily reference'}<small>{d.asOf} · UTC</small></span>
      <strong>{ready ? value(d.remaining) : uk ? 'Замало даних' : 'Not enough data'}</strong>
    </summary>
    {!ready && <p>{!d.coversWeek
      ? uk ? 'Потрібна історія покупок щонайменше за тиждень.' : 'At least a week of purchase history is needed.'
      : uk ? 'За попередні 7 днів потрібні покупки у 3 різні дні.' : 'Purchases on 3 different days in the previous 7 days are needed.'}</p>}
    <dl>
      <dt>{uk ? 'За попередні 7 днів' : 'Previous 7 days'}</dt><dd>{value(d.week)}</dd>
      {ready && <><dt>{uk ? 'У середньому за день' : 'Daily average'}</dt><dd>{value(d.average)}</dd></>}
      <dt>{uk ? 'Витрачено за день' : 'Spent on this date'}</dt><dd>{value(d.spentToday)}</dd>
      <dt>{uk ? 'Баланс' : 'Balance'}</dt><dd>{value(total.netBalance)}</dd>
      <dt>{uk ? 'На цілі' : 'Saved for goals'}</dt><dd>{value(d.saved)}</dd>
      <dt>{uk ? 'Позичено в інших' : 'Borrowed from others'}</dt><dd>{value(d.borrowed)}</dd>
      {d.committed != null && <><dt>{uk ? 'Планові платежі' : 'Planned bills'}</dt><dd>{value(d.committed)}</dd></>}
      <dt>{uk ? 'Вільний залишок' : 'Available funds'}</dt><dd>{value(d.available)}</dd>
    </dl>
    {ready && <p>{uk ? 'Від середнього віднімаємо витрати за день. Орієнтир не перевищує вільний залишок після накопичень, боргів і планових платежів.'
      : 'We subtract spending on this date from the daily average and cap the result at available funds after savings, debt and planned bills.'}</p>}
    <p>{uk ? 'Це не ліміт. Майбутні доходи й невнесені платежі не враховано.' : 'This is not a limit. Future income and unlisted bills are not included.'}</p>
  </details>;
}

function Balance({ total, locale }: {
  total: WalletBook['totals'][number]; locale: Locale;
}) {
  const [mode, setMode] = useState(0);
  const t = labels[locale];
  const labelsByRing = [t.net, t.own, t.debt];
  const amounts = [total.netBalance, total.ownFunds, total.creditDebt];
  // Only arc lengths use floating point. All displayed values come from the server.
  const magnitudes = amounts.map(value => Math.abs(Number(value)));
  const scale = Math.max(...magnitudes);
  const ratios = magnitudes.map(value => scale > 0 ? value / scale : 0);

  return <>
    <Pulse negative={total.netBalance.startsWith('-')} ratios={ratios} mode={mode} label={labelsByRing[mode]}
      amount={money(amounts[mode], locale)} currency={total.currency}
      next={t.next} onMode={setMode} onRing={setMode} />
    <div className="wallet-summary">
      {[1, 2].map(index => <button key={index} aria-pressed={mode === index}
        onClick={() => setMode(mode === index ? 0 : index)}>
        <small>{labelsByRing[index]}</small>
        <b className={amounts[index].length > 11 ? 'long-amount' : undefined}>{money(amounts[index], locale)}</b>
      </button>)}
    </div>
  </>;
}

function Editor({ locale, initial, busy, failure, close, save }: {
  locale: Locale; initial: WalletDraft; busy: boolean; failure: Failure | null;
  close: () => void; save: (draft: WalletDraft) => void;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const [draft, setDraft] = useState(initial);
  const [invalid, setInvalid] = useState(false);
  const credit = draft.kind === 'credit';
  const negative = /^[-−]/.test(draft.balance.trim());
  const retry = failure === 'uncertain';

  useEffect(() => { dialog.current?.showModal(); }, []);

  function submit(event: FormEvent) {
    event.preventDefault();
    const balance = decimalInput(draft.balance, credit);
    const creditLimit = credit && draft.creditLimit?.trim() ? decimalInput(draft.creditLimit) : undefined;
    const name = draft.name.trim() || t[draft.kind];
    if (!balance || creditLimit === null) {
      setInvalid(true);
      return;
    }
    setInvalid(false);
    save({ ...draft, name, balance, creditLimit });
  }

  return <dialog ref={dialog} className="wallet-editor" aria-labelledby="add-title"
    onCancel={event => { event.preventDefault(); if (!busy) close(); }}>
    <header><h2 id="add-title">{t.add}</h2>
      <button disabled={busy} aria-label={t.cancel} onClick={close}><X /></button></header>
    <form onSubmit={submit} autoComplete="off">
      <fieldset disabled={busy || retry}>
        <div className="switch">{kinds.map(kind =>
          <button type="button" key={kind} aria-pressed={kind === draft.kind}
            onClick={() => setDraft({ ...draft, kind })}>{t[kind]}</button>)}</div>
        <label>{t.name}<input value={draft.name} placeholder={t[draft.kind]} maxLength={64}
          onChange={e => setDraft({ ...draft, name: e.target.value })} /></label>
        <div className="amount-fields">
          <label>{t.balance}<input required inputMode="decimal" placeholder="0.00" value={draft.balance}
            onChange={e => setDraft({ ...draft, balance: e.target.value })} /></label>
          <label>{t.currency}<select value={draft.currency}
            onChange={e => setDraft({ ...draft, currency: e.target.value })}>
            {['UAH', 'USD', 'EUR', 'GBP'].map(code => <option key={code}>{code}</option>)}
          </select></label>
        </div>
        {credit && <>
          <div className="switch">{[false, true].map(debt =>
            <button type="button" key={String(debt)} aria-pressed={debt === negative}
              onClick={() => setDraft({ ...draft, balance: (debt ? '-' : '') + draft.balance.trim().replace(/^[-−]/, '') })}>
              {debt ? t.negative : t.positive}</button>)}</div>
          <label>{t.limit}<input inputMode="decimal" value={draft.creditLimit ?? ''}
            onChange={e => setDraft({ ...draft, creditLimit: e.target.value })} /></label>
        </>}
      </fieldset>
      {(invalid || failure) && <p role="alert">{t[invalid ? 'invalid' : failure!]}</p>}
      <button className="primary" disabled={busy} type="submit"><Check />
        {busy ? t.loading : retry ? t.retry : t.save}</button>
    </form>
  </dialog>;
}

export function Wallets({ locale, session, logout, onExpired }: {
  locale: Locale; session: Session; logout: () => void; onExpired: () => void;
}) {
  const t = labels[locale];
  const [book, setBook] = useState<WalletBook | null>(null);
  const [entry, setEntry] = useState<EntryDraft | TransferDraft | LoanDraft | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [planning, setPlanning] = useState(false);
  const [savings, setSavings] = useState(false);
  const [debts, setDebts] = useState(false);
  const [saved, setSaved] = useState<EntryDraft['kind'] | 'transfer' | 'loan' | null>(null);
  const pending = session.pendingEntry();
  const [draft, setDraft] = useState<WalletDraft | null>(null);
  const [failure, setFailure] = useState<Failure | null>(null);
  const [busy, setBusy] = useState(true);
  const version = useRef(0);

  async function update(change?: WalletDraft | { id: string }) {
    const current = ++version.current;
    setBusy(true);
    const result = await session.wallets(change);
    if (current !== version.current) return;
    if (result === 'expired') return onExpired();
    setBusy(false);
    if (typeof result === 'string') {
      setFailure(result);
      return;
    }
    setFailure(null);
    if (change) setSelected('currency' in change ? change.currency : null);
    setBook(result);
    setDraft(null);
  }

  useEffect(() => {
    void update();
    return () => { version.current++; };
  }, [session]);

  function open(initial: Proposal = { kind: 'cash', currency: 'UAH', balance: '' }) {
    setSaved(null);
    setDraft({ ...initial, id: crypto.randomUUID(), name: '' });
  }

  const primaryCurrency = book?.items.find(item => item.id === book.defaultWalletId)?.currency;
  const currency = book?.totals.find(total => total.currency === selected)?.currency
    ?? primaryCurrency ?? book?.totals[0]?.currency;
  const ready = !!book && !busy && (!failure || !!draft);
  const review = book && {
    locale, session, book, onExpired,
    close: () => { setDebts(false); setEntry(null); if (session.pendingEntry()) void update(); },
    onSaved: () => { setDebts(false); setEntry(null); setSaved(entry?.kind ?? 'loan'); setBook(null); void update(); }
  };
  return <>
    <section className="wallets">
      <header><h1>{t.title}</h1>
        <button title={t.refresh} aria-label={t.refresh} disabled={busy} onClick={() => update()}><RefreshCw /></button>
        {book?.reminder && <Reminder locale={locale} session={session} state={book.reminder}
          disabled={!ready || !!pending} refresh={() => update()} onExpired={onExpired}
          hasBills={book.totals.some(t => t.bills?.some(bill => bill.due <= book.reminder!.asOf))} />}
        <button onClick={logout} aria-label={t.logout} title={t.logout}><LogOut /></button>
      </header>
      <div className="wallet-tools">
        <button disabled={!ready || !!pending} onClick={() => { setSaved(null); setSavings(true); }}>
          <PiggyBank />{t.savings}</button>
        <button className="debts" disabled={!ready || !book?.items.length || !!pending}
          onClick={() => { setSaved(null); setDebts(true); }}><HandCoins />{t.debts}</button>
      </div>
      {saved && <p role="status">{saved === 'loan' ? t.loanSaved : saved === 'transfer' ? t.transferSaved : saved === 'income' ? t.incomeSaved : t.saved}</p>}
      {pending && !entry && <button disabled={!book} onClick={() =>
        setEntry(pending.kind === 'loan' ? { ...pending, counterparty: pending.counterparty ?? '' }
          : pending.kind === 'transfer' ? pending :
          { kind: pending.kind, name: pending.merchant, currency: pending.currency, amount: pending.amount })}>
        <RefreshCw />{pending.kind === 'loan' ? t.loanPending : pending.kind === 'transfer' ? t.transferPending : pending.kind === 'income' ? t.incomePending : t.pending}</button>}
      {!draft && busy && <small role="status">{t.loading}</small>}
      {!draft && failure && <div role="alert">{t[failure]}
        <button onClick={() => update()} disabled={busy}><RefreshCw />{t.refresh}</button></div>}
      {!failure && book?.items.length === 0 && <div className="empty-wallet">
        <Wallet /><p>{t.first}</p></div>}
      {book && book.totals.length > 1 && <div className="switch" role="group" aria-label={t.currency}>
        {book.totals.map(total => <button key={total.currency} aria-pressed={currency === total.currency}
          onClick={() => setSelected(total.currency)}>{total.currency}</button>)}
      </div>}
      {book?.totals.filter(total => total.currency === currency).map(total => <section key={total.currency} className="currency-group">
        <Balance total={total} locale={locale} />
        {!busy && !failure && !pending && <DailyReference total={total} locale={locale} />}
        {total.plan && !pending && !failure && !busy && <Discipline locale={locale} plan={total.plan}
          total={total} session={session} onExpired={onExpired} refresh={() => { setSaved(null); void update(); }} />}
        {total.bills && !pending && <button className="bill-list" disabled={!ready}
          onClick={() => { setSaved(null); setPlanning(true); }}>
          <CalendarClock />{locale === 'uk' ? 'Планові платежі' : 'Planned bills'}
          {total.bills.length > 0 && <small>{total.bills[0].due}</small>}
        </button>}
        {planning && total.bills && <Bills locale={locale} currency={total.currency} bills={total.bills}
          session={session} onExpired={onExpired} close={refresh => { setPlanning(false); if (refresh) void update(); }} />}
        {book.items.filter(item => item.currency === total.currency).map(item => {
          const primary = item.id === book.defaultWalletId;
          const action = primary ? t.primary : t.select;
          return <div className="wallet-row" key={item.id}>
            {item.kind === 'cash' ? <Banknote /> : <CreditCard />}
            <div><span>{item.name}</span><small>{t[item.kind]}{primary && ' · ' + t.primary}</small></div>
            <div className="wallet-value">{money(item.balance, locale)}
              {item.unusedCredit != null && <small>{t.unused}: {money(item.unusedCredit, locale)}</small>}</div>
            <button disabled={!ready || primary} aria-pressed={primary} title={action}
              aria-label={action + ': ' + item.name} onClick={() => update({ id: item.id })}><Star /></button>
          </div>;
        })}
      </section>)}
      <button className="primary" disabled={!ready} onClick={() => open()}><Plus />{t.add}</button>
      {draft && <Editor locale={locale} initial={draft} busy={busy} failure={failure} save={update}
        close={() => {
          setDraft(null);
          setFailure(null);
          if (failure === 'uncertain') void update();
        }} />}
    </section>
    {savings && book && <Savings locale={locale} session={session} book={book}
      close={changed => { setSavings(false); if (changed) void update(); }} onExpired={onExpired} />}
    {review && (debts || entry?.kind === 'loan') &&
      <Loans {...review} draft={entry?.kind === 'loan' ? entry : null} />}
    {review && entry && entry.kind !== 'loan' && (entry.kind === 'transfer'
      ? <Transfer {...review} draft={entry} />
      : <Entry {...review} draft={entry} />)}
    <Composer locale={locale} session={session} wallets={ready ? book?.items : undefined}
      total={ready && !pending ? book?.totals.find(item => item.currency === currency) : undefined}
      onWallet={ready ? open : undefined} onEntry={ready && book?.items.length && !pending
        ? draft => { setSaved(null); setEntry(draft); } : undefined} />
  </>;
}
