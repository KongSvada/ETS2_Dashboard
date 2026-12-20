#!/usr/bin/env python3
"""
Turns the page designs (design/*.dc.html) into live templates for the tablet app (web/pages/*.html).
Demo values in the designs are swapped for {{holes}} that web/js/pages.js fills with live data.
Run from the repo root:  python3 tools/build_templates.py
"""
import re, sys, pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
DESIGN = ROOT / 'design'
OUT = ROOT / 'web' / 'pages'
OUT.mkdir(parents=True, exist_ok=True)

class Page:
    def __init__(self, name):
        src = (DESIGN / f'{name}.dc.html').read_text(encoding='utf-8')
        body = src[src.index('<x-dc>') + 6: src.index('</x-dc>')]
        body = re.sub(r'<helmet>.*?</helmet>', '', body, flags=re.S)
        self.name, self.s = name, body.strip()

    def r(self, old, new, count=1):
        n = self.s.count(old)
        if count is not None and n != count:
            sys.exit(f'{self.name}: expected {count}× {old[:80]!r}, found {n}')
        self.s = self.s.replace(old, new)
        return self

    def re(self, pattern, new, count=1, flags=re.S):
        res, n = re.subn(pattern, new, self.s, flags=flags)
        if count is not None and n != count:
            sys.exit(f'{self.name}: expected {count}× /{pattern[:80]}/, found {n}')
        self.s = res
        return self

    def save(self, out=None):
        (OUT / f'{out or self.name}.html').write_text(extras_1_1(self.s) + '\n', encoding='utf-8')
        print('wrote', out or self.name)

LANG_ROW = ('\n          <div style="display: flex; align-items: center; gap: 10px; font-size: 16px"><span style="color: #8b929b">Språk / Language</span>'
            '<button type="button" onClick="{{cycleLang}}" style="min-height: 44px; padding: 0 14px; border-radius: 10px; border: 1px solid #2a2f36; '
            'background: transparent; color: #e8e6e1; font-family: inherit; font-size: 16px; cursor: pointer">{{langName}} ›</button></div>')

def extras_1_1(html):
    """1.1: the language row and a pinch-zoomable map."""
    html = html.replace('<svg width="790" height="776" viewBox="0 0 790 776" role="img" aria-label="Kart" style="position: absolute; inset: 0"',
                        '<svg data-map="1" width="790" height="776" viewBox="0 0 790 776" role="img" aria-label="Kart" style="position: absolute; inset: 0; touch-action: none"')
    if '{{cycleStart}}' in html and '{{cycleLang}}' not in html:
        html = html.replace('{{startPageName}} ›</button></div>', '{{startPageName}} ›</button></div>' + LANG_ROW, 1)
    return html

LINKS = {'Main.dc.html': '#/knapper', 'Dashboard.dc.html': '#/instrumenter', 'PC.dc.html': '#/pc', 'Media.dc.html': '#/media',
         'Oppsett.dc.html': '#/oppsett', 'Profiler.dc.html': '#/oppsett/profiler', 'Nettbrett.dc.html': '#/oppsett/nettbrett',
         'Hjelp.dc.html': '#/oppsett/hjelp'}

def common(p, header=True):
    p.s = p.s.replace('letter-spacing: 0.04em">ETS2 DECK</span>', 'letter-spacing: 0.04em">ETS2 DASHBOARD</span>').replace('ETS2 Deck', 'ETS2_Dashboard')
    for k, v in LINKS.items():
        p.s = p.s.replace(f'href="{k}"', f'href="{v}"')
    if header:
        p.r('<div style="width: 260px; display: flex; justify-content: flex-end">',
            '<div style="min-width: 260px; display: flex; justify-content: flex-end; align-items: center; gap: 8px">'
            '<sc-if value="{{restWarn}}"><div style="{{restStyle}}">{{restText}}</div></sc-if>')
        p.r('<div style="display: flex; align-items: center; gap: 8px; padding: 7px 14px; border-radius: 999px; background: #14261b; border: 1px solid #1f4a2e; font-size: 15px; font-weight: 500; color: #7ee2a0">',
            '<div style="{{pillStyle}}">')
        p.r('<span style="width: 9px; height: 9px; border-radius: 50%; background: #3ccf6e"></span>Førerhus · tilkoblet',
            '<span style="width: 9px; height: 9px; border-radius: 50%; background: {{connDot}}"></span>{{deviceName}} · {{connText}}')
    return p

