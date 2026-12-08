// A stand-in for RelateDb that understands the three statements graph.js sends.
export function fakeDb() {
  const recipes = [];
  const respond = rows => JSON.stringify({ rows, error: null });
  return {
    calls: [],
    execute(query, paramsJson) {
      const p = paramsJson ? JSON.parse(paramsJson) : {};
      this.calls.push({ query, p });
      if (query.includes('UNWIND $rows')) {
        recipes.push(...p.rows);
        return respond([]);
      }
      if (query.includes('RETURN i.name AS name')) {
        const all = [...new Set(recipes.flatMap(r => r.ingredients))].sort();
        return respond(all.map(name => ({ name })));
      }
      if (query.includes('ALL(')) {
        const rows = recipes
          .filter(r => r.ingredients.every(i => p.have.includes(i)))
          .map(r => ({ name: r.name, ingredients: r.ingredients }))
          .sort((a, b) => a.name.localeCompare(b.name));
        return respond(rows);
      }
      return JSON.stringify({ rows: [], error: 'unknown query' });
    },
  };
}

// Minimal DOM element with just what view.bind uses.
export function fakeEls(names) {
  const listeners = [];
  const ingredients = {
    innerHTML: '',
    addEventListener: (_, fn) => listeners.push(fn),
    querySelectorAll() {
      return [...this.innerHTML.matchAll(/<input[^>]*value="([^"]*)"/g)]
        .map(m => ({ value: m[1] }))
        .filter(i => ingredients.ticked.has(i.value));
    },
    ticked: new Set(),
    tick(n) { this.ticked.add(n); listeners.forEach(f => f()); },
  };
  return { ingredients, recipes: { innerHTML: '' } };
}
