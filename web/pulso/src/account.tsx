import { useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowRight, Eye, EyeOff, LogOut, Play, RefreshCw } from 'lucide-react';
import { authenticate, type Operation, type Problem, type Session } from './access';
import { Wallets } from './wallets';
import { ReceiptPicker } from './receipt';

const labels = {
  uk: {
    'sign-in': 'Увійти', register: 'Створити акаунт', email: 'Електронна пошта', password: 'Пароль',
    rules: '12–128 символів, велика й мала літери, цифра та спеціальний знак.',
    demo: 'Відкрити демо', show: 'Показати пароль', hide: 'Приховати пароль',
    pending: 'Зачекайте…', retry: 'Перевірити знову', logout: 'Вийти',
    reconnect: 'Не вдалося перевірити сеанс. Дані приховано. Запис очікує перевірки.',
    discard: 'Після виходу або перезавантаження вкладки перевірте баланс перед повторним введенням.',
    invalid: 'Перевірте пошту й пароль.', conflict: 'Не вдалося створити акаунт. Спробуйте увійти.',
    limited: 'Забагато спроб. Повторіть пізніше.', unavailable: 'Не вдалося перевірити вхід. Спробуйте ще раз.',
    expired: 'Сеанс завершено. Увійдіть знову.', localOnly: 'Ви вийшли на цьому пристрої. Сервер не підтвердив вихід.'
  },
  en: {
    'sign-in': 'Sign in', register: 'Create account', email: 'Email', password: 'Password',
    rules: '12–128 characters, including uppercase and lowercase letters, a number and a symbol.',
    demo: 'Open demo', show: 'Show password', hide: 'Hide password',
    pending: 'Please wait…', retry: 'Check again', logout: 'Sign out',
    reconnect: 'Session check unavailable. Data is hidden and an entry is waiting for review.',
    discard: 'After signing out or reloading this tab, check your balance before entering it again.',
    invalid: 'Check your email and password.', conflict: 'Could not create the account. Try signing in.',
    limited: 'Too many attempts. Try again later.', unavailable: 'Could not verify sign-in. Please try again.',
    expired: 'Session ended. Sign in again.', localOnly: 'Signed out on this device. Server sign-out was not confirmed.'
  }
};

export function Account({ locale, openDemo }: { locale: keyof typeof labels; openDemo: () => void }) {
  const t = labels[locale];
  const [operation, setOperation] = useState<Operation>('sign-in');
  const [session, setSession] = useState<Session | null>(null);
  const [problem, setProblem] = useState<Problem | null>(null);
  const [pending, setPending] = useState(false);
  const [checking, setChecking] = useState<'checking' | 'retry' | null>(null);
  const retry = useRef<(() => void) | null>(null);
  const [visible, setVisible] = useState(false);
  const email = useRef<HTMLInputElement>(null);
  const password = useRef<HTMLInputElement>(null);
  const creating = operation === 'register';

  useEffect(() => {
    if (!session) return;
    // Ignore late replies from a previous visibility cycle or a discarded session.
    let revision = 0;
    const end = (reason: Problem) => {
      revision++;
      setSession(null);
      setOperation('sign-in');
      setProblem(reason);
    };
    const hide = () => {
      revision++;
      retry.current = null;
      setChecking('checking');
    };
    const resume = async () => {
      hide();
      if (document.hidden) return;
      const current = revision;
      const reason = await session.verify();
      if (current !== revision) return;
      if (reason === 'unavailable' && session.pendingEntry() && session.expires > Date.now()) {
        // Preserve only the session's frozen confirmation. Never resend on reconnect.
        retry.current = resume;
        setChecking('retry');
      } else if (reason) end(reason);
      else setChecking(null);
    };
    const reconnect = () => retry.current?.();
    const restore = (event: PageTransitionEvent) => {
      if (event.persisted) void resume();
    };
    if (document.hidden) hide();
    const timer = setTimeout(() => end('expired'), Math.max(0, session.expires - Date.now()));
    document.addEventListener('visibilitychange', resume);
    window.addEventListener('online', reconnect);
    window.addEventListener('pagehide', hide);
    window.addEventListener('pageshow', restore);
    return () => {
      revision++;
      retry.current = null;
      window.removeEventListener('online', reconnect);
      clearTimeout(timer);
      document.removeEventListener('visibilitychange', resume);
      window.removeEventListener('pagehide', hide);
      window.removeEventListener('pageshow', restore);
    };
  }, [session]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (pending) return;
    setProblem(null);
    setPending(true);
    setVisible(false);
    const result = authenticate(operation, email.current!.value, password.current!.value);
    password.current!.value = '';
    const response = await result;
    if (typeof response === 'string') setProblem(response);
    else {
      setChecking(document.hidden ? 'checking' : null);
      setSession(response);
    }
    setPending(false);
  }

  async function logout() {
    if (!session || pending) return;
    setSession(null);
    setPending(true);
    setOperation('sign-in');
    setProblem(await session.logout() ? null : 'localOnly');
    setPending(false);
  }

  if (session && checking === 'retry') return <section className="account connected reconnect">
    <p role="status">{t.reconnect}</p>
    <button className="primary" onClick={() => retry.current?.()}><RefreshCw />{t.retry}</button>
    <small>{t.discard}</small>
    <button onClick={logout}><LogOut />{t.logout}</button>
  </section>;
  if (session) return <ReceiptPicker expires={session.expires}>
    {checking ? <section className="account connected" role="status">{t.pending}</section>
      : <Wallets locale={locale} session={session} logout={logout}
        onExpired={() => {
          setSession(null);
          setOperation('sign-in');
          setProblem('expired');
        }} />}
  </ReceiptPicker>;

  return <section className="account">
    <img src="./icon-180.png" width="76" height="76" alt="" />
    <div className="switch">
      {(['sign-in', 'register'] as const).map(key => <button key={key} aria-pressed={key === operation}
        disabled={pending} onClick={() => {
          setOperation(key);
          setProblem(null);
          setVisible(false);
          password.current!.value = '';
        }}>{t[key]}</button>)}
    </div>
    <form onSubmit={submit} method="post" aria-busy={pending}>
      <label htmlFor="email">{t.email}</label>
      <input id="email" ref={email} type="email" autoComplete="username" autoCapitalize="none"
        required maxLength={320} disabled={pending} />
      <label htmlFor="password">{t.password}</label>
      <div className="password">
        <input id="password" ref={password} type={visible ? 'text' : 'password'} required
          autoComplete={creating ? 'new-password' : 'current-password'} disabled={pending}
          autoCapitalize="none" spellCheck={false} minLength={creating ? 12 : 1} maxLength={128}
          aria-describedby={creating ? 'rules' : undefined} />
        <button type="button" disabled={pending} aria-label={visible ? t.hide : t.show}
          title={visible ? t.hide : t.show} onClick={() => setVisible(!visible)}>{visible ? <EyeOff /> : <Eye />}</button>
      </div>
      {creating && <small id="rules">{t.rules}</small>}
      {problem && <p role="alert">{t[problem]}</p>}
      <button className="primary" type="submit" disabled={pending}>
        {pending ? t.pending : t[operation]}<ArrowRight />
      </button>
    </form>
    <button onClick={openDemo} disabled={pending}><Play />{t.demo}</button>
  </section>;
}
