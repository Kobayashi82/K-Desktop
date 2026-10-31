// The assistants from the phone: the same conversations as Panel → Assistant on the PC. An order written here (or said
// with the microphone of this tab) goes to the chosen assistant; its answer arrives line by line through the event
// stream (event "chat"), and away from this tab it comes as a toast. Only the active ones (on the desktop) are listed.

let ctx;
const c = {
  enabled: false,      // the module is on: the tab is shown
  active: false,       // this tab is on screen
  list: [],
  id: null,            // the chosen assistant
  chats: new Map(),    // id → lines [{ role, turn, text, final, at }]
  did: new Map(),      // id → what it did [{ text, ok, at }]: chips under the answer of that moment
  loaded: new Set(),   // conversations read from the PC (the rest only have what came by events)
  asked: new Map(),    // id → when this phone last asked it something
  sending: false,
  listTimer: 0,
  waiting: new Map(),  // id → when this phone asked it something it has not started answering yet (the three dots)
  waitTimer: 0,
  attached: [],        // what goes with the next order: { file (a File), url (its thumbnail, pictures only) }
};

const MAX_ATTACHED = 8;
const MAX_FILE = 100 * 1024 * 1024;

const $ = id => document.getElementById(id);

/** The phone keyboard: the tallest the page has been (without it) and whether it is up now (the page shrinks for it). */
const keyboard = { full: 0, up: false };

function keyboardUp() {
  keyboard.full = Math.max(keyboard.full, window.innerHeight);
  return window.innerHeight < keyboard.full * 0.78;
}
const ASKED_TOAST = 3 * 60 * 1000;

export function setupChat(deps) {
  ctx = deps;
  c.id = ctx.store.get('assistant', null);
  const input = $('chatInput');
  $('chatForm').addEventListener('submit', e => {
    e.preventDefault();
    send();
  });
  input.addEventListener('keydown', e => {
    // Enter sends, Shift+Enter is a new line (the phone's «send» key sends too).
    if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
      e.preventDefault();
      send();
    }
  });
  input.addEventListener('input', () => {
    grow();
    updateBar();
  });
  // Typing on a phone: the tab bar makes way for the keyboard.
  const touch = matchMedia('(pointer: coarse)');
  input.addEventListener('focus', () => {
    keyboard.up = false;
    keyboardUp();
    document.body.classList.toggle('chat-typing', touch.matches);
  });
  input.addEventListener('blur', () => document.body.classList.remove('chat-typing'));
  // Closed with Android's back button the box keeps the focus: once the keyboard has gone, the typing is over too (the
  // tab bar stayed hidden).
  window.addEventListener('resize', () => {
    if (document.activeElement !== input || !touch.matches) return;
    const up = keyboardUp();
    if (keyboard.up && !up) input.blur();
    keyboard.up = up;
  });
  window.addEventListener('orientationchange', () => { keyboard.full = 0; });
  $('chatStop').addEventListener('click', stop);
  // The buttons of the bar keep the focus in the box: taking it closed the phone keyboard, everything moved up and the
  // tap landed somewhere else (nothing was sent). The keyboard stays open, as in any chat app.
  for (const id of ['chatSend', 'chatStop', 'chatAttach', 'chatMic', 'chatQuiet'])
    $(id).addEventListener('pointerdown', e => { if (document.activeElement === input) e.preventDefault(); });
  // Attach: the phone's picker (pictures, files); what is chosen waits above the box until it is sent.
  $('chatAttach').addEventListener('click', attachMenu);
  // «Never speaks»: also what is said with the microphone is answered only in writing (kept on this phone).
  showQuiet();
  $('chatQuiet').addEventListener('click', () => {
    navigator.vibrate?.(5);
    ctx.store.set('chatQuiet', !chatQuiet());
    showQuiet();
  });
  $('chatFile').addEventListener('change', () => {
    const picked = [...$('chatFile').files];
    $('chatFile').value = '';
    for (const file of picked) {
      if (c.attached.length >= MAX_ATTACHED) break;
      if (file.size > MAX_FILE) {
        ctx.toast('warning', file.name, ctx.t('pwa.chat.tooBig'), 3000);
        continue;
      }
      c.attached.push({ file, url: file.type.startsWith('image/') ? URL.createObjectURL(file) : null });
    }
    drawAttached();
    updateBar();
  });
  $('chatMic').addEventListener('click', () => {
    // To talk, the keyboard goes (once the tap has landed).
    input.blur();
    if (c.id) ctx.talk(c.id);
  });
}

