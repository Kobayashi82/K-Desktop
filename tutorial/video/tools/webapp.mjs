// Screenshots of the real web app (src/KDesktop.Core/Web) as a phone shows it, with a simulated K-Desktop behind it
// (made-up data of a user called Alex). They land in public/webapp/<lang>/<view>.png.
//   node tools/webapp.mjs [--lang en] [--only name,name]
import { createRequire } from 'node:module';
import { mkdirSync, readFileSync, existsSync } from 'node:fs';
import { dirname, extname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { browserExecutable } from './common.mjs';

// Playwright is the one already installed on the machine; its Chromium, or any headless shell it downloaded before.
const { chromium } = createRequire(import.meta.url)('playwright');

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const repo = join(root, '..', '..');
const web = join(repo, 'src', 'KDesktop.Core', 'Web');
const arg = name => (process.argv.includes(name) ? process.argv[process.argv.indexOf(name) + 1] : null);
const lang = arg('--lang') ?? 'en';
const only = arg('--only')?.split(',') ?? null;
const out = join(root, 'public', 'webapp', lang);
mkdirSync(out, { recursive: true });

// The texts the web app asks for (api/i18n gives the same prefixes: the agenda shares the PC's).
const PREFIXES = ['pwa.', 'agenda.', 'calendar.', 'common.'];
const strings = file => Object.fromEntries(Object.entries(JSON.parse(readFileSync(join(repo, 'src', 'KDesktop.Core', 'Languages', file), 'utf8'))).filter(([k]) => PREFIXES.some(p => k.startsWith(p))));
const texts = { ...strings('en.json'), ...strings(`${lang}.json`) };
const L = lang === 'es';

// Icons: K-Desktop tiles (gradient, shine, white Fluent symbol), drawn by the browser itself.
const PALETTE = { gold: ['#FFD45A', '#E09A0B'], blue: ['#5AA9FF', '#1E62DA'], sky: ['#55D2FF', '#0C8FD6'], teal: ['#3EDCC1', '#0C9A87'], green: ['#6BDE79', '#209E3E'], indigo: ['#8C93FF', '#4A4FD9'], purple: ['#BC8CFF', '#7B3FE4'], pink: ['#FF8CC6', '#DB3F86'], red: ['#FF7A7A', '#D9363E'], orange: ['#FFB061', '#F06A12'], yellow: ['#FFE066', '#F2B807'], gray: ['#A9B2BD', '#606A77'], dark: ['#5B6573', '#1E2530'], lime: ['#C3EB5C', '#7CB518'] };
const ICONS = {
  morning: ['weather_sunny', 'orange'], work: ['flash', 'gold'], music: ['music_note_2', 'pink'], snapl: ['panel_left', 'sky'], snapr: ['panel_right', 'sky'],
  shot: ['screenshot', 'green'], lights: ['lightbulb_filament', 'yellow'], phones: ['headphones_sound_wave', 'purple'], game: ['xbox_controller', 'indigo'],
  sign: ['text_t', 'brown'], link: ['link', 'teal'], nas: ['desktop_pulse', 'green'], chrome: ['globe', 'blue'], code: ['code', 'blue'], steam: ['games', 'indigo'],
  windows: ['window', 'sky'], web: ['globe', 'sky'], folders: ['folder', 'yellow'], system: ['settings', 'gray'], downloads: ['arrow_download', 'teal'], lock: ['lock_closed', 'orange'],
  recycle: ['delete', 'gray'], volume: ['speaker_2', 'teal'], power: ['power', 'red'], dark: ['dark_theme', 'dark'], calc: ['calculator', 'gray'],
  spotify: ['music_note_2', 'green'], browser: ['globe', 'blue'], discord: ['chat', 'indigo'],
};
PALETTE.brown = ['#D2A375', '#8F5C34'];
const svgOf = name => readFileSync(join(root, 'node_modules', '@fluentui', 'svg-icons', 'icons', `${name}_24_filled.svg`), 'utf8').replace(/fill="[^"]*"/g, '').replace('<svg', '<svg fill="white"');

const T = (en, es) => (L ? es : en);
const cmd = (id, name, icon, runs, more = {}) => ({ id, name, icon, runs, hidden: false, ...more });
const commands = [
  cmd('c1', T('Morning routine', 'Rutina de mañana'), 'morning', 61, { summary: T('Opens mail, calendar and the news', 'Abre el correo, la agenda y las noticias'), hotkeys: ['CTRL + ALT + M'] }),
  cmd('c2', T('Work mode', 'Modo trabajo'), 'work', 92, { summary: T('Arranges the windows and silences notifications', 'Coloca las ventanas y silencia los avisos'), hotkeys: ['CTRL + ALT + W'] }),
  cmd('c3', T('Music', 'Música'), 'music', 48, { summary: T('Opens Spotify and plays my list', 'Abre Spotify y pone mi lista') }),
  cmd('c4', T('Snap left', 'Mitad izquierda'), 'snapl', 130, { summary: T('Window to the left half', 'La ventana a la mitad izquierda'), hotkeys: ['WIN + ALT + LEFT'] }),
  cmd('c5', T('Snap right', 'Mitad derecha'), 'snapr', 118, { summary: T('Window to the right half', 'La ventana a la mitad derecha'), hotkeys: ['WIN + ALT + RIGHT'] }),
  cmd('c6', T('Screenshot region', 'Captura de una región'), 'shot', 40, { summary: T('Saves it and copies it', 'La guarda y la copia'), hotkeys: ['PRINTSCREEN'] }),
  cmd('c7', T('Living room lights off', 'Apagar luces del salón'), 'lights', 22, { summary: 'Home Assistant' }),
  cmd('c8', T('Switch to headphones', 'Cambiar a auriculares'), 'phones', 35, { summary: T('Audio output: headphones', 'Salida de audio: auriculares') }),
  cmd('c9', T('Gaming mode', 'Modo juego'), 'game', 17, { summary: T('High performance and Steam', 'Alto rendimiento y Steam') }),
  cmd('c10', T('Type my signature', 'Escribir mi firma'), 'sign', 12, { apps: ['Outlook', 'Thunderbird'] }),
  cmd('c11', T('Clean link in clipboard', 'Limpiar enlace del portapapeles'), 'link', 9),
  cmd('c12', T('Wake up the NAS', 'Encender el NAS'), 'nas', 6, { summary: 'Wake-on-LAN' }),
  cmd('c13', 'Chrome', 'chrome', 70), cmd('c14', 'VS Code', 'code', 55), cmd('c15', 'Steam', 'steam', 30),
  cmd('c16', T('Downloads', 'Descargas'), 'downloads', 28), cmd('c17', T('Lock PC', 'Bloquear PC'), 'lock', 14), cmd('c18', T('Empty Recycle Bin', 'Vaciar papelera'), 'recycle', 11),
];
const node = (id, kind, label, commandId, icon, children) => ({ id, kind, label, commandId, icon, children });
const menus = [
  { id: 'm1', name: T('Main', 'Principal'), items: [
    node('i0', 'title', T('Apps', 'Aplicaciones')), node('i1', 'command', 'Chrome', 'c13', 'chrome'), node('i2', 'command', 'VS Code', 'c14', 'code'), node('i3', 'command', 'Steam', 'c15', 'steam'),
    node('i4', 'separator'), node('i5', 'submenu', T('Windows', 'Ventanas'), null, 'windows', [node('j1', 'command', T('Snap left', 'Mitad izquierda'), 'c4', 'snapl'), node('j2', 'command', T('Snap right', 'Mitad derecha'), 'c5', 'snapr')]),
    node('i6', 'submenu', 'Web', null, 'web', [node('j5', 'command', 'Chrome', 'c13', 'chrome')]), node('i7', 'submenu', T('Folders', 'Carpetas'), null, 'folders', [node('j3', 'command', T('Downloads', 'Descargas'), 'c16', 'downloads')]),
    node('i8', 'submenu', T('System', 'Sistema'), null, 'system', [node('j4', 'command', T('Lock PC', 'Bloquear PC'), 'c17', 'lock')]),
    node('i9', 'command', T('Screenshot region', 'Captura de una región'), 'c6', 'shot'), node('i10', 'command', T('Work mode', 'Modo trabajo'), 'c2', 'work'),
  ] },
  { id: 'm2', name: T('Home', 'Casa'), items: [node('k1', 'command', T('Living room lights off', 'Apagar luces del salón'), 'c7', 'lights'), node('k2', 'command', T('Wake up the NAS', 'Encender el NAS'), 'c12', 'nas')] },
  { id: 'm3', name: T('Media', 'Multimedia'), items: [node('k3', 'command', T('Music', 'Música'), 'c3', 'music'), node('k4', 'command', T('Switch to headphones', 'Cambiar a auriculares'), 'c8', 'phones')] },
];

// The day of the shots: Thursday 5 November 2026, 9:41 (the agenda reads «today» from it).
const NOW = new Date('2026-11-05T09:41:00');
const at = (h, m = 0) => new Date(2026, 10, 5, h, m).toISOString();
const chat = [
  { role: 'user', turn: 't1', text: T('What do I have tomorrow?', '¿Qué tengo mañana?'), final: true, at: at(9, 30) },
  { role: 'assistant', turn: 't1', text: T('Dentist at 17:30, and you told me to remind you about Ana’s birthday. Shall I set a reminder at 16:45?', 'Dentista a las 17:30, y me pediste que te recordara el cumpleaños de Ana. ¿Te pongo un aviso a las 16:45?'), final: true, at: at(9, 30) },
  { role: 'user', turn: 't2', text: T('Yes, and turn off the living room lights', 'Sí, y apaga las luces del salón'), final: true, at: at(9, 31) },
  { role: 'assistant', turn: 't2', text: T('Done: reminder at 16:45. Lights off. 🌙', 'Hecho: aviso a las 16:45. Luces apagadas. 🌙'), final: true, at: at(9, 31) },
  { role: 'user', turn: 't3', text: T('What plant is this?', '¿Qué planta es esta?'), final: true, at: at(9, 40), images: ['plant'] },
];
const chatAnswered = [...chat, { role: 'assistant', turn: 't3', text: T('A monstera, a Swiss cheese plant. It likes bright light without direct sun, and water when the top of the soil is dry.', 'Una monstera, la «costilla de Adán». Le gusta mucha luz sin sol directo, y agua cuando la tierra de arriba está seca.'), final: true, at: at(9, 40) }];
const did = [{ text: T('Turned off Living room lights', 'Apagó Luces del salón'), ok: true, at: at(9, 31) }];

// The agenda: two calendars, a week around «today».
const calendars = [
  { key: 'local/personal', name: T('Personal', 'Personal'), color: '#F2B807', writable: true, visible: true },
  { key: 'google/work', name: T('Work', 'Trabajo'), color: '#3B82F6', writable: true, visible: true },
  { key: 'ics/holidays', name: T('Holidays', 'Festivos'), color: '#22C55E', writable: false, visible: true },
];
const cita = (key, title, day, from, to, calendar, more = {}) => ({
  key, title, calendar, allDay: from === null,
  start: from === null ? `2026-11-${String(day).padStart(2, '0')}` : `2026-11-${String(day).padStart(2, '0')} ${from}`,
  end: from === null ? `2026-11-${String(day).padStart(2, '0')}` : `2026-11-${String(day).padStart(2, '0')} ${to}`,
  location: null, meeting: null, repeats: false, notes: null, reminder: 10, ...more,
});
const items = [
  cita('e1', T('Team stand-up', 'Reunión del equipo'), 5, '10:00', '10:15', 'google/work', { meeting: 'https://meet.example.com/abc', repeats: true }),
  cita('e2', T('Lunch with Sara', 'Comida con Sara'), 5, '14:00', '15:00', 'local/personal', { location: T('La Tagliatella', 'La Tagliatella') }),
  cita('e3', T('Dentist', 'Dentista'), 6, '17:30', '18:15', 'local/personal', { location: T('Clinic, 3rd floor', 'Clínica, 3.ª planta') }),
  cita('e4', T('Ana’s birthday', 'Cumpleaños de Ana'), 6, null, null, 'local/personal', { repeats: true }),
  cita('e5', T('Sprint review', 'Revisión del sprint'), 9, '12:00', '13:00', 'google/work'),
  cita('e6', T('Gym', 'Gimnasio'), 10, '19:00', '20:00', 'local/personal', { repeats: true }),
  cita('e7', T('Football with friends', 'Fútbol con amigos'), 12, '20:30', '22:00', 'local/personal'),
  cita('e8', T('Quarterly report', 'Informe trimestral'), 16, null, null, 'google/work'),
  cita('e9', T('Saint Martin', 'San Martín'), 11, null, null, 'ics/holidays'),
  cita('e10', T('Flight to Lisbon', 'Vuelo a Lisboa'), 20, '08:10', '10:25', 'local/personal'),
  cita('e11', T('Team dinner', 'Cena del equipo'), 26, '21:00', '23:30', 'google/work'),
  cita('e12', T('Car service', 'Revisión del coche'), 3, '09:00', '10:00', 'local/personal'),
];
const calendarFrom = (from, days) => {
  const a = from, b = new Date(new Date(from).getTime() + days * 86400000).toISOString().slice(0, 10);
  return items.filter(i => i.start.slice(0, 10) >= a && i.start.slice(0, 10) < b).sort((x, y) => x.start.localeCompare(y.start));
};

// What plays: an app with its cover, and the programs with sound.
const media = { sessions: [
  { appId: 'Spotify.exe', app: 'Spotify', title: T('Midnight Drive', 'Midnight Drive'), artist: 'The Neon Lights', album: 'City After Dark', state: 'playing', position: 74, length: 214, canPrevious: true, canNext: true, canSeek: true, art: 'c1' },
  { appId: 'chrome.exe', app: 'Chrome', title: T('Cooking pasta like an Italian', 'Pasta como un italiano'), artist: 'YouTube', state: 'paused', position: 300, length: 900, canPrevious: false, canNext: true, canSeek: true, art: null },
] };
const audio = {
  volume: 42, muted: false, devices: [
    { id: 'a1', name: T('Speakers', 'Altavoces'), adapter: 'Realtek(R) Audio', active: true, default: true, kind: 'speakers' },
    { id: 'a2', name: T('Headphones', 'Auriculares'), adapter: 'Arctis 7', active: true, default: false, kind: 'headphones' },
    { id: 'a3', name: 'LG TV', adapter: 'NVIDIA High Definition Audio', active: true, default: false, kind: 'digital' },
  ],
  apps: [
    { process: 'spotify', name: 'Spotify', icon: 'spotify', level: 80, muted: false, active: true },
    { process: 'chrome', name: 'Chrome', icon: 'browser', level: 65, muted: false, active: false },
    { process: 'discord', name: 'Discord', icon: 'discord', level: 40, muted: true, active: false },
  ],
};
const inbox = { messages: [
  { id: 'n1', from: 'ALEX-PC', title: T('Download finished', 'Descarga terminada'), text: T('The report is ready: report-Q3.pdf', 'El informe está listo: informe-T3.pdf'), at: at(9, 20) },
  { id: 'n2', from: 'Lander', text: T('Here is the address you asked for: Rua Augusta 24, Lisbon', 'Aquí tienes la dirección que pediste: Rua Augusta 24, Lisboa'), url: 'https://maps.example.com/rua-augusta-24', at: at(9, 35) },
] };

const json = (route, data) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(data) });
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.png': 'image/png', '.json': 'application/json' };

