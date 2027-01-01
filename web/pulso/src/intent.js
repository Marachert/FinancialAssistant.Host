// Match a complete instruction locally. Never forward arbitrary composer text to a bank.
export function bankIntent(value) {
  const command = value.trim().toLowerCase();
  return /^(?:(?:підключити|підключи|під['’]єднати|додати|подключить|подключи|connect|link|add)\s+)?(?:mono\s*bank|моно\s*банк|mono|моно)[.!]?$/u.test(command)
    ? 'monobank' : null;
}

/** @returns {'today'|'week'|null} */
export function spendingQuestion(value, followUp = false) {
  const text = value.trim().toLowerCase().replace(/\s+/gu, ' ').replace(/\s*\?$/, '');
  const question = /^(?:скільки (?:я |ми )?(?:витратив|витратила|витратили|витрачено)|(?:мої )?витрати|how much (?:did (?:i|we) spend|have (?:i|we) spent)|(?:my )?spending) (.+)$/u.exec(text);
  const period = question?.[1] ?? (followUp ? text.replace(/^(?:а|and|what about|how about) /u, '') : '');
  if (/^(?:сьогодні|за сьогодні|today)$/u.test(period)) return 'today';
  if (/^(?:за тиждень|за (?:попередні |останні )?7 днів|(?:over |for |in )?(?:the )?(?:last|previous) (?:7|seven) (?:full )?days)$/u.test(period)) return 'week';
  return null;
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

/** @returns {{ kind: 'income'|'expense', name: string, amount: string, currency: string|null } | null} */
export function entryIntent(value) {
  const expense = expenseIntent(value);
  if (expense) return { kind: 'expense', ...expense };
  const match = /^(?:(?:дохід|income) +([\p{L}][\p{L} '’.-]{0,47})|(зарплата|salary|бонус|премія|bonus|дохід|income)) +(\d{1,12}|\d{1,3}(?:[ \u00a0\u202f]\d{3}){1,3})([.,]\d{1,2})? *(грн|₴|uah|usd|eur|gbp)?$/iu.exec(value.trim());
  if (!match) return null;
  const amount = decimalInput(match[3].replace(/\s/g, '') + (match[4] ?? ''));
  if (!amount || !/[1-9]/.test(amount)) return null;
  const unit = match[5]?.toUpperCase();
  return { kind: 'income', name: (match[1] ?? match[2]).trim(), amount,
    currency: unit === 'ГРН' || unit === '₴' ? 'UAH' : unit ?? null };
}

/** @returns {{kind: 'transfer', amount: string, currency: string|null} | null} */
export function transferIntent(value) {
  const match = /^(?:переказ|переказати|transfer) +(\d{1,12}|\d{1,3}(?:[ \u00a0\u202f]\d{3}){1,3})([.,]\d{1,2})? *(грн|₴|uah|usd|eur|gbp)?$/iu.exec(value.trim());
  if (!match) return null;
  const amount = decimalInput(match[1].replace(/\s/g, '') + (match[2] ?? ''));
  if (!amount || !/[1-9]/.test(amount)) return null;
  const unit = match[3]?.toUpperCase();
  return { kind: 'transfer', amount, currency: unit === 'ГРН' || unit === '₴' ? 'UAH' : unit ?? null };
}

/** @returns {{kind:'loan',action:'lend'|'borrow'|'collect'|'repay',amount:string,currency:string|null,counterparty:string}|null} */
export function loanIntent(value) {
  const match = /^(позичи(?:в|ла) [ув]|взя(?:в|ла) у борг|borrowed from|borrowed|borrow|да(?:в|ла) у борг|позичив|позичила|lent|lend|мені повернули|повернули борг|collected|collect|повернув борг|повернула борг|repaid|repay) +(?:([\p{L}][\p{L} ’'.-]{0,63}) +)?(\d{1,12}|\d{1,3}(?:[ \u00a0\u202f]\d{3}){1,3})([.,]\d{1,2})? *(грн|₴|uah|usd|eur|gbp)?$/iu.exec(value.trim());
  if (!match) return null;
  const verb = match[1].toLowerCase();
  const counterparty = match[2]?.trim() ?? '';
  if (/^(позичив|позичила)$/u.test(verb) && (!counterparty || /^(у|в|від)( |$)/iu.test(counterparty))) return null;
  if (!counterparty && / (у|в|from)$/u.test(verb)) return null;
  const action = /^(позичи.* [ув]|вз|borrow)/u.test(verb) ? 'borrow'
    : /^(мені|повернули|collect)/u.test(verb) ? 'collect'
    : /^(поверн|repa)/u.test(verb) ? 'repay' : 'lend';
  const amount = decimalInput(match[3].replace(/\s/g, '') + (match[4] ?? ''));
  if (!amount || !/[1-9]/.test(amount)) return null;
  const unit = match[5]?.toUpperCase();
  return { kind: 'loan', action, amount, counterparty,
    currency: unit === 'ГРН' || unit === '₴' ? 'UAH' : unit ?? null };
}

export function expenseIntent(value) {
  const match = /^(?:(?:витрата|expense) +([\p{L}][\p{L} '’.-]{0,47})|(кава|coffee|таксі|taxi|обід|lunch|продукти|groceries)) +(\d{1,12}(?:[.,]\d{1,2})?) *(грн|₴|uah|usd|eur|gbp)?$/iu.exec(value.trim());
  if (!match || !/[1-9]/.test(match[3])) return null;
  const unit = match[4]?.toUpperCase();
  return { name: (match[1] ?? match[2]).trim(), amount: match[3].replace(',', '.'),
    currency: unit === 'ГРН' || unit === '₴' ? 'UAH' : unit ?? null };
}
