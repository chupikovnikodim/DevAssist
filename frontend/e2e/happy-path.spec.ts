import { test, expect } from '@playwright/test';

test('create -> decompose -> toggle subtask', async ({ page }) => {
  const title = `Implement feature ${Date.now()}`;

  // 1. Open the list page
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Tasks' })).toBeVisible();

  // 2. Open create form
  await page.getByRole('button', { name: '+ New task' }).click();

  // 3. Fill title and submit
  await page.getByPlaceholder('What needs to be done?').fill(title);
  await page.getByRole('button', { name: 'Create' }).click();

  // 4. New card should appear with Draft badge
  const card = page.getByRole('link', { name: new RegExp(title) });
  await expect(card).toBeVisible();
  await expect(card.getByText('Draft')).toBeVisible();

  // 5. Open detail page
  await card.click();
  await expect(page.getByRole('heading', { name: title })).toBeVisible();

  // 6. Click Decompose
  await page.getByRole('button', { name: /Decompose with AI/i }).click();

  // 7. Wait for the stub to return 5 subtasks
  await expect(page.getByText(/Stub: analyze/)).toBeVisible({ timeout: 10_000 });
  const subtaskLabels = page.locator('label').filter({ hasText: /^Stub:/ });
  await expect(subtaskLabels).toHaveCount(5);

  // 8. Badge should now be Decomposed
  await expect(page.getByText('Decomposed').first()).toBeVisible();

  // 9. Toggle the first subtask
  // Use .click() (not .check()) — the checkbox is controlled by server state,
  // so its `checked` attribute only flips after the mutation round-trip
  // completes. .check() would assert checked=true synchronously and time out.
  const firstCheckbox = page.getByRole('checkbox').first();
  await firstCheckbox.click();
  await expect(firstCheckbox).toBeChecked();

  // 10. Badge should flip to InProgress
  await expect(page.getByText('InProgress').first()).toBeVisible();
});
