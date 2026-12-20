// Runs only in the disposable edge network namespace. The browser normally
// supplies location and resolves relative URLs for the very same client module.
import { authenticate } from './src/access.ts';
import { randomUUID } from 'node:crypto';

const origin = new URL('https://localhost:8443');
globalThis.location = origin;
const send = globalThis.fetch;
let currentHeaders;
globalThis.fetch = async (path, options) => {
  const url = new URL(path, origin);
  if (url.origin !== origin.origin) throw new Error('Unexpected origin');
  if (path === '/auth/v1/me') currentHeaders = options.headers;
  return send(url, options);
};

function account() {
  return { email: randomUUID() + '@example.test', password: randomUUID() + 'A!3' };
}

async function current(headers, expected = 200, requestedUser) {
  const url = new URL('/auth/v1/me', origin);
  if (requestedUser) url.searchParams.set('userId', requestedUser);
  const response = await send(url, {
    headers, redirect: 'error', signal: AbortSignal.timeout(12000)
  });
  if (response.status !== expected) throw new Error('Unexpected current identity status');
  if (expected === 200) return response.json();
}

async function enter(operation, credentials) {
  currentHeaders = undefined;
  const session = await authenticate(operation, credentials.email, credentials.password);
  if (typeof session === 'string' || !currentHeaders) throw new Error(operation + ' failed');
  const headers = currentHeaders;
  const identity = await current(headers);
  return { session, headers, identity };
}

async function leave({ session, headers }) {
  if (!await session.logout()) throw new Error('Logout not confirmed');
  await current(headers, 401);
  if (await session.verify() !== 'expired') throw new Error('Session restored after logout');
}

const owner = account();
const first = await enter('register', owner);
const second = await enter('register', account());
if (first.identity.userId === second.identity.userId || first.identity.sessionId === second.identity.sessionId) {
  throw new Error('Distinct accounts must have separate identities and sessions');
}
// The current account belongs to the authenticated session, not a client-supplied ID.
const scoped = await current(second.headers, 200, first.identity.userId);
if (scoped.userId !== second.identity.userId || scoped.sessionId !== second.identity.sessionId) {
  throw new Error('Current identity was not scoped to the caller');
}
if (await first.session.verify() || await second.session.verify()) throw new Error('Concurrent return failed');
await leave(first);
if (await second.session.verify()) throw new Error('Logout affected a different account');
const back = await enter('sign-in', owner);
if (back.identity.userId !== first.identity.userId || back.identity.sessionId === first.identity.sessionId) {
  throw new Error('Re-entry must preserve the owner but issue a separate session');
}
await current(first.headers, 401);
await leave(second);
if (await back.session.verify()) throw new Error('Returning account did not remain isolated');
await leave(back);
console.log('Pulso: PWA client registration, current identity, logout, revocation and sign-in verified.');
console.log('Pulso: two distinct identities, independent logout and owner re-entry verified.');
