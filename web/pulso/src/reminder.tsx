import { useEffect, useRef, useState } from 'react';
import { Bell, Check } from 'lucide-react';
import type { ReminderAction, ReminderState, Session } from './access';

const labels = {
  uk: {
    title: 'Сповіщення', active: 'Є нагадування', toggle: 'Щоденне нагадування',
    note: 'Тільки в Pulso під час завантаження гаманців. Без системних сповіщень.',
    check: 'Перевірте сьогоднішні витрати. Чи все записано?',
    bills: 'У плані є платежі на сьогодні або раніше. Перевірте, що вже сплачено.',
    done: 'На сьогодні приховано. Наступна перевірка завтра за UTC.',
    dismiss: 'Приховати до завтра', close: 'Закрити', error: 'Стан не підтверджено. Закрийте вікно, щоб оновити дані.'
  },
  en: {
    title: 'Notifications', active: 'Reminder available', toggle: 'Daily reminder',
    note: 'Only in Pulso when wallets load. No system notifications.',
    check: 'Review today’s expenses. Is anything missing?',
    bills: 'Some planned bills are due today or earlier. Check which ones you have paid.',
    done: 'Hidden for today. Next check-in tomorrow (UTC).',
    dismiss: 'Hide until tomorrow', close: 'Close', error: 'Could not confirm the change. Close to refresh.'
  }
};

export function Reminder({ locale, state, session, disabled, refresh, onExpired, hasBills }: {
  locale: keyof typeof labels; state: ReminderState; session: Session; disabled: boolean;
  refresh: () => void; onExpired: () => void; hasBills: boolean;
}) {
  const t = labels[locale];
  const dialog = useRef<HTMLDialogElement>(null);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  const title = state.visible ? t.title + ': ' + t.active : t.title;

  useEffect(() => { if (open) dialog.current?.showModal(); }, [open]);

  function close() {
    setOpen(false);
    if (failed) refresh();
  }

  async function change(action: ReminderAction) {
    if (busy || disabled || failed) return;
    setBusy(true);
    const result = await session.changeReminder(state, action);
    if (result === 'expired') return onExpired();
    setBusy(false);
    if (result === 'refresh') return setFailed(true);
    setOpen(false);
    refresh();
  }

  return <>
    <button className="bell" disabled={disabled} data-active={!disabled && state.visible}
      title={title} aria-label={title} onClick={() => { setFailed(false); setOpen(true); }}><Bell /></button>
    {open && <dialog ref={dialog} className="wallet-editor savings reminder" aria-labelledby="reminder-title"
      onClose={close} onCancel={event => { if (busy) event.preventDefault(); }}>
      <h2 id="reminder-title">{t.title}</h2>
      <label className="option">{t.toggle}
        <input type="checkbox" checked={state.enabled} disabled={busy || failed}
          onChange={e => change(e.target.checked ? 'enable' : 'disable')} /></label>
      <small>{t.note}</small>
      {state.visible ? <>
        <p>{hasBills ? t.bills : t.check}</p>
        <button className="primary" disabled={busy || failed} onClick={() => change('dismiss')}>
          <Check />{t.dismiss}</button>
      </> : state.enabled && <p>{t.done}</p>}
      {failed && <p role="alert">{t.error}</p>}
      <button disabled={busy} onClick={close}>{t.close}</button>
    </dialog>}
  </>;
}
