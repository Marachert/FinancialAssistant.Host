import { cp, mkdir, readFile, writeFile } from 'node:fs/promises';
import { gunzipSync } from 'node:zlib';
import { build, context } from 'esbuild';
import { PNG } from 'pngjs';

// The three Pulse arcs share the same geometry at every launcher size.
function icon(size) {
  const image = new PNG({ width: size, height: size });
  const colors = [[42, 245, 207], [90, 149, 255], [255, 174, 62]];
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const u = (x + 0.5) / size - 0.5;
      const v = (y + 0.5) / size - 0.5;
      const turn = (Math.atan2(u, -v) / (2 * Math.PI) + 1) % 1;
      const pixel = [7, 19, 25, 255];
      colors.forEach((color, i) => {
        const end = [0.84, 0.73, 0.6][i];
        const r = 0.39 - 0.115 * i;
        const angle = (turn > (end + 1) / 2 ? 0 : Math.min(turn, end)) * 2 * Math.PI;
        const d = Math.hypot(u - r * Math.sin(angle), v + r * Math.cos(angle));
        const alpha = Math.min(1, Math.max(0, (0.047 - d) * size + 0.5));
        color.forEach((c, j) => {
          pixel[j] = Math.round(pixel[j] * (1 - alpha) + c * alpha * (1 - 0.25 * (d / 0.05) ** 2));
        });
      });
      image.data.set(pixel, 4 * (size * y + x));
    }
  }
  return PNG.sync.write(image);
}

await cp('public', 'dist', { recursive: true });
await mkdir('dist/ocr', { recursive: true });
await cp('node_modules/tesseract.js-core/tesseract-core-lstm.wasm.js', 'dist/ocr/core.js');
await cp('node_modules/tesseract.js-core/LICENSE', 'dist/ocr/LICENSE.txt');
for (const lang of ['ukr', 'eng']) {
  const source = 'node_modules/@tesseract.js-data/' + lang + '/4.0.0_best_int/' + lang + '.traineddata.gz';
  await writeFile('dist/ocr/' + lang + '.traineddata', gunzipSync(await readFile(source)));
}
await build({ entryPoints: ['src/ocr-worker.js'], bundle: true, minify: true, outfile: 'dist/ocr/worker.js' });
for (const size of [180, 192, 512]) await writeFile(`dist/icon-${size}.png`, icon(size));
const options = {
  entryPoints: ['src/app.tsx'], bundle: true, minify: true, outfile: 'dist/app.js',
  define: { 'process.env.NODE_ENV': '"production"' }
};
if (process.argv.includes('--serve')) {
  const dev = await context(options);
  await dev.watch();
  const { port } = await dev.serve({ host: '127.0.0.1', servedir: 'dist' });
  console.log('http://127.0.0.1:' + port);
} else {
  await build(options);
}
