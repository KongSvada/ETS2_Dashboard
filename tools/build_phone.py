#!/usr/bin/env python3
"""
Builds the phone pages (web/pages-phone/*.html). Phones get simpler pages that fit any screen size and both orientations,
filled with the same live values (web/js/pages.js) as the tablet pages. Run from the repo root:  python3 tools/build_phone.py
"""
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / 'web' / 'pages-phone'
OUT.mkdir(parents=True, exist_ok=True)

ICON = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="{d}"/></svg>'
TABS = [
    ('knapper', 'Knapper', 'M4 4h7v7H4z M13 4h7v7h-7z M4 13h7v7H4z M13 13h7v7h-7z'),
    ('instrumenter', 'Instrumenter', 'M4 16a8 8 0 1 1 16 0 M12 16l4-5 M9 20h6'),
    ('media', 'Kart', 'M9 4 3 6v14l6-2 6 2 6-2V4l-6 2z M9 4v14 M15 6v14'),
    ('pc', 'PC', 'M3 5h18v11H3z M8 20h8 M12 16v4'),
    ('oppsett', 'Mer', 'M12 9a3 3 0 1 0 0 6 3 3 0 1 0 0-6 M19.4 15a1.7 1.7 0 0 0 .3 1.8l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.8-.3 1.7 1.7 0 0 0-1 1.5V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1.1-1.5 1.7 1.7 0 0 0-1.8.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1a1.7 1.7 0 0 0 .3-1.8 1.7 1.7 0 0 0-1.5-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.5-1.1 1.7 1.7 0 0 0-.3-1.8l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1a1.7 1.7 0 0 0 1.8.3H9a1.7 1.7 0 0 0 1-1.5V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.5 1.7 1.7 0 0 0 1.8-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.8V9a1.7 1.7 0 0 0 1.5 1H21a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.5 1z'),
]


def page(name, title, main):
    tabs = ''.join(f'<a href="#/{k}" class="{{{{tabs.{k}}}}}">{ICON.format(d=d)}<span>{label}</span></a>' for k, label, d in TABS)
    html = f'''<div class="ph">
  <div class="ph-body">
    <header class="ph-top"><span class="ph-title">{title}</span><span class="ph-pill"><span class="ph-dot" style="background: {{{{connDot}}}}"></span>{{{{deviceName}}}} · {{{{connText}}}}</span></header>
    <main class="ph-main">
{main}
    </main>
  </div>
  <nav class="ph-tabs" aria-label="Sider">{tabs}</nav>
</div>
'''
    (OUT / f'{name}.html').write_text(html, encoding='utf-8')
    print('wrote', name)


BUTTON = '''<button type="button" aria-pressed="{{b.pressed}}" style="{{b.style}}" onPointerDown="{{b.down}}" onPointerUp="{{b.up}}" onPointerCancel="{{b.up}}" onContextMenu="{{noop}}">''' + ICON.format(d='{{b.icon}}') + '''<span style="font-family: 'Barlow Condensed', sans-serif; font-weight: 600; text-align: center; line-height: 1.1">{{b.label}}</span></button>'''

page('knapper', 'Knapper', f'''      <div class="ph-row">
        <div class="ph-card ph-stat"><small>Fart</small><b>{{{{speed}}}} <span style="font-size: 15px; color: #8b929b">km/t</span></b></div>
        <div class="ph-card ph-stat"><small>Gir</small><b>{{{{gear}}}}</b></div>
        <div class="ph-card ph-stat" style="flex: 1.4"><small>Drivstoff · {{{{fuelPct}}}} %</small><div class="ph-bar" style="margin-top: 8px"><i style="width: {{{{fuelPct}}}}%; background: {{{{fuelColor}}}}"></i></div></div>
      </div>
      <div class="ph-grid"><sc-for list="{{{{buttons}}}}" as="b">{BUTTON}</sc-for></div>''')

