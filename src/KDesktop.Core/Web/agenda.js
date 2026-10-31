// The agenda on the phone (calendar, phase 9): the citas of the PC's calendars by days (api/calendar), as a list or as
// a month, and new, change and delete in a sheet. Which calendars it shows is chosen here (only on this phone). The PC
// says «calendar» in the event stream when something changed.
let ctx = null;
let data = null;
let days = 14;
let active = false;
let loading = false;
let mode = 'list';           // list | month
let month = null;            // the first day of the month on screen
let picked = null;           // the day picked in the month (iso)
let hidden = new Set();      // keys of the calendars not shown on this phone

const SCOPES = ['this', 'following', 'all'];

export function setupAgenda(context) {
  ctx = context;
  mode = ctx.store.get('agendaMode', 'list') === 'month' ? 'month' : 'list';
  hidden = new Set(ctx.pcStore.get('agendaHidden', []));
  ctx.$('agendaNew').addEventListener('click', () => openEditor(null, mode === 'month' ? picked : null));
  ctx.$('agendaMore').addEventListener('click', () => {
    days += 14;
    load();
  });
  for (const b of ctx.$('agendaMode').querySelectorAll('button'))
    b.addEventListener('click', () => {
      if (b.dataset.mode === mode) return;
      navigator.vibrate?.(4);
      mode = b.dataset.mode;
      ctx.store.set('agendaMode', mode);
      if (mode === 'month' && !month) toMonth(new Date());
      load();
    });
  ctx.$('monthPrev').addEventListener('click', () => stepMonth(-1));
  ctx.$('monthNext').addEventListener('click', () => stepMonth(1));
  ctx.$('monthTitle').addEventListener('click', () => {
    navigator.vibrate?.(4);
    toMonth(new Date());
    picked = isoDay(new Date());
    load();
  });
  // A swipe sideways over the month: the next or the previous one.
  let swipe = null;
  const grid = ctx.$('monthGrid');
  grid.addEventListener('pointerdown', e => { swipe = { x: e.clientX, y: e.clientY }; });
  grid.addEventListener('pointerup', e => {
    if (!swipe) return;
    const dx = e.clientX - swipe.x, dy = e.clientY - swipe.y;
    swipe = null;
    if (Math.abs(dx) > 60 && Math.abs(dx) > Math.abs(dy) * 1.5) stepMonth(dx < 0 ? 1 : -1);
  });
  toMonth(new Date());
  picked = isoDay(new Date());
}

/** The tab is on screen (or not): it reads the agenda when it shows. */
export function agendaActive(on) {
  active = on;
  if (on) {
    hidden = new Set(ctx.pcStore.get('agendaHidden', []));
    load();
  }
}

/** The PC says the calendar changed. */
export function onCalendarEvent() {
  if (active) load();
}

function toMonth(d) {
  month = new Date(d.getFullYear(), d.getMonth(), 1);
}

function stepMonth(delta) {
  navigator.vibrate?.(4);
  month = new Date(month.getFullYear(), month.getMonth() + delta, 1);
  // The picked day goes with it: today in this month, else its first day.
  const today = new Date();
  picked = today.getFullYear() === month.getFullYear() && today.getMonth() === month.getMonth() ? isoDay(today) : isoDay(month);
  load();
}

/** The first day the month grid shows (the start of the week of the 1st) and how many (six weeks). */
function gridStart() {
  const shift = (month.getDay() - firstDay() + 7) % 7;
  return new Date(month.getFullYear(), month.getMonth(), 1 - shift);
}

/** The first day of the week where the phone is (Monday, or Sunday in English). */
function firstDay() {
  try {
    const info = new Intl.Locale(lang()).weekInfo ?? new Intl.Locale(lang()).getWeekInfo?.();
    if (info?.firstDay) return info.firstDay % 7;
  } catch { /* old browsers */ }
  return lang().startsWith('en') ? 0 : 1;
}

