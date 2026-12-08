export function renderIngredients(doc, container, names, onChange) {
  container.replaceChildren();
  for (const name of names) {
    const label = doc.createElement('label');
    const box = doc.createElement('input');
    box.type = 'checkbox';
    box.value = name;
    box.addEventListener('change', onChange);
    label.append(box, ' ' + name);
    container.append(label);
  }
}

export function selectedIngredients(container) {
  return [...container.querySelectorAll('input')].filter((b) => b.checked).map((b) => b.value);
}

export function renderRecipes(doc, container, recipes, haveAny) {
  container.replaceChildren();
  if (recipes.length === 0) {
    const p = doc.createElement('p');
    p.textContent = haveAny ? 'No recipe matches yet.' : 'Tick the ingredients you have.';
    container.append(p);
    return;
  }
  for (const r of recipes) {
    const li = doc.createElement('li');
    li.textContent = `${r.name} (${r.needed.join(', ')})`;
    container.append(li);
  }
}
