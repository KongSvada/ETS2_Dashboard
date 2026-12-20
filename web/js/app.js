import { mount } from './engine.js';
import { PAGES, base, STYLE_PAGES, STYLE_NAMES, ICONS, esc, prettyKey, setNumberLocale } from './pages.js';
import { T, setLang, getLang, translateTree } from './i18n.js';

// ---------------- State ----------------
const S = {
  tel: {}, pc: {}, nav: {}, state: null, ctx: {}, career: null,
  online: false, blink: false,
  ui: { zoom: 0.45, pcPage: 0, pcEdit: false, pcSel: null, hideRoute: false, liked: false, styleOverride: null },
};
const TOKEN_KEY = 'ets2dash.token';
const params = new URLSearchParams(location.search);
if (params.get('token')) { localStorage.setItem(TOKEN_KEY, params.get('token')); }
// A new pairing from the QR code. A Home Screen app (iPad) keeps the address it was added with, ?pair=… included,
// so the same code again must not throw away a pairing that already worked.
if (params.get('pair') && params.get('pair') !== localStorage.getItem('ets2dash.pairCode')) { localStorage.removeItem(TOKEN_KEY); }
let token = localStorage.getItem(TOKEN_KEY);
let ws = null, retry = 0;
const app = window.ETS2App; // Android bridge (only in the APK)

// ---------------- Scaling to the tablet screen ----------------
// Phones (shortest side under 600 px) get their own pages that fit the screen instead of a scaled tablet page.
// ?view=phone or ?view=tablet overrides the guess and is remembered.
if (params.get('view')) localStorage.setItem('ets2dash.view', params.get('view'));
const PHONE = (localStorage.getItem('ets2dash.view') || (Math.min(screen.width, screen.height) < 600 ? 'phone' : 'tablet')) === 'phone';
if (PHONE) document.body.classList.add('phone');
const stage = document.getElementById('stage');
function fit() {
  if (PHONE) { stage.style.transform = ''; return; }
  const s = Math.min(innerWidth / 1280, innerHeight / 800);
  stage.style.transform = `translate(-50%, -50%) scale(${s})`;
}
addEventListener('resize', fit); fit();

// ---------------- Connection ----------------
function connect() {
  if (!token) { showPairing(); return; }
  const proto = location.protocol === 'https:' ? 'wss' : 'ws';
  ws = new WebSocket(`${proto}://${location.host}/ws?token=${encodeURIComponent(token)}`);
  ws.onopen = () => { S.online = true; retry = 0; banner(null); send({ t: 'page', page: currentRoute() }); render(); };
  ws.onmessage = e => {
    try { onMessage(JSON.parse(e.data)); } catch (err) { console.error(err); }
  };
  ws.onclose = ev => {
    S.online = false; render();
    if (!token) return;
    banner(T('Mistet kontakten med PC-en – prøver igjen …'));
    setTimeout(connect, Math.min(10000, 1000 * ++retry));
  };
  ws.onerror = () => {
    // A rejected token shows up as an error before open: ask the PC if it still knows us.
    fetch(`/api/check?token=${encodeURIComponent(token)}`).then(r => {
      if (r.status === 401) { localStorage.removeItem(TOKEN_KEY); token = null; showPairing(); }
    }).catch(() => {});
  };
}
export function send(msg) { if (ws && ws.readyState === 1) ws.send(JSON.stringify(msg)); }

function onMessage({ t, d }) {
  switch (t) {
    case 'tel': S.tel = d; break;
    case 'pc': S.pc = d; break;
    case 'nav': S.nav = d; break;
    case 'ctx': S.ctx = d; if (currentRoute() === 'instrumenter') route(); break;
    case 'state':
      S.state = d; S.ctx = d.ctx || S.ctx;
      applyLang(d.device?.lang || '');
      if (!location.hash && d.device?.startPage) location.hash = '#/' + d.device.startPage;
      whatsNew(d);
      break;
    case 'career': S.career = d; break;
    case 'toast': toast(d); break;
    case 'identify': identify(d.name); break;
    case 'unlocked': if (pinResolve) pinResolve(d.ok); break;
    case 'keyCapture': if (captureCb) captureCb(d); break;
    case 'keysImported': keysImported(d); break;
    case 'unpaired': localStorage.removeItem(TOKEN_KEY); token = null; ws?.close(); showPairing(); return;
  }
  scheduleRender();
}

// ---------------- Language ----------------
// Each tablet has its own language ("" = follow the tablet). Translated pages are drawn again from scratch on a change.
setLang(localStorage.getItem('ets2dash.lang') || '');
setNumberLocale(getLang());
function applyLang(l) {
  localStorage.setItem('ets2dash.lang', l || '');
  if (!setLang(l)) return;
  setNumberLocale(getLang());
  pageKey = null; wantKey = null; route();
  styleButton(false); styleButton(!PHONE && currentRoute() === 'instrumenter');
}

// ---------------- Router ----------------
const ROUTES = {
  knapper: 'knapper', instrumenter: null, pc: 'pc', media: 'media', oppsett: 'oppsett',
  'oppsett/profiler': 'profiler', 'oppsett/nettbrett': 'nettbrett', 'oppsett/hjelp': 'hjelp', 'oppsett/karriere': 'karriere',
};
const templates = {};
let update = null, pageKey = null, wantKey = null;

function currentRoute() { return (location.hash || '#/instrumenter').slice(2) || 'instrumenter'; }

function styleNow() { return S.ui.styleOverride || S.ctx?.style || 'standard'; }

