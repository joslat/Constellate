// Minimal DOM fake: just what view.js and app.js use.
class El {
  constructor(tag) { this.tag = tag; this.children = []; this.listeners = {}; this.checked = false; this.textContent = ''; }
  append(...kids) { this.children.push(...kids); }
  replaceChildren() { this.children = []; }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  click() { this.checked = !this.checked; this.listeners.change?.(); }
  walk() { return this.children.flatMap((c) => (typeof c === 'string' ? [] : [c, ...c.walk()])); }
  querySelectorAll(sel) {
    if (sel !== 'input:checked') throw new Error('unsupported selector ' + sel);
    return this.walk().filter((e) => e.tag === 'input' && e.checked);
  }
}

export function makeDoc(ids = ['ingredients', 'recipes']) {
  const byId = Object.fromEntries(ids.map((i) => [i, new El('div')]));
  return { createElement: (t) => new El(t), getElementById: (i) => byId[i] };
}

export const boxFor = (container, name) => container.walk().find((e) => e.tag === 'input' && e.value === name);
export const recipeNames = (list) => list.children.map((li) => li.textContent.split(' (')[0]);