# ---------------- Knapper ----------------
p = common(Page('Main'))
p.r('line-height: 1">72 <span', 'line-height: 1">{{speed}} <span')
p.r('line-height: 1">A10</span>', 'line-height: 1">{{gear}}</span>')
p.r('Drivstoff · 64 %', 'Drivstoff · {{fuelPct}} %')
p.r('<div style="width: 64%; height: 100%; border-radius: 5px; background: #f5a524"></div>', '<div style="width: {{fuelPct}}%; height: 100%; border-radius: 5px; background: {{fuelColor}}"></div>')
p.r('Til mål · Göteborg', '{{destLabel}}')
p.r('line-height: 1">412 <span', 'line-height: 1">{{destKm}} <span')
p.re(r'<div style="width: 46px; height: 46px; box-sizing: border-box; border-radius: 50%; border: 5px solid #e0362c; background: #fff;[^"]*">80</div>',
     '<div style="{{limitStyle}}">{{limit}}</div>')
p.r('onClick="{{b.press}}"', 'onPointerDown="{{b.down}}" onPointerUp="{{b.up}}" onPointerCancel="{{b.up}}" onContextMenu="{{noop}}"')
p.save('knapper')

# ---------------- Instrumenter: standard (2016-) ----------------
p = common(Page('Dashboard'))
p.r('>48 213 km</text>', '>{{odoText}}</text>')
p.r('>Trip 312,4 km</text>', '>Rekkevidde {{rangeText}}</text>')
p.r('>21:12</text>', '>{{clock}}</text>')
p.r('>4 °C</text>', '>{{restShort}}</text>')
p.re(r'(<rect x="\d+" y="243" width="8" height="5" fill="[^"]+"></rect>)+', '<g sc-html="{{adblueBar}}"></g>')
p.re(r'(<rect x="\d+" y="352" width="12" height="5" fill="[^"]+"></rect>)+', '<g sc-html="{{SEGBAR}}"></g>', count=2)
p.s = p.s.replace('<g sc-html="{{SEGBAR}}"></g>', '<g sc-html="{{fuelBar}}"></g>', 1).replace('<g sc-html="{{SEGBAR}}"></g>', '<g sc-html="{{tempBar}}"></g>', 1)
p.re(r'<span role="img" aria-label="Parkeringsbrems" style="[^"]*">P</span>', '<span role="img" aria-label="Parkeringsbrems" style="{{pStyle}}">P</span>')
p.r('fill="#4a1a17" role="img" aria-label="Varsel av"', 'fill="{{warnFill}}" role="img" aria-label="Varsel"')
p.r('fill="#0f2414"></path></svg>', 'fill="{{blinkR}}"></path></svg>')
p.r('<span>Kanal: Eksempel FM 101,9</span><span>Ingen telefon tilkoblet</span>', '<span>{{topLeft}}</span><span>{{topRight}}</span>')
p.re(r'<span style="font-size: 16px; font-weight: 700; text-align: center">Kjørepoeng</span>.*?(?=\s*</div>\s*<div style="display: flex; flex-direction: column; gap: 4px">)',
     '<div sc-html="{{centerInfo}}" style="display: flex; flex-direction: column; gap: 8px"></div>')
p.r('font-size: 22px; font-weight: 700">A</span>', 'font-size: 22px; font-weight: 700">{{gearMode}}</span>')
p.r('font-size: 22px; font-weight: 700">10</span>', 'font-size: 22px; font-weight: 700">{{gearNum}}</span>')
p.r('<span>Eksempel FM · 101,9</span>', '<span>{{bottomLine}}</span>')
p.save('style-standard')

# ---------------- Instrumenter: klassisk A ----------------
p = common(Page('Dashboard-Retro'))
for label, hole in [('Parkeringsbrems', 'lampP'), ('Tilhenger-ABS', 'lampTabs'), ('ABS', 'lampAbs'), ('Nærlys', 'lampLow'), ('Fjernlys', 'lampHigh'), ('Lading', 'lampBat')]:
    p.re(r'<span role="img" aria-label="%s" style="[^"]*">' % label, '<span role="img" aria-label="%s" style="{{%s}}">' % (label, hole))
