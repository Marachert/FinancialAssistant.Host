export type Operation = 'register' | 'sign-in';
export type Problem = 'invalid' | 'conflict' | 'limited' | 'unavailable' | 'expired' | 'localOnly';
export type BankAction = 'connect' | 'preview' | 'forget';
export type BankMapping = { action: 'map' | 'unmap'; reference: string; walletId: string };
export type BankPreview = {
  state: 'idle' | 'disabled' | 'approval' | 'ready' | 'expired' | 'failed' | 'mapped';
  approvalUrl?: string;
  partial?: boolean;
  reservedWalletIds?: string[];
  accounts?: { reference?: string; walletId?: string | null; currency: string; balance: string; creditLimit: string;
    entries: { time: number; description: string; amount: string }[] }[];
};
export type WalletDraft = {
  id: string;
  name: string;
  kind: 'cash' | 'debit' | 'credit';
  currency: string;
  balance: string;
  creditLimit?: string | null;
};
export type Bill = { id: string; name: string; amount: string; due: string };
type DailySpending = {
  asOf: string; coversWeek: boolean; activeDays: number; week: string; spentToday: string;
  saved: string; borrowed: string; committed?: string; available: string;
} & ({ state: 'ready'; average: string; remaining: string } |
  { state: 'insufficient_history'; average: null; remaining: null });

export type WeeklyPlan = { target: string | null; version: number; score: number | null };
export type ReminderState = { version: number; asOf: string; enabled: boolean; visible: boolean };
export type ReminderAction = 'enable' | 'disable' | 'dismiss';
export type WalletBook = {
  reminder?: ReminderState;
  defaultWalletId: string | null;
  items: (WalletDraft & { unusedCredit: string | null })[];
  totals: { currency: string; ownFunds: string; creditDebt: string; netBalance: string; plan?: WeeklyPlan; bills?: Bill[]; daily?: DailySpending | null }[];
};
export type WalletResult = WalletBook | 'invalid' | 'expired' | 'unavailable' | 'uncertain';
export type EntryKind = 'expense' | 'income';
export type Projection = {
  walletId: string; currency: string; amount: string; balanceBefore: string; balanceAfter: string;
} & ({ state: 'income'; debtRepaid: string } |
  { additionalDebt: string; state: 'own' | 'insufficient' | 'credit' | 'unknownLimit' | 'overLimit' });
export type EntryOrder = Readonly<{
  kind: EntryKind;
  confirmationId: string; walletId: string; amount: string; currency: string;
  categoryId: string; merchant: string; date: string;
}>;
export type EntryOutcome = 'saved' | 'expired' | 'invalid' | 'shortfall' | 'conflict' | 'uncertain';
type TransferTerms = Readonly<{ sourceId: string; destinationId: string; amount: string; currency: string }>;
export type Loan = {
  id: string; direction: 'lend' | 'borrow'; counterparty: string;
  principal: string; outstanding: string; currency: string;
};
export type LoanTerms = {
  action: Loan['direction'] | 'collect' | 'repay'; walletId: string; amount: string;
  currency: string; counterparty: string | null; loanId: string | null;
};
export type LoanPreview = LoanTerms & {
  state: 'own' | 'credit' | 'unknownLimit' | 'overLimit' | 'insufficient' | 'received';
  balanceBefore: string; balanceAfter: string; outstandingBefore: string;
  outstandingAfter: string; additionalDebt: string; debtRepaid: string;
};
type LoanOrder = Readonly<LoanTerms & { kind: 'loan'; confirmationId: string }>;
type Confirmation = EntryOrder | LoanOrder | (TransferTerms & Readonly<{ kind: 'transfer'; confirmationId: string }>);
type Leg = Pick<Projection, 'walletId' | 'balanceBefore' | 'balanceAfter'>;
export type TransferPreview = {
  amount: string; currency: string;
  source: Leg & Pick<Exclude<Projection, { state: 'income' }>, 'additionalDebt' | 'state'>;
  destination: Leg & { debtRepaid: string };
};
export type GoalDraft = { id: string; name: string; target: string; walletId: string; currency: string };
export type Goal = GoalDraft & { saved: string; remaining: string; percent: number };
type PlanResult = 'saved' | 'expired' | 'invalid' | 'conflict' | 'uncertain';
export type Session = {
  changeReminder: (state: ReminderState, action: ReminderAction) => Promise<'saved' | 'expired' | 'refresh'>;
  setWeeklyPlan: (change: Omit<WeeklyPlan, 'score'> & { currency: string }) => Promise<PlanResult>;
  changeBill: (change: (Bill & { currency: string }) | { id: string }) => Promise<PlanResult>;
  goals: () => Promise<Goal[] | 'expired' | 'unavailable'>;
  changeGoal: (change: GoalDraft | { id: string }) => Promise<PlanResult>;
  loans: () => Promise<Loan[] | 'expired' | 'unavailable'>;
  previewLoan: (terms: LoanTerms) => Promise<LoanPreview | 'expired' | 'unavailable' | 'invalid'>;
  pendingEntry: () => Confirmation | null;
  previewTransfer: (terms: TransferTerms) => Promise<TransferPreview | 'unavailable' | 'expired'>;
  confirmEntry: (order: Confirmation) => Promise<EntryOutcome>;
  previewEntry: (kind: EntryKind, walletId: string, amount: string, currency: string) => Promise<Projection | 'unavailable' | 'expired'>;
  wallets: (change?: WalletDraft | { id: string }) => Promise<WalletResult>;
  bank: (action: BankAction | BankMapping) => Promise<BankPreview>;
  expires: number;
  verify: () => Promise<'expired' | 'unavailable' | null>;
  logout: () => Promise<boolean>;
};

