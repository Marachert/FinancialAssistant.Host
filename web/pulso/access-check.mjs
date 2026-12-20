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

const email = randomUUID() + '@example.test';
const password = randomUUID() + 'A!3';
for (const operation of ['register', 'sign-in']) {
  currentHeaders = undefined;
  const session = await authenticate(operation, email, password);
  if (typeof session === 'string' || !currentHeaders) throw new Error(operation + ' failed');
  if (!await session.logout()) throw new Error('Logout not confirmed');
  const revoked = await send(new URL('/auth/v1/me', origin), {
    headers: currentHeaders, redirect: 'error', signal: AbortSignal.timeout(12000)
  });
  if (revoked.status !== 401) throw new Error('Revoked access was not rejected');
}
console.log('Pulso: PWA client registration, current identity, logout, revocation and sign-in verified.');
