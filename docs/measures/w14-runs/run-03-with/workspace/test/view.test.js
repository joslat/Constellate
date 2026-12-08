import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ingredientsHtml, recipesHtml } from '../view.js';

test('ingredientsHtml makes a checkbox per name and escapes', () => {
  const html = ingredientsHtml(['eggs', '<b>']);
  assert.equal((html.match(/type="checkbox"/g) || []).length, 2);
  assert.ok(!html.includes('<b>'));
});

test('recipesHtml shows a hint when empty', () => {
  assert.match(recipesHtml([]), /Nothing yet/);
});

test('recipesHtml lists recipes with ingredients', () => {
  const html = recipesHtml([{ name: 'Omelette', ingredients: ['eggs', 'salt'] }]);
  assert.match(html, /Omelette/);
  assert.match(html, /eggs, salt/);
});