/** The module is on or off (session and list say it): its tab comes and goes. */
export function chatEnabled(on) {
  on = !!on;
  if (on === c.enabled) return;
  c.enabled = on;
  ctx.showTab(on);
  if (!on) {
    c.chats.clear();
    c.loaded.clear();
  }
}

/** The microphone of this tab: when the PC understands voice. */
export function chatVoice(on) {
  $('chatMic').hidden = !on;
  $('chatQuiet').hidden = !on;
}

/** The language changed: the texts that name the assistant. */
export function chatTexts() {
  // «Today» and the times in the new language: drawn again.
  drawn.clear();
  $('chatList')?.replaceChildren();
  if (ctx && c.active) render();
}

/** The tab is shown or left. */
export function chatActive(on) {
  c.active = on;
  if (!on) {
    document.body.classList.remove('chat-typing');
    return;
  }
  loadList();
}

/** The live stream came back (or the app is visible again): what was missed. */
export function chatResync() {
  c.loaded.clear();
  if (c.active) loadList();
}

/** Event "assistants": who is active or busy changed. A little later, several come together. */
export function onAssistants() {
  clearTimeout(c.listTimer);
  c.listTimer = setTimeout(() => {
    if (c.active) loadList(false);
    else refreshEnabled();
  }, 250);
}

/** Event "did": it did something (opened a program, set the volume…): a chip under its answer. */
export function onDid(data) {
  const id = data?.assistant;
  if (!id || !data.did) return;
  const list = c.did.get(id) ?? [];
  list.push(data.did);
  if (list.length > 60) list.splice(0, list.length - 60);
  c.did.set(id, list);
  if (c.active && id === c.id) render();
}

/** Each answer gets what was done between the order before it and the next one. */
function attach(lines, did) {
  let from = -Infinity;
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i];
    if (l.role === 'user') {
      from = Date.parse(l.at);
      continue;
    }
    const next = lines.slice(i + 1).find(x => x.role === 'user');
    const until = next ? Date.parse(next.at) : Infinity;
    // Several answers to one order: only the last one shows them.
    const later = lines.slice(i + 1).find(x => x.role !== 'user' || x === next);
    l.did = later && later.role !== 'user' ? [] : did.filter(d => Date.parse(d.at) >= from - 1000 && Date.parse(d.at) < until);
  }
}

/** Event "chat": a line is new or grew; null = the conversation was cleared. */
export function onChatLine(data) {
  const id = data?.assistant;
  if (!id) return;
  if (!data.line) {
    c.chats.set(id, []);
    if (c.active && id === c.id) render();
    return;
  }
  const lines = c.chats.get(id) ?? [];
  c.chats.set(id, lines);
  const line = data.line;
  const same = lines.find(l => l.turn === line.turn && l.role === line.role);
  if (same) {
    // Events can overtake one another: never go back from the final text.
    if (same.final && !line.final) return;
    Object.assign(same, line);
  } else lines.push(line);
  if (lines.length > 100) lines.splice(0, lines.length - 100);
  // Its answer has started: no more dots.
  if (line.role === 'assistant') c.waiting.delete(id);

  if (c.active && id === c.id) render(line);
  else if (line.role === 'assistant' && line.final && line.text && Date.now() - (c.asked.get(id) ?? 0) < ASKED_TOAST) {
    const who = c.list.find(a => a.id === id)?.name ?? id;
    ctx.toast('info', who, line.text, Math.min(15000, 3000 + line.text.length * 60), () => {
      c.id = id;
      ctx.store.set('assistant', id);
      ctx.openTab();
    });
  }
  updateBar();
}