p.re(r'<span role="img" aria-label="Motorbrems aktiv" style="[^"]*">', '<span role="img" aria-label="Motorbrems" style="{{lampMB}}">')
p.r('fill="#132a17" role="img" aria-label="Blinklys høyre"', 'fill="{{blinkR}}" role="img" aria-label="Blinklys høyre"')
p.r('fill="#132a17" role="img" aria-label="Nødblink"', 'fill="{{hazardFill}}" role="img" aria-label="Nødblink"')
p.r('>4.0°</span>', '>{{lcd}}</span>')
p.re(r'174073<span style="([^"]*)">5</span>', r'{{odo6}}<span style="\1">{{odoTenth}}</span>')
p.r('<div style="font-size: 18px">85 km/h</div>', '<div style="font-size: 18px">{{limitText}}</div>')
p.save('style-retroA')

# ---------------- Instrumenter: klassisk B ----------------
p = common(Page('Dashboard-Volvo'))
p.r('fill="#102414"></path></svg>', 'fill="{{blinkR}}"></path></svg>')
p.r('>48213</text>', '>{{odo5}}</text>')
p.save('style-retroB')

# ---------------- Instrumenter: fulldigital ----------------
p = common(Page('Dashboard-Digital'))
p.r('fill="#1c2a1f" aria-label="Blinklys høyre"', 'fill="{{blinkR}}" aria-label="Blinklys høyre"')
p.r('21:12</span>', '{{clock}}</span>')
p.r('>4 °C<svg', '>{{restShort}}<svg')
p.r('>A10</span>', '>{{gear}}</span>')
p.r('>ACC 80 km/h</span>', '>{{accText}}</span>')
p.r('>62 m</span>', '>{{limitText}}</span>')
p.r('>1,2 km</div>', '>{{navDist}}</div>')
p.r('>E6 mot Göteborg</div>', '>{{navText}}</div>')
p.r('stroke="#2fd37a" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" role="img" aria-label="Nærlys"', 'stroke="{{lowBeamColor}}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" role="img" aria-label="Nærlys"')
p.r('stroke="#2a3446" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" role="img" aria-label="Parkeringsbrems av"', 'stroke="{{pbColor}}" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" role="img" aria-label="Parkeringsbrems"')
p.re(r'(font-weight: 700; font-size: 22px">)80(</span>)', r'\1{{limit}}\2')
p.r('<path d="M8 21V11c0-3 2-5 5-5h6 M15 2l4 4-4 4"></path>', '<path d="{{navIcon}}"></path>')
p.save('style-digital')

# ---------------- Instrumenter: moderne A ----------------
p = common(Page('Dashboard-ModernA'))
p.r('fill="#0f2418"></path></svg></span>', 'fill="{{blinkR}}"></path></svg></span>')
p.r('stroke="#35d0b5" stroke-width="2" stroke-linecap="round" role="img" aria-label="Nærlys"', 'stroke="{{lowBeamColor}}" stroke-width="2" stroke-linecap="round" role="img" aria-label="Nærlys"')
p.r('>21:12</span>', '>{{clock}}</span>')
p.r('>4 °C<svg', '>{{restShort}}<svg')
for val, pct, hole in [('64 %', '64', 'fuel'), ('81 %', '81', 'adblue'), ('8,6 bar', '86', 'air1'), ('8,4 bar', '84', 'air2'), ('27,8 V', '90', 'bat')]:
    p.r(f'font-weight: 600">{val}</span>', f'font-weight: 600">{{{{{hole}Text}}}}</span>')
    p.r(f'<div style="width: {pct}%; height: 100%; border-radius: 4px;', f'<div style="width: {{{{{hole}Pct}}}}%; height: 100%; border-radius: 4px;')
p.r('<b style="color: #e8eef8">1 220 km</b>', '<b style="color: #e8eef8">{{rangeText}}</b>')
p.r('font-size: 20px">A 10</span>', 'font-size: 20px">{{gear}}</span>')
p.r('<b style="color: #e8eef8">9 044,5 km</b>', '<b style="color: #e8eef8">{{odoText}}</b>')
p.r('>ACC 80</span>', '>{{accText}}</span>')
p.r('>Avstand 3</span>', '>{{limitText}}</span>')
p.re(r'<span style="font-size: 14px; font-weight: 600; color: #e8eef8">Kjørestil</span>.*?(?=\s*</div>\s*</div>\s*</div>\s*<div style="display: flex; justify-content: space-between; align-items: center; padding-top: 8px)',
     '<span style="font-size: 14px; font-weight: 600; color: #e8eef8">Oppdrag</span><div sc-html="{{jobInfo}}" style="display: flex; flex-direction: column; gap: 8px"></div>')
