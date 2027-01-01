import { useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { Camera, Square } from 'lucide-react';
import type { receiptTotal } from './receipt-total.js';

export function Receipt({ locale, complete, busy, setBusy }: {
  busy: boolean; setBusy: (value: boolean) => void;
  locale: 'uk' | 'en';
  complete: (text: string | null) => void;
}) {
  const input = useRef<HTMLInputElement>(null);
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

  return <>
    {createPortal(<input ref={input} type="file" hidden accept="image/jpeg,image/png"
      onChange={event => {
        const file = event.target.files?.[0];
        event.target.value = '';
        start(file);
      }} />, document.body)}
    <button type="button" aria-label={action} title={action} aria-busy={busy}
      onClick={() => busy ? stop() : input.current?.click()}>
      {busy ? <Square /> : <Camera />}
    </button>
  </>;
}