async function refreshEnabled() {
  try {
    const r = await ctx.api('assistants');
    c.list = r.assistants ?? [];
    chatEnabled(r.enabled);
  } catch { /* offline: next time */ }
}

async function loadList(withChat = true) {
  try {
    const r = await ctx.api('assistants');
    chatEnabled(r.enabled);
    c.list = r.assistants ?? [];
    if (!c.list.some(a => a.id === c.id)) c.id = c.list[0]?.id ?? null;
    renderChips();
    if (c.id && (withChat || !c.loaded.has(c.id))) await loadChat(c.id);
    else render();
  } catch (e) {
    if (!e?.unpaired) render();
  }
}

async function loadChat(id) {
  try {
    const r = await ctx.api('assistants/chat?id=' + encodeURIComponent(id));
    c.chats.set(id, r.lines ?? []);
    c.did.set(id, r.did ?? []);
    c.loaded.add(id);
  } catch { /* keep what came by events */ }
  if (id === c.id) render();
}

function renderChips() {
  const box = $('assistantChips');
  box.replaceChildren();
  // With one there is nothing to choose: its name is enough in the box's placeholder.
  box.hidden = c.list.length < 2;
  for (const a of c.list) {
    const chip = document.createElement('button');
    chip.type = 'button';
    chip.className = 'chip' + (a.id === c.id ? ' active' : '') + (a.busy ? ' busy' : '');
    if (a.icon) {
      const img = document.createElement('img');
      img.src = 'api/icon/' + a.icon + '.png';
      img.alt = '';
      chip.append(img);
    }
    chip.append(document.createTextNode(a.name), document.createElement('i'));
    chip.addEventListener('click', () => {
      if (a.id === c.id) return;
      navigator.vibrate?.(4);
      c.id = a.id;
      ctx.store.set('assistant', a.id);
      renderChips();
      if (c.loaded.has(a.id)) render();
      else loadChat(a.id);
    });
    box.append(chip);
  }
}

/** The conversation; with <line>, only that bubble changes (the answer as it is written). */
function render(line) {
  const list = $('chatList');
  const near = list.scrollHeight - list.scrollTop - list.clientHeight < 80;
  const assistant = c.list.find(a => a.id === c.id);
  const empty = $('chatEmpty');
  $('chatForm').hidden = !assistant;
  if (!assistant) {
    list.replaceChildren();
    list.hidden = true;
    empty.hidden = false;
    empty.textContent = ctx.t('pwa.chat.nobody');
    return;
  }
  $('chatInput').placeholder = ctx.t('pwa.chat.placeholder', assistant.name);
  const lines = c.chats.get(c.id) ?? [];
  empty.hidden = lines.length > 0;
  list.hidden = lines.length === 0;
  if (!lines.length) empty.textContent = ctx.t('pwa.chat.empty', assistant.name);

  attach(lines, c.did.get(c.id) ?? []);
  // Only what changed is touched: redrawing everything replayed every bubble's entrance and reloaded its pictures
  // (the chat blinked with each notice while it answered).
  const wanted = [];
  let day = '';
  lines.forEach((l, index) => {
    const d = new Date(l.at).toLocaleDateString(ctx.lang());
    if (d !== day) {
      day = d;
      wanted.push(dayTag(d));
    }
    wanted.push(bubbleOf(l, l.role !== 'user' && lines[index + 1]?.role !== 'assistant' ? assistant.icon : null));
  });
  if (thinking(lines, assistant)) wanted.push(typingRow(assistant.icon));
  wanted.forEach((node, i) => {
    if (list.children[i] !== node) list.insertBefore(node, list.children[i] ?? null);
  });
  while (list.children.length > wanted.length) list.lastElementChild.remove();
  if (near || !line) list.scrollTop = list.scrollHeight;
  updateBar();
}

/** The bubbles drawn, by assistant and line: kept while they do not change (see render). */
const drawn = new Map();

function dayTag(d) {
  const key = c.id + '|day|' + d;
  let tag = drawn.get(key)?.node;
  if (!tag) {
    tag = document.createElement('p');
    tag.className = 'day';
    tag.textContent = d === new Date().toLocaleDateString(ctx.lang()) ? ctx.t('pwa.chat.today') : d;
    drawn.set(key, { node: tag });
  }
  return tag;
}