const PHONE_ROUTES = { knapper: 'knapper', instrumenter: 'instr', media: 'media', pc: 'pc', oppsett: 'oppsett' };
const PHONE_DATA = { knapper: 'knapper', instr: 'phone-instr', traktor: 'style-traktor', media: 'media', pc: 'pc', oppsett: 'phone-oppsett' };

async function route() {
  const r = currentRoute();
  let key = ROUTES[r] === undefined ? 'knapper' : ROUTES[r];
  if (r === 'instrumenter') key = STYLE_PAGES[styleNow()] || 'style-standard';
  let file = `pages/${key}.html`;
  if (PHONE) {
    let k = PHONE_ROUTES[r.split('/')[0]] || 'knapper';
    if (k === 'instr' && styleNow() === 'traktor') k = 'traktor';
    key = 'ph:' + k; file = `pages-phone/${k}.html`;
  }
  if (key === pageKey || key === wantKey) return;
  wantKey = key;
  if (!templates[key]) templates[key] = await (await fetch(file)).text();
  if (wantKey !== key) return;
  update = mount(stage, templates[key]);
  pageKey = key; wantKey = null;
  styleButton(!PHONE && r === 'instrumenter');
  send({ t: 'page', page: r.split('/')[0] });
  render();
}
addEventListener('hashchange', route);

let pending = false;
function scheduleRender() { if (!pending) { pending = true; requestAnimationFrame(() => { pending = false; render(); }); } }
function render() {
  if (!update || !pageKey) return;
  const fn = PAGES[PHONE ? PHONE_DATA[pageKey.slice(3)] : pageKey];
  const r = currentRoute().split('/')[0];
  const tabs = { knapper: r === 'knapper' ? 'on' : '', instrumenter: r === 'instrumenter' ? 'on' : '', media: r === 'media' ? 'on' : '', pc: r === 'pc' ? 'on' : '', oppsett: r === 'oppsett' ? 'on' : '' };
  try { update({ ...base(S, act), tabs, ...(fn ? fn(S, act) : {}) }); } catch (e) { console.error(e); }
  translateTree(stage);
  nightDim();
}
setInterval(() => { S.blink = !S.blink; scheduleRender(); }, 500);

