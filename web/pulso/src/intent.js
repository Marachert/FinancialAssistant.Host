// Match a complete instruction locally. Never forward arbitrary composer text to a bank.
export function bankIntent(value) {
  const command = value.trim().toLowerCase();
  return /^(?:(?:підключити|підключи|під['’]єднати|додати|подключить|подключи|connect|link|add)\s+)?(?:mono\s*bank|моно\s*банк|mono|моно)[.!]?$/u.test(command)
    ? 'monobank' : null;
}

export function decimalInput(value, signed = false) {
  const amount = value.trim().replace(',', '.').replace('−', '-');
  return /^-?\d{1,12}(?:\.\d{1,2})?$/.test(amount) && (signed || !amount.startsWith('-')) ? amount : null;
}

/** @returns {{kind: 'cash'|'debit'|'credit', balance: string, currency: string} | null} */
export function walletIntent(value) {
  const match = /^(готівка|cash|дебетова картка|дебетка|debit(?: card)?|кредитна картка|кредитка|credit card) +([−-]?\d{1,12}(?:[.,]\d{1,2})?) *(грн|₴|uah|usd|eur|gbp)?$/u.exec(value.trim().toLowerCase());
  if (!match) return null;
  const kind = /^(cash|готівка)/u.test(match[1]) ? 'cash' : /^(debit|дебет)/u.test(match[1]) ? 'debit' : 'credit';
  const balance = decimalInput(match[2], kind === 'credit');
  const currency = !match[3] || ['грн', '₴'].includes(match[3]) ? 'UAH' : match[3].toUpperCase();
  return balance ? { kind, balance, currency } : null;
}