/** A line's bubble (in its row with the picture, for the assistant's): the same element, filled again only when it changed. */
function bubbleOf(l, icon) {
  const key = c.id + '|' + keyOf(l);
  const sig = JSON.stringify([l.text, l.final, l.written, l.images, l.files, l.did?.map(d => [d.text, d.ok]), l.at]);
  let entry = drawn.get(key);
  if (!entry) {
    const bubble = document.createElement('div');
    bubble.dataset.key = keyOf(l);
    let node = bubble, avatar = null;
    if (l.role !== 'user') {
      node = document.createElement('div');
      node.className = 'chat-row';
      avatar = document.createElement('span');
      avatar.className = 'chat-avatar';
      node.append(avatar, bubble);
    }
    entry = { node, bubble, avatar, sig: null, icon: undefined };
    drawn.set(key, entry);
  }
  if (entry.sig !== sig) {
    fill(entry.bubble, l);
    entry.sig = sig;
  }
  // Its picture by the last of its answers in a row, like a chat app.
  if (entry.avatar && entry.icon !== icon) {
    entry.icon = icon;
    entry.avatar.replaceChildren();
    if (icon) {
      const img = new Image();
      img.alt = '';
      img.src = 'api/icon/' + icon + '.png';
      entry.avatar.append(img);
    }
  }
  return entry.node;
}

const keyOf = l => l.role + '/' + l.turn;

const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