// ---------------- Actions used by the pages ----------------
const CATALOG = {
  'stat:disk': ['Diskplass', 'stat'], 'stat:gpu': ['GPU-bruk', 'stat'], 'stat:gputemp': ['GPU-temperatur', 'stat'], 'stat:cpu': ['CPU-bruk', 'stat'],
  'stat:ram': ['Minne (RAM)', 'stat'], 'stat:ping': ['Ping', 'stat'], 'stat:net': ['Nettverk opp/ned', 'stat'], 'stat:clock': ['Klokke', 'stat'],
  'mic-toggle': ['Demp mikrofon', 'Windows'], 'vol-up': ['Volum opp', ''], 'vol-down': ['Volum ned', ''], 'vol-mute': ['Demp all lyd', ''],
  'audio-next-device': ['Bytt lydkilde', ''], 'mute-app:eurotrucks2.exe': ['Demp spillet', 'Kun ETS2'],
  'discord-mute': ['Discord: mikrofon', 'Hurtigtast'], 'discord-deafen': ['Discord: demp lyd', 'Hurtigtast'], 'discord-stream': ['Discord-stream', 'Eksperimentell'], 'discord-ptt': ['Push-to-talk', 'Hold inne'],
  'media-playpause': ['Spill/pause', 'Spotify'], 'media-next': ['Neste låt', 'Spotify'], 'media-prev': ['Forrige låt', 'Spotify'],
  'screenshot': ['Skjermbilde', 'Game Bar'], 'clip': ['Lagre klipp', 'Siste 30 sek'], 'record': ['Start/stopp opptak', 'Game Bar'],
  'launch:steam://rungameid/227300': ['Start ETS2', 'Steam'], 'launch:steam://rungameid/270880': ['Start ATS', 'Steam'], 'hotkey:': ['Egen tastekombinasjon', ''],
  '': ['Tom rute', ''],
};
const PC_ICONS = {
  stat: 'M3 12h4l3-8 4 16 3-8h4', 'mic-toggle': 'M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z M5 11a7 7 0 0 0 14 0 M12 18v3',
  micOff: 'M3 3l18 18 M9 9v3a3 3 0 0 0 5 2.2 M15 10V6a3 3 0 0 0-6 0 M5 11a7 7 0 0 0 11 5.7 M19 11a7 7 0 0 1-.5 2.6 M12 18v3',
  'vol-up': 'M4 9v6h4l5 4V5L8 9z M16 12h5 M18.5 9.5v5', 'vol-down': 'M4 9v6h4l5 4V5L8 9z M16 12h5', 'vol-mute': 'M4 9v6h4l5 4V5L8 9z M16 9l5 6 M21 9l-5 6',
  'audio-next-device': 'M4 15v-3a8 8 0 0 1 16 0v3 M4 15h3v5H4z M17 15h3v5h-3z', 'discord-deafen': 'M4 15v-3a8 8 0 0 1 16 0v3 M4 15h3v5H4z M17 15h3v5h-3z',
  'discord-mute': 'M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z M5 11a7 7 0 0 0 14 0', 'discord-stream': 'M3 6h18v12H3z M10 9.5v5l4.5-2.5z',
  'discord-ptt': 'M12 3a3 3 0 0 0-3 3v6a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3z M8 21h8', 'media-playpause': 'M7 5h3.5v14H7z M13.5 5H17v14h-3.5z', play: 'M8 5v14l11-7z',
  'media-next': 'M5 5v14l10-7z M17 5v14', 'media-prev': 'M19 5v14L9 12z M7 5v14', screenshot: 'M3 8h4l2-3h6l2 3h4v11H3z M12 10a3 3 0 1 0 0 6 3 3 0 1 0 0-6',
  clip: 'M4 6h16v12H4z M4 10h16 M8 6l2 4 M13 6l2 4', record: 'M12 4a8 8 0 1 0 0 16 8 8 0 1 0 0-16 M12 9a3 3 0 1 0 0 6 3 3 0 1 0 0-6',
  launch: 'M2 6h11v10H2z M13 9h4l4 4v3h-8z M6 18a2 2 0 1 0 0 .1 M17 18a2 2 0 1 0 0 .1', mute: 'M4 9v6h4l5 4V5L8 9z M16 9l5 6 M21 9l-5 6',
  hotkey: 'M3 7h18v10H3z M7 11h.01 M11 11h.01 M15 11h.01 M7 14h10', add: 'M12 5v14 M5 12h14',
};
const nb = new Intl.NumberFormat('nb-NO', { maximumFractionDigits: 0 });
const nb1 = new Intl.NumberFormat('nb-NO', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

function statValue(id, pc) {
  switch (id) {
    case 'stat:disk': return [`${nb.format(pc.diskFreeGb || 0)} GB`, `ledig på ${pc.diskName || 'C:'}`, 100 - Math.round((pc.diskFreeGb || 0) / (pc.diskTotalGb || 1) * 100)];
    case 'stat:gpu': return pc.gpuAvailable ? [`${pc.gpuPercent} %`, `${pc.gpuTemp} °C`, pc.gpuPercent] : ['–', 'ingen Nvidia', 0];
    case 'stat:gputemp': return pc.gpuAvailable ? [`${pc.gpuTemp} °C`, pc.gpuName || 'GPU', Math.min(100, pc.gpuTemp)] : ['–', 'ingen Nvidia', 0];
    case 'stat:cpu': return [`${pc.cpuPercent || 0} %`, 'prosessor', pc.cpuPercent || 0];
    case 'stat:ram': return [`${nb1.format(pc.ramUsedGb || 0)} GB`, `av ${nb.format(pc.ramTotalGb || 0)} GB`, Math.round((pc.ramUsedGb || 0) / (pc.ramTotalGb || 1) * 100)];
    case 'stat:ping': return pc.pingMs >= 0 ? [`${pc.pingMs} ms`, pc.pingMs < 40 ? 'god' : pc.pingMs < 100 ? 'ok' : 'treg', Math.min(100, pc.pingMs)] : ['–', 'ingen svar', 100];
    case 'stat:net': return [`${nb1.format(pc.netDownMbit || 0)}`, `↓ / ${nb1.format(pc.netUpMbit || 0)} ↑ Mbit`, Math.min(100, pc.netDownMbit || 0)];
    case 'stat:clock': return [pc.clock || '', 'klokka', 0];
  }
  return ['', '', 0];
}

const act = {
  send,
  ui(patch) { Object.assign(S.ui, patch); scheduleRender(); },
  profile() {
    const id = S.ctx?.profileId;
    return S.state?.profiles?.find(p => p.id === id) || S.state?.profiles?.[0];
  },
  key(b, phase) {
    if (phase === 'down') { haptic(15); send({ t: 'key', id: b.id, phase: b.hold ? 'down' : 'tap' }); }
    else if (b.hold) send({ t: 'key', id: b.id, phase: 'up' });
  },
  pc(action, phase = 'tap') { haptic(15); send({ t: 'pc', action, phase }); },
  toast,
  lockToggle() {
    if (!S.state?.pinSet) { toast({ kind: 'info', title: 'Ingen PIN satt', text: 'PIN-kode settes i kontrollpanelet på PC-en.' }); return; }
    if (S.state.unlocked) send({ t: 'lock' }); else askPin();
  },
  async guard() {
    if (!S.state?.pinSet || S.state.unlocked) return true;
    return await askPin();
  },
  pairHelp() {
    modal(`<h2>Par et nettbrett</h2><p>På PC-en: høyreklikk ETS2_Dashboard-ikonet nede ved klokka og velg <b>Par nytt nettbrett</b>. Skann QR-koden med kameraet på det nye nettbrettet og følg stegene.</p>`, [['OK', null]]);
  },
  reconnect() { ws?.close(); retry = 0; setTimeout(connect, 200); },
  async renameDevice(d) {
    if (!(await act.guard())) return;
    const name = await prompt2('Nytt navn på nettbrettet', d.name || '');
    if (name) send({ t: 'renameDevice', id: d.id, name });
  },
  confirm(title, text, ok) { modal(`<h2>${esc(title)}</h2><p>${esc(text)}</p>`, [['Avbryt', null], ['Ja', async () => { if (await act.guard()) ok(); }]]); },
  async useProfile(p) {
    if (!(await act.guard())) return;
    const truck = S.ctx?.truckId;
    if (truck && S.state.autoProfile !== false) {
      const copy = structuredClone(p);
      const others = S.state.profiles.filter(x => x.id !== p.id && x.trucks?.includes(truck));
      for (const o of others) { const c = structuredClone(o); c.trucks = c.trucks.filter(x => x !== truck); send({ t: 'saveProfile', profile: c }); }
      if (!copy.trucks.includes(truck)) copy.trucks.push(truck);
      send({ t: 'saveProfile', profile: copy });
      toast({ kind: 'good', title: `${p.name} brukes nå`, text: `for ${S.ctx.truck || truck}` });
    } else send({ t: 'setActiveProfile', id: p.id });
  },
  async newProfile() {
    if (!(await act.guard())) return;
    const name = await prompt2('Navn på ny profil', 'Ny profil');
    if (name) send({ t: 'newProfile', name, game: S.tel.game || 'ets2', truckId: S.ctx?.truckId || '' });
  },
  async editProfile(p) { if (await act.guard()) profileEditor(p); },
  mapSvg() { return mapSvg(); },
  pcStats(pc) {
    const ids = ['stat:disk', 'stat:gpu', 'stat:cpu', 'stat:ram', 'stat:ping'];
    const icons = { 'stat:disk': 'M4 6h16v12H4z M4 14h16 M16 16h.01', 'stat:gpu': 'M3 7h18v10H3z M7 17v3 M17 17v3 M8 11a2 2 0 1 0 0 .1 M14 10h4 M14 13h4', 'stat:cpu': 'M7 7h10v10H7z M10 3v4 M14 3v4 M10 17v4 M14 17v4 M3 10h4 M3 14h4 M17 10h4 M17 14h4', 'stat:ram': 'M3 8h18v8H3z M7 8v8 M11 8v8 M15 8v8', 'stat:ping': 'M2 9a15 15 0 0 1 20 0 M5 12.5a10 10 0 0 1 14 0 M8.5 16a5 5 0 0 1 7 0 M12 19.5h.01' };
    const labels = { 'stat:disk': `Disk ${pc.diskName || 'C:'}`, 'stat:gpu': pc.gpuName ? pc.gpuName.replace('NVIDIA GeForce ', '') : 'GPU', 'stat:cpu': 'CPU', 'stat:ram': 'Minne', 'stat:ping': `Ping ${pc.pingTarget || ''}` };
    return ids.map(id => {
      const [value, sub, p] = statValue(id, pc);
      const color = id === 'stat:ping' ? (pc.pingMs >= 0 && pc.pingMs < 60 ? '#3ccf6e' : '#f5a524') : '#e8e6e1';
      return { label: labels[id], value, sub, color, icon: icons[id], bar: `width: ${p}%; height: 100%; border-radius: 3px; background: ${p > 85 ? '#ef4444' : id === 'stat:disk' ? '#f5a524' : '#3ccf6e'}` };
    });
  },
  pcKeyView(k, i, page, pc, edit) {
    const base = 'display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px; border-radius: 16px; cursor: pointer; font-family: inherit; padding: 8px; min-height: 44px; touch-action: manipulation; user-select: none; -webkit-user-select: none; ';
    const sel = edit && S.ui.pcSel === i;
    const outline = sel ? ' outline: 3px solid #f5a524; outline-offset: 2px;' : edit ? ' outline: 1px dashed #3a4048; outline-offset: 3px;' : '';
    if (!k.action) {
      return { label: edit ? 'Legg til' : '', sub: '', subColor: '#5b636d', icon: edit ? PC_ICONS.add : '', pressed: 'false',
        style: base + `background: transparent; color: #5b636d; border: 2px dashed ${edit ? '#3a4048' : '#1d2126'};` + outline,
        down: e => { e.preventDefault(); if (edit) act.ui({ pcSel: i }); }, up: () => {} };
    }
    let label = k.label, sub = k.sub, icon = k.icon || PC_ICONS[k.action.split(':')[0]] || PC_ICONS[k.action] || PC_ICONS.hotkey, active = false, color = k.color || '#3b82f6';
    const m = pc.media || {};
    if (k.action.startsWith('stat:')) { const [v, s2] = statValue(k.action, pc); label = v; sub = `${CATALOG[k.action]?.[0] || ''} · ${s2}`; icon = PC_ICONS.stat; }
    if (k.action === 'mic-toggle') { active = !!pc.micMuted; label = pc.micMuted ? 'Mikrofon av' : 'Mikrofon på'; icon = pc.micMuted ? PC_ICONS.micOff : PC_ICONS['mic-toggle']; color = '#ef4444'; }
    if (k.action === 'vol-mute') { active = !!pc.muted; color = '#ef4444'; }
    if (k.action === 'vol-up' || k.action === 'vol-down') sub = pc.volumePercent != null ? `${pc.volumePercent} %` : sub;
    if (k.action === 'audio-next-device') { label = pc.outputDevice || label; sub = 'Bytt lydkilde'; active = true; color = '#3b82f6'; }
    if (k.action === 'media-playpause') { active = !!m.playing; label = m.playing ? 'Pause' : 'Spill av'; icon = m.playing ? PC_ICONS['media-playpause'] : PC_ICONS.play; color = '#22c55e'; }
    const style = base + (active ? `background: ${color}26; border: 2px solid ${color}; color: ${color};` : 'background: #181b1f; border: 2px solid #2a2f36; color: #e8e6e1;') + outline;
    const hold = k.action === 'discord-ptt' || k.action.startsWith('hotkey:');
    return { label, sub, icon, pressed: String(active), style, subColor: active ? '#e8e6e1' : '#8b929b',
      down: e => { e.preventDefault(); if (edit) { act.ui({ pcSel: i }); return; } if (!k.action.startsWith('stat:')) act.pc(k.action, hold ? 'down' : 'tap'); },
      up: e => { e.preventDefault(); if (!edit && hold) act.pc(k.action, 'up'); } };
  },
  catalogHtml() {
    const groups = S.state?.catalog || [];
    return groups.map(g => `<div style="display: flex; flex-direction: column; gap: 8px"><span style="font-size: 14px; font-weight: 600; color: #8b929b">${esc(g.group)}</span><div style="display: flex; flex-wrap: wrap; gap: 6px">${g.items.map(a => `<button type="button" data-action="${esc(a)}" style="min-height: 40px; padding: 0 12px; border-radius: 10px; background: #1d2126; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; font-weight: 500; cursor: pointer">${esc(CATALOG[a]?.[0] || a)}</button>`).join('')}</div></div>`).join('')
      + `<div style="display: flex; flex-direction: column; gap: 8px"><span style="font-size: 14px; font-weight: 600; color: #8b929b">Annet</span><div style="display: flex; flex-wrap: wrap; gap: 6px"><button type="button" data-action="" style="min-height: 40px; padding: 0 12px; border-radius: 10px; background: #1d2126; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; cursor: pointer">Tøm ruten</button></div></div>`;
  },
  async assignPc(page, action) {
    if (S.ui.pcSel == null) { toast({ kind: 'info', title: 'Velg en rute først', text: 'Trykk på ruten som skal endres.' }); return; }
    if (!(await act.guard())) return;
    let a = action;
    if (a === 'hotkey:') { const combo = await prompt2('Tastekombinasjon (f.eks. Ctrl+Shift+S)', ''); if (!combo) return; a = 'hotkey:' + combo; }
    if (a === 'launch:custom') return;
    const [label, sub] = CATALOG[action] || [a.replace(/^hotkey:/, ''), ''];
    send({ t: 'savePcKey', page, index: S.ui.pcSel, key: { action: a, label: a.startsWith('hotkey:') ? a.slice(7) : label, sub, icon: '', color: '#3b82f6' } });
    act.ui({ pcSel: null });
  },
};
window.__act = act;

// ---------------- Map drawing (Kart) ----------------
function mapSvg() {
  if (S.tel.game === 'fs25') return `<rect width="790" height="776" fill="#1b2027"></rect><text x="395" y="380" fill="#7f8a96" text-anchor="middle" style="font-family: Inter, sans-serif; font-size: 20px">${esc(T('Kart finnes bare i lastebilspillene'))}</text>`;
  const n = S.nav || {}, z = S.ui.zoom || 0.45, cx = 395, cy = 600;
  const P = (r, u) => `${(cx + r * z).toFixed(1)} ${(cy - u * z).toFixed(1)}`;
  const path = pts => { let d = ''; for (let i = 0; i < pts.length; i += 2) d += (i ? 'L' : 'M') + P(pts[i], pts[i + 1]); return d; };
  let roads = '', minor = '', ferry = '';
  for (const r of n.roads || []) {
    const d = path(r.p);
    if (r.k === 1) roads += d; else if (r.k === 3) ferry += d; else minor += d;
  }
  const w = v => Math.max(1.5, v * z / 0.45);
  let svg = `<rect width="790" height="776" fill="#1b2027"></rect>`;
  svg += `<path d="${minor}" stroke="#2f3742" stroke-width="${w(9)}" fill="none" stroke-linecap="round" stroke-linejoin="round"></path>`;
  svg += `<path d="${roads}" stroke="#47505d" stroke-width="${w(18)}" fill="none" stroke-linecap="round" stroke-linejoin="round"></path>`;
  if (ferry) svg += `<path d="${ferry}" stroke="#3a6ea5" stroke-width="3" stroke-dasharray="8 8" fill="none"></path>`;
  if (!S.ui.hideRoute) for (const r of n.route || []) {
    const d = path(r);
    svg += `<path d="${d}" stroke="#1f5fbf" stroke-width="${w(16)}" fill="none" stroke-linecap="round" stroke-linejoin="round"></path><path d="${d}" stroke="#3e8ef7" stroke-width="${w(11)}" fill="none" stroke-linecap="round" stroke-linejoin="round"></path>`;
  }
  for (const l of n.labels || []) {
    const x = cx + l.r * z, y = cy - l.u * z;
    if (x < -50 || x > 840 || y < -20 || y > 800) continue;
    svg += `<text x="${x.toFixed(0)}" y="${y.toFixed(0)}" fill="#aeb4bc" text-anchor="middle" style="font-family: Inter, sans-serif; font-size: 16px; font-weight: 600; paint-order: stroke; stroke: #1b2027; stroke-width: 4px">${esc(l.name)}</text>`;
  }
  if (!n.ready && !S.tel.demo) svg += `<text x="395" y="380" fill="#7f8a96" text-anchor="middle" style="font-family: Inter, sans-serif; font-size: 18px">${esc(T(n.status || 'Kartet lastes …'))}</text>`;
  svg += `<circle cx="${cx}" cy="${cy}" r="30" fill="#3e8ef7" opacity="0.25"></circle><circle cx="${cx}" cy="${cy}" r="17" fill="#3e8ef7" stroke="#fff" stroke-width="4"></circle><path d="M${cx} ${cy - 11} ${cx + 7} ${cy + 7} ${cx} ${cy + 3} ${cx - 7} ${cy + 7}Z" fill="#fff"></path>`;
  return svg;
}

// Pinch with two fingers to zoom the map, double-tap to reset (mouse wheel on a PC).
let pinch = null, lastTap = 0;
const zclamp = z => Math.max(0.12, Math.min(2.5, z));
const fingers = t => Math.hypot(t[0].clientX - t[1].clientX, t[0].clientY - t[1].clientY);
const onMap = e => e.target?.closest?.('[data-map]');
document.addEventListener('touchstart', e => {
  if (!onMap(e)) return;
  if (e.touches.length === 2) { pinch = { d: fingers(e.touches) || 1, z: S.ui.zoom || 0.45 }; e.preventDefault(); }
  else if (e.touches.length === 1) { const now = Date.now(); if (now - lastTap < 300) act.ui({ zoom: 0.45 }); lastTap = now; }
}, { passive: false });
document.addEventListener('touchmove', e => {
  if (!pinch || e.touches.length !== 2) return;
  e.preventDefault();
  const z = zclamp(pinch.z * fingers(e.touches) / pinch.d);
  if (Math.abs(z - (S.ui.zoom || 0.45)) > 0.003) act.ui({ zoom: z });
}, { passive: false });
document.addEventListener('touchend', e => { if (e.touches.length < 2) pinch = null; });
document.addEventListener('wheel', e => {
  if (!onMap(e)) return;
  e.preventDefault();
  act.ui({ zoom: zclamp((S.ui.zoom || 0.45) * (e.deltaY < 0 ? 1.12 : 1 / 1.12)) });
}, { passive: false });

// ---------------- Overlays ----------------
const overlay = document.getElementById('overlay');

function banner(text) {
  let b = document.getElementById('banner');
  if (!text) { b?.remove(); return; }
  if (!b) { b = document.createElement('div'); b.id = 'banner'; overlay.appendChild(b); }
  b.textContent = T(text);
}

const TOAST_ICONS = { fine: ICONS.arrive, info: 'M12 3a9 9 0 1 0 0 18 9 9 0 1 0 0-18 M12 8h.01 M11 12h1v5h1', warn: 'M12 3 2 20h20z M12 9v5 M12 17h.01', danger: 'M12 3 2 20h20z M12 9v5 M12 17h.01', good: 'M5 12l5 5 9-10' };
function toast(d) {
  const box = document.getElementById('toasts');
  const el = document.createElement('div');
  el.className = `toast ${d.kind || 'info'}`;
  el.innerHTML = `<svg viewBox="0 0 24 24" width="30" height="30" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${TOAST_ICONS[d.kind] || TOAST_ICONS.info}"></path></svg><div><b>${esc(T(d.title))}</b>${d.text ? `<span>${esc(T(d.text))}</span>` : ''}</div>`;
  box.appendChild(el);
  if (d.sound !== false) beep(d.kind);
  if (d.vibrate) haptic(250);
  setTimeout(() => el.classList.add('out'), 4500);
  setTimeout(() => el.remove(), 5000);
  while (box.children.length > 3) box.firstChild.remove();
}

let audioCtx;
function beep(kind) {
  try {
    audioCtx ||= new AudioContext();
    const o = audioCtx.createOscillator(), g = audioCtx.createGain();
    o.frequency.value = kind === 'danger' ? 520 : kind === 'good' ? 880 : 700;
    g.gain.setValueAtTime(0.0001, audioCtx.currentTime);
    g.gain.exponentialRampToValueAtTime(0.15, audioCtx.currentTime + 0.02);
    g.gain.exponentialRampToValueAtTime(0.0001, audioCtx.currentTime + 0.25);
    o.connect(g).connect(audioCtx.destination); o.start(); o.stop(audioCtx.currentTime + 0.3);
  } catch { }
}
function haptic(ms) { try { if (app?.vibrate) app.vibrate(ms); else navigator.vibrate?.(ms); } catch { } }

function modal(html, buttons) {
  return new Promise(resolve => {
    const wrap = document.createElement('div');
    wrap.className = 'modal-wrap';
    wrap.innerHTML = `<div class="modal">${html}<div class="modal-buttons"></div></div>`;
    const bar = wrap.querySelector('.modal-buttons');
    buttons.forEach(([label, fn], i) => {
      const b = document.createElement('button');
      b.type = 'button'; b.textContent = label; b.className = i === buttons.length - 1 ? 'primary' : '';
      b.onclick = async () => { const r = fn ? await fn(wrap) : null; if (r !== false) { wrap.remove(); resolve(r); } };
      bar.appendChild(b);
    });
    overlay.appendChild(wrap);
    translateTree(wrap);
    wrap.querySelector('input')?.focus();
  });
}

function prompt2(title, value) {
  return modal(`<h2>${esc(title)}</h2><input type="text" maxlength="40" value="${esc(value)}" aria-label="${esc(title)}">`,
    [['Avbryt', () => null], ['Lagre', w => w.querySelector('input').value.trim() || null]]);
}

let pinResolve = null;
function askPin() {
  return new Promise(resolve => {
    let pin = '';
    const wrap = document.createElement('div');
    wrap.className = 'modal-wrap';
    const keys = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '⌫', '0', 'OK'];
    wrap.innerHTML = `<div class="modal pin"><h2>Skriv inn PIN-kode</h2><div class="pin-dots"></div><div class="pin-pad">${keys.map(k => `<button type="button" data-k="${k}">${k}</button>`).join('')}</div><div class="modal-buttons"><button type="button" data-k="x">Avbryt</button></div></div>`;
    const dots = wrap.querySelector('.pin-dots');
    const draw = () => { dots.textContent = '•'.repeat(pin.length) || ' '; };
    draw();
    wrap.addEventListener('click', e => {
      const k = e.target.closest('button')?.dataset.k;
      if (!k) return;
      if (k === 'x') { wrap.remove(); resolve(false); return; }
      if (k === '⌫') pin = pin.slice(0, -1);
      else if (k === 'OK') {
        pinResolve = ok => { pinResolve = null; if (ok) { wrap.remove(); resolve(true); } else { pin = ''; draw(); wrap.querySelector('.modal').classList.add('shake'); setTimeout(() => wrap.querySelector('.modal')?.classList.remove('shake'), 400); } };
        send({ t: 'unlock', pin });
        return;
      } else if (pin.length < 8) pin += k;
      draw();
    });
    overlay.appendChild(wrap);
    translateTree(wrap);
  });
}

