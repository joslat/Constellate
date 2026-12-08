const escapeHtml = (s) =>
  String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

export function renderIngredients(names, checked = []) {
  return names
    .map((n) => {
      const e = escapeHtml(n);
      return `<label><input type="checkbox" value="${e}"${checked.includes(n) ? ' checked' : ''}> ${e}</label>`;
    })
    .join('');
}

export function renderRecipes(recipes, hasTicks) {
  if (!hasTicks) return '<p>Tick the ingredients you have.</p>';
  if (recipes.length === 0) return '<p>No recipe matches yet.</p>';
  return `<ul>${recipes
    .map((r) => `<li><strong>${escapeHtml(r.name)}</strong> <small>${r.ingredients.map(escapeHtml).join(', ')}</small></li>`)
    .join('')}</ul>`;
}
