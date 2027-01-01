import { X } from 'lucide-react';
import type { WalletBook } from './access';
import type { spendingQuestion } from './intent.js';

export type Period = NonNullable<ReturnType<typeof spendingQuestion>>;
type CurrencyTotal = WalletBook['totals'][number];
export type Total = {
  currency: string;
  plan?: Pick<NonNullable<CurrencyTotal['plan']>, 'target'>;
  daily?: Pick<NonNullable<CurrencyTotal['daily']>,
    'state' | 'asOf' | 'coversWeek' | 'week' | 'spentToday' | 'average'> | null;
};

export function Spending({ locale, total, period, select, close }: {
  locale: 'uk' | 'en'; total: Total; period: Period;
  select: (period: Period) => void; close: () => void;
}) {
  const uk = locale === 'uk';
  const daily = total.daily;
  const week = period === 'week';
  const title = uk ? 'Витрати' : 'Spending';
  const dismiss = uk ? 'Закрити' : 'Close';
  const todayLabel = uk ? 'Сьогодні' : 'Today';
  const weekLabel = uk ? 'Попередні 7 днів' : 'Previous 7 days';
  const actual = week ? daily?.week : daily?.spentToday;
  const reference = week ? total.plan?.target : daily?.state === 'ready' ? daily.average : null;
  // Only relative bar widths use floats. Amount labels are the server's exact strings.
  const scale = Math.max(Number(actual ?? 0), Number(reference ?? 0));
  function bar(label: string, amount: string) {
    return <div className="spending-row">
      <div><span>{label}</span><strong>{amount.replace(/\B(?=(\d{3})+\.)/g, uk ? '\u00a0' : ',')
        .replace('.', uk ? ',' : '.')} {total.currency}</strong></div>
      <div aria-hidden="true"><div style={{ width: (scale ? Number(amount) / scale * 100 : 0) + '%' }} /></div>
    </div>;
  }
  return <aside className="spending" aria-label={title}>
    <header><strong>{title}</strong><small>{daily?.asOf} {daily && 'UTC'}</small>
      <button type="button" aria-label={dismiss} title={dismiss} onClick={close}><X /></button>
    </header>
    <div className="switch">
      <button aria-pressed={!week} onClick={() => select('today')}>{todayLabel}</button>
      <button aria-pressed={week} onClick={() => select('week')}>{weekLabel}</button>
    </div>
    <div role="status" aria-atomic="true">
      {!daily || !actual || daily.asOf !== new Date().toISOString().slice(0, 10)
        ? <p>{uk ? 'Оновіть гаманці для перегляду витрат.' : 'Refresh wallets to see spending.'}</p>
        : <>
          {bar(week ? weekLabel : todayLabel, actual)}
          {reference && bar(week ? uk ? 'Ціль' : 'Target' : uk ? 'У середньому за день' : 'Daily average', reference)}
          {week && !daily.coversWeek && <small>{uk ? 'Історія неповна.' : 'Partial history.'}</small>}
          {!week && !reference && <small>{uk ? 'Замало даних для середнього.' : 'Not enough history for an average.'}</small>}
        </>}
    </div>
  </aside>;
}