p.save('style-modernA')

# ---------------- Instrumenter: moderne B ----------------
p = common(Page('Dashboard-ModernB'))
p.r('fill="#0b2216"></path></svg>', 'fill="{{blinkR}}"></path></svg>')
p.r('<b style="color: #eaf4fb">09:11</b> · 4 °C', '<b style="color: #eaf4fb">{{clock}}</b> · {{restShort}}')
p.r('line-height: 1.1">31,4 <span', 'line-height: 1.1">{{fuelAvg}} <span')
p.r('line-height: 1.1">640 <span', 'line-height: 1.1">{{range}} <span')
p.r('Tur</span><span style="font-size: 28px; font-weight: 600; line-height: 1.1">312,4 <span', 'Til mål</span><span style="font-size: 28px; font-weight: 600; line-height: 1.1">{{navKm}} <span')
p.r('<b style="color: #eaf4fb">4 644,7 km</b>', '<b style="color: #eaf4fb">{{odoText}}</b>')
p.r('>Cruise 80</span>', '>{{accText}}</span>')
p.re(r'(font-weight: 700; font-size: 25px">)80(</div>)', r'\1{{limit}}\2')
for val, pct, hole in [('64 %', '64', 'fuel'), ('81 %', '81', 'adblue'), ('8,6 bar', '86', 'air1'), ('8,4 bar', '84', 'air2')]:
    p.r(f'font-weight: 600">{val}</span>', f'font-weight: 600">{{{{{hole}Text}}}}</span>')
    p.r(f'<div style="width: {pct}%; height: 100%; border-radius: 3px;', f'<div style="width: {{{{{hole}Pct}}}}%; height: 100%; border-radius: 3px;')
p.save('style-modernB')

# ---------------- Instrumenter: moderne C ----------------
p = common(Page('Dashboard-ModernC'))
p.r('fill="#0f2414"></path></svg>', 'fill="{{blinkR}}"></path></svg>')
p.r('<span>21:12</span><span>4 °C</span>', '<span>{{clock}}</span><span>{{restShort}}</span>')
p.r('<span>31,4 l</span><span>312 km</span>', '<span>{{fuelAvg}} l</span><span>{{range}} km</span>')
for pct, hole in [('48', 'temp'), ('81', 'adblue'), ('64', 'fuel')]:
    p.r(f'<div style="width: {pct}%; background: #efe3c2">', f'<div style="width: {{{{{hole}Pct}}}}%; background: #efe3c2">')
for pct, hole in [('74', 'air1'), ('70', 'air2')]:
    p.r(f'<div style="width: {pct}%; background: #efe3c2">', f'<div style="width: {{{{{hole}Pct}}}}%; background: #efe3c2">')
p.re(r'(font-size: 30px">)80(</text>)', r'\1{{cruiseText}}\2')
p.re(r'(font-size: 26px; font-weight: 700">)A(</text>)', r'\1{{gearMode}}\2')
p.re(r'(font-size: 34px; font-weight: 700">)10(</text>)', r'\1{{gearNum}}\2')
p.save('style-modernC')

# ---------------- Media (kart + Spotify) ----------------
p = common(Page('Media'), header=False)
p.re(r'<svg width="790" height="776" viewBox="0 0 790 776" role="img" aria-label="Kart med rute mot Göteborg" style="position: absolute; inset: 0">.*?</svg>',
     '<svg width="790" height="776" viewBox="0 0 790 776" role="img" aria-label="Kart" style="position: absolute; inset: 0" sc-html="{{mapSvg}}"></svg>')