page('instr', 'Instrumenter', '''      <div class="ph-split">
        <div class="ph-card" style="display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px; min-height: 180px">
          <div style="display: flex; align-items: center; gap: 18px">
            <svg viewBox="0 0 24 20" width="34" height="28" aria-label="Blinklys venstre"><path d="M0 10 10 1v5h14v8H10v5z" fill="{{blinkL}}"/></svg>
            <span class="ph-big" style="font-size: clamp(72px, 22vw, 140px)">{{speed}}</span>
            <svg viewBox="0 0 24 20" width="34" height="28" aria-label="Blinklys høyre"><path d="M24 10 14 1v5H0v8h14v5z" fill="{{blinkR}}"/></svg>
          </div>
          <span style="font-size: 15px; color: #8b929b"><span>km/t</span> · <span>{{limitText}}</span></span>
          <div class="ph-bar" style="width: 90%; height: 12px; margin-top: 6px"><i style="width: {{rpmPct}}%; background: {{rpmColor}}"></i></div>
          <span style="font-size: 14px; color: #8b929b">{{rpmText}}</span>
        </div>
        <div style="display: flex; flex-direction: column; gap: 10px">
          <div class="ph-row">
            <div class="ph-card ph-stat"><small>Gir</small><b>{{gear}}</b></div>
            <div class="ph-card ph-stat"><small>Cruise</small><b>{{cruiseText}}</b></div>
            <div class="ph-card ph-stat"><small>Klokke</small><b>{{clock}}</b></div>
          </div>
          <div class="ph-card" style="display: flex; flex-direction: column; gap: 8px">
            <small style="font-size: 12px; color: #8b929b">Drivstoff · {{fuelPct}} % · {{rangeText}}</small><div class="ph-bar"><i style="width: {{fuelPct}}%; background: #f5a524"></i></div>
            <small style="font-size: 12px; color: #8b929b">AdBlue · {{adbluePct}} %</small><div class="ph-bar"><i style="width: {{adbluePct}}%; background: #3b82f6"></i></div>
          </div>
          <div class="ph-card" style="display: flex; align-items: center; gap: 12px">
            <svg viewBox="0 0 24 24" width="34" height="34" fill="none" stroke="#e8e6e1" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="{{navIcon}}"/></svg>
            <div style="min-width: 0"><div class="ph-big" style="font-size: 26px">{{navDist}}</div><div style="font-size: 14px; color: #8b929b; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">{{navText}}</div></div>
          </div>
        </div>
      </div>''')

page('traktor', 'Traktor', '''      <div class="ph-split">
        <div class="ph-card" style="display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px; min-height: 170px">
          <span style="font-family: 'Barlow Condensed', sans-serif; font-weight: 700; font-size: 20px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 100%">{{fsVehicle}}</span>
          <div style="display: flex; align-items: center; gap: 18px">
            <svg viewBox="0 0 24 20" width="30" height="24" aria-label="Blinklys venstre"><path d="M0 10 10 1v5h14v8H10v5z" fill="{{blinkL}}"/></svg>
            <span class="ph-big" style="font-size: clamp(64px, 20vw, 120px)">{{speed}}</span>
            <svg viewBox="0 0 24 20" width="30" height="24" aria-label="Blinklys høyre"><path d="M24 10 14 1v5H0v8h14v5z" fill="{{blinkR}}"/></svg>
          </div>
          <span style="font-size: 15px; color: #8b929b"><span>km/t</span> · <span>{{fsDir}}</span> · <span>{{fsRpmText}}</span> <span>o/min</span></span>
          <div style="display: flex; gap: 8px; flex-wrap: wrap; justify-content: center"><span style="{{fsChipEngine}}">{{fsEngineText}}</span><span style="{{fsChipCruise}}">{{fsCruiseText}}</span></div>
        </div>
        <div style="display: flex; flex-direction: column; gap: 10px">
          <div class="ph-card" style="display: flex; flex-direction: column; gap: 8px">
            <small style="font-size: 12px; color: #8b929b">{{fsFuelLabel}} · {{fuelPct}} %</small><div class="ph-bar"><i style="width: {{fuelPct}}%; background: {{fsFuelColor}}"></i></div>
            <small style="font-size: 12px; color: #8b929b">AdBlue · {{adbluePct}} %</small><div class="ph-bar"><i style="width: {{adbluePct}}%; background: #3b82f6"></i></div>
          </div>
          <span class="ph-label">REDSKAPER</span>
          <div class="ph-list"><sc-for list="{{fsImpl}}" as="i"><div class="ph-card" style="display: flex; align-items: center; gap: 8px"><span style="flex: 1; min-width: 0; font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">{{i.name}}</span><span style="{{i.lowStyle}}">{{i.low}}</span><span style="{{i.onStyle}}">{{i.on}}</span></div></sc-for><span style="font-size: 14px; color: #5b636d; display: {{fsNoImpl}}">{{fsImplEmpty}}</span></div>
          <span style="font-size: 14px; color: #8b929b">{{fsDayTime}} · {{fsMoney}}</span>
        </div>
      </div>''')

