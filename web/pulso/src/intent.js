// Match a complete instruction locally. Never forward arbitrary composer text to a bank.
export function bankIntent(value) {
  const command = value.trim().toLowerCase();
  return /^(?:(?:підключити|підключи|під['’]єднати|додати|подключить|подключи|connect|link|add)\s+)?(?:mono\s*bank|моно\s*банк|mono|моно)[.!]?$/u.test(command)
    ? 'monobank' : null;
}
