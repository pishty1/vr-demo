import { readdir, writeFile } from 'node:fs/promises';
import { createReadStream } from 'node:fs';
import { join, relative } from 'node:path';
import { createHash } from 'node:crypto';

const directory = process.argv[2] || 'dist';
const entries = await readdir(directory, { recursive: true, withFileTypes: true });
const files = entries.filter(e => e.isFile() && e.name !== 'sw.js')
  .map(e => relative(directory, join(e.parentPath,e.name))).sort();
const hash=createHash('sha256');
for (const p of files) {
  hash.update(p);
  for await (const chunk of createReadStream(join(directory,p))) hash.update(chunk);
}
const version=hash.digest('hex').slice(0,16);
await writeFile(join(directory,'sw.js'), `
const scope = self.registration.scope;
const prefix = 'first-shift|' + scope + '|';
const name = prefix + ${JSON.stringify(version)};
const assets = ${JSON.stringify(files)}.map(file => new URL(file,scope).href);
self.oninstall = event => event.waitUntil(caches.open(name).then(cache => cache.addAll(assets)).then(() => self.skipWaiting()));
self.onactivate = event => event.waitUntil(caches.keys().then(keys => Promise.all(keys.filter(key =>
  (key.startsWith(prefix) && key !== name) || (new URL(scope).pathname === '/' && /^stop-demo-[0-9a-f]{16}$/.test(key))
).map(key => caches.delete(key)))).then(() => self.clients.claim()));
self.onfetch = event => {
  if (event.request.method !== 'GET' || !event.request.url.startsWith(scope)) return;
  const url = new URL(event.request.url);
  url.search = ''; url.hash = '';
  if (url.href === scope) url.pathname += 'index.html';
  if (assets.includes(url.href)) event.respondWith(caches.open(name).then(async cache => await cache.match(url.href) || fetch(event.request)));
};
`);