/** Inline Markdown of escaped text: code, bold, italics, struck, links (http and https only). */
function inline(s) {
  return esc(s)
    .replace(/`([^`]+)`/g, '<code>$1</code>')
    .replace(/\*\*(.+?)\*\*/g, '<b>$1</b>').replace(/__(.+?)__/g, '<b>$1</b>')
    .replace(/~~(.+?)~~/g, '<s>$1</s>')
    .replace(/(^|[^\w*])\*([^*\s][^*]*?)\*(?![\w*])/g, '$1<i>$2</i>')
    .replace(/\[([^\]]+)\]\((https?:\/\/[^)\s]+)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>');
}

/** A long answer's Markdown as HTML: headings, paragraphs, lists, quotes, code, tables and rules. */
function markdown(text) {
  const lines = text.replace(/\r\n/g, '\n').split('\n');
  const out = [];
  let para = [], list = null;
  const endPara = () => { if (para.length) out.push('<p>' + inline(para.join(' ')) + '</p>'); para = []; };
  const endList = () => { if (list) out.push('</' + list + '>'); list = null; };
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i], t = line.trim();
    if (t.startsWith('```')) {
      endPara(); endList();
      const code = [];
      while (++i < lines.length && !lines[i].trim().startsWith('```')) code.push(lines[i]);
      out.push('<pre>' + esc(code.join('\n')) + '</pre>');
      continue;
    }
    if (!t) { endPara(); continue; }
    let m;
    if ((m = t.match(/^(#{1,6})\s+(.*)$/))) { endPara(); endList(); const h = Math.min(6, m[1].length + 2); out.push(`<h${h}>${inline(m[2])}</h${h}>`); continue; }
    if (/^([-*_])(\s*\1){2,}$/.test(t)) { endPara(); endList(); out.push('<hr>'); continue; }
    if ((m = line.match(/^\s*([-*+•]|\d{1,3}[.)])\s+(.*)$/))) {
      endPara();
      const kind = /\d/.test(m[1]) ? 'ol' : 'ul';
      if (list !== kind) { endList(); list = kind; out.push('<' + kind + '>'); }
      out.push('<li>' + inline(m[2]) + '</li>');
      continue;
    }
    if (t.startsWith('>')) { endPara(); endList(); out.push('<blockquote>' + inline(t.replace(/^>\s?/, '')) + '</blockquote>'); continue; }
    if (t.startsWith('|')) {
      endPara(); endList();
      const rows = [];
      for (; i < lines.length && lines[i].trim().startsWith('|'); i++) {
        const row = lines[i].trim().replace(/^\||\|$/g, '');
        if (!row.replace(/[|\s:-]/g, '')) continue;
        rows.push(row.split('|').map(c => c.trim()));
      }
      i--;
      out.push('<table>' + rows.map((r, n) => '<tr>' + r.map(c => (n ? '<td>' : '<th>') + inline(c) + (n ? '</td>' : '</th>')).join('') + '</tr>').join('') + '</table>');
      continue;
    }
    endList();
    para.push(t);
  }
  endPara(); endList();
  return out.join('');
}

function fill(b, l) {
  b.className = 'bubble ' + (l.role === 'user' ? 'user' : 'assistant') + (l.final ? '' : ' writing');
  b.textContent = l.text;
  // A long answer (stage 14.2): its summary, then the whole text.
  if (l.role !== 'user' && l.written) {
    b.classList.add('long');
    const body = document.createElement('div');
    body.className = 'md';
    body.innerHTML = markdown(l.written);
    b.append(body);
  }
  // Its pictures (the ones given with the order, or the ones of the answer), by their key; a tap opens them whole.
  if (l.images?.length && c.id) {
    const pics = document.createElement('div');
    pics.className = 'pics' + (l.images.length === 1 ? ' one' : '');
    const urls = l.images.map(key => 'api/assistants/image?id=' + encodeURIComponent(c.id) + '&k=' + encodeURIComponent(key));
    urls.forEach((url, i) => {
      const button = document.createElement('button');
      button.type = 'button';
      button.setAttribute('aria-label', ctx.t('pwa.chat.openImage'));
      const img = document.createElement('img');
      img.src = url;
      img.loading = 'lazy';
      img.alt = '';
      // Gone from the PC: nothing is left of it.
      img.addEventListener('error', () => button.remove());
      button.append(img);
      // A tap opens it on the whole screen (and the others of the line, swiping).
      button.addEventListener('click', () => openViewer(urls, i));
      pics.append(button);
    });
    b.append(pics);
  }
  // The other files given with the order: by their name.
  if (l.files?.length) {
    const files = document.createElement('div');
    files.className = 'chat-files';
    for (const name of l.files) {
      const f = document.createElement('span');
      f.className = 'chat-file';
      f.innerHTML = ctx.svg('file');
      f.append(document.createTextNode(name));
      files.append(f);
    }
    b.append(files);
  }
  if (l.did?.length) {
    const chips = document.createElement('div');
    chips.className = 'did';
    for (const d of l.did) {
      const chip = document.createElement('span');
      chip.className = 'did-chip' + (d.ok ? '' : ' failed');
      chip.textContent = d.text;
      chips.append(chip);
    }
    b.append(chips);
  }
  if (l.final) {
    const time = document.createElement('small');
    time.textContent = new Date(l.at).toLocaleTimeString(ctx.lang(), { hour: '2-digit', minute: '2-digit' });
    b.append(time);
  }
}

/** Send or stop: stop while the chosen one is thinking or answering. */
function updateBar() {
  const assistant = c.list.find(a => a.id === c.id);
  const lines = c.chats.get(c.id) ?? [];
  const last = lines[lines.length - 1];
  const busy = !!assistant?.busy || (last && !last.final);
  const typed = $('chatInput').value.trim().length > 0 || c.attached.length > 0;
  $('chatStop').hidden = !busy || typed;
  $('chatSend').hidden = busy && !typed;
  $('chatSend').disabled = !typed || c.sending;
}

function grow() {
  const input = $('chatInput');
  input.style.height = 'auto';
  input.style.height = Math.min(input.scrollHeight, 120) + 'px';
}

/** The phone's picker for what is asked: a photo now (the camera), the gallery, or any file (several at once but the photo). */
function pick(accept, capture) {
  const input = $('chatFile');
  input.accept = accept;
  if (capture) input.setAttribute('capture', 'environment');
  else input.removeAttribute('capture');
  input.multiple = !capture;
  input.click();
}

/** Attach, on a phone: camera, gallery or file, like a chat app; on a computer, straight to the files. */
function attachMenu() {
  if (!matchMedia('(pointer: coarse)').matches) {
    pick('', false);
    return;
  }
  navigator.vibrate?.(5);
  $('chatInput').blur();
  const choices = [
    ['camera', 'pwa.chat.camera', () => pick('image/*', true)],
    ['image', 'pwa.chat.gallery', () => pick('image/*,video/*', false)],
    ['file', 'pwa.chat.file', () => pick('', false)],
  ];
  const close = ctx.openSheet(box => {
    const title = document.createElement('h2');
    title.textContent = ctx.t('pwa.chat.attach');
    const grid = document.createElement('div');
    grid.className = 'power-grid';
    grid.style.setProperty('--n', choices.length);
    for (const [icon, label, run] of choices) {
      const b = document.createElement('button');
      b.className = 'power-btn';
      b.innerHTML = `<span>${ctx.svg(icon)}</span><b></b>`;
      b.querySelector('b').textContent = ctx.t(label);
      // Still within the tap: the picker opens while the sheet slides away.
      b.addEventListener('click', () => {
        run();
        close();
      });
      grid.append(b);
    }
    box.append(title, grid);
  });
}

/** The files waiting to go: a thumbnail for each picture, the name for the rest; each with its ✕. */
function drawAttached() {
  const box = $('chatAttached');
  box.hidden = c.attached.length === 0;
  box.replaceChildren(...c.attached.map((a, i) => {
    const item = document.createElement('div');
    item.className = 'attached' + (a.url ? ' pic' : '');
    if (a.url) {
      const img = new Image();
      img.src = a.url;
      img.alt = a.file.name;
      item.append(img);
    } else {
      const icon = document.createElement('span');
      icon.innerHTML = ctx.svg('file');
      const name = document.createElement('b');
      name.textContent = a.file.name;
      item.append(icon, name);
    }
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.className = 'attached-x';
    remove.innerHTML = ctx.svg('error');
    remove.setAttribute('aria-label', ctx.t('pwa.chat.remove', a.file.name));
    remove.addEventListener('click', () => {
      navigator.vibrate?.(4);
      if (a.url) URL.revokeObjectURL(a.url);
      c.attached.splice(i, 1);
      drawAttached();
      updateBar();
    });
    item.append(remove);
    return item;
  }));
}

/** Each file to the PC first (its key comes back), then the order with them. */
async function upload() {
  const keys = [];
  for (const a of c.attached) {
    const file = await shrink(a.file);
    const r = await ctx.upload('assistants/file?name=' + encodeURIComponent(file.name), file);
    keys.push(r.file);
  }
  return keys;
}

const SHRINK_SIDE = 2048;
const SHRINK_FROM = 600 * 1024;

/**
 * A big photo is made smaller here before it goes: 2048 px at most, as JPEG (a phone's 4 MB photo becomes some 500 KB:
 * quicker, and the model looks at 1600 px anyway). It also comes upright, its EXIF orientation applied. Small files, GIFs
 * and anything that does not get smaller go as they are.
 */
async function shrink(file) {
  if (!/^image\/(jpeg|png|webp|heic|heif)$/.test(file.type) || file.size < SHRINK_FROM) return file;
  try {
    const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
    const scale = Math.min(1, SHRINK_SIDE / Math.max(bitmap.width, bitmap.height));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(bitmap.width * scale));
    canvas.height = Math.max(1, Math.round(bitmap.height * scale));
    const g = canvas.getContext('2d');
    // A transparent PNG on white (JPEG has no transparency: it would go black).
    g.fillStyle = '#fff';
    g.fillRect(0, 0, canvas.width, canvas.height);
    g.imageSmoothingQuality = 'high';
    g.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close?.();
    const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/jpeg', 0.86));
    if (!blob || blob.size >= file.size) return file;
    return new File([blob], file.name.replace(/\.[^.]+$/, '') + '.jpg', { type: 'image/jpeg' });
  } catch {
    return file;
  }
}

