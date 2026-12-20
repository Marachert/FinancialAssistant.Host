import { useEffect, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { Bell, Camera, HandCoins, Mic, PiggyBank, Sparkles, X } from 'lucide-react';
import { Account } from './account';
import { paintPulse } from './pulse.js';
import './app.css';

const copy = {
  uk: {
    demo: 'Демо', savings: 'Накопичення', debts: 'Борги', alerts: 'Сповіщення',
    modes: ['Вільні кошти', 'Усі кошти', 'Чистий капітал'],
    next: 'Змінити показник', today: 'Можна сьогодні', score: 'Рейтинг',
    wallet: 'Гаманці', tip: 'Оренда через 3 дні. Суму вже враховано в бюджеті.',
    prompt: 'Запитайте Pulso…', close: 'Закрити', language: 'Switch to English',
    details: {
      savings: 'Резерв: 20 000 ₴ · Депозит: 20 000 ₴',
      debts: 'Мені винні 2 000 ₴. Борг за кредитною карткою: 7 500 ₴.',
      today: 'План на день: 2 000 ₴. Витрачено 760 ₴.',
      score: 'Дисципліна: 574 / 700 · Стійкість: 208 / 300',
      wallet: 'Основна картка: 36 250 ₴ · Готівка: 12 000 ₴. На початку місяця було 60 000 ₴.'
    }
  },
  en: {
    demo: 'Demo', savings: 'Savings', debts: 'Debts', alerts: 'Notifications',
    modes: ['Available funds', 'Total funds', 'Net worth'],
    next: 'Change metric', today: 'Left today', score: 'Score',
    wallet: 'Wallets', tip: 'Rent is due in 3 days. Your budget already accounts for it.',
    prompt: 'Ask Pulso…', close: 'Close', language: 'Перейти на українську',
    details: {
      savings: 'Reserve: ₴20,000 · Deposit: ₴20,000',
      debts: 'Others owe you ₴2,000. Credit card debt: ₴7,500.',
      today: 'Daily plan: ₴2,000. Spent: ₴760.',
      score: 'Discipline: 574 / 700 · Resilience: 208 / 300',
      wallet: 'Main card: ₴36,250 · Cash: ₴12,000. Starting funds this month: ₴60,000.'
    }
  }
};

type Panel = keyof typeof copy.uk.details | 'alerts';
const sample = { amounts: [48250, 88250, 82750], ratios: [0.804, 0.782, 0.62] };

function App() {
  const [locale, setLocale] = useState<'uk' | 'en'>(() => {
    try { return localStorage.getItem('pulso.locale') === 'en' ? 'en' : 'uk'; }
    catch { return 'uk'; }
  });
  const secure = location.protocol === 'https:';
  const [demo, setDemo] = useState(!secure);
  const t = copy[locale];
  useEffect(() => {
    document.documentElement.lang = locale;
    try { localStorage.setItem('pulso.locale', locale); } catch { /* Private browsing */ }
  }, [locale]);

  return <main>
    <header>
      <strong>Pulso {demo && <small>{t.demo}</small>}</strong>
      {demo && secure && <button onClick={() => setDemo(false)}>{locale === 'uk' ? 'Увійти' : 'Sign in'}</button>}
      <button aria-label={t.language} onClick={() => setLocale(locale === 'uk' ? 'en' : 'uk')}>{locale === 'uk' ? 'EN' : 'UA'}</button>
    </header>
    {demo ? <Demo locale={locale} /> : <Account locale={locale} openDemo={() => setDemo(true)} />}
  </main>;
}

function Demo({ locale }: { locale: keyof typeof copy }) {
  const [mode, setMode] = useState(0);
  const [panel, setPanel] = useState<Panel>('alerts');
  const dialog = useRef<HTMLDialogElement>(null);
  const canvas = useRef<HTMLCanvasElement>(null);
  const t = copy[locale];
  const money = new Intl.NumberFormat(locale === 'uk' ? 'uk-UA' : 'en-US',
    { style: 'currency', currency: 'UAH', currencyDisplay: 'narrowSymbol', maximumFractionDigits: 0 });

  useEffect(() => paintPulse(canvas.current!, sample.ratios), []);

  function show(key: Panel) {
    setPanel(key);
    if (!dialog.current?.open) dialog.current?.showModal();
  }

  return <>
    <nav>
      <button onClick={() => show('savings')}><PiggyBank />{t.savings}</button>
      <button onClick={() => show('debts')}><HandCoins />{t.debts}</button>
      <button aria-label={t.alerts} onClick={() => show('alerts')}><Bell /></button>
    </nav>
    <section className="graph">
      <canvas ref={canvas} aria-hidden="true" onClick={e => {
        const b = e.currentTarget.getBoundingClientRect();
        const r = 2 * Math.hypot(e.clientX - b.left - b.width / 2, e.clientY - b.top - b.height / 2) / b.width;
        if (r <= 0.95) show(r > 0.81 ? 'wallet' : r > 0.67 ? 'score' : 'today');
      }} />
      <button className="center" onClick={() => setMode((mode + 1) % 3)} title={t.next}>
        <span aria-live="polite">{t.modes[mode]}<b>{money.format(sample.amounts[mode])}</b></span>
        <span className="dots" aria-hidden="true">{sample.amounts.map((v, i) => <i key={v} className={mode === i ? 'on' : ''} />)}</span>
      </button>
    </section>
    <div className="metrics">
      <button onClick={() => show('today')}><span>{t.today}</span><b>{money.format(1240)}</b></button>
      <button onClick={() => show('score')}><span>{t.score}</span><b>782 <small>/ 1000</small></b></button>
    </div>
    <button className="tip" onClick={() => show('alerts')}><Sparkles />{t.tip}</button>
    <div className="composer" aria-disabled="true"><Camera /><span>{t.prompt}</span><Mic /></div>
    <dialog ref={dialog} aria-labelledby="heading">
      <header><h2 id="heading">{t[panel]}</h2><button aria-label={t.close} onClick={() => dialog.current?.close()}><X /></button></header>
      <p>{panel === 'alerts' ? t.tip : t.details[panel]}</p>
      {panel !== 'wallet' && <button onClick={() => setPanel('wallet')}>{t.wallet}</button>}
    </dialog>
  </>;
}

createRoot(document.getElementById('root')!).render(<App />);
