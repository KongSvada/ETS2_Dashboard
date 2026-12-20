// Norwegian is written in the pages and code; English is put in place when the app shows English.
// T() translates one text; translateTree() translates every text and label in a part of the page after it is drawn.
import { EN_EXACT, EN_PATTERNS } from './lang-en.js';

let lang = 'no';

/** "no" or "en". "" or "auto" follows the device. */
export function setLang(l) {
  if (!l || l === 'auto') {
    const nav = (navigator.languages?.[0] || navigator.language || 'nb').toLowerCase();
    l = /^(nb|nn|no)\b/.test(nav) ? 'no' : 'en';
  }
  const changed = l !== lang;
  lang = l;
  document.documentElement.lang = l === 'en' ? 'en' : 'nb';
  return changed;
}
export const getLang = () => lang;

const cache = new Map();

/** English for a Norwegian text (whole text, or a known pattern such as "Hvil om 1 t 20 min"); the text itself if unknown. */
export function T(s) {
  if (lang !== 'en' || s == null) return s;
  const key = String(s).trim();
  if (!key) return s;
  let out = cache.get(key);
  if (out === undefined) {
    out = EN_EXACT[key];
    if (out === undefined) {
      for (const [re, rep] of EN_PATTERNS) {
        if (re.test(key)) { out = key.replace(re, (...m) => (typeof rep === 'function' ? rep(...m) : rep.replace(/\$(\d)/g, (_, i) => (m[+i] == null ? '' : T(m[+i]))))); break; }
      }
    }
    if (out === undefined) out = null;
    if (cache.size > 4000) cache.clear();
    cache.set(key, out);
  }
  if (out == null) return s;
  return String(s).replace(key, out);
}

const ATTRS = ['placeholder', 'title', 'aria-label'];

/** Translates text nodes and labels under root in place. Cheap enough to run after every redraw. */
export function translateTree(root) {
  if (lang !== 'en' || !root) return;
  const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT | NodeFilter.SHOW_ELEMENT);
  let n = walker.currentNode;
  while (n) {
    if (n.nodeType === 3) {
      const v = n.nodeValue;
      if (v && v !== n.__en && /[A-Za-zÆØÅæøå]/.test(v)) {
        const tr = T(v);
        if (tr !== v) { n.nodeValue = tr; }
        n.__en = n.nodeValue;
      }
    } else if (n.nodeType === 1) {
      if (n.localName === 'script' || n.localName === 'style') { n = walker.nextSibling() || walker.nextNode(); continue; }
      for (const a of ATTRS) {
        const v = n.getAttribute(a);
        if (v && !v.includes('{{')) { const tr = T(v); if (tr !== v) n.setAttribute(a, tr); }
      }
    }
    n = walker.nextNode();
  }
}