function identify(name) {
  const el = document.createElement('div');
  el.className = 'identify';
  el.innerHTML = `<span>${esc(T('Dette nettbrettet heter'))}</span><b>${esc(name)}</b>`;
  overlay.appendChild(el);
  haptic(400);
  setTimeout(() => el.remove(), 8000);
  el.onclick = () => el.remove();
}

function whatsNew(st) {
  const key = 'ets2dash.seenVersion';
  const seen = localStorage.getItem(key);
  if (!st.version || seen === st.version) return;
  localStorage.setItem(key, st.version);
  if (!seen) return; // first start: no news
  const md = st.changelog || '';
  const section = md.split(/\n## /).find(s => s.startsWith(`[${st.version}]`) || s.startsWith(st.version) || s.startsWith(`v${st.version}`));
  const lines = (section || '').split('\n').slice(1).filter(l => l.trim().startsWith('-')).slice(0, 10).map(l => `<li>${esc(l.replace(/^\s*-\s*/, ''))}</li>`).join('');
  modal(`<h2>Hva er nytt i versjon ${esc(st.version)}</h2>${lines ? `<ul>${lines}</ul>` : '<p>Appen er oppdatert.</p>'}`, [['Fint!', null]]);
}

// Style picker on the instrument page
function styleButton(show) {
  let b = document.getElementById('style-btn');
  if (!show) { b?.remove(); return; }
  if (b) return;
  b = document.createElement('button');
  b.id = 'style-btn'; b.type = 'button'; b.textContent = T('Stil');
  b.onclick = stylePicker;
  overlay.appendChild(b);
}
function stylePicker() {
  const cur = styleNow();
  const truck = S.ctx?.truck || S.ctx?.truckId || 'denne lastebilen';
  const list = ['auto', ...Object.keys(STYLE_PAGES)];
  const html = `<h2>Velg instrumentstil</h2><p>Gjelder nå. Trykk «Husk» for å bruke stilen hver gang du kjører ${esc(truck)}.</p><div class="style-list">${list.map(s => `<button type="button" data-s="${s}" class="${(s === 'auto' ? !S.ui.styleOverride : s === cur && S.ui.styleOverride) ? 'on' : ''}">${esc(STYLE_NAMES[s])}${s === 'auto' ? ` – ${esc(STYLE_NAMES[S.ctx?.autoStyle] || '')}` : ''}</button>`).join('')}</div>`;
  let chosen = S.ui.styleOverride || 'auto';
  modal(html, [['Lukk', null], ['Husk for denne bilen', () => { if (S.ctx?.truckId) { send({ t: 'setTruckStyle', truckId: S.ctx.truckId, style: chosen }); toast({ kind: 'good', title: 'Lagret', text: `${T(STYLE_NAMES[chosen])} – ${truck}` }); S.ui.styleOverride = null; } }]]);
  document.querySelector('.style-list').onclick = e => {
    const s = e.target.closest('button')?.dataset.s; if (!s) return;
    chosen = s;
    document.querySelectorAll('.style-list button').forEach(x => x.classList.toggle('on', x.dataset.s === s));
    S.ui.styleOverride = s === 'auto' ? null : s;
    pageKey = null; wantKey = null; route();
  };
}

// Profile editor (buttons, keys, style, truck link)
// Keys can be typed, caught from the PC keyboard ("Trykk på PC"), or fetched from the game's own key settings.
let captureCb = null;
function profileEditor(p) {
  const prof = structuredClone(p);
  const rows = prof.buttons.map((b, i) => `<tr><td><input data-i="${i}" data-f="label" value="${esc(b.label)}" maxlength="24" aria-label="Navn"></td><td><div class="key-cell"><input data-i="${i}" data-f="key" value="${esc(prettyKey(b.key))}" maxlength="24" aria-label="Tast"><button type="button" class="cap" data-cap="${i}">Trykk på PC</button></div></td><td><input type="checkbox" data-i="${i}" data-f="hold" ${b.hold ? 'checked' : ''} aria-label="Hold inne"></td></tr>`).join('');
  const styles = ['auto', ...Object.keys(STYLE_PAGES)].map(s => `<option value="${s}" ${prof.style === s ? 'selected' : ''}>${esc(T(STYLE_NAMES[s]))}</option>`).join('');
  const truck = S.ctx?.truckId;
  const html = `<h2>Rediger ${esc(prof.name)}</h2>
    <div class="form-row"><label>Navn <input data-f="name" value="${esc(prof.name)}" maxlength="24"></label><label>Instrumentstil <select data-f="style">${styles}</select></label></div>
    ${truck && prof.game !== 'fs25' ? `<label class="check"><input type="checkbox" data-f="truck" ${prof.trucks.includes(truck) ? 'checked' : ''}> Bruk for ${esc(S.ctx.truck || truck)}</label>` : ''}
    <div class="import-row"><button type="button" class="import">Hent tastene fra spillet</button><span class="hint">Leser tastene du har satt i spillet og lagrer dem med en gang.</span></div>
    <div class="table-wrap"><table><thead><tr><th>Knapp</th><th>Tast i spillet</th><th>Hold</th></tr></thead><tbody>${rows}</tbody></table></div>
    <p class="hint">«Trykk på PC» venter i 10 sekunder på en tast fra PC-tastaturet. Du kan også skrive: bokstaver, tall, F1–F12, Space, Enter, piltaster og kombinasjoner som Ctrl+F1.</p>`;
  const done = modal(html, [['Slett profil', () => act.confirm(`Slette ${prof.name}?`, 'Dette kan ikke angres.', () => send({ t: 'deleteProfile', id: prof.id }))], ['Avbryt', null], ['Lagre', w => {
    w.querySelectorAll('[data-i]').forEach(inp => {
      const b = prof.buttons[+inp.dataset.i];
      if (inp.dataset.f === 'hold') b.hold = inp.checked; else b[inp.dataset.f] = inp.value.trim();
    });
    prof.name = w.querySelector('[data-f=name]').value.trim() || prof.name;
    prof.style = w.querySelector('[data-f=style]').value;
    const tr = w.querySelector('[data-f=truck]');
    if (tr && truck) { prof.trucks = prof.trucks.filter(x => x !== truck); if (tr.checked) prof.trucks.push(truck); }
    send({ t: 'saveProfile', profile: prof });
  }]]);
  const wrap = overlay.lastElementChild;
  wrap.querySelector('.import').onclick = () => { send({ t: 'importKeys', id: prof.id }); wrap.remove(); };
  wrap.querySelectorAll('[data-cap]').forEach(btn => {
    btn.onclick = () => {
      const inp = wrap.querySelector(`input[data-i="${btn.dataset.cap}"][data-f="key"]`);
      wrap.querySelectorAll('[data-cap]').forEach(x => { x.disabled = true; });
      btn.classList.add('waiting');
      const before = inp.value;
      inp.value = ''; inp.placeholder = T('Trykk tasten på PC-tastaturet nå …');
      captureCb = d => {
        if (d.state === 'listening') return;
        captureCb = null;
        wrap.querySelectorAll('[data-cap]').forEach(x => { x.disabled = false; });
        btn.classList.remove('waiting');
        inp.placeholder = '';
        if (d.state === 'done' && d.key) { inp.value = prettyKey(d.key); haptic(30); }
        else { inp.value = before; toast({ kind: 'warn', title: 'Fikk ingen tast. Prøv igjen.', sound: false }); }
      };
      send({ t: 'captureKey' });
    };
  });
  return done;
}

function keysImported(d) {
  if (!d.ok) { toast({ kind: 'warn', title: 'Hent fra spillet', text: d.message }); return; }
  const changed = (d.updated || []).map(u => `<li><b>${esc(u.label)}</b>: ${esc(prettyKey(u.from) || '–')} → ${esc(prettyKey(u.to))}</li>`).join('');
  const missing = (d.missing || []).map(m => `<li>${esc(m)}</li>`).join('');
  modal(`<h2>Tastene er hentet fra spillet</h2>
    ${changed ? `<ul>${changed}</ul>` : '<p>Ingen endringer – tastene stemte allerede.</p>'}
    ${missing ? `<p>Uten tast i spillet (bare ratt/håndkontroll):</p><ul>${missing}</ul>` : ''}
    <p class="hint">${esc(d.source || '')}</p>`, [['OK', null]]);
}

// ---------------- Pairing screen ----------------
async function showPairing() {
  const code = params.get('pair') || '';
  const model = app?.model ? app.model() : (navigator.userAgentData?.platform || 'nettleser');
  overlay.innerHTML = `<div class="pairing"><h1>Koble til PC-en</h1>
    <p>På PC-en: åpne ETS2_Dashboard (ikonet ved klokka) → <b>Par nytt nettbrett</b>. Skriv inn koden som vises der, og gi nettbrettet et navn.</p>
    <label>Kode <input id="pcode" inputmode="numeric" maxlength="6" value="${esc(code)}" placeholder="123456"></label>
    <label>Navn på nettbrettet <input id="pname" maxlength="30" placeholder="F.eks. Førerhus"></label>
    <button type="button" id="pgo">Koble til</button><p id="perr" class="err"></p></div>`;
  const go = async () => {
    const res = await fetch('/api/pair', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ code: document.getElementById('pcode').value, name: document.getElementById('pname').value, model }) });
    const j = await res.json().catch(() => ({}));
    if (!j.ok) { document.getElementById('perr').textContent = T(j.error || 'Det gikk ikke. Prøv igjen.'); return; }
    token = j.token; localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem('ets2dash.pairCode', document.getElementById('pcode').value);
    app?.saveToken?.(token);
    overlay.innerHTML = '<div id="toasts"></div>';
    if (!navigator.standalone) history.replaceState(null, '', '/');
    connect();
  };
  translateTree(overlay);
  document.getElementById('pgo').onclick = go;
  if (code) document.getElementById('pname').focus();
}

// ---------------- Night dimming ----------------
function nightDim() {
  const t = S.tel; const h = Math.floor((t.gameMinutes || 0) / 60) % 24;
  const night = t.connected && (t.lowBeam || t.parkingLights) && (h >= 21 || h < 6);
  document.body.classList.toggle('night', !!night);
}

// ---------------- Keep the screen on (browser and iPad; the Android app does this itself) ----------------
let wakeLock = null;
async function keepAwake() {
  if (app || wakeLock || document.visibilityState !== 'visible' || !('wakeLock' in navigator)) return;
  try { wakeLock = await navigator.wakeLock.request('screen'); wakeLock.addEventListener('release', () => { wakeLock = null; }); } catch { }
}
document.addEventListener('visibilitychange', keepAwake);
document.addEventListener('pointerdown', keepAwake);

// ---------------- Start ----------------
route();
connect();
