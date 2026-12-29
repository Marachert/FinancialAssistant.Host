import { useEffect, useRef } from 'react';
import { paintPulse } from './pulse.js';

type PulseProps = {
  ratios: number[];
  mode: number;
  label: string;
  amount: string;
  currency?: string;
  negative?: boolean;
  next: string;
  onMode: (index: number) => void;
  onRing: (index: number) => void;
};

export function Pulse({ ratios, mode, label, amount, currency, negative, next, onMode, onRing }: PulseProps) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const start = useRef<number | null>(null);
  const swiped = useRef(false);
  const [outer, middle, inner] = ratios;
  useEffect(() => paintPulse(canvas.current!, [outer, middle, inner], negative), [outer, middle, inner, negative]);

  function step(delta: number) {
    onMode((mode + delta + 3) % 3);
  }

  const size = amount.length > 16 ? 'tiny' : amount.length > 12 ? 'small' :
    amount.length > 9 ? 'medium' : amount.length > 7 ? 'compact' : '';
  return <section className="graph" data-negative={negative || undefined}>
    <canvas ref={canvas} aria-hidden="true" onClick={event => {
      const b = event.currentTarget.getBoundingClientRect();
      const r = 2 * Math.hypot(event.clientX - b.left - b.width / 2, event.clientY - b.top - b.height / 2) / b.width;
      if (r <= 0.95) onRing(r > 0.81 ? 0 : r > 0.67 ? 1 : 2);
    }} />
    <button className="center" title={next} data-mode={mode}
      onPointerDown={event => {
        if (!event.isPrimary || event.button !== 0) return;
        event.currentTarget.setPointerCapture(event.pointerId);
        start.current = event.clientX;
        swiped.current = false;
      }}
      onPointerCancel={() => { start.current = null; }}
      onPointerUp={event => {
        if (!event.isPrimary || start.current === null) return;
        const delta = event.clientX - start.current;
        start.current = null;
        if (Math.abs(delta) >= 32) {
          swiped.current = true;
          step(delta < 0 ? 1 : -1);
        }
      }}
      onKeyDown={event => {
        if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') {
          event.preventDefault();
          step(event.key === 'ArrowRight' ? 1 : -1);
        }
      }}
      onClick={event => { if (!event.detail || !swiped.current) step(1); }}>
      <span aria-live="polite" aria-atomic="true">{label}
        <b className={size}>{amount}</b>
        {currency && <small>{currency}</small>}
      </span>
      <span className="dots" aria-hidden="true">
        {ratios.map((_, index) => <i key={index} className={mode === index ? 'on' : ''} />)}
      </span>
    </button>
  </section>;
}