const routes = {
  register: '/auth/v1/register', 'sign-in': '/auth/v1/sign-in', me: '/auth/v1/me', logout: '/auth/v1/logout',
  monobank: '/wallets/v1/monobank', wallets: '/wallets/v1', primary: '/wallets/v1/default',
  expensePreview: '/wallets/v1/expense-preview', incomePreview: '/wallets/v1/income-preview',
  transferPreview: '/wallets/v1/transfer-preview', transfers: '/wallets/v1/transfers',
  reminder: '/wallets/v1/reminder',
  weeklyPlan: '/wallets/v1/weekly-plan',
  bills: '/wallets/v1/bills', releaseBill: '/wallets/v1/bills/release',
  goals: '/wallets/v1/goals', retireGoal: '/wallets/v1/goals/retire',
  loans: '/wallets/v1/loans', loanPreview: '/wallets/v1/loan-preview',
  purchases: '/purchases/v1', incomes: '/incomes/v1'
};

async function request(path: keyof typeof routes, body?: object, access?: string) {
  if (location.protocol !== 'https:') throw new Error('HTTPS required');
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 12000);
  try {
    const headers = new Headers();
    if (body) headers.set('Content-Type', 'application/json');
    if (access) headers.set('Authorization', 'Bearer ' + access);
    const response = await fetch(routes[path], {
      method: body ? 'POST' : 'GET', headers, body: JSON.stringify(body),
      redirect: 'error', credentials: 'omit', mode: 'same-origin', cache: 'no-store',
      signal: controller.signal
    });
    const data = response.ok && response.status !== 204 ? await response.json() : null;
    return { status: response.status, data };
  } finally {
    clearTimeout(timer);
  }
}

function present(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0;
}

function fixedAmount(amount: string) {
  const [whole, fraction = ''] = amount.split('.');
  return whole.replace(/^0+(?=\d)/, '') + '.' + fraction.padEnd(2, '0');
}

function legMatches(leg: Leg | undefined, id: string, debt: unknown) {
  return leg?.walletId === id && typeof debt === 'string' && /^\d{1,12}\.\d{2}$/.test(debt) &&
    [leg.balanceBefore, leg.balanceAfter].every(value => typeof value === 'string' && /^-?\d{1,12}\.\d{2}$/.test(value));
}

function money(value: unknown, signed = false) {
  return typeof value === 'string' && /^-?\d{1,12}\.\d{2}$/.test(value) && (signed || !value.startsWith('-'));
}

function matchesLoan(result: LoanTerms, terms: LoanTerms) {
  return result.action === terms.action && result.walletId === terms.walletId &&
    (result.counterparty ?? null) === terms.counterparty && result.currency === terms.currency &&
    result.amount === fixedAmount(terms.amount);
}