p.r('<span style="font-size: 20px; font-weight: 600; font-variant-numeric: tabular-nums">21:12</span>', '<span style="font-size: 20px; font-weight: 600; font-variant-numeric: tabular-nums">{{pcClock}}</span>')
p.r('>Førerhus</span>', '>{{deviceName}}</span>')
p.r('<path d="M8 21V11c0-3 2-5 5-5h6 M15 2l4 4-4 4"></path>', '<path d="{{navIcon}}"></path>')
p.r('line-height: 1">1,2 km</div>', 'line-height: 1">{{navDist}}</div>')
p.r('margin-top: 4px">E6 mot Göteborg</div>', 'margin-top: 4px">{{navText}}</div>')
p.r('<path d="M12 20V4 M6 10l6-6 6 6"></path>', '<path d="{{thenIcon}}"></path>')
p.r('<span>Fortsett 38 km</span>', '<span>{{thenText}}</span>')
p.re(r'(font-weight: 700; font-size: 22px">)80(</div>)', r'\1{{limit}}\2')
p.r('line-height: 1">76</span>', 'line-height: 1">{{speed}}</span>')
p.r('line-height: 1.1">21:48</div>', 'line-height: 1.1">{{eta}}</div>')
p.r('line-height: 1.1">5:12</div>', 'line-height: 1.1">{{etaDur}}</div>')
p.r('line-height: 1.1">412</div>', 'line-height: 1.1">{{navKmShort}}</div>')
p.r('<button type="button" style="margin-left: auto; height: 52px;', '<button type="button" onClick="{{toggleRoute}}" style="margin-left: auto; height: 52px;')
p.r('>Avslutt</button>', '>{{routeBtn}}</button>')
p.r('<button type="button" aria-label="Zoom inn"', '<button type="button" onClick="{{zoomIn}}" aria-label="Zoom inn"')
p.r('<button type="button" aria-label="Zoom ut"', '<button type="button" onClick="{{zoomOut}}" aria-label="Zoom ut"')
p.r('Spotify · GAMING-PC', '{{mediaHeader}}')
p.r('line-height: 1.2">Lange veier</div>', 'line-height: 1.2">{{trackTitle}}</div>')
p.r('margin-top: 2px">Eksempelartist</div>', 'margin-top: 2px">{{trackArtist}}</div>')
p.r('<div style="width: 38%; height: 100%; border-radius: 3px; background: #fff"></div>', '<div style="width: {{trackProgress}}%; height: 100%; border-radius: 3px; background: #fff"></div>')
p.r('<span>1:24</span><span>−2:17</span>', '<span>{{trackLeft}}</span><span>{{trackRight}}</span>')
p.r('<button type="button" aria-label="Forrige"', '<button type="button" onClick="{{mediaPrev}}" aria-label="Forrige"')
p.r('<button type="button" aria-label="Neste"', '<button type="button" onClick="{{mediaNext}}" aria-label="Neste"')
p.r('<button type="button" aria-label="Tilfeldig rekkefølge"', '<button type="button" onClick="{{volDown}}" aria-label="Volum ned"')
p.r('<button type="button" aria-label="Spillelister"', '<button type="button" onClick="{{volUp}}" aria-label="Volum opp"')
p.r('<path d="M3 7h3c5 0 7 10 12 10h3 M3 17h3c2 0 3.5-1.5 4.7-3.5 M13.3 10.5C14.5 8.5 16 7 18 7h3 M18 4l3 3-3 3 M18 14l3 3-3 3"></path>', '<path d="M4 9v6h4l5 4V5L8 9z M16 12h5"></path>')
p.r('<path d="M4 6h16 M4 12h10 M4 18h10 M18 14v6 M15 17h6"></path>', '<path d="M4 9v6h4l5 4V5L8 9z M16 12h5 M18.5 9.5v5"></path>')
p.r('<span style="font-size: 14px; font-weight: 600; color: #30d158">4 t 30 min igjen</span>', '<span style="font-size: 14px; font-weight: 600; color: {{jobRemainColor}}">{{jobRemain}}</span>')
p.r('line-height: 1.2">Oslo → Göteborg</div>', 'line-height: 1.2">{{jobRoute}}</div>')
p.r('color: #d1d1d6">Maskindeler · 18,4 t</div>', 'color: #d1d1d6">{{jobCargo}}</div>')
p.r('font-weight: 700">24 850 €</span>', 'font-weight: 700">{{jobIncome}}</span>')
p.save('media')

# ---------------- PC ----------------
p = common(Page('PC'))
p.r('<span style="font-size: 15px; color: #8b929b">Side 1 av 2</span>',
    '<button type="button" onClick="{{nextPage}}" style="min-height: 44px; padding: 0 14px; border-radius: 10px; background: transparent; border: 1px solid #2a2f36; color: #8b929b; font-family: inherit; font-size: 15px; cursor: pointer">Side {{pageNo}} av {{pageCount}} ›</button>')
p.re(r'<div style="display: flex; flex-direction: column; gap: 14px; overflow-y: auto">.*?</div>\s*</aside>',
     '<div onClick="{{chipClick}}" sc-html="{{catalogHtml}}" style="display: flex; flex-direction: column; gap: 14px; overflow-y: auto"></div>\n    </aside>')