async function load() {
  if (loading) return;
  loading = true;
  const from = mode === 'month' ? gridStart() : new Date();
  const span = mode === 'month' ? 42 : days;
  try {
    data = await ctx.api(`calendar?from=${isoDay(from)}&days=${span}`);
    data.mode = mode;
    if (mode === 'list') ctx.store.set('agenda', data);
  } catch {
    data = data?.mode === mode ? data : mode === 'list' ? ctx.store.get('agenda', null) : null;
  } finally {
    loading = false;
  }
  render();
}

function isoDay(d) {
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

function lang() { return ctx.lang(); }

/** «Hoy», «Mañana» or «jueves, 5 nov». */
function dayTitle(iso) {
  const today = isoDay(new Date());
  const tomorrow = isoDay(new Date(Date.now() + 86400000));
  if (iso === today) return ctx.t('calendar.today');
  if (iso === tomorrow) return ctx.t('calendar.tomorrow');
  const [y, m, d] = iso.split('-').map(Number);
  return new Date(y, m - 1, d).toLocaleDateString(lang(), { weekday: 'long', day: 'numeric', month: 'short' });
}

function calendarOf(item) { return data?.calendars?.find(c => c.key === item.calendar); }

function hours(item) {
  if (item.allDay) return ctx.t('calendar.allDay');
  const start = item.start.slice(11, 16);
  const end = item.end.slice(11, 16);
  return item.end.slice(0, 10) === item.start.slice(0, 10) ? `${start} – ${end}` : start;
}

/** The citas of the calendars shown on this phone. */
const shown = () => (data?.items ?? []).filter(i => !hidden.has(i.calendar));

function render() {
  for (const b of ctx.$('agendaMode').querySelectorAll('button')) b.classList.toggle('active', b.dataset.mode === mode);
  requestAnimationFrame(() => {
    const pill = ctx.$('agendaMode').querySelector('.seg-pill');
    const on = ctx.$('agendaMode').querySelector('button.active');
    if (pill && on?.offsetWidth) {
      pill.style.width = on.offsetWidth + 'px';
      pill.style.transform = `translateX(${on.offsetLeft}px)`;
    }
  });
  ctx.$('agendaNew').hidden = !(data?.calendars ?? []).some(c => c.writable);
  renderCalendars();
  ctx.$('agendaMonth').hidden = mode !== 'month';
  ctx.$('agendaMore').hidden = mode !== 'list';
  if (mode === 'month') renderMonth();
  else renderList();
}

/** One chip per calendar (with two or more): tapping it shows or hides its citas here. */
function renderCalendars() {
  const box = ctx.$('agendaCals');
  const calendars = data?.calendars?.filter(c => c.visible !== false) ?? [];
  box.hidden = calendars.length < 2;
  box.replaceChildren(...(calendars.length < 2 ? [] : calendars.map(c => {
    const chip = ctx.el('button', 'chip cal-chip' + (hidden.has(c.key) ? '' : ' on'));
    const dot = ctx.el('i', 'cal-dot');
    dot.style.background = c.color;
    chip.append(dot, document.createTextNode(c.name));
    chip.setAttribute('aria-pressed', String(!hidden.has(c.key)));
    chip.addEventListener('click', () => {
      navigator.vibrate?.(4);
      if (hidden.has(c.key)) hidden.delete(c.key);
      else if (calendars.filter(x => !hidden.has(x.key)).length > 1) hidden.add(c.key);
      else {
        // The last one shown stays: an agenda with nothing is not what anyone wants.
        ctx.toast('info', ctx.t('agenda.lastVisible'), '', 2200);
        return;
      }
      ctx.pcStore.set('agendaHidden', [...hidden]);
      render();
    });
    return chip;
  })));
}

/** The days with their citas (the list mode, or the day picked in the month). */
function renderList() {
  const list = ctx.$('agendaList');
  list.replaceChildren();
  const items = shown();
  ctx.$('agendaEmpty').hidden = items.length > 0;
  const byDay = new Map();
  for (const item of items) {
    const day = item.start.slice(0, 10) < isoDay(new Date()) ? isoDay(new Date()) : item.start.slice(0, 10);
    if (!byDay.has(day)) byDay.set(day, []);
    byDay.get(day).push(item);
  }
  for (const [day, dayItems] of [...byDay.entries()].sort()) {
    list.append(ctx.el('h3', 'section-title', dayTitle(day)));
    const group = ctx.el('div', 'group');
    for (const item of dayItems) group.append(row(item));
    list.append(group);
  }
}

/** Whether a cita is on a day (iso): it starts then, or it spans it (several days, all day or not). */
function onDay(item, iso) {
  const first = item.start.slice(0, 10);
  let last = item.end.slice(0, 10);
  // Ending at 00:00 of a day is ending the day before.
  if (!item.allDay && item.end.slice(11, 16) === '00:00' && last > first) {
    const [y, m, d] = last.split('-').map(Number);
    last = isoDay(new Date(y, m - 1, d - 1));
  }
  return first <= iso && iso <= last;
}

/** The month: a grid of six weeks with a dot per cita (in its calendar's colour); a day tapped shows its citas below. */
function renderMonth() {
  const title = month.toLocaleDateString(lang(), { month: 'long', year: 'numeric' });
  ctx.$('monthTitle').textContent = title.charAt(0).toUpperCase() + title.slice(1);
  const start = gridStart();
  const names = [];
  for (let i = 0; i < 7; i++) {
    const d = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i);
    names.push(ctx.el('span', '', d.toLocaleDateString(lang(), { weekday: 'narrow' })));
  }
  ctx.$('monthDays').replaceChildren(...names);
  const items = shown();
  const today = isoDay(new Date());
  const cells = [];
  for (let i = 0; i < 42; i++) {
    const d = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i);
    const iso = isoDay(d);
    const those = items.filter(item => onDay(item, iso));
    const cell = ctx.el('button', 'month-day');
    cell.classList.toggle('other', d.getMonth() !== month.getMonth());
    cell.classList.toggle('today', iso === today);
    cell.classList.toggle('picked', iso === picked);
    cell.append(ctx.el('b', '', String(d.getDate())));
    const dots = ctx.el('span', 'month-dots');
    for (const item of those.slice(0, 3)) {
      const dot = ctx.el('i');
      dot.style.background = calendarOf(item)?.color ?? 'var(--accent)';
      dots.append(dot);
    }
    if (those.length > 3) dots.append(ctx.el('small', '', '+'));
    cell.append(dots);
    cell.setAttribute('aria-label', `${dayTitle(iso)} · ${those.length}`);
    cell.addEventListener('click', () => {
      navigator.vibrate?.(4);
      picked = iso;
      // A day of the month before or after: that month.
      if (d.getMonth() !== month.getMonth()) {
        toMonth(d);
        load();
        return;
      }
      render();
    });
    cells.push(cell);
  }
  ctx.$('monthGrid').replaceChildren(...cells);

  // The picked day's citas, below.
  const list = ctx.$('agendaList');
  const dayItems = items.filter(item => onDay(item, picked));
  list.replaceChildren(ctx.el('h3', 'section-title', dayTitle(picked)));
  ctx.$('agendaEmpty').hidden = true;
  if (dayItems.length) {
    const group = ctx.el('div', 'group');
    for (const item of dayItems) group.append(row(item));
    list.append(group);
  } else list.append(ctx.el('p', 'muted center agenda-none', ctx.t('pwa.agenda.noneThatDay')));
}