page('media', 'Kart', '''      <div class="ph-split">
        <div class="ph-map">
          <svg data-map="1" viewBox="0 0 790 776" preserveAspectRatio="xMidYMid slice" role="img" aria-label="Kart" style="touch-action: none" sc-html="{{mapSvg}}"></svg>
          <div style="position: absolute; left: 10px; top: 10px; right: 10px; display: flex; align-items: center; gap: 10px; background: rgba(20,23,26,.92); border-radius: 12px; padding: 8px 12px">
            <svg viewBox="0 0 24 24" width="32" height="32" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="{{navIcon}}"/></svg>
            <div style="min-width: 0"><div class="ph-big" style="font-size: 26px">{{navDist}}</div><div style="font-size: 14px; color: #c7ccd2; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">{{navText}}</div></div>
          </div>
        </div>
        <div class="ph-card" style="display: flex; flex-direction: column; gap: 10px; justify-content: center">
          <span style="font-size: 13px; color: #8b929b">{{mediaHeader}}</span>
          <div style="min-width: 0"><div style="font-size: 20px; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">{{trackTitle}}</div><div style="font-size: 15px; color: #8b929b">{{trackArtist}}</div></div>
          <div style="display: flex; justify-content: space-around; align-items: center">
            <button type="button" class="ph-btn" onClick="{{volDown}}" aria-label="Volum ned">−</button>
            <button type="button" class="ph-btn" onClick="{{mediaPrev}}" aria-label="Forrige låt">⏮</button>
            <button type="button" class="ph-btn pri" onClick="{{togglePlay}}" aria-label="{{playLabel}}" style="min-width: 64px"><svg viewBox="0 0 24 24" width="22" height="22" fill="currentColor" aria-hidden="true"><path d="{{playIcon}}"/></svg></button>
            <button type="button" class="ph-btn" onClick="{{mediaNext}}" aria-label="Neste låt">⏭</button>
            <button type="button" class="ph-btn" onClick="{{volUp}}" aria-label="Volum opp">+</button>
          </div>
          <span style="font-size: 13px; color: #8b929b">{{trackRight}}</span>
        </div>
      </div>''')

page('pc', 'PC', '''      <div style="display: flex; gap: 8px; overflow-x: auto; flex: none; padding-bottom: 2px"><sc-for list="{{stats}}" as="s"><div class="ph-card ph-stat" style="min-width: 118px; flex: none"><small>{{s.label}}</small><b style="font-size: 22px; color: {{s.color}}">{{s.value}}</b><small>{{s.sub}}</small></div></sc-for></div>
      <div class="ph-grid pc"><sc-for list="{{keys}}" as="k"><button type="button" aria-pressed="{{k.pressed}}" style="{{k.style}}" onPointerDown="{{k.down}}" onPointerUp="{{k.up}}" onPointerCancel="{{k.up}}">''' + ICON.format(d='{{k.icon}}') + '''<span style="font-weight: 600; text-align: center; line-height: 1.1">{{k.label}}</span><span style="font-size: 12px; color: {{k.subColor}}">{{k.sub}}</span></button></sc-for></div>
      <div style="display: flex; justify-content: center"><button type="button" class="ph-btn" onClick="{{nextPage}}">Side {{pageNo}} av {{pageCount}} ›</button></div>''')

page('oppsett', 'Mer', '''      <div class="ph-card" style="display: flex; flex-direction: column; gap: 10px">
        <span class="ph-label">DENNE ENHETEN</span>
        <div style="display: flex; align-items: center; justify-content: space-between; gap: 10px"><span style="font-family: 'Barlow Condensed', sans-serif; font-size: 28px; font-weight: 700">{{deviceName}}</span><button type="button" class="ph-btn pri" onClick="{{rename}}">Gi nytt navn</button></div>
        <div style="display: flex; align-items: center; justify-content: space-between; gap: 10px"><span style="color: #8b929b">Språk / Language</span><button type="button" class="ph-btn" onClick="{{cycleLang}}">{{langName}} ›</button></div>
        <div style="display: flex; align-items: center; justify-content: space-between; gap: 10px"><span style="color: #8b929b">Starter på</span><button type="button" class="ph-btn" onClick="{{cycleStart}}">{{startPageName}} ›</button></div>
        <div style="display: flex; gap: 8px; flex-wrap: wrap"><button type="button" class="ph-btn" onClick="{{lockToggle}}">{{lockText}}</button><button type="button" class="ph-btn" onClick="{{reconnect}}">Koble til på nytt</button></div>
      </div>
      <span class="ph-label">PROFILER</span>
      <div class="ph-list"><sc-for list="{{profiles}}" as="p"><div style="{{p.cardStyle}}"><div style="font-size: 18px; font-weight: 700">{{p.name}}</div><div style="font-size: 13px; color: #8b929b">{{p.meta1}}</div><div style="display: flex; gap: 8px; margin-top: 6px"><button type="button" class="ph-btn" onClick="{{p.use}}">{{p.useText}}</button><button type="button" class="ph-btn" onClick="{{p.edit}}">Rediger</button></div></div></sc-for></div>
      <p style="margin: 0; font-size: 13px; color: #8b929b">ETS2_Dashboard {{version}} · github.com/kongsvada/ETS2_Dashboard</p>''')