const browser = await chromium.launch(browserExecutable ? { executablePath: browserExecutable } : {});
// 1) The icons, drawn as PNG; the cover of what plays and the photo of the chat, drawn too.
const iconPage = await browser.newPage({ deviceScaleFactor: 1 });
const iconPngs = {};
for (const [key, [symbol, color]] of Object.entries(ICONS)) {
  const [top, bottom] = PALETTE[color];
  await iconPage.setContent(`<body style="margin:0;background:transparent"><div id="t" style="width:96px;height:96px;position:relative;border-radius:22px;background:linear-gradient(${top},${bottom});box-shadow:inset 0 0 0 2px rgba(0,0,0,.24);display:flex;align-items:center;justify-content:center"><div style="position:absolute;inset:0;border-radius:22px;background:linear-gradient(rgba(255,255,255,.28),rgba(255,255,255,0) 55%)"></div><div style="width:50px;height:50px;position:relative">${svgOf(symbol).replace('<svg', '<svg width="50" height="50"')}</div></div></body>`);
  iconPngs[key] = await iconPage.locator('#t').screenshot({ omitBackground: true });
}
for (const a of ['lander', 'kobii', 'pip']) iconPngs[a] = readFileSync(join(root, 'public', 'brand', a, 'icon.png'));
await iconPage.setContent(`<body style="margin:0"><div id="t" style="width:300px;height:300px;position:relative;overflow:hidden;background:linear-gradient(160deg,#1b1046,#5b1f6e 45%,#e2546b 75%,#ffb35c)"><div style="position:absolute;left:105px;top:150px;width:90px;height:90px;border-radius:50%;background:#ffd76a;box-shadow:0 0 60px #ffb35c"></div><div style="position:absolute;left:0;right:0;bottom:0;height:110px;background:linear-gradient(#0d0b22,#05040f)"></div><div style="position:absolute;left:0;right:0;bottom:108px;height:4px;background:#ff5fa2;box-shadow:0 0 16px #ff5fa2"></div><div style="position:absolute;left:24px;top:22px;font:800 34px system-ui;color:#fff;letter-spacing:.04em">CITY AFTER<br>DARK</div></div></body>`);
const cover = await iconPage.locator('#t').screenshot();
await iconPage.setContent(`<body style="margin:0"><div id="t" style="width:640px;height:480px;position:relative;overflow:hidden;background:radial-gradient(circle at 70% 20%,#fff6dc,#e9dcc0 45%,#cbb994)">${[0, 1, 2, 3, 4, 5, 6].map(i => `<div style="position:absolute;left:${300 + Math.cos(i) * 40}px;top:${120 + i * 6}px;width:150px;height:120px;border-radius:50% 50% 50% 0;background:radial-gradient(circle at 30% 30%,#4f9a4f,#1f5f2f);transform:rotate(${i * 52}deg);transform-origin:0 100%;box-shadow:inset 0 0 0 4px rgba(0,0,0,.08)"></div>`).join('')}<div style="position:absolute;left:250px;top:300px;width:150px;height:150px;border-radius:12px 12px 40px 40px;background:linear-gradient(#c8693f,#8a3f22)"></div></div></body>`);
const plant = await iconPage.locator('#t').screenshot();

