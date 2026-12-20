// PC control panel (only reachable from this PC).
const $ = id => document.getElementById(id);
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const post = (url, body) => fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body || {}) });
let lastUrl = '', filled = false, i18n = null, adminLang = 'auto';
const T = x => (i18n ? i18n.T(x) : x);

async function loadState() {
  const s = await (await fetch('/api/admin/state')).json();
  $('ver').textContent = T('versjon') + ' ' + s.version;
  $('tel').textContent = s.telemetry; $('tel').className = 'pill' + (s.telemetry.startsWith('Spillet') ? '' : ' wait');
  $('code').textContent = s.code;
  $('exp').textContent = `(gyldig ${Math.max(0, Math.round(s.expiresIn / 60))} min til)`;
  $('addr').textContent = `http://${s.lanAddress}:${s.port}`;
  if (s.onboardUrl !== lastUrl) {
    lastUrl = s.onboardUrl;
    const qr = qrcode(0, 'M'); qr.addData(s.onboardUrl); qr.make();
    $('qr').innerHTML = qr.createSvgTag({ cellSize: 6, margin: 0, scalable: true });
  }
  $('devices').innerHTML = s.devices.map(d => `<tr><td>${esc(d.name)} ${d.online ? '<span class="on">● tilkoblet</span>' : ''}<br><span class="muted">${esc(d.model)}</span></td><td>${esc(d.id)}</td><td>${esc(d.lastSeen)}</td>
    <td><button data-a="identify" data-id="${esc(d.id)}">Vis navn</button><button data-a="rename" data-id="${esc(d.id)}" data-name="${esc(d.name)}">Gi nytt navn</button><button data-a="remove" data-id="${esc(d.id)}">Fjern</button></td></tr>`).join('') || '<tr><td colspan="4" class="muted">Ingen nettbrett er paret ennå.</td></tr>';
  $('game').innerHTML = `<dt>Telemetri</dt><dd>${esc(s.telemetry)}</dd><dt>Kart</dt><dd>${esc(s.map)}</dd>` +
    (s.games.length ? s.games.map(g => `<dt>${esc(g.game)}</dt><dd>${esc(g.folder)}<br>${g.pluginInstalled ? (g.pluginCurrent ? '<span class="on">Plugin installert</span>' : 'Plugin må oppdateres') : 'Plugin mangler'}</dd>`).join('') : '<dt>Spill</dt><dd>Fant ikke ETS2/ATS i Steam</dd>');
  $('pluginReport').textContent = s.plugin || '';
  $('upd').textContent = s.update.available ? `Versjon ${s.update.latest} er klar (du har ${s.update.current}).` : `Du har versjon ${s.update.current}${s.update.latest ? ' – det er den nyeste.' : '.'}`;
  $('install').hidden = !s.update.available;
  const c = s.career;
  $('career').innerHTML = `<dt>Kjørt</dt><dd>${c.totalKm.toLocaleString('nb-NO')} km</dd><dt>Leveranser</dt><dd>${c.deliveries}</dd><dt>Tjent</dt><dd>${c.income.toLocaleString('nb-NO')} €</dd><dt>Bøter</dt><dd>${c.fines}</dd>`;
  $('ptToday').textContent = s.playtimeToday;
  $('log').textContent = s.log;
  // 1.1: language, Farming Simulator 25, keys from the games, audio outputs
  adminLang = s.language || 'auto';
  const f = s.fs25 || {};
  $('fs25').innerHTML = `<dt>${T('Spillet')}</dt><dd>${f.found ? 'OK' : esc(T('Fant ikke Farming Simulator 25'))}</dd>` +
    `<dt>Mod</dt><dd>${f.modInstalled ? `<span class="on">${esc(T('Mod installert'))}</span>` : esc(T('Mod ikke installert'))}${f.connected ? ` · <span class="on">${esc(T('Moden sender data'))}</span>` : ''}</dd>` +
    `<dt>${T('Modmappe')}</dt><dd>${esc(f.modsDir || '')}</dd>`;
  $('fsInstall').disabled = !f.found;
  // Audio outputs for "Bytt lydkilde": redraw only when the list changes, so ticks are not lost while choosing.
  const outs = s.audioOutputs || [];
  const sig = JSON.stringify(outs.map(o => [o.id, o.name, o.isDefault, o.chosen]));
  if (sig !== audioSig && !audioDirty) {
    audioSig = sig;
    $('audioList').innerHTML = outs.map(o => `<label><input type="checkbox" value="${esc(o.id)}"${o.chosen ? ' checked' : ''}> <span>${esc(o.name || o.id)}</span>` +
      `${o.isDefault ? ` <span class="tag on">${esc(T('i bruk nå'))}</span>` : ''}${o.isVirtual ? ` <span class="tag">${esc(T('virtuell'))}</span>` : ''}</label>`).join('')
      || `<p class="muted">${esc(T('Fant ingen lydutganger.'))}</p>`;
  }
  $('profiles').innerHTML = (s.profiles || []).map(p => `<div><span><b>${esc(p.name)}</b> <span class="muted">${esc(p.game.toUpperCase())}</span></span><button type="button" data-import="${esc(p.id)}">${esc(T('Hent fra spillet'))}</button></div>`).join('');
  if (!filled) {
    filled = true;
    $('pin').placeholder = s.pinSet ? 'PIN er satt – skriv ny for å endre' : 'Ingen PIN';
    $('demo').checked = s.demo; $('autoUpdate').checked = s.autoUpdate; $('ping').value = s.pingTarget;
    $('dMute').value = s.discord.mute; $('dDeafen').value = s.discord.deafen; $('dPtt').value = s.discord.pushToTalk; $('dStream').value = s.discord.stream;
    $('extra').value = (s.extraGameFolders || [])[0] || '';
    $('lang').value = s.language || 'auto';
    $('ptOn').checked = s.playtime.enabled; $('ptBed').value = s.playtime.bedtime; $('ptDaily').value = s.playtime.dailyMinutes; $('ptWarn').value = s.playtime.warnBeforeMinutes;
  }
}