p.r('<p style="margin: 0; font-size: 14px; color: #8b929b; line-height: 1.4">Trykk på en tom rute, og velg hva den skal gjøre.</p>',
    '<p style="margin: 0; font-size: 14px; color: #8b929b; line-height: 1.4">{{editHint}}</p>')
p.r('onClick="{{k.press}}"', 'onPointerDown="{{k.down}}" onPointerUp="{{k.up}}" onPointerCancel="{{k.up}}" onContextMenu="{{noop}}"')
p.save('pc')

# ---------------- Oppsett ----------------
SUBNAV_LOCK = ('\n      <span style="flex: 1"></span><a href="#/oppsett/karriere" style="font-size: 17px; font-weight: 600; padding: 10px 20px; border-radius: 10px">Karriere</a>'
               '<button type="button" onClick="{{lockToggle}}" style="{{lockStyle}}">{{lockText}}</button>\n    </nav>')
def subnav(p):
    p.re(r'(<nav aria-label="Oppsett"[^>]*>.*?)\n    </nav>', lambda m: m.group(1) + SUBNAV_LOCK)
    p.r('style="height: 44px; flex: none; display: flex; gap: 6px; padding: 14px 24px 0"', 'style="height: 44px; flex: none; display: flex; gap: 6px; padding: 14px 24px 0; align-items: center"')
    return p

p = subnav(common(Page('Oppsett')))
p.r('>192.168.1.50:8080</span>', '>{{pcAddress}}</span>')
p.r('<span style="color: #8b929b">Paret enhet</span><span>Galaxy Tab Active3</span>', '<span style="color: #8b929b">Dette nettbrettet</span><span>{{deviceName}} · {{deviceModel}}</span>')
p.r('<span style="color: #8b929b">Paret</span><span>13.12.2026</span>', '<span style="color: #8b929b">Spill</span><span>{{gameText}}</span>')
p.re(r'(<button type="button" )(style="[^"]*">Par på nytt</button>)', r'\1onClick="{{pairHelp}}" \2')
p.r('>v0.3.1</span>', '>v{{version}}</span>')
p.r('color: #f5a524">v0.3.2</span>', 'color: {{latestColor}}">{{latestText}}</span>')
p.re(r'(<button type="button" )(style="[^"]*">Oppdater nå</button>)', r'<sc-if value="{{updateAvailable}}">\1onClick="{{installUpdate}}" \2</sc-if>')
p.r('<span style="color: #8b929b">Knapper på siden</span><span>18</span>', '<span style="color: #8b929b">Knapper på siden</span><span>{{buttonCount}}</span>')
p.r('<span style="color: #8b929b">Tastebindinger</span><span>Standard ETS2</span>', '<span style="color: #8b929b">Profil i bruk</span><span>{{profileName}}</span>')
p.re(r'(<button type="button" )(style="[^"]*">Rediger knapper</button>)', r'\1onClick="{{editButtons}}" \2')
p.save('oppsett')

p = subnav(common(Page('Profiler')))
p.r('4 lastebilprofiler', '{{ets2Count}} lastebilprofiler', count=None)
p.r('3 lastebilprofiler', '{{ets2Count}} lastebilprofiler', count=None)
p.re(r'<button type="button" style="([^"]*)">Installer mod</button>', r'<button type="button" onClick="{{fsMod}}" style="\1">{{fsBtn}}</button>')
p.r('Trenger telemetri-mod', '{{fsStatus}}')
p.re(r'<button type="button" style="([^"]*)">Vis hvordan</button>', r'<button type="button" onClick="{{howTo}}" style="\1">Vis hvordan</button>', count=2)
p.r('onClick="{{toggleAuto}}"', 'onClick="{{toggleAuto}}"')
# Profile cards → live list
p.re(r'(<div style="flex: 1; display: grid; grid-template-columns: repeat\(2, minmax\(0, 1fr\)\); grid-template-rows: repeat\(2, minmax\(0, 1fr\)\); gap: 14px">).*?(<button type="button" style="border: 2px dashed)',
     r'''\1
        <sc-for list="{{profiles}}" as="pr" hint-placeholder-count="3">
        <div style="{{pr.cardStyle}}">
          <div style="display: flex; justify-content: space-between; align-items: center"><span style="font-family: 'Barlow Condensed', sans-serif; font-size: 26px; font-weight: 600">{{pr.name}}</span><sc-if value="{{pr.active}}"><span style="font-size: 13px; font-weight: 600; padding: 4px 10px; border-radius: 999px; background: #f5a52422; color: #f5a524">I bruk nå</span></sc-if></div>
          <div style="font-size: 15px; color: #c7ccd2">{{pr.meta1}}</div>
          <div style="font-size: 14px; color: #8b929b">{{pr.meta2}}</div>
          <div style="margin-top: auto; display: flex; gap: 8px; flex-wrap: wrap">
            <button type="button" onClick="{{pr.edit}}" style="min-height: 44px; padding: 0 18px; border-radius: 10px; background: transparent; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; font-weight: 600; cursor: pointer">Rediger</button>
            <button type="button" onClick="{{pr.use}}" style="min-height: 44px; padding: 0 18px; border-radius: 10px; background: transparent; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; font-weight: 600; cursor: pointer">{{pr.useText}}</button>
          </div>
        </div>
        </sc-for>
          \2''')