// 2) The app.
const session = { app: 'K-Desktop 5.0', version: '5.0.467', api: 2, pc: 'demo', machine: 'ALEX-PC', device: { id: 'd1', name: T('Alex’s phone', 'Móvil de Alex') }, local: false, input: true, voice: true, assistants: true, agenda: true, power: true, wake: null, addresses: ['http://192.168.1.150:2502/'], android: null, cookie: false };

const shoot = async (name, { tab, paired = true, after, store = {}, busy = false, answered = false, withInbox = false } = {}) => {
  if (only && !only.includes(name)) return;
  const context = await browser.newContext({ viewport: { width: 412, height: 892 }, deviceScaleFactor: 3, colorScheme: 'dark', isMobile: true, hasTouch: true, locale: lang });
  await context.clock.setFixedTime(NOW);
  await context.addInitScript(([paired, tab, lang, store]) => {
    localStorage.setItem('kd.lang', JSON.stringify(lang));
    if (paired) localStorage.setItem('kd.token', JSON.stringify('demo'));
    if (tab) localStorage.setItem('kd.tab', JSON.stringify(tab));
    localStorage.setItem('kd.padHintSeen', 'true');
    // The live stream and the touchpad's socket of a PC that answers (the simulated one has neither).
    class FakeSource {
      static CLOSED = 2;
      constructor() { this.readyState = 1; this.listeners = {}; setTimeout(() => (this.listeners.open ?? []).forEach(f => f({})), 50); }
      addEventListener(type, f) { (this.listeners[type] ??= []).push(f); }
      close() { this.readyState = 2; }
    }
    class FakeSocket {
      static OPEN = 1;
      constructor() { this.readyState = 1; setTimeout(() => this.onopen?.(), 50); }
      send() {}
      close() {}
    }
    window.EventSource = FakeSource;
    window.WebSocket = FakeSocket;
    localStorage.setItem('kd.pc.favorites', JSON.stringify(['c2', 'c4', 'c7']));
    for (const [k, v] of Object.entries(store)) localStorage.setItem('kd.' + k, JSON.stringify(v));
  }, [paired, tab, lang, store]);
  const page = await context.newPage();
  await page.route('http://kdesktop.local/**', async route => {
    const url = new URL(route.request().url());
    const path = url.pathname;
    if (path.startsWith('/api/')) {
      const api = path.slice(5);
      if (api === 'i18n') return json(route, { lang, languages: [{ code: 'en', name: 'English' }, { code: 'es', name: 'Español' }], strings: texts });
      if (!paired && api !== 'pair') return route.fulfill({ status: 401, contentType: 'application/json', body: '{"error":"unpaired"}' });
      if (api === 'session') return json(route, session);
      if (api === 'catalog') return json(route, { machine: 'ALEX-PC', commands, menus });
      if (api === 'audio') return json(route, audio);
      if (api === 'media') return json(route, media);
      if (api === 'media/art') return route.fulfill({ status: 200, contentType: 'image/png', body: cover });
      if (api === 'calendar') return json(route, { calendars, defaultCalendar: 'local/personal', items: calendarFrom(url.searchParams.get('from'), Number(url.searchParams.get('days') ?? 14)) });
      if (api === 'pcload') return json(route, { cpu: 18, ram: 46, gpu: 31, vram: 52 });
      if (api === 'inbox') return json(route, withInbox ? inbox : { messages: [] });
      if (api === 'assistants') return json(route, { enabled: true, assistants: [{ id: 'lander', name: 'Lander', busy, icon: 'lander' }, { id: 'kobii', name: 'Kobii', busy: false, icon: 'kobii' }, { id: 'pip', name: 'Pip', busy: false, icon: 'pip' }] });
      if (api === 'assistants/chat') return json(route, url.searchParams.get('id') === 'lander' ? { lines: answered ? chatAnswered : chat, did } : { lines: [], did: [] });
      if (api === 'assistants/image') return route.fulfill({ status: 200, contentType: 'image/png', body: plant });
      if (api === 'events') return route.fulfill({ status: 200, contentType: 'text/event-stream', body: ': hi\n\n' });
      if (api.startsWith('icon/')) {
        const key = api.slice(5).replace('.png', '');
        return iconPngs[key] ? route.fulfill({ status: 200, contentType: 'image/png', body: iconPngs[key] }) : route.fulfill({ status: 404 });
      }
      return json(route, {});
    }
    if (path.endsWith('manifest.webmanifest')) return json(route, { name: 'K-Desktop', start_url: '.', display: 'standalone' });
    const file = join(web, path === '/' ? 'index.html' : path.slice(1));
    if (!existsSync(file)) return route.fulfill({ status: 404 });
    return route.fulfill({ status: 200, contentType: TYPES[extname(file)] ?? 'application/octet-stream', body: readFileSync(file) });
  });
  await page.goto('http://kdesktop.local/');
  await page.waitForTimeout(1500);
  if (after) await after(page);
  await page.waitForTimeout(900);
  await page.screenshot({ path: join(out, `${name}.png`) });
  console.log(name);
  await context.close();
};

