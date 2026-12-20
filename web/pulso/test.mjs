import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { PNG } from 'pngjs';

const output = file => readFile(new URL('./dist/' + file, import.meta.url));

test('Pulso installs as a standalone, Ukrainian-first web app', async () => {
  const html = (await output('index.html')).toString();
  assert.match(html, /<html lang="uk">/);
  assert.match(html, /rel="manifest" href=".\/manifest.webmanifest"/);
  assert.match(html, /rel="apple-touch-icon" href=".\/icon-180.png"/);
  const manifest = JSON.parse(await output('manifest.webmanifest'));
  assert.equal(manifest.name, 'Pulso');
  assert.equal(manifest.display, 'standalone');
  assert.equal(manifest.start_url, './');
  assert.equal(manifest.scope, './');
  assert.deepEqual(manifest.icons.map(i => i.sizes), ['192x192', '512x512']);
  for (const {src, sizes} of [...manifest.icons, {src:'icon-180.png', sizes:'180x180'}]) {
    const png = PNG.sync.read(await output(src));
    assert.equal(png.width + 'x' + png.height, sizes);
    assert.ok(png.data.some((value, i) => i % 4 !== 3 && value > 200));
  }
  for (const file of ['app.js', 'app.css']) assert.ok((await output(file)).length);
});
