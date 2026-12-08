import { startApp } from './app.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';
const mod = await import(BASE + 'relate.js');
await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
startApp(document, new mod.RelateDb());
