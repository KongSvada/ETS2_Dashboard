// Tiny template engine for the page designs.
// Supports: {{path}} in text and attributes, on*="{{fn}}" events, <sc-for list as>, <sc-if value>, sc-html="{{html}}".
// The DOM is built once per page; update(scope) only touches what changed.

function lookup(scope, path) {
  if (path === 'true') return true;
  if (path === 'false') return false;
  let v = scope;
  for (const part of path.split('.')) {
    if (v == null) return undefined;
    v = v[part];
  }
  return v;
}

const HOLE = /\{\{\s*([\w$.]+)\s*\}\}/g;
const WHOLE = /^\{\{\s*([\w$.]+)\s*\}\}$/;

function interp(str, scope) {
  return str.replace(HOLE, (_, p) => {
    const v = lookup(scope, p);
    return v == null ? '' : String(v);
  });
}

// Rename attributes that contain holes (d="{{icon}}") to data-sc-* while the template is still inert,
// so the browser never tries to parse "{{...}}" as SVG path data or a transform.
function prep(root) {
  const walker = document.createTreeWalker(root, 1);
  let el = walker.currentNode.nodeType === 1 ? walker.currentNode : walker.nextNode();
  while (el) {
    if (el.localName !== 'sc-for' && el.localName !== 'sc-if') {
      for (const a of Array.from(el.attributes)) {
        if (a.value.includes('{{') && !a.name.startsWith('on') && a.name !== 'sc-html' && !a.name.startsWith('data-sc-')) {
          el.setAttribute('data-sc-' + a.name, a.value);
          el.removeAttribute(a.name);
        }
      }
    }
    el = walker.nextNode();
  }
}

class Instance {
  constructor(fragment) {
    this.bindings = [];
    this.nodes = Array.from(fragment.childNodes);
    for (const n of this.nodes) this.scan(n);
  }

  scan(node) {
    if (node.nodeType === 3) {
      if (node.nodeValue.includes('{{')) {
        const tpl = node.nodeValue;
        let last;
        this.bindings.push(scope => {
          const s = interp(tpl, scope);
          if (s !== last) { node.nodeValue = s; last = s; }
        });
      }
      return;
    }
    if (node.nodeType !== 1) return;
    const tag = node.localName;
    if (tag === 'sc-for' || tag === 'sc-if') { this.block(node); return; }
    for (const attr of Array.from(node.attributes)) {
      const name = attr.name, val = attr.value;
      if (!val.includes('{{')) continue;
      const whole = val.match(WHOLE);
      if (name.startsWith('on')) {
        node.removeAttribute(name);
        const ev = name.slice(2).toLowerCase();
        const path = whole ? whole[1] : null;
        let current;
        node.addEventListener(ev, e => { if (typeof current === 'function') current(e); });
        this.bindings.push(scope => { current = path ? lookup(scope, path) : null; });
        continue;
      }
      if (name === 'sc-html') {
        node.removeAttribute(name);
        let last;
        this.bindings.push(scope => {
          const s = whole ? (lookup(scope, whole[1]) ?? '') : interp(val, scope);
          if (s !== last) { node.innerHTML = s; last = s; }
        });
        continue;
      }
      const real = name.startsWith('data-sc-') ? name.slice(8) : name;
      if (real !== name) node.removeAttribute(name);
      let last;
      this.bindings.push(scope => {
        const v = whole ? lookup(scope, whole[1]) : interp(val, scope);
        if (v === last) return;
        last = v;
        if (v == null || v === false) node.removeAttribute(real);
        else node.setAttribute(real, v === true ? '' : String(v));
      });
    }
    for (const child of Array.from(node.childNodes)) this.scan(child);
  }

  block(el) {
    const anchor = document.createComment(el.localName);
    el.parentNode.replaceChild(anchor, el);
    const tpl = document.createDocumentFragment();
    while (el.firstChild) tpl.appendChild(el.firstChild);
    if (el.localName === 'sc-if') {
      const m = (el.getAttribute('value') || '').match(WHOLE);
      let inst = null;
      this.bindings.push(scope => {
        const on = !!(m && lookup(scope, m[1]));
        if (on && !inst) {
          inst = new Instance(tpl.cloneNode(true));
          let ref = anchor;
          for (const n of inst.nodes) { ref.parentNode.insertBefore(n, ref.nextSibling); ref = n; }
        } else if (!on && inst) {
          inst.nodes.forEach(n => n.remove()); inst = null;
        }
        if (inst) inst.update(scope);
      });
      return;
    }
    const m = (el.getAttribute('list') || '').match(WHOLE);
    const as = el.getAttribute('as') || 'item';
    const items = [];
    this.bindings.push(scope => {
      const list = (m && lookup(scope, m[1])) || [];
      while (items.length > list.length) items.pop().nodes.forEach(n => n.remove());
      while (items.length < list.length) {
        const inst = new Instance(tpl.cloneNode(true));
        const prev = items.length ? items[items.length - 1].nodes[items[items.length - 1].nodes.length - 1] : anchor;
        let ref = prev;
        for (const n of inst.nodes) { ref.parentNode.insertBefore(n, ref.nextSibling); ref = n; }
        items.push(inst);
      }
      for (let i = 0; i < list.length; i++) {
        const s = Object.create(scope);
        s[as] = list[i];
        s.$index = i;
        items[i].update(s);
      }
    });
  }

  update(scope) {
    for (const b of this.bindings) b(scope);
  }
}

/** Builds the template into `container` and returns an updater. */
export function mount(container, html) {
  const t = document.createElement('template');
  t.innerHTML = html;
  prep(t.content);
  const inst = new Instance(t.content);
  container.replaceChildren(...inst.nodes);
  return scope => inst.update(scope);
}
