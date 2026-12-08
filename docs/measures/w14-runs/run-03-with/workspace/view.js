const esc = s => String(s).replace(/[&<>"']/g, c => `&#${c.charCodeAt(0)};`);

export function ingredientsHtml(names) {
  return names
    .map(n => `<label><input type="checkbox" value="${esc(n)}"> ${esc(n)}</label>`)
    .join('');
}

export function recipesHtml(recipes) {
  if (recipes.length === 0) return '<li class="none">Nothing yet. Tick some ingredients.</li>';
  return recipes
    .map(r => `<li><strong>${esc(r.name)}</strong> <small>${r.ingredients.map(esc).join(', ')}</small></li>`)
    .join('');
}

// Wires the page: `els` has { ingredients, recipes } elements.
export function bind(graph, els) {
  els.ingredients.innerHTML = ingredientsHtml(graph.ingredients());
  const refresh = () => {
    const have = [...els.ingredients.querySelectorAll('input:checked')].map(i => i.value);
    els.recipes.innerHTML = recipesHtml(have.length ? graph.makeable(have) : []);
  };
  els.ingredients.addEventListener('change', refresh);
  refresh();
  return refresh;
}
