// Minimal DOM stand-in, just enough for view.js.
class El {
  constructor(tag) { this.tag = tag; this.children = []; this.listeners = {}; this.checked = false; this._text = ''; }
  set innerHTML(_) { this.children = []; this._text = ''; }
  set textContent(t) { this._text = t; }
  get textContent() { return this._text + this.children.map((c) => (typeof c === 'string' ? c : c.textContent)).join(''); }
  append(...nodes) { this.children.push(...nodes); }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  click() { this.checked = !this.checked; this.listeners.change?.(); }
  all(tag) { return this.children.flatMap((c) => (typeof c === 'string' ? [] : [...(c.tag === tag ? [c] : []), ...c.all(tag)])); }
  querySelectorAll(sel) { return this.all('input').filter((i) => sel !== 'input:checked' || i.checked); }
}

export function installFakeDom() {
  globalThis.document = { createElement: (tag) => new El(tag) };
  return () => new El('div');
}