$('devices').onclick = async e => {
  const b = e.target.closest('button'); if (!b) return;
  if (b.dataset.a === 'identify') await post('/api/admin/device/identify', { id: b.dataset.id });
  if (b.dataset.a === 'rename') { const n = prompt('Nytt navn', b.dataset.name); if (n) await post('/api/admin/device/rename', { id: b.dataset.id, name: n }); }
  if (b.dataset.a === 'remove' && confirm('Fjerne nettbrettet? Det må pares på nytt.')) await post('/api/admin/device/remove', { id: b.dataset.id });
  load();
};
$('newcode').onclick = async () => { await post('/api/admin/newcode'); load(); };
$('plugin').onclick = async () => { const r = await (await post('/api/admin/plugin/install')).json(); $('pluginReport').textContent = r.report; load(); };
$('check').onclick = async () => { await post('/api/admin/update/check'); load(); };
$('install').onclick = async () => { if (confirm('Installere oppdateringen nå? Programmet starter på nytt.')) await post('/api/admin/update/install'); };
$('save').onclick = async () => {
  const body = { demo: $('demo').checked, autoUpdate: $('autoUpdate').checked, pingTarget: $('ping').value,
    discord: { mute: $('dMute').value, deafen: $('dDeafen').value, pushToTalk: $('dPtt').value, stream: $('dStream').value },
    extraGameFolders: $('extra').value.trim() ? [$('extra').value.trim()] : [], language: $('lang').value };
  if ($('pin').value.trim() !== '') body.pin = $('pin').value.trim();
  await post('/api/admin/settings', body);
  $('pin').value = ''; $('saved').textContent = 'Lagret ✓'; setTimeout(() => $('saved').textContent = '', 2500);
  filled = false; load();
};
$('ptSave').onclick = async () => {
  await post('/api/admin/settings', { playtime: { enabled: $('ptOn').checked, bedtime: $('ptBed').value.trim(), dailyMinutes: +$('ptDaily').value || 0, warnBeforeMinutes: +$('ptWarn').value || 20 } });
  filled = false; load();
};
$('clearPin').onclick = async () => { if (confirm('Fjerne PIN-koden?')) { await post('/api/admin/settings', { pin: '' }); filled = false; load(); } };
// ---- Farming Simulator 25 and keys from the games ----
$('fsInstall').onclick = async () => { const r = await (await post('/api/admin/fs25/install')).json(); $('fsReport').textContent = T(r.report); load(); };
$('profiles').onclick = async e => {
  const id = e.target.closest('[data-import]')?.dataset.import; if (!id) return;
  const r = await (await post('/api/admin/keys/import', { id })).json();
  $('keysReport').textContent = r.ok
    ? `${T('Tastene er hentet fra spillet')}: ${r.updated.length} ${T('endret')}, ${r.missing.length} ${T('uten tast')}${r.missing.length ? ' (' + r.missing.join(', ') + ')' : ''}.`
    : T(r.message);
};

// ---- Audio outputs ----
let audioSig = '', audioDirty = false;
$('audioList').onchange = () => { audioDirty = true; };
$('audioSave').onclick = async () => {
  const ids = [...$('audioList').querySelectorAll('input:checked')].map(i => i.value);
  await post('/api/admin/settings', { audioOutputs: ids });
  audioDirty = false; audioSig = ''; $('audioMsg').textContent = T('Lagret') + ' ✓'; load();
};
$('audioAuto').onclick = async () => {
  await post('/api/admin/settings', { audioOutputs: [] });
  audioDirty = false; audioSig = ''; $('audioMsg').textContent = T('Lagret') + ' ✓'; load();
};

// ---- English when chosen (or when Windows is not Norwegian) ----
function translatePage() {
  if (!i18n) return;
  i18n.setLang(adminLang);
  if (i18n.getLang() !== 'en') return;
  document.querySelectorAll('[data-en]').forEach(el => { if (el.textContent !== el.dataset.en) el.textContent = el.dataset.en; });
  i18n.translateTree(document.body);
}
async function load() { try { await loadState(); } finally { translatePage(); } }
import('/js/i18n.js').then(m => { i18n = m; load(); }).catch(() => {});
load(); setInterval(load, 4000);