p.r('<button type="button" style="border: 2px dashed', '<button type="button" onClick="{{newProfile}}" style="border: 2px dashed')
p.save('profiler')

p = subnav(common(Page('Nettbrett')))
p.r('letter-spacing: 0.03em">FØRERHUS</div>', 'letter-spacing: 0.03em">{{deviceNameUpper}}</div>')
p.r('>ID TAB-7F3K · Galaxy Tab Active3</div>', '>ID {{deviceId}} · {{deviceModel}}</div>')
p.re(r'<button type="button" style="([^"]*)">Gi nytt navn</button>', r'<button type="button" onClick="{{rename}}" style="\1">Gi nytt navn</button>')
p.r('<span style="padding: 8px 14px; border-radius: 10px; border: 1px solid #2a2f36">Instrumenter</span>',
    '<button type="button" onClick="{{cycleStart}}" style="min-height: 44px; padding: 0 14px; border-radius: 10px; border: 1px solid #2a2f36; background: transparent; color: #e8e6e1; font-family: inherit; font-size: 16px; cursor: pointer">{{startPageName}} ›</button>')
p.re(r'<button type="button" style="([^"]*)">Par nytt nettbrett</button>', r'<button type="button" onClick="{{pairHelp}}" style="\1">Par nytt nettbrett</button>')
p.re(r'(<span style="width: 186px"></span>\s*</div>).*?(\s*<p style="margin: auto 0 0;)',
     r'''\1
        <sc-for list="{{devices}}" as="dv" hint-placeholder-count="2">
        <div style="display: grid; grid-template-columns: 1.4fr 1fr 1fr 1fr auto; align-items: center; gap: 16px; padding: 14px 4px; border-bottom: 1px solid #23272d">
          <div style="display: flex; align-items: center; gap: 10px"><span style="font-family: 'Barlow Condensed', sans-serif; font-size: 24px; font-weight: 600">{{dv.name}}</span><sc-if value="{{dv.me}}"><span style="font-size: 13px; font-weight: 600; padding: 4px 10px; border-radius: 999px; background: #2a2f36; color: #e8e6e1">Dette nettbrettet</span></sc-if></div>
          <span style="font-family: ui-monospace, Menlo, monospace; font-size: 16px; color: #c7ccd2">{{dv.id}}</span>
          <span style="font-size: 16px">{{dv.start}}</span>
          <span style="font-size: 16px; color: {{dv.seenColor}}">{{dv.seen}}</span>
          <div style="display: flex; gap: 8px"><button type="button" onClick="{{dv.identify}}" style="min-height: 44px; padding: 0 16px; border-radius: 10px; background: transparent; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; font-weight: 600; cursor: pointer">Vis navn</button><button type="button" onClick="{{dv.remove}}" style="min-height: 44px; padding: 0 16px; border-radius: 10px; background: transparent; border: 1px solid #2a2f36; color: #e8e6e1; font-family: inherit; font-size: 15px; font-weight: 600; cursor: pointer">Fjern</button></div>
        </div>
        </sc-for>\2''')
p.save('nettbrett')

p = subnav(common(Page('Hjelp')))
p.re(r'<button type="button" style="([^"]*)">Koble til på nytt</button>', r'<button type="button" onClick="{{reconnect}}" style="\1">Koble til på nytt</button>')
p.save('hjelp')
print('done')