async function send() {
  const input = $('chatInput');
  const text = input.value.trim();
  if ((!text && !c.attached.length) || !c.id || c.sending) return;
  c.sending = true;
  $('chatForm').classList.toggle('uploading', c.attached.length > 0);
  updateBar();
  navigator.vibrate?.(6);
  try {
    const files = c.attached.length ? await upload() : undefined;
    // Written, it answers in writing: nothing is said, on the phone or on the PC.
    await ctx.api('assistants/say', { method: 'POST', body: { id: c.id, text, speak: 'none', files } });
    c.asked.set(c.id, Date.now());
    waitFor(c.id);
    input.value = '';
    for (const a of c.attached) if (a.url) URL.revokeObjectURL(a.url);
    c.attached = [];
    drawAttached();
    grow();
  } catch (e) {
    if (!e?.unpaired) {
      const busy = e?.status === 409;
      ctx.toast(busy ? 'warning' : 'error', busy ? ctx.t('pwa.chat.notActive') : ctx.t('pwa.offline'), '', 3500);
      if (busy) loadList(false);
    }
  } finally {
    c.sending = false;
    $('chatForm').classList.remove('uploading');
    updateBar();
  }
}

async function stop() {
  if (!c.id) return;
  navigator.vibrate?.(8);
  ctx.stopSpeech(c.id);
  try { await ctx.api('assistants/stop', { method: 'POST', body: { id: c.id } }); } catch { /* offline */ }
}