function row(item) {
  const button = ctx.el('button', 'row row-button agenda-row');
  const bar = ctx.el('span', 'agenda-bar');
  bar.style.background = calendarOf(item)?.color ?? 'var(--accent)';
  const label = ctx.el('span', 'row-label', item.title || ctx.t('agenda.untitled'));
  const sub = [hours(item), item.location, calendarOf(item)?.name].filter(Boolean).join(' · ');
  label.append(ctx.el('span', 'row-sub', sub));
  button.append(bar, label);
  if (item.meeting) {
    const join = ctx.el('span', 'row-icon');
    join.innerHTML = ctx.svg('video');
    button.append(join);
  }
  button.addEventListener('click', () => openItem(item));
  return button;
}

/** A cita: its details, join, change and delete. */
function openItem(item) {
  navigator.vibrate?.(4);
  const writable = calendarOf(item)?.writable;
  const close = ctx.openSheet(box => {
    box.append(ctx.el('h2', '', item.title || ctx.t('agenda.untitled')));
    const day = item.start.slice(0, 10);
    box.append(ctx.el('p', '', `${dayTitle(day)} · ${hours(item)}`));
    if (item.location) box.append(ctx.el('p', '', item.location));
    if (item.notes) box.append(ctx.el('p', 'agenda-notes', item.notes));
    const buttons = ctx.el('div', 'sheet-buttons');
    if (item.meeting) {
      const join = ctx.el('button', 'btn primary', ctx.t('agenda.join'));
      join.addEventListener('click', () => window.open(item.meeting, '_blank', 'noopener'));
      buttons.append(join);
    }
    if (writable) {
      const edit = ctx.el('button', 'btn', ctx.t('agenda.edit'));
      edit.addEventListener('click', () => {
        close();
        setTimeout(() => openEditor(item), 250);
      });
      const remove = ctx.el('button', 'btn danger', ctx.t('common.delete'));
      remove.addEventListener('click', () => {
        close();
        setTimeout(() => confirmDelete(item), 250);
      });
      buttons.append(edit, remove);
    }
    box.append(buttons);
  });
}

