export function renderIngredients(container, names, onChange) {
  container.innerHTML = '';
  for (const name of names) {
    const label = document.createElement('label');
    const box = document.createElement('input');
    box.type = 'checkbox';
    box.value = name;
    box.addEventListener('change', onChange);
    label.append(box, ` ${name}`);
    container.append(label);
  }
}

export function checkedValues(container) {
  return [...container.querySelectorAll('input:checked')].map((b) => b.value);
}

export function renderRecipes(container, recipes) {
  container.innerHTML = '';
  if (recipes.length === 0) {
    const p = document.createElement('p');
    p.textContent = 'Nothing yet. Tick more ingredients.';
    container.append(p);
    return;
  }
  for (const r of recipes) {
    const li = document.createElement('li');
    li.textContent = `${r.name} (${r.needed.join(', ')})`;
    container.append(li);
  }
}