// ── the pictures on the whole screen ────────────────────────────

/**
 * A picture of the chat on the whole screen: fitted to it, two fingers (or a double tap) zoom in, one finger moves it
 * while zoomed; sideways it goes to the others of the same line, down it closes. Back closes it too.
 */
function openViewer(urls, index) {
  navigator.vibrate?.(5);
  let at = index;
  const close = ctx.openSheet(box => {
    const stage = document.createElement('div');
    stage.className = 'viewer-stage';
    const img = new Image();
    img.alt = '';
    img.draggable = false;
    stage.append(img);
    const shut = document.createElement('button');
    shut.className = 'viewer-close';
    shut.innerHTML = ctx.svg('error');
    shut.setAttribute('aria-label', ctx.t('pwa.inbox.close'));
    shut.addEventListener('click', () => close());
    const count = document.createElement('span');
    count.className = 'viewer-count';
    box.append(stage, shut, count);

    let scale = 1, x = 0, y = 0;
    const apply = (smooth = false) => {
      img.style.transition = smooth ? 'transform .25s ease' : 'none';
      img.style.transform = `translate(${x}px, ${y}px) scale(${scale})`;
    };
    const show = i => {
      at = (i + urls.length) % urls.length;
      img.src = urls[at];
      scale = 1; x = y = 0;
      apply();
      count.textContent = urls.length > 1 ? `${at + 1} / ${urls.length}` : '';
    };
    show(at);

    const points = new Map();
    let start = null, lastTap = 0;
    stage.addEventListener('pointerdown', e => {
      stage.setPointerCapture(e.pointerId);
      points.set(e.pointerId, { x: e.clientX, y: e.clientY });
      const p = [...points.values()];
      start = { scale, x, y, cx: e.clientX, cy: e.clientY, d: p.length === 2 ? Math.hypot(p[0].x - p[1].x, p[0].y - p[1].y) : 0, n: p.length, t: Date.now() };
    });
    stage.addEventListener('pointermove', e => {
      if (!points.has(e.pointerId) || !start) return;
      points.set(e.pointerId, { x: e.clientX, y: e.clientY });
      const p = [...points.values()];
      if (p.length === 2 && start.d) {
        scale = Math.max(1, Math.min(6, start.scale * Math.hypot(p[0].x - p[1].x, p[0].y - p[1].y) / start.d));
        apply();
      } else if (p.length === 1) {
        const dx = e.clientX - start.cx, dy = e.clientY - start.cy;
        if (scale > 1) { x = start.x + dx; y = start.y + dy; }
        else { x = dx; y = Math.max(0, dy); }
        apply();
      }
    });
    const up = e => {
      if (!points.delete(e.pointerId) || !start) return;
      if (points.size) {
        // One finger left after zooming: it moves from here.
        const [q] = points.values();
        start = { scale, x, y, cx: q.x, cy: q.y, d: 0, n: 1, t: Date.now() };
        return;
      }
      const dx = e.clientX - start.cx, dy = e.clientY - start.cy;
      const moved = Math.hypot(dx, dy) > 10;
      if (scale <= 1.01) {
        if (start.n === 1 && dy > 110 && dy > Math.abs(dx)) { close(); return; }
        if (start.n === 1 && urls.length > 1 && Math.abs(dx) > 70 && Math.abs(dx) > Math.abs(dy)) { show(at + (dx < 0 ? 1 : -1)); return; }
        scale = 1; x = y = 0;
        apply(true);
      }
      // A double tap: zoomed in where it was, or back to fit.
      if (!moved && start.n === 1 && Date.now() - start.t < 250) {
        if (Date.now() - lastTap < 300) {
          if (scale > 1) { scale = 1; x = y = 0; }
          else {
            const r = stage.getBoundingClientRect();
            scale = 2.5;
            x = (r.left + r.width / 2 - e.clientX) * 1.5;
            y = (r.top + r.height / 2 - e.clientY) * 1.5;
          }
          apply(true);
          lastTap = 0;
        } else lastTap = Date.now();
      }
      start = null;
    };
    stage.addEventListener('pointerup', up);
    stage.addEventListener('pointercancel', up);
  }, 'viewer');
}