function scopeSelect() {
  const select = ctx.el('select', 'agenda-scope');
  for (const s of SCOPES) {
    const option = ctx.el('option', '', ctx.t({ this: 'agenda.scope.this', following: 'agenda.scope.following', all: 'agenda.scope.all' }[s]));
    option.value = s;
    select.append(option);
  }
  return select;
}

function confirmDelete(item) {
  const close = ctx.openSheet(box => {
    box.append(ctx.el('h2', '', ctx.t('agenda.deleteTitle')));
    box.append(ctx.el('p', '', ctx.t('agenda.deleteText', item.title)));
    let scope = null;
    if (item.repeats) {
      scope = scopeSelect();
      box.append(field(ctx.t('agenda.scope.delete'), scope));
    }
    const buttons = ctx.el('div', 'sheet-buttons');
    const cancel = ctx.el('button', 'btn', ctx.t('common.cancel'));
    cancel.addEventListener('click', () => close());
    const remove = ctx.el('button', 'btn danger', ctx.t('common.delete'));
    remove.addEventListener('click', async () => {
      remove.disabled = true;
      if (await send({ op: 'delete', key: item.key, scope: scope?.value ?? 'this' })) close();
      remove.disabled = false;
    });
    buttons.append(cancel, remove);
    box.append(buttons);
  });
}

function field(label, input) {
  const wrap = ctx.el('label', 'field agenda-field');
  wrap.append(ctx.el('span', '', label), input);
  return wrap;
}

function input(type, value) {
  const i = document.createElement('input');
  i.type = type;
  if (value !== undefined && value !== null) i.value = value;
  return i;
}

const REMINDERS = [-1, 0, 5, 10, 15, 30, 60, 1440];

