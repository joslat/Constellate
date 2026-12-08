// Pure DOM helpers; take a document so they can be tested with a fake.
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

export function checkedValues(container) {
  return [...container.querySelectorAll('input:checked')].map((b) => b.value);
}

export function renderRecipes(doc, list, recipes) {
  list.replaceChildren();
  if (recipes.length === 0) {
    const li = doc.createElement('li');
    li.textContent = 'Nothing yet. Tick more ingredients.';
    list.append(li);
    return;
  }
  for (const r of recipes) {
    const li = doc.createElement('li');
    li.textContent = `${r.name} (${r.needs.join(', ')})`;
    list.append(li);
  }
}