/** The assistant never speaks to this phone's orders (the speaker button of the chat). */
export function chatQuiet() {
  return !!ctx?.store.get('chatQuiet', false);
}

function showQuiet() {
  const b = $('chatQuiet');
  const quiet = chatQuiet();
  b.innerHTML = ctx.svg(quiet ? 'speakerOff' : 'speaker');
  b.classList.toggle('on', quiet);
  b.title = ctx.t(quiet ? 'pwa.chat.quietOn' : 'pwa.chat.quietOff');
  b.setAttribute('aria-label', b.title);
  b.setAttribute('aria-pressed', String(quiet));
}

/** «Hablar» (a shortcut of the app): to the chosen assistant, in its tab; false when there is none. */
export function chatTalk() {
  if (!c.enabled || !c.id) return false;
  ctx.openTab();
  ctx.talk(c.id);
  return true;
}

/** Said with this tab's microphone: the answer comes as for something written. */
export function chatAsked(id) {
  c.asked.set(id, Date.now());
  waitFor(id);
}

/** How long the dots wait for an answer that does not start (a stopped or failed order says nothing). */
const WAIT_DOTS = 90 * 1000;

/** Asked something: the dots until its answer starts. */
function waitFor(id) {
  c.waiting.set(id, Date.now());
  clearTimeout(c.waitTimer);
  c.waitTimer = setTimeout(() => { if (c.active) render(); }, WAIT_DOTS + 100);
  if (c.active && id === c.id) render();
}

/** It is thinking or doing something and nothing of its answer is being written yet. */
function thinking(lines, assistant) {
  const last = lines[lines.length - 1];
  if (last?.role === 'assistant' && !last.final) return false;
  const asked = c.waiting.get(assistant.id);
  return !!assistant.busy || (asked !== undefined && Date.now() - asked < WAIT_DOTS);
}

/** Its bubble with three dots, last in the chat (one element, kept). */
let typing = null;

function typingRow(icon) {
  if (!typing) {
    typing = document.createElement('div');
    typing.className = 'chat-row typing-row';
    const avatar = document.createElement('span');
    avatar.className = 'chat-avatar';
    const bubble = document.createElement('div');
    bubble.className = 'bubble assistant typing';
    bubble.setAttribute('aria-label', ctx.t('pwa.chat.thinking'));
    bubble.append(document.createElement('i'), document.createElement('i'), document.createElement('i'));
    typing.append(avatar, bubble);
  }
  const avatar = typing.firstElementChild;
  if (avatar.dataset.icon !== (icon ?? '')) {
    avatar.dataset.icon = icon ?? '';
    avatar.replaceChildren();
    if (icon) {
      const img = new Image();
      img.alt = '';
      img.src = 'api/icon/' + icon + '.png';
      avatar.append(img);
    }
  }
  return typing;
}