/** New (<item> null; on <day> when one is picked in the month) or changing one. */
function openEditor(item, day = null) {
  const now = new Date();
  now.setHours(now.getHours() + 1, 0, 0, 0);
  const startDay = item ? item.start.slice(0, 10) : day ?? isoDay(now);
  const startTime = item && !item.allDay ? item.start.slice(11, 16) : `${String(now.getHours()).padStart(2, '0')}:00`;
  const endTime = item && !item.allDay ? item.end.slice(11, 16) : `${String((now.getHours() + 1) % 24).padStart(2, '0')}:00`;
  const close = ctx.openSheet(box => {
    box.append(ctx.el('h2', '', ctx.t(item ? 'agenda.dialogEdit' : 'agenda.dialogNew')));
    const title = input('text', item?.title ?? '');
    title.placeholder = ctx.t('agenda.field.titleHint');
    box.append(field(ctx.t('agenda.field.title'), title));
    const allDay = input('checkbox');
    allDay.className = 'switch';
    allDay.checked = !!item?.allDay;
    const allDayRow = ctx.el('label', 'row agenda-switch');
    allDayRow.append(ctx.el('span', 'row-label', ctx.t('agenda.field.allDay')), allDay);
    box.append(allDayRow);
    const date = input('date', startDay);
    box.append(field(ctx.t('agenda.field.start'), date));
    const from = input('time', startTime);
    const to = input('time', endTime);
    const times = ctx.el('div', 'agenda-times');
    times.append(field(ctx.t('agenda.field.start'), from), field(ctx.t('agenda.field.end'), to));
    box.append(times);
    const syncTimes = () => { times.hidden = allDay.checked; };
    allDay.addEventListener('change', syncTimes);
    syncTimes();
    const place = input('text', item?.location ?? '');
    box.append(field(ctx.t('agenda.field.location'), place));
    const notes = document.createElement('textarea');
    notes.rows = 3;
    notes.value = item?.notes ?? '';
    box.append(field(ctx.t('agenda.field.notes'), notes));
    let calendar = null;
    if (!item) {
      calendar = document.createElement('select');
      for (const c of (data?.calendars ?? []).filter(c => c.writable)) {
        const option = ctx.el('option', '', c.name);
        option.value = c.key;
        option.selected = c.key === data.defaultCalendar;
        calendar.append(option);
      }
      box.append(field(ctx.t('agenda.field.calendar'), calendar));
    }
    const reminder = document.createElement('select');
    for (const m of REMINDERS) {
      const option = ctx.el('option', '', m < 0 ? ctx.t('agenda.reminder.none') : m === 0 ? ctx.t('agenda.reminder.atStart')
        : ctx.t('agenda.reminder.before', m >= 60 ? (m % 1440 === 0 ? ctx.t('calendar.days', m / 1440) : ctx.t('calendar.hours', m / 60)) : ctx.t('calendar.minutes', m)));
      option.value = String(m);
      option.selected = (item?.reminder ?? -1) === m;
      reminder.append(option);
    }
    box.append(field(ctx.t('agenda.field.reminder'), reminder));
    let scope = null;
    if (item?.repeats) {
      scope = scopeSelect();
      box.append(field(ctx.t('agenda.scope.change'), scope));
    }
    const buttons = ctx.el('div', 'sheet-buttons');
    const cancel = ctx.el('button', 'btn', ctx.t('common.cancel'));
    cancel.addEventListener('click', () => close());
    const save = ctx.el('button', 'btn primary', ctx.t('agenda.save'));
    save.addEventListener('click', async () => {
      if (!title.value.trim()) {
        title.focus();
        return;
      }
      let end = allDay.checked ? null : `${date.value} ${to.value}`;
      if (end && to.value < from.value) {
        const next = new Date(date.value);
        next.setDate(next.getDate() + 1);
        end = `${isoDay(next)} ${to.value}`;
      }
      const cita = {
        title: title.value.trim(),
        start: allDay.checked ? date.value : `${date.value} ${from.value}`,
        end,
        allDay: allDay.checked,
        location: place.value,
        notes: notes.value,
        reminder: Number(reminder.value),
        calendar: calendar?.value,
      };
      save.disabled = true;
      const ok = item ? await send({ op: 'change', key: item.key, scope: scope?.value ?? 'this', cita }) : await send({ op: 'add', cita });
      save.disabled = false;
      if (ok) close();
    });
    buttons.append(cancel, save);
    box.append(buttons);
  });
}

async function send(body) {
  try {
    await ctx.api('calendar', { method: 'POST', body });
    navigator.vibrate?.(8);
    load();
    return true;
  } catch (e) {
    ctx.toast('error', ctx.t('agenda.errorTitle'), e.data?.message ?? '', 4000);
    return false;
  }
}