export async function authenticate(operation: Operation, email: string, password: string): Promise<Session | Problem> {
  try {
    const client = { clientInstanceId: crypto.randomUUID(), platform: 'web', appVersion: '0.1.0' };
    const { status, data } = await request(operation, { email: email.trim(), password, client });
    if (status === 429) return 'limited';
    if (status === 409 && operation === 'register') return 'conflict';
    if (status === 400 || status === 401) return 'invalid';
    if (status !== (operation === 'register' ? 201 : 200) || data?.tokenType !== 'Bearer' ||
        !present(data.accessToken) || !present(data.refreshToken) ||
        !present(data.user?.userId) || !present(data.user.sessionId)) return 'unavailable';

    const expires = Date.parse(data.accessTokenExpiresAtUtc);
    if (!Number.isFinite(expires) || expires <= Date.now()) return 'expired';
    const verify: Session['verify'] = async () => {
      if (expires <= Date.now()) return 'expired';
      try {
        const me = await request('me', undefined, data.accessToken);
        if (me.status === 401 || expires <= Date.now()) return 'expired';
        if (me.status !== 200 || me.data?.userId !== data.user.userId ||
            me.data?.sessionId !== data.user.sessionId) return 'unavailable';
        return null;
      } catch { return 'unavailable'; }
    };
    const problem = await verify();
    if (problem) return problem;
    // Keep an ambiguous write in the verified session, even when backgrounding unmounts the dialog.
    let pending: Confirmation | null = null;
    let sending = false;
    async function changePlan(route: 'goals' | 'retireGoal' | 'bills' | 'releaseBill', change: { id: string }): Promise<PlanResult> {
      if (expires <= Date.now()) return 'expired';
      try {
        const result = await request(route, change, data.accessToken);
        if (result.status === 401 || expires <= Date.now()) return 'expired';
        if (result.status === 409) return 'conflict';
        if (result.status === 400 || result.status === 404) return 'invalid';
        if ((result.status === 200 || result.status === 201) && result.data?.id === change.id) return 'saved';
      } catch { /* Keep the original ID for retry. */ }
      return 'uncertain';
    }
    return {
      expires, verify,
      pendingEntry: () => pending,
      confirmEntry: async order => {
        if (expires <= Date.now()) return 'expired';
        if (sending || (pending && pending !== order)) return 'uncertain';
        pending ??= Object.freeze({ ...order });
        sending = true;
        try {
          const { kind, ...body } = pending;
          const path = kind === 'loan' ? 'loans' : kind === 'transfer' ? 'transfers' : kind === 'income' ? 'incomes' : 'purchases';
          const reply = await request(path, body, data.accessToken);
          if (reply.status === 401) return 'expired';
          if ([400, 404, 409, 422].includes(reply.status)) {
            pending = null;
            return reply.status === 422 ? 'shortfall' : reply.status === 409 ? 'conflict' : 'invalid';
          }
          const receipt = reply.data;
          if ((reply.status === 200 || reply.status === 201) && present(receipt?.transactionId) &&
              receipt.currency === pending.currency && receipt.amount === pending.amount &&
              (pending.kind === 'loan'
                ? matchesLoan(receipt, pending) && receipt.confirmationId === pending.confirmationId &&
                  receipt.loanId === (pending.loanId ?? receipt.transactionId)
                : pending.kind === 'transfer'
                ? receipt.confirmationId === pending.confirmationId && receipt.sourceId === pending.sourceId &&
                  receipt.destinationId === pending.destinationId
                : receipt.walletId === pending.walletId && receipt.status === 'active' &&
                  receipt.categoryId === pending.categoryId && receipt.date === pending.date && receipt.merchant === pending.merchant)) {
            pending = null;
            return 'saved';
          }
        } catch { /* Never replace an uncertain confirmation ID. */ }
        finally { sending = false; }
        return 'uncertain';
      },
      goals: async () => {
        if (expires <= Date.now()) return 'expired';
        try {
          const reply = await request('goals', undefined, data.accessToken);
          if (reply.status === 401 || expires <= Date.now()) return 'expired';
          const items = reply.data?.items;
          if (reply.status === 200 && Array.isArray(items) && items.every((g: Goal) =>
            present(g?.id) && present(g.name) && present(g.walletId) && ['UAH', 'USD', 'GBP', 'EUR'].includes(g.currency) &&
            money(g.target) && money(g.saved) && money(g.remaining) && Number.isInteger(g.percent) &&
            g.percent >= 0 && g.percent <= 100)) return items;
        } catch { /* No local savings estimate. */ }
        return 'unavailable';
      },
      changeGoal: change => changePlan('walletId' in change ? 'goals' : 'retireGoal', change),
      changeReminder: async ({ version, asOf }, action) => {
        if (expires <= Date.now()) return 'expired';
        try {
          const reply = await request('reminder', { version, asOf, action }, data.accessToken);
          if (reply.status === 401 || expires <= Date.now()) return 'expired';
          if (reply.status === 200 && reply.data?.version === version + 1) return 'saved';
        } catch { /* Reconcile with a fresh overview rather than retrying stale intent. */ }
        return 'refresh';
      },
      setWeeklyPlan: async change => {
        if (expires <= Date.now()) return 'expired';
        try {
          const result = await request('weeklyPlan', change, data.accessToken);
          if (result.status === 401 || expires <= Date.now()) return 'expired';
          if (result.status === 409) return 'conflict';
          if (result.status === 400) return 'invalid';
          if (result.status === 200 && result.data?.currency === change.currency &&
              result.data.version === change.version + 1) return 'saved';
        } catch { /* Keep the same version for retry. */ }
        return 'uncertain';
      },
      changeBill: change => changePlan('due' in change ? 'bills' : 'releaseBill', change),
      loans: async () => {
        try {
          const { status, data: result } = await request('loans', undefined, data.accessToken);
          if (status === 401 || expires <= Date.now()) return 'expired';
          if (status === 200 && Array.isArray(result?.items) && result.items.every((l: Loan) =>
            present(l?.id) && present(l.counterparty) && ['lend', 'borrow'].includes(l.direction) &&
            ['UAH', 'USD', 'EUR', 'GBP'].includes(l.currency) && money(l.outstanding) && money(l.principal))) {
            return result.items;
          }
        } catch { /* Keep private records in memory only. */ }
        return 'unavailable';
      },
      previewLoan: async terms => {
        try {
          const { status, data: p } = await request('loanPreview', terms, data.accessToken);
          if (status === 401 || expires <= Date.now()) return 'expired';
          if (status === 400 || status === 404) return 'invalid';
          const incoming = terms.action === 'borrow' || terms.action === 'collect';
          if (status === 200 && p && matchesLoan(p, terms) && (p.loanId ?? null) === terms.loanId &&
              money(p.balanceBefore, true) && money(p.balanceAfter, true) &&
              [p.outstandingBefore, p.outstandingAfter, p.additionalDebt, p.debtRepaid].every(v => money(v)) &&
              (incoming ? p.state === 'received' :
                ['own', 'credit', 'insufficient', 'unknownLimit', 'overLimit'].includes(p.state))) return p;
        } catch { /* A preview is not a local estimate. */ }
        return 'unavailable';
      },
      previewTransfer: async terms => {
        if (expires <= Date.now()) return 'expired';
        if (!terms.sourceId || !terms.destinationId || terms.sourceId === terms.destinationId) return 'unavailable';
        try {
          const { status, data: result } = await request('transferPreview', terms, data.accessToken);
          if (status === 401 || expires <= Date.now()) return 'expired';
          if (status === 200 && result?.currency === terms.currency && result.amount === fixedAmount(terms.amount) &&
              legMatches(result.source, terms.sourceId, result.source?.additionalDebt) &&
              legMatches(result.destination, terms.destinationId, result.destination?.debtRepaid) &&
              ['credit', 'own', 'insufficient', 'unknownLimit', 'overLimit'].includes(result.source.state)) return result;
        } catch { /* Only show complete server projections. */ }
        return 'unavailable';
      },
      previewEntry: async (kind, walletId, amount, currency) => {
        try {
          const route = kind === 'income' ? 'incomePreview' : 'expensePreview';
          const reply = await request(route, { walletId, amount, currency }, data.accessToken);
          if (reply.status === 401 || expires <= Date.now()) return 'expired';
          const fixed = fixedAmount(amount);
          if (reply.status === 200 && reply.data?.walletId === walletId && reply.data.currency === currency &&
              reply.data.amount === fixed &&
              [reply.data.balanceBefore, reply.data.balanceAfter].every(value =>
                typeof value === 'string' && /^-?\d{1,12}\.\d{2}$/.test(value)) &&
              (kind === 'income'
                ? reply.data.state === 'income' && typeof reply.data.debtRepaid === 'string' && /^\d{1,12}\.\d{2}$/.test(reply.data.debtRepaid)
                : ['credit', 'own', 'insufficient', 'unknownLimit', 'overLimit'].includes(reply.data.state))) return reply.data;
        } catch { /* A failed preview never becomes a local estimate. */ }
        return 'unavailable';
      },
      wallets: async change => {
        if (expires <= Date.now()) return 'expired';
        const creating = change && 'kind' in change;
        try {
          const route = change && !creating ? 'primary' : 'wallets';
          let reply = await request(route, change, data.accessToken);
          if (reply.status === 400) return 'invalid';
          // A previous response can be lost after commit. Reconcile this same draft ID.
          if (creating && reply.status === 409) reply = await request('wallets', undefined, data.accessToken);
          if (reply.status === 401 || expires <= Date.now()) return 'expired';
          const book: WalletBook = reply.data;
          if ((reply.status === 200 || reply.status === 201) && Array.isArray(book?.items) &&
              Array.isArray(book.totals) && (!change || (creating
                ? book.items.some(item => item.id === change.id) : book.defaultWalletId === change.id))) return book;
        } catch { /* Do not infer successful writes from network failures. */ }
        return change ? 'uncertain' : 'unavailable';
      },
      bank: async action => {
        try {
          const reply = await request('monobank', typeof action === 'string' ? { action } : action, data.accessToken);
          if (reply.status === 200 && reply.data?.state) return reply.data;
        } catch { /* No raw server responses in the UI. */ }
        return { state: 'failed' };
      },
      logout: async () => {
        try {
          const response = await request('logout', { client, refreshToken: data.refreshToken }, data.accessToken);
          return response.status === 204;
        } catch { return false; }
      }
    };
  } catch { return 'unavailable'; }
}
