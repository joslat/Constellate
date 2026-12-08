// Minimal DOM stand-in, just enough for ui.js and app.js.
class El {
  constructor(tag) { this.tag = tag; this.children = []; this.listeners = {}; this.checked = false; this.textContent = ''; }
  append(...nodes) { for (const n of nodes) this.children.push(n); }
  replaceChildren() { this.children = []; }
  addEventListener(type, fn) { (this.listeners[type] ||= []).push(fn); }
  click() { this.checked = !this.checked; (this.listeners.change || []).forEach((f) => f()); }
  querySelectorAll(sel) {
    const out = [];
    const walk = (n) => { if (n instanceof El) { if (n.tag === sel) out.push(n); n.children.forEach(walk); } };
    this.children.forEach(walk);
    return out;
  }
  get text() {
    return this.textContent + this.children.map((c) => (c instanceof El ? c.text : String(c))).join('');
  }
}

export function createDoc(ids = ['ingredients', 'recipes']) {
  const byId = Object.fromEntries(ids.map((id) => [id, new El('div')]));
  return { createElement: (t) => new El(t === 'input' ? 'input' : t), getElementById: (id) => byId[id] };
}
