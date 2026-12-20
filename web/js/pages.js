// Live values for every page template. Each function gets the app state S and an `act` helper object.
let nb = new Intl.NumberFormat('nb-NO', { maximumFractionDigits: 0 });
let nb1 = new Intl.NumberFormat('nb-NO', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
/** Numbers follow the app language: "1 547,5" in Norwegian, "1,547.5" in English. */
export function setNumberLocale(lang) {
  const loc = lang === 'en' ? 'en-GB' : 'nb-NO';
  nb = new Intl.NumberFormat(loc, { maximumFractionDigits: 0 });
  nb1 = new Intl.NumberFormat(loc, { minimumFractionDigits: 1, maximumFractionDigits: 1 });
}
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const pct = (a, b) => (b > 0 ? clamp(Math.round((a / b) * 100), 0, 100) : 0);
const fmtKm = m => (m >= 10000 ? nb.format(m / 1000) : nb1.format(m / 1000));
export const fmtDist = m => (m == null ? '' : m < 1000 ? `${Math.max(0, Math.round(m / 50) * 50)} m` : `${nb1.format(m / 1000)} km`);
const fmtDur = s => { const m = Math.max(0, Math.round(s / 60)); return `${Math.floor(m / 60)}:${String(m % 60).padStart(2, '0')}`; };
const fmtRest = min => (min > 0 ? `${Math.floor(min / 60)} t ${String(min % 60).padStart(2, '0')} min` : '');
const money = n => `${nb.format(n || 0)} €`;
const clockFromMin = m => `${String(Math.floor(m / 60) % 24).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`;

export const STYLE_PAGES = {
  standard: 'style-standard', retroA: 'style-retroA', retroB: 'style-retroB', digital: 'style-digital',
  modernA: 'style-modernA', modernB: 'style-modernB', modernC: 'style-modernC', traktor: 'style-traktor',
};
export const STYLE_NAMES = {
  auto: 'Automatisk', standard: 'Standard (2016–)', retroA: 'Klassisk A (tidlig 90-tall)', retroB: 'Klassisk B (1993–2001)',
  digital: 'Fulldigital (generisk)', modernA: 'Moderne A (widescreen)', modernB: 'Moderne B (stort tall)', modernC: 'Moderne C (2012–2020)',
  traktor: 'Traktor (Farming Simulator 25)',
};
export const START_PAGES = [['knapper', 'Knapper'], ['instrumenter', 'Instrumenter'], ['pc', 'PC'], ['media', 'Kart og Spotify']];
export const LANGS = [['', 'Automatisk / Automatic'], ['no', 'Norsk'], ['en', 'English']];

export const ICONS = {
  right: 'M8 21V11c0-3 2-5 5-5h6 M15 2l4 4-4 4', left: 'M16 21V11c0-3-2-5-5-5H5 M9 2 5 6l4 4',
  'slight-right': 'M9 21v-8l7-8 M11 5h5v5', 'slight-left': 'M15 21v-8L8 5 M13 5H8v5', straight: 'M12 21V4 M6 10l6-6 6 6',
  uturn: 'M8 21V9a4 4 0 0 1 8 0v6 M12 12l4 4 4-4', 'roundabout-right': 'M12 21v-4 M12 17a5 5 0 1 1 5-5 M17 12h4 M19 10l2 2-2 2',
  'roundabout-left': 'M12 21v-4 M12 17a5 5 0 1 0-5-5 M7 12H3 M5 10l-2 2 2 2', 'roundabout-straight': 'M12 21v-4 M12 7a5 5 0 1 0 .1 0 M12 7V2 M10 4l2-2 2 2',
  ferry: 'M3 16l2 5h14l2-5z M5 16V9h14v7 M9 9V5h6v4', arrive: 'M5 21V4 M5 4h12l-2 4 2 4H5',
};

/** Values every page uses (header pill, rest warning). */
export function base(S, act) {
  const t = S.tel, st = S.state;
  const online = S.online;
  const demo = t.demo;
  const connText = !online ? 'frakoblet' : demo ? 'demo – spillet kjører ikke' : t.connected ? 'tilkoblet' : 'venter på spillet';
  const color = !online ? '#ef4444' : demo || !t.connected ? '#f5a524' : '#3ccf6e';
  const bg = !online ? '#2a1414' : demo || !t.connected ? '#2a2114' : '#14261b';
  const bd = !online ? '#4a1f1f' : demo || !t.connected ? '#4a3a1f' : '#1f4a2e';
  const fg = !online ? '#fca5a5' : demo || !t.connected ? '#f5c97a' : '#7ee2a0';
  const rest = t.restMin || 0;
  return {
    deviceName: st?.device?.name || 'Nettbrett',
    deviceNameUpper: (st?.device?.name || 'Nettbrett').toUpperCase(),
    deviceId: st?.device?.id || '',
    deviceModel: st?.device?.model || 'nettleser',
    connText, connDot: color,
    pillStyle: `display: flex; align-items: center; gap: 8px; padding: 7px 14px; border-radius: 999px; background: ${bg}; border: 1px solid ${bd}; font-size: 15px; font-weight: 500; color: ${fg}; white-space: nowrap`,
    restWarn: t.connected && rest > 0 && rest <= 120,
    restText: `Hvil om ${fmtRest(rest)}`,
    restStyle: `padding: 7px 12px; border-radius: 999px; font-size: 15px; font-weight: 600; white-space: nowrap; ${rest <= 30 ? 'background: #3a1414; color: #fca5a5; border: 1px solid #6b2020' : 'background: #2a2114; color: #f5c97a; border: 1px solid #4a3a1f'}`,
    restShort: rest > 0 ? `Hvil ${fmtDur(rest * 60)}` : '',
    clock: clockFromMin(t.gameMinutes || 0),
    noop: e => e.preventDefault(),
    lockText: st?.pinSet ? (st.unlocked ? 'Lås' : 'Lås opp') : 'PIN',
    lockStyle: `min-height: 40px; padding: 0 16px; border-radius: 10px; font-family: inherit; font-size: 15px; font-weight: 600; cursor: pointer; ${st?.pinSet && !st.unlocked ? 'background: #f5a524; color: #14171a; border: none' : 'background: transparent; color: #8b929b; border: 1px solid #2a2f36'}`,
    lockToggle: () => act.lockToggle(),
  };
}

function gearParts(t) {
  const g = t.gearText || 'N';
  const m = g.match(/^([A-Z]?)(\d+)$/);
  return m ? { mode: m[1] || (g.startsWith('R') ? 'R' : 'M'), num: m[2] } : { mode: g, num: '' };
}

function common(S) {
  const t = S.tel;
  const fuelPct = pct(t.fuel, t.fuelCap), adbluePct = pct(t.adBlue, t.adBlueCap);
  const air = t.air || 0;
  return {
    speed: Math.round(t.speed || 0), limit: t.speedLimit > 1 ? Math.round(t.speedLimit) : '–',
    gear: t.gearText || 'N', fuelPct, adbluePct,
    fuelText: `${fuelPct} %`, adblueText: `${adbluePct} %`,
    air1Pct: clamp(Math.round(air * 10), 0, 100), air2Pct: clamp(Math.round(air * 9.8), 0, 100),
    air1Text: `${nb1.format(air)} bar`, air2Text: `${nb1.format(air * 0.98)} bar`,
    batPct: clamp(Math.round(((t.battery || 0) - 20) / 10 * 100), 0, 100), batText: `${nb1.format(t.battery || 0)} V`,
    tempPct: clamp(Math.round(((t.waterTemp || 0) - 40) / 80 * 100), 0, 100),
    odoText: `${nb.format(t.odometer || 0)} km`, rangeText: `${nb.format(t.fuelRange || 0)} km`, range: nb.format(t.fuelRange || 0),
    fuelAvg: nb1.format(t.fuelAvg || 0),
    accText: t.cruiseOn ? `Cruise ${Math.round(t.cruise)}` : 'Cruise av',
    cruiseText: t.cruiseOn ? Math.round(t.cruise) : '–',
    limitText: t.speedLimit > 1 ? `Fartsgrense ${Math.round(t.speedLimit)}` : 'Ingen fartsgrense',
    navKm: fmtKm(t.navDistance || 0), lowBeamColor: t.lowBeam ? '#2fd37a' : '#2a3446',
    pbColor: t.parkingBrake ? '#ef4444' : '#2a3446',
    blinkL: (t.blinkL || (t.hazard && t.blinkR)) ? '#36d460' : '#0f2414',
    blinkR: (t.blinkR || (t.hazard && t.blinkL)) ? '#36d460' : '#0f2414',
    gearMode: gearParts(t).mode, gearNum: gearParts(t).num,
  };
}

function segbar(x, y, n, lit, w = 12, gap = 4, col = '#f4f6f8', redFirst = true, redLast = false) {
  let s = '';
  for (let i = 0; i < n; i++) {
    let c = i < lit ? col : '#2a2f36';
    if (redFirst && i === 0) c = '#ff2b1f';
    if (redLast && i === n - 1 && i < lit) c = '#ff2b1f';
    s += `<rect x="${x + i * (w + gap)}" y="${y}" width="${w}" height="5" fill="${c}"></rect>`;
  }
  return s;
}

function jobRows(t) {
  if (!t.onJob) return '<div style="font-size: 15px; color: #9fb2cc">Ingen oppdrag</div>';
  const row = (a, b) => `<div style="display: flex; justify-content: space-between; gap: 10px"><span style="font-size: 14px; color: #9fb2cc">${a}</span><span style="font-size: 14px; color: #e8eef8; text-align: right">${b}</span></div>`;
  return row('Til', esc(t.jobTo)) + row('Last', `${esc(t.cargo)} · ${nb1.format((t.cargoMass || 0) / 1000)} t`) + row('Skade', `${Math.round((t.cargoDamage || 0) * 100)} %`) + row('Lønn', money(t.income));
}

export const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export const PAGES = {
  knapper(S, act) {
    const t = S.tel, c = common(S);
    const prof = act.profile();
    const buttons = (prof?.buttons || []).map(b => {
      const active = b.state ? !!(t[b.state] ?? t.fs?.[b.state]) : false;
      const blink = b.state === 'blinkLActive' || b.state === 'blinkRActive' || b.state === 'hazard';
      const lit = active && (!blink || t.blinkL || t.blinkR);
      const base = 'display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; border-radius: 16px; cursor: pointer; font-family: inherit; padding: 8px; min-height: 44px; touch-action: manipulation; user-select: none; -webkit-user-select: none; ';
      const style = base + (active
        ? `background: ${lit ? b.color + '26' : '#181b1f'}; border: 2px solid ${b.color}; color: ${lit ? b.color : '#e8e6e1'};`
        : 'background: #181b1f; border: 2px solid #2a2f36; color: #e8e6e1;');
      return {
        label: b.label, icon: b.icon, key: prettyKey(b.key), pressed: String(active), style,
        keyStyle: 'font-size: 13px; font-weight: 500; padding: 2px 8px; border-radius: 6px; background: #0f1113; border: 1px solid #2a2f36; color: #8b929b',
        down: e => { e.preventDefault(); act.key(b, 'down'); },
        up: e => { e.preventDefault(); act.key(b, 'up'); },
      };
    });
    const speeding = t.speedLimit > 1 && t.speed > t.speedLimit + 5;
    return {
      ...c, buttons,
      fuelColor: c.fuelPct < 15 ? '#ef4444' : '#f5a524',
      destLabel: t.onJob ? `Til mål · ${t.jobTo}` : 'Ingen oppdrag',
      destKm: t.onJob ? fmtKm(t.navDistance || 0) : '–',
      limitStyle: `width: 46px; height: 46px; box-sizing: border-box; border-radius: 50%; border: 5px solid #e0362c; background: ${speeding && S.blink ? '#e0362c' : '#fff'}; color: ${speeding && S.blink ? '#fff' : '#111'}; display: flex; align-items: center; justify-content: center; font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 20px`,
    };
  },

  'style-standard'(S) {
    const t = S.tel, c = common(S), rpm = (t.rpm || 0) / 100;
    const center = t.onJob
      ? `<span style="font-size: 16px; font-weight: 700; text-align: center">${esc(t.jobFrom)} → ${esc(t.jobTo)}</span>` +
        row2('Last', `${esc(t.cargo)}`) + row2('Vekt', `${nb1.format((t.cargoMass || 0) / 1000)} t`) + row2('Skade', `${Math.round((t.cargoDamage || 0) * 100)} %`) + row2('Igjen', `${fmtKm(t.navDistance || 0)} km · ${fmtDur(t.navTime || 0)}`)
      : `<span style="font-size: 16px; font-weight: 700; text-align: center">Fri kjøring</span>` + row2('Rekkevidde', `${nb.format(t.fuelRange || 0)} km`) + row2('Snittforbruk', `${nb1.format(t.fuelAvg || 0)} l/100`);
    return {
      ...c,
      speedA: (150 + 240 * clamp(t.speed || 0, 0, 130) / 125).toFixed(1),
      rpmA: (150 + 240 * clamp(rpm, 0, 26) / 25).toFixed(1),
      spdText: Math.round(t.speed || 0),
      fuelBar: segbar(150, 352, 7, Math.round(c.fuelPct / 100 * 7)),
      tempBar: segbar(150, 352, 7, Math.round(c.tempPct / 100 * 7), 12, 4, '#f4f6f8', false, true),
      adblueBar: segbar(206, 243, 4, Math.round(c.adbluePct / 100 * 4), 8, 3, '#3a9bff', false),
      pStyle: `width: 30px; height: 30px; border-radius: 50%; border: 3px solid ${t.parkingBrake ? '#ff2b1f' : '#4a1a17'}; color: ${t.parkingBrake ? '#ff2b1f' : '#4a1a17'}; display: flex; align-items: center; justify-content: center; font-family: Arimo, Helvetica, Arial, sans-serif; font-weight: 700; font-size: 15px; box-sizing: border-box`,
      warnFill: (t.wAir || t.wOil || t.wWater || t.wBattery || t.wFuel) ? '#ff2b1f' : '#4a1a17',
      topLeft: t.cruiseOn ? `Cruise ${Math.round(t.cruise)} km/h` : (t.truckBrand ? `${t.truckBrand} ${t.truckName}` : ''),
      topRight: t.retarderMax > 0 ? `Retarder ${t.retarder}/${t.retarderMax}` : '',
      centerInfo: center,
      bottomLine: t.speedLimit > 1 ? `Fartsgrense ${Math.round(t.speedLimit)}` : '',
    };
    function row2(a, b) { return `<div style="display: flex; justify-content: space-between; gap: 8px; font-size: 15px"><span style="color: #b9c4d0">${a}</span><span>${b}</span></div>`; }
  },

  'style-retroA'(S) {
    const t = S.tel, c = common(S), rpm = (t.rpm || 0) / 100;
    const small = f => (212 + 116 * clamp(f, 0, 1)).toFixed(1);
    const lamp = (on, color, dim = '#2a1a18', dimFg = '#4b3530') => `width: 62px; height: 46px; border-radius: 4px; background: ${on ? color : dim}; color: ${on ? '#fff' : dimFg}; display: flex; align-items: center; justify-content: center; font-family: Arimo, Helvetica, Arial, sans-serif; font-size: 15px; font-weight: 700`;
    const odo = Math.floor(t.odometer || 0);
    return {
      ...c,
      speedA: (135 + 270 * clamp(t.speed || 0, 0, 125) / 125).toFixed(1),
      rpmA: (135 + 270 * clamp(rpm, 0, 30) / 30).toFixed(1),
      fuelA: small(c.fuelPct / 100), tempA: small(((t.waterTemp || 0) - 40) / 80), oilA: small((t.oilPressure || 0) / 7),
      batA: small(0.5 + ((t.battery || 27.5) - 27.5) / 8), air1A: small((t.air || 0) / 10), air2A: small((t.air || 0) * 0.98 / 10),
      lampP: lamp(t.parkingBrake, '#e5302a'), lampTabs: lamp(false, '#e5302a'), lampAbs: lamp(false, '#f26a1b'),
      lampLow: lamp(t.lowBeam, '#2fbf5a'), lampHigh: lamp(t.highBeam, '#2f6bff'), lampBat: lamp(t.wBattery || (!t.engineOn && t.electricOn), '#e5302a'),
      lampMB: `width: 50px; height: 46px; border-radius: 6px; background: ${t.motorBrake || t.retarder > 0 ? '#7cc43c' : '#1f2a18'}; display: flex; align-items: center; justify-content: center`,
      hazardFill: t.hazard && (t.blinkL || t.blinkR) ? '#36d460' : '#132a17',
      blinkL: t.blinkL && !t.hazard ? '#36d460' : '#132a17', blinkR: t.blinkR && !t.hazard ? '#36d460' : '#132a17',
      lcd: S.ui.retroLcd === 'trip' ? `${fmtKm(t.navDistance || 0)}` : `${nb1.format(t.waterTemp || 0)}°`,
      odo6: String(odo % 1000000).padStart(6, '0'), odoTenth: String(Math.floor(((t.odometer || 0) * 10) % 10)),
      limitText: t.speedLimit > 1 ? `${Math.round(t.speedLimit)} km/h` : '– km/h',
    };
  },

  'style-retroB'(S) {
    const t = S.tel, c = common(S), rpm = (t.rpm || 0) / 100;
    const small = f => (205 + 130 * clamp(f, 0, 1)).toFixed(1);
    const lamp = (label, text, color, on) => ({ label, text, style: `min-width: 54px; height: 34px; padding: 0 6px; box-sizing: border-box; border-radius: 4px; display: flex; align-items: center; justify-content: center; font-family: Arimo, sans-serif; font-size: 13px; font-weight: 700; background: ${on ? color : '#1a1b1c'}; color: ${on ? '#fff' : '#3a3b3d'}` });
    return {
      ...c,
      speedA: (135 + 270 * clamp(t.speed || 0, 0, 125) / 125).toFixed(1),
      rpmA: (135 + 270 * clamp(rpm, 0, 30) / 30).toFixed(1),
      oilA: small((t.oilPressure || 0) / 4), tempA: small(((t.waterTemp || 0) - 60) / 60), boostA: small(clamp((rpm - 8) / 12, 0, 1) * (t.speed > 3 ? 0.9 : 0.2)),
      fuelA: small(c.fuelPct / 100), air1A: small(((t.air || 0) - 5) / 5), air2A: small(((t.air || 0) * 0.98 - 5) / 5),
      blinkL: t.blinkL ? '#36d460' : '#102414', blinkR: t.blinkR ? '#36d460' : '#102414',
      hazard: t.hazard && (t.blinkL || t.blinkR) ? '#e2231a' : '#2a1212',
      odo5: String(Math.floor(t.odometer || 0) % 100000).padStart(5, '0'),
      lamps: [lamp('Nærlys', 'LYS', '#2c9e4b', t.lowBeam), lamp('Fjernlys', 'FJERN', '#2f6bff', t.highBeam), lamp('Parkeringsbrems', 'P', '#d92a22', t.parkingBrake),
        lamp('Motorbrems', 'MB', '#d98a12', t.motorBrake || t.retarder > 0), lamp('Lading', '− +', '#d92a22', t.wBattery)],
    };
  },

  'style-digital'(S) {
    const t = S.tel, c = common(S), n = S.nav || {};
    const C = 1068.14, ARC = C * 0.75;
    const dash = f => `${(ARC * clamp(f, 0, 1)).toFixed(1)} ${C.toFixed(1)}`;
    const rpm = t.rpm || 0, max = t.rpmMax || 2500;
    const bar = (label, value, p, color) => ({ label, value, fill: `width: ${p}%; height: 100%; border-radius: 3px; background: ${color}` });
    return {
      ...c,
      rpmDash: dash(rpm / max), rpmColor: rpm > max * 0.62 ? '#ffb000' : '#2fd37a', rpmText: Math.round(rpm / 10) * 10,
      spdDash: dash((t.speed || 0) / 125), spdColor: '#4cc9f0', spdText: Math.round(t.speed || 0),
      blinkLeft: c.blinkL === '#36d460' ? '#2fd37a' : '#1c2a1f', blinkR: c.blinkR === '#36d460' ? '#2fd37a' : '#1c2a1f',
      navDist: n.next ? fmtDist(n.next.distance) : '–', navText: n.next ? n.next.text : (t.onJob ? `Mot ${t.jobTo}` : 'Fri kjøring'),
      navIcon: ICONS[n.next?.type] || ICONS.straight,
      accText: t.cruiseOn ? `Cruise ${Math.round(t.cruise)} km/h` : 'Cruise av',
      bars: [bar('Drivstoff', c.fuelText, c.fuelPct, c.fuelPct < 15 ? '#ef4444' : '#eef3fb'), bar('AdBlue', c.adblueText, c.adbluePct, '#4cc9f0'),
        bar('Lufttrykk', c.air1Text, c.air1Pct, t.wAir ? '#ef4444' : '#2fd37a'), bar('Kjølevæske', `${Math.round(t.waterTemp || 0)} °C`, c.tempPct, t.wWater ? '#ef4444' : '#2fd37a')],
    };
  },

  'style-modernA'(S) {
    const t = S.tel, c = common(S);
    const d = f => `${(1000 * clamp(f, 0, 1)).toFixed(0)} 1000`;
    return {
      ...c, spdDash: d((t.speed || 0) / 120), rpmDash: d((t.rpm || 0) / 2500),
      spdText: Math.round(t.speed || 0), rpmText: Math.round((t.rpm || 0) / 10) * 10,
      blinkL: c.blinkL === '#36d460' ? '#35d0b5' : '#0f2418', blinkR: c.blinkR === '#36d460' ? '#35d0b5' : '#0f2418',
      lowBeamColor: t.lowBeam ? '#35d0b5' : '#14233a',
      gear: t.gearText, accText: t.cruiseOn ? `ACC ${Math.round(t.cruise)}` : 'ACC av',
      jobInfo: jobRows(t),
    };
  },

  'style-modernB'(S) {
    const t = S.tel, c = common(S);
    const g = gearParts(t);
    const num = parseInt(g.num || '0', 10);
    const gears = [-2, -1, 0, 1, 2].map(o => num + o).map(n => ({
      label: n > 0 ? `${g.mode === 'A' ? 'A' : ''}${n}` : '',
      style: `font-size: ${n === num ? '26px' : '17px'}; font-weight: ${n === num ? '700' : '500'}; color: ${n === num ? '#eaf4fb' : '#3d5568'}; padding: 0 6px; min-width: 30px; text-align: center`,
    }));
    return {
      ...c, rpmDash: `${(1000 * clamp((t.rpm || 0) / 2500, 0, 1)).toFixed(0)} 1000`, spdText: Math.round(t.speed || 0),
      blinkL: c.blinkL === '#36d460' ? '#2fd37a' : '#0b2216', blinkR: c.blinkR === '#36d460' ? '#2fd37a' : '#0b2216',
      gears: num > 0 ? gears : [{ label: t.gearText, style: 'font-size: 26px; font-weight: 700; color: #eaf4fb' }],
    };
  },

  'style-modernC'(S) {
    const t = S.tel, c = common(S), rpm = (t.rpm || 0) / 100;
    return {
      ...c,
      speedA: (150 + 240 * (clamp(t.speed || 0, 10, 130) - 15) / 110).toFixed(1),
      rpmA: (180 + 180 * (clamp(rpm, 5, 25) - 5) / 20).toFixed(1),
    };
  },

  media(S, act) {
    const t = S.tel, n = S.nav || {}, pc = S.pc || {}, m = pc.media || {}, c = common(S);
    const gm = t.gameMinutes || 0;
    const showRoute = !S.ui.hideRoute;
    return {
      ...c,
      mapSvg: act.mapSvg(),
      pcClock: pc.clock || '',
      navIcon: ICONS[n.next?.type] || ICONS.straight,
      navDist: n.next ? fmtDist(n.next.distance) : (t.onJob ? fmtDist(t.navDistance) : '–'),
      navText: n.next ? n.next.text : (t.onJob ? `Kjør mot ${t.jobTo}` : n.status || 'Fri kjøring'),
      thenIcon: ICONS[n.then?.type] || ICONS.straight,
      thenText: n.then ? `${n.then.text} etter ${fmtDist(n.then.distance)}` : (t.onJob ? `${fmtKm(t.navDistance || 0)} km til ${t.jobTo}` : 'Ingen rute'),
      eta: t.onJob ? clockFromMin(gm + Math.round((t.navTime || 0) / 60)) : '–',
      etaDur: t.onJob ? fmtDur(t.navTime || 0) : '–',
      navKmShort: t.onJob ? fmtKm(t.navDistance || 0) : '–',
      routeBtn: showRoute ? 'Skjul rute' : 'Vis rute',
      toggleRoute: () => act.ui({ hideRoute: showRoute }),
      zoomIn: () => act.ui({ zoom: clamp((S.ui.zoom || 0.45) * 1.4, 0.12, 2.5) }),
      zoomOut: () => act.ui({ zoom: clamp((S.ui.zoom || 0.45) / 1.4, 0.12, 2.5) }),
      mediaHeader: m.running ? `Spotify · ${S.state?.machine || 'PC'}` : 'Spotify er ikke startet på PC-en',
      trackTitle: m.title || (m.running ? 'Ingenting spilles' : '–'),
      trackArtist: m.artist || '',
      trackProgress: m.playing ? 100 : 0,
      trackLeft: m.playing ? 'Spiller nå' : (m.running ? 'Pause' : ''),
      trackRight: pc.volumePercent != null ? `Volum ${pc.volumePercent} %` : '',
      playLabel: m.playing ? 'Pause' : 'Spill av',
      playIcon: m.playing ? 'M7 5h3.5v14H7z M13.5 5H17v14h-3.5z' : 'M8 5v14l11-7z',
      togglePlay: () => act.pc('media-playpause'),
      mediaPrev: () => act.pc('media-prev'), mediaNext: () => act.pc('media-next'),
      volDown: () => act.pc('vol-down'), volUp: () => act.pc('vol-up'),
      liked: String(!!S.ui.liked), likeColor: S.ui.liked ? '#1ed760' : '#aeaeb2', likeFill: S.ui.liked ? '#1ed760' : 'none',
      toggleLike: () => act.ui({ liked: !S.ui.liked }),
      jobRemain: t.onJob ? `${fmtRest(t.jobRemainingMin)} igjen` : 'Ingen oppdrag',
      jobRemainColor: t.jobRemainingMin > 60 ? '#30d158' : '#ff9f0a',
      jobRoute: t.onJob ? `${t.jobFrom} → ${t.jobTo}` : 'Fri kjøring',
      jobCargo: t.onJob ? `${t.cargo} · ${nb1.format((t.cargoMass || 0) / 1000)} t` : (t.trailers?.length ? t.trailers.map(x => x.name).join(', ') : 'Ingen henger'),
      jobIncome: t.onJob ? money(t.income) : '–',
    };
  },

  pc(S, act) {
    const pc = S.pc || {}, st = S.state || {};
    const pages = st.pcPages || [[]];
    const page = clamp(S.ui.pcPage || 0, 0, pages.length - 1);
    const edit = !!S.ui.pcEdit;
    const keys = (pages[page] || []).map((k, i) => act.pcKeyView(k, i, page, pc, edit));
    const statsList = act.pcStats(pc);
    return {
      stats: statsList, keys, pageNo: page + 1, pageCount: pages.length,
      nextPage: () => act.ui({ pcPage: (page + 1) % pages.length, pcSel: null }),
      editing: String(edit), editLabel: edit ? 'Ferdig' : 'Rediger',
      toggleEdit: () => act.ui({ pcEdit: !edit, pcSel: null }),
      editStyle: `min-height: 44px; padding: 0 20px; border-radius: 10px; font-family: inherit; font-size: 16px; font-weight: 600; cursor: pointer; ${edit ? 'background: #f5a524; color: #14171a; border: none;' : 'background: transparent; color: #e8e6e1; border: 1px solid #2a2f36;'}`,
      panelStyle: `width: 340px; flex: none; box-sizing: border-box; background: #14171a; border: 1px solid #23272d; border-radius: 16px; padding: 18px; flex-direction: column; gap: 12px; display: ${edit ? 'flex' : 'none'}`,
      editHint: S.ui.pcSel == null ? 'Trykk på en rute til venstre, og velg hva den skal gjøre.' : `Rute ${S.ui.pcSel + 1} er valgt. Trykk på en handling under.`,
      catalogHtml: act.catalogHtml(),
      chipClick: e => { const a = e.target.closest('[data-action]'); if (a) act.assignPc(page, a.dataset.action); },
    };
  },

  oppsett(S, act) {
    const st = S.state || {}, t = S.tel;
    const u = st.update || {};
    const prof = act.profile();
    return {
      pcAddress: `${st.lanAddress || location.hostname}:${st.port || location.port}`,
      gameText: t.connected && !t.demo ? (t.game === 'ats' ? 'American Truck Simulator' : 'Euro Truck Simulator 2') : 'Ikke startet',
      version: st.version || '', latestText: u.latest ? `v${u.latest}` : 'ukjent', latestColor: u.available ? '#f5a524' : '#e8e6e1',
      updateAvailable: !!u.available, installUpdate: () => act.send({ t: 'installUpdate' }),
      pairHelp: () => act.pairHelp(),
      buttonCount: prof?.buttons?.length || 0, profileName: prof?.name || '–',
      editButtons: () => prof && act.editProfile(prof),
    };
  },

  profiler(S, act) {
    const st = S.state || {}, ctx = st.ctx || {};
    const auto = st.autoProfile !== false;
    const profiles = (st.profiles || []).map(p => {
      const active = p.id === (S.ctx?.profileId || ctx.profileId);
      const usesTruck = (p.trucks || []).includes(S.ctx?.truckId);
      return {
        name: p.name, active,
        meta1: `${STYLE_NAMES[p.style] || p.style} · ${p.buttons.length} knapper`,
        meta2: p.trucks?.length ? `Brukes for: ${p.trucks.join(', ')}` : p.game === 'fs25' ? 'Alle kjøretøy i FS25' : `Alle lastebiler i ${p.game.toUpperCase()}`,
        cardStyle: `background: #181b1f; border: 2px solid ${active ? '#f5a524' : '#23272d'}; border-radius: 14px; padding: 16px 18px; display: flex; flex-direction: column; gap: 6px`,
        edit: () => act.editProfile(p),
        useText: usesTruck ? 'Koblet til denne bilen' : 'Bruk nå',
        use: () => act.useProfile(p),
      };
    });
    return {
      profiles, auto: String(auto), ets2Count: (st.profiles || []).filter(p => p.game === 'ets2').length,
      toggleAuto: () => act.send({ t: 'setAutoProfile', on: !auto }),
      track: `width: 52px; height: 30px; border-radius: 15px; position: relative; display: inline-block; background: ${auto ? '#f5a524' : '#3a4048'}`,
      knob: `position: absolute; top: 3px; left: ${auto ? '25px' : '3px'}; width: 24px; height: 24px; border-radius: 50%; background: #fff`,
      newProfile: () => act.newProfile(),
      fsStatus: !st.fs25?.found ? 'Fant ikke spillet på denne PC-en' : st.fs25.connected ? 'Moden sender data' : st.fs25.modInstalled ? 'Mod installert – hak den av når du laster spillet' : 'Trenger mod',
      fsBtn: st.fs25?.modInstalled ? 'Installer på nytt' : 'Installer mod',
      fsMod: async () => { if (await act.guard()) act.send({ t: 'installFsMod' }); },
      howTo: () => act.toast({ kind: 'info', title: 'Slå på telemetri i spillet', text: 'BeamNG: Innstillinger › Andre › OutGauge. Forza: Innstillinger › HUD › Data Out. Full støtte kommer senere.' }),
    };
  },

  nettbrett(S, act) {
    const st = S.state || {};
    const me = st.device || {};
    const startName = (START_PAGES.find(p => p[0] === me.startPage) || START_PAGES[1])[1];
    return {
      rename: () => act.renameDevice(me),
      langName: (LANGS.find(l => l[0] === (me.lang || '')) || LANGS[0])[1],
      cycleLang: () => {
        const i = LANGS.findIndex(l => l[0] === (me.lang || ''));
        act.send({ t: 'setLang', lang: LANGS[(i + 1) % LANGS.length][0] });
      },
      startPageName: startName,
      cycleStart: () => {
        const i = START_PAGES.findIndex(p => p[0] === me.startPage);
        act.send({ t: 'setStartPage', id: me.id, page: START_PAGES[(i + 1) % START_PAGES.length][0] });
      },
      pairHelp: () => act.pairHelp(),
      devices: (st.devices || []).map(d => ({
        name: d.name, id: d.id, me: d.id === me.id,
        start: (START_PAGES.find(p => p[0] === d.startPage) || START_PAGES[1])[1],
        seen: d.online ? 'Nå' : d.lastSeen, seenColor: d.online ? '#3ccf6e' : '#8b929b',
        identify: () => act.send({ t: 'identify', id: d.id }),
        remove: () => act.confirm(`Fjerne «${d.name}»?`, 'Nettbrettet må pares på nytt for å brukes igjen.', () => act.send({ t: 'removeDevice', id: d.id })),
      })),
    };
  },

  hjelp(S, act) { return { reconnect: () => act.reconnect() }; },

  // Phones: one simple instrument page for all trucks, and one settings page.
  'phone-instr'(S) {
    const t = S.tel, c = common(S), n = S.nav || {};
    const rpm = t.rpm || 0, max = t.rpmMax || 2500;
    return {
      ...c,
      rpmPct: clamp(Math.round(rpm / max * 100), 0, 100), rpmColor: rpm > max * 0.85 ? '#ef4444' : '#3ccf6e',
      rpmText: `${nb.format(Math.round(rpm / 10) * 10)} o/min`,
      navIcon: ICONS[n.next?.type] || ICONS.straight,
      navDist: n.next ? fmtDist(n.next.distance) : (t.onJob ? fmtDist(t.navDistance) : '–'),
      navText: n.next ? n.next.text : (t.onJob ? `Kjør mot ${t.jobTo}` : 'Fri kjøring'),
    };
  },
  'phone-oppsett'(S, act) {
    return { ...PAGES.oppsett(S, act), ...PAGES.profiler(S, act), ...PAGES.nettbrett(S, act), reconnect: () => act.reconnect() };
  },

  'style-traktor'(S) {
    const t = S.tel, c = common(S), fs = t.fs || {};
    const chip = (on, color) => `padding: 6px 12px; border-radius: 999px; font-size: 15px; font-weight: 600; ${on ? `background: ${color}26; color: ${color}; border: 1px solid ${color}` : 'background: #181b1f; color: #8b929b; border: 1px solid #2a2f36'}`;
    const lamp = (on, color) => (on ? color : '#1d2126');
    const rpm = t.rpm || 0;
    const impl = (fs.implements || []).map(i => ({
      name: i.name || 'Redskap',
      low: i.lowered ? 'Senket' : 'Hevet', lowStyle: chip(i.lowered, '#f5a524'),
      on: i.on ? 'På' : 'Av', onStyle: chip(i.on, '#3ccf6e'),
      fill: i.fill >= 0 ? `${Math.round(i.fill * 100)} %` : '',
    }));
    const fuelLabel = fs.fuelType === 'electric' ? 'Batteri' : fs.fuelType === 'methane' ? 'Metan' : 'Diesel';
    const gm = t.gameMinutes || 0;
    return {
      ...c,
      fsSpeedA: (135 + 270 * clamp(t.speed || 0, 0, 60) / 60).toFixed(1),
      fsSpeedUnit: 'km/t',
      fsRpmA: (135 + 270 * clamp(rpm, 0, 2500) / 2500).toFixed(1),
      fsRpmText: nb.format(Math.round(rpm / 10) * 10), fsRpmUnit: 'o/min',
      fsDir: !fs.inVehicle ? '–' : (t.speed || 0) < 0.5 ? 'N' : fs.direction < 0 ? 'R' : 'F',
      fsDirColor: fs.direction < 0 ? '#f5a524' : '#e8e6e1',
      fsVehicle: fs.inVehicle ? (fs.vehicle || 'Kjøretøy') : 'Ikke i et kjøretøy',
      fsDayTime: `Dag ${fs.day || 1} · ${clockFromMin(gm)}`,
      fsFuelLabel: fuelLabel, fsFuelColor: c.fuelPct < 15 ? '#ef4444' : '#f5a524',
      fsEngineText: t.engineOn ? 'Motor på' : 'Motor av', fsChipEngine: chip(t.engineOn, '#3ccf6e'),
      fsCruiseText: t.cruiseOn ? `Cruise ${Math.round(t.cruise || 0)} km/t` : 'Cruise av', fsChipCruise: chip(t.cruiseOn, '#3b82f6'),
      fsGearText: `Gir ${t.gearText || 'N'}${fs.gearGroup ? ' · ' + fs.gearGroup : ''}`, fsChipGear: chip(false, '#e8e6e1'),
      fsImpl: impl, fsNoImpl: impl.length ? 'none' : 'block', fsImplEmpty: fs.inVehicle ? 'Ingen redskaper koblet til' : 'Sett deg i en traktor',
      fsLamp: lamp(t.lowBeam, '#3ccf6e'), fsWorkF: lamp(fs.workFront, '#3b82f6'), fsWorkB: lamp(fs.workBack, '#3b82f6'),
      fsBeacon: lamp(t.beacon && S.blink, '#f5a524'), fsAi: lamp(fs.ai, '#a855f7'),
      fsMoney: fs.money ? money(Math.round(fs.money)) : '',
    };
  },

  karriere(S) {
    const c = S.career || {};
    const badges = (c.badges || []).map(b => ({
      title: b.title,
      style: `padding: 8px 14px; border-radius: 999px; font-size: 15px; font-weight: 600; ${b.got ? 'background: #2a2114; color: #f5c97a; border: 1px solid #f5a524' : 'background: transparent; color: #5b636d; border: 1px dashed #3a4048'}`,
    }));
    return {
      stats: [
        { label: 'Kjørt', value: `${nb.format(c.totalKm || 0)} km` },
        { label: 'Leveranser', value: nb.format(c.deliveries || 0) },
        { label: 'Tjent', value: money(c.income) },
        { label: 'Timer bak rattet', value: nb1.format(c.hours || 0) },
        { label: 'Bomstasjoner / ferger', value: `${c.tolls || 0} / ${c.ferries || 0}` },
      ],
      noDeliveries: !(c.recent && c.recent.length),
      recent: (c.recent || []).map(d => ({ date: d.date, route: d.route, cargo: d.cargo, damage: d.damage, revenue: money(d.revenue) })),
      bestText: c.best ? `${money(c.best.revenue)} · ${c.best.route}` : '–',
      favRoute: c.routes && c.routes.length ? `${c.routes[0].route} (${c.routes[0].count}×)` : '–',
      finesText: c.fines ? `${c.fines} stk · ${money(c.finesAmount)}` : 'Ingen – bra jobba!',
      badges, badgeCount: `${badges.filter(b => b.style.includes('#f5a524')).length} av ${badges.length}`,
    };
  },
};

export function prettyKey(k) {
  const map = { OemOpenBrackets: '[', OemCloseBrackets: ']', OemQuotes: "'", OemSemicolon: ';', D1: '1', Space: 'Space', OemComma: ',', OemPeriod: '.', OemMinus: '-', OemPlus: '+' };
  return (k || '').split('+').map(x => map[x] || x).join('+');
}
