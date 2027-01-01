import { receiptTotal } from './receipt-total.js';

// One worker per image. Only a bounded amount and currency may leave it.
async function scan(file) {
  const bitmap = await createImageBitmap(file);
  const scale = Math.min(1, 1800 / Math.max(bitmap.width, bitmap.height));
  const canvas = new OffscreenCanvas(Math.round(bitmap.width * scale), Math.round(bitmap.height * scale));
  const context = canvas.getContext('2d');
  context.fillStyle = 'white';
  context.fillRect(0, 0, canvas.width, canvas.height);
  context.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();
  const png = await canvas.convertToBlob({ type: 'image/png' });

  importScripts('./core.js');
  const core = await self.TesseractCore({ print() {}, printErr() {} });
  for (const name of ['ukr.traineddata', 'eng.traineddata']) {
    const response = await fetch('./' + name, { credentials: 'omit', redirect: 'error' });
    if (!response.ok) throw new Error('Language unavailable');
    core.FS.writeFile(name, new Uint8Array(await response.arrayBuffer()));
  }
  const api = new core.TessBaseAPI();
  if (api.Init(null, 'eng+ukr', 1, '') !== 0) return null;
  core.FS.writeFile('/input', new Uint8Array(await png.arrayBuffer()));
  if (api.SetImageFile(1, 0) === 1) return null;
  api.Recognize(null);
  return receiptTotal(api.GetUTF8Text());
}

self.onmessage = event => {
  scan(event.data).then(result => self.postMessage(result), () => self.postMessage(null));
};
