// Never guess from item prices, subtotals or a missing currency.
export function receiptTotal(text) {
  const lines = text.split(/\r?\n/).map(line => line.trim().toUpperCase())
    .filter(line => /^(?:СУМА|РАЗОМ|ВСЬОГО|УСЬОГО|ДО СПЛАТИ|TOTAL|GRAND TOTAL|AMOUNT DUE)(?=[\s:])/u.test(line));
  if (lines.length !== 1) return null;
  const match = /^(?:СУМА|РАЗОМ|ВСЬОГО|УСЬОГО|ДО СПЛАТИ|TOTAL|GRAND TOTAL|AMOUNT DUE)[\s:]+(\d{1,12})[,.](\d{2})\s*(UAH|ГРН\.?|₴|USD|EUR|GBP)$/u.exec(lines[0]);
  if (!match || !/[1-9]/.test(match[1] + match[2])) return null;
  return { amount: match[1] + '.' + match[2], currency: /^(ГРН|₴)/u.test(match[3]) ? 'UAH' : match[3] };
}
