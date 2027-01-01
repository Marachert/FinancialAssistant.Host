import { createContext, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { Camera, Square } from 'lucide-react';
import type { receiptTotal } from './receipt-total.js';

type Selection = { file: File; until: number };
export const Picker = createContext<{
  open: () => void;
  selected: Selection | null;
  discard: () => void;
} | null>(null);

// Keep only the native picker mounted while Account hides all private views.
// A new login mounts a fresh picker; the file never goes into browser storage.
export function ReceiptPicker({ expires, children }: { expires: number; children: ReactNode }) {
  const input = useRef<HTMLInputElement>(null);
  const [selected, setSelected] = useState<Selection | null>(null);
  useEffect(() => {
    if (!selected) return;
    const timeout = setTimeout(() => setSelected(null), Math.max(0, selected.until - Date.now()));
    return () => clearTimeout(timeout);
  }, [selected]);

  return <Picker.Provider value={{
    open: () => input.current?.click(), selected, discard: () => setSelected(null)
  }}>
    <input ref={input} type="file" hidden accept="image/jpeg,image/png"
      onChange={event => {
        const file = event.target.files?.[0];
        event.target.value = '';
        const until = Math.min(expires, Date.now() + 30000);
        setSelected(file && Date.now() < until ? { file, until } : null);
      }} />
    {children}
  </Picker.Provider>;
}

export function Receipt({ locale, complete, busy, setBusy }: {
  busy: boolean; setBusy: (value: boolean) => void;
  locale: 'uk' | 'en';
  complete: (text: string | null) => void;
}) {
  const picker = useContext(Picker);
  const worker = useRef<Worker | null>(null);
  const timer = useRef<number | undefined>(undefined);

  const uk = locale === 'uk';
  const action = busy ? uk ? 'Скасувати сканування' : 'Cancel scan'
    : uk ? 'Фото чека' : 'Receipt photo';

  function stop() {
    window.clearTimeout(timer.current);
    worker.current?.terminate();
    worker.current = null;
    setBusy(false);
  }

  useEffect(() => {
    const hide = () => { if (document.hidden) stop(); };
    document.addEventListener('visibilitychange', hide);
    window.addEventListener('pagehide', stop);
    return () => {
      document.removeEventListener('visibilitychange', hide);
      window.removeEventListener('pagehide', stop);
      stop();
    };
  }, []);

  function start(file: File | undefined) {
    stop();
    if (!file || document.hidden) return;
    if (!['image/jpeg', 'image/png'].includes(file.type) || file.size > 10 * 1024 * 1024) return complete(null);
    try {
      const scanner = new Worker('/ocr/worker.js');
      worker.current = scanner;
      setBusy(true);
      function finish(total: ReturnType<typeof receiptTotal>) {
        if (worker.current !== scanner) return;
        stop();
        if (document.hidden || document.querySelector('dialog[open]')) return;
        complete(total ? (uk ? 'Витрата Чек ' : 'Expense Receipt ') + total.amount + ' ' + total.currency : null);
      }
      scanner.onmessage = event => finish(event.data);
      scanner.onerror = () => finish(null);
      timer.current = window.setTimeout(() => finish(null), 30000);
      scanner.postMessage(file);
    } catch {
      stop();
      complete(null);
    }
  }

  // Receipt only mounts with verified, loaded wallets and an empty composer.
  useEffect(() => {
    if (!picker?.selected || document.hidden) return;
    const { file, until } = picker.selected;
    picker.discard();
    if (Date.now() < until && !document.querySelector('dialog[open]')) start(file);
  }, [picker?.selected]);

  return <button type="button" aria-label={action} title={action} aria-busy={busy}
    onClick={() => busy ? stop() : picker?.open()}>
    {busy ? <Square /> : <Camera />}
  </button>;
}
