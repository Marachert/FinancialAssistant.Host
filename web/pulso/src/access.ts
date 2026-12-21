export type Operation = 'register' | 'sign-in';
export type Problem = 'invalid' | 'conflict' | 'limited' | 'unavailable' | 'expired' | 'localOnly';
export type BankAction = 'connect' | 'preview' | 'forget';
export type BankPreview = {
  state: 'idle' | 'disabled' | 'approval' | 'ready' | 'expired' | 'failed';
  approvalUrl?: string;
  partial?: boolean;
  accounts?: { currency: string; balance: string; creditLimit: string;
    entries: { time: number; description: string; amount: string }[] }[];
};
export type Session = {
  bank: (action: BankAction) => Promise<BankPreview>;
  expires: number;
  verify: () => Promise<'expired' | 'unavailable' | null>;
  logout: () => Promise<boolean>;
};

async function request(path: Operation | 'me' | 'logout' | 'monobank', body?: object, access?: string) {
  if (location.protocol !== 'https:') throw new Error('HTTPS required');
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 12000);
  try {
    const headers = new Headers();
    if (body) headers.set('Content-Type', 'application/json');
    if (access) headers.set('Authorization', 'Bearer ' + access);
    const response = await fetch(path === 'monobank' ? '/wallets/v1/monobank' : '/auth/v1/' + path, {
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
    return {
      expires, verify,
      bank: async action => {
        try {
          const reply = await request('monobank', { action }, data.accessToken);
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