const tap = selector => async p => { await p.click(selector).catch(e => console.warn(selector, e.message)); };
const hold = selector => async p => { await p.dispatchEvent(selector, 'contextmenu').catch(e => console.warn(selector, e.message)); };

await shoot('pair', { paired: false });
await shoot('all', { tab: 'all' });
await shoot('cmd-sheet', { tab: 'all', after: hold('#allGrid .cmd') });
await shoot('menus', { tab: 'menus' });
await shoot('menus-sub', { tab: 'menus', after: async p => { await p.getByText(T('Windows', 'Ventanas'), { exact: true }).first().click().catch(() => {}); } });
await shoot('pad', { tab: 'pad' });
await shoot('pad-keys', { tab: 'pad', store: { padKeys: true } });
await shoot('keys-editor', { tab: 'all', after: async p => { await p.click('#settingsButton'); await p.waitForTimeout(500); await p.click('#padKeysEdit'); } });
await shoot('audio', { tab: 'audio' });
await shoot('audio-output', { tab: 'audio', after: tap('#outputButton') });
await shoot('audio-apps', { tab: 'audio', after: tap('#appsButton') });
await shoot('agenda', { tab: 'agenda', store: { agendaMode: 'list' } });
await shoot('agenda-month', { tab: 'agenda', store: { agendaMode: 'month' } });
await shoot('assistant', { tab: 'assistant', busy: true });
await shoot('assistant-answer', { tab: 'assistant', answered: true });
await shoot('assistant-attach', { tab: 'assistant', after: tap('#chatAttach') });
await shoot('pc-sheet', { tab: 'all', store: { pcLoad: true }, after: tap('#connPill') });
await shoot('inbox', { tab: 'all', withInbox: true, after: async p => { await p.waitForTimeout(500); await p.click('#inboxButton').catch(() => {}); } });
await shoot('settings', { tab: 'all', after: tap('#settingsButton') });
// A voice order while it listens (the sheet as voice.js opens it; without a real microphone).
await shoot('voice', { tab: 'all', after: async p => { await p.evaluate(t => {
  const sheet = document.getElementById('voiceSheet');
  sheet.hidden = false;
  document.getElementById('voiceText').textContent = t;
  document.getElementById('voiceRing').style.setProperty('--level', '0.55');
  document.getElementById('voiceButton').classList.add('on');
}, texts['pwa.voice.listening']); } });
await browser.close();