# ---------------- Karriere (new page, same look as Hjelp) ----------------
p = subnav(common(Page('Hjelp')))
p.s = p.s[:p.s.index('<main')]
p.r('<a href="#/oppsett/hjelp" aria-current="page" style="font-size: 17px; font-weight: 600; padding: 10px 20px; border-radius: 10px; background: #2a2f36; color: #e8e6e1">Hjelp</a>',
    '<a href="#/oppsett/hjelp" style="font-size: 17px; font-weight: 600; padding: 10px 20px; border-radius: 10px">Hjelp</a>')
p.r('<a href="#/oppsett/karriere" style="font-size: 17px; font-weight: 600; padding: 10px 20px; border-radius: 10px">Karriere</a>',
    '<a href="#/oppsett/karriere" aria-current="page" style="font-size: 17px; font-weight: 600; padding: 10px 20px; border-radius: 10px; background: #2a2f36; color: #e8e6e1">Karriere</a>')
CARD = 'background: #14171a; border: 1px solid #23272d; border-radius: 16px'
F = "font-family: 'Barlow Condensed', sans-serif"
p.s += f'''<main style="flex: 1; display: flex; flex-direction: column; gap: 16px; padding: 16px 24px 20px; min-height: 0">
      <div style="display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 14px">
        <sc-for list="{{{{stats}}}}" as="st" hint-placeholder-count="5">
          <div style="{CARD}; padding: 14px 18px">
            <div style="font-size: 14px; color: #8b929b; font-weight: 500">{{{{st.label}}}}</div>
            <div style="{F}; font-size: 36px; font-weight: 600; line-height: 1.1">{{{{st.value}}}}</div>
          </div>
        </sc-for>
      </div>
      <div style="flex: 1; min-height: 0; display: grid; grid-template-columns: 1.3fr 1fr; gap: 16px">
        <section style="{CARD}; padding: 18px 20px; display: flex; flex-direction: column; gap: 10px; min-height: 0">
          <h2 style="margin: 0; {F}; font-size: 26px; font-weight: 600">Siste leveranser</h2>
          <sc-if value="{{{{noDeliveries}}}}"><p style="margin: 0; font-size: 16px; color: #8b929b">Ingen leveranser ennå. Lever et oppdrag i spillet, så dukker det opp her.</p></sc-if>
          <sc-for list="{{{{recent}}}}" as="d" hint-placeholder-count="5">
            <div style="display: grid; grid-template-columns: 52px 1fr auto; gap: 12px; align-items: center; padding: 8px 0; border-bottom: 1px solid #23272d">
              <span style="font-size: 14px; color: #8b929b">{{{{d.date}}}}</span>
              <div><div style="font-size: 17px; font-weight: 600">{{{{d.route}}}}</div><div style="font-size: 14px; color: #8b929b">{{{{d.cargo}}}} · skade {{{{d.damage}}}} %</div></div>
              <span style="{F}; font-size: 22px; font-weight: 600; color: #3ccf6e">{{{{d.revenue}}}}</span>
            </div>
          </sc-for>
        </section>
        <div style="display: flex; flex-direction: column; gap: 16px; min-height: 0">
          <section style="{CARD}; padding: 18px 20px; display: flex; flex-direction: column; gap: 8px">
            <h2 style="margin: 0; {F}; font-size: 26px; font-weight: 600">Rekorder</h2>
            <div style="display: flex; justify-content: space-between; font-size: 16px"><span style="color: #8b929b">Beste levering</span><span>{{{{bestText}}}}</span></div>
            <div style="display: flex; justify-content: space-between; font-size: 16px"><span style="color: #8b929b">Favorittrute</span><span>{{{{favRoute}}}}</span></div>
            <div style="display: flex; justify-content: space-between; font-size: 16px"><span style="color: #8b929b">Bøter</span><span>{{{{finesText}}}}</span></div>
          </section>
          <section style="{CARD}; padding: 18px 20px; display: flex; flex-direction: column; gap: 12px; flex: 1; min-height: 0">
            <h2 style="margin: 0; {F}; font-size: 26px; font-weight: 600">Merker · {{{{badgeCount}}}}</h2>
            <div style="display: flex; flex-wrap: wrap; gap: 8px">
              <sc-for list="{{{{badges}}}}" as="b" hint-placeholder-count="10">
                <span style="{{{{b.style}}}}">{{{{b.title}}}}</span>
              </sc-for>
            </div>
          </section>
        </div>
      </div>
    </main>
  </div>
</div>'''
p.save('karriere')
