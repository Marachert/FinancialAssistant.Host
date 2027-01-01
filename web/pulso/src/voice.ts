type Recognizer = {
  processLocally: boolean;
  lang: string;
  onresult: (event: { results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }> }) => void;
  onerror: () => void;
  onend: () => void;
  start(): void;
  abort(): void;
};
type Recognition = {
  new(): Recognizer;
  available(options: { langs: string[]; processLocally: true }): Promise<string>;
};
type SpeechWindow = Window & { SpeechRecognition?: Recognition; webkitSpeechRecognition?: Recognition };

export function dictate(host: SpeechWindow, locale: 'uk' | 'en', finish: (text: string | null) => void) {
  let active = true;
  let speech: Recognizer | undefined;
  const timer = setTimeout(() => complete(null), 20_000);

  function complete(text?: string | null) {
    if (!active) return;
    active = false;
    clearTimeout(timer);
    try { speech?.abort(); } catch { /* The browser may already have stopped. */ }
    if (text !== undefined) finish(text);
  }

  async function begin() {
    const Recognition = host.SpeechRecognition ?? host.webkitSpeechRecognition;
    const lang = locale === 'uk' ? 'uk-UA' : 'en-US';
    if (!host.isSecureContext || !Recognition?.available ||
        !('processLocally' in Recognition.prototype)) return complete(null);
    const state = await Recognition.available({ langs: [lang], processLocally: true });
    if (!active || state !== 'available') return complete(null);

    speech = new Recognition();
    speech.lang = lang;
    speech.processLocally = true;
    if (speech.processLocally !== true) return complete(null);
    speech.onerror = speech.onend = () => complete(null);
    speech.onresult = ({ results }) => {
      if (!active || !results[0]?.isFinal) return;
      const text = results[0][0]?.transcript?.trim();
      complete(results.length === 1 && text && text.length <= 100 && !/[\r\n]/.test(text) ? text : null);
    };
    speech.start();
  }

  // Defer even unsupported-browser results until the caller has the cancel handle.
  void Promise.resolve().then(() => { if (active) return begin(); }).catch(() => complete(null));
  return () => complete();
}
