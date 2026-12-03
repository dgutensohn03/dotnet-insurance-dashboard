import { test, expect } from '@playwright/test';

async function ready(page) {
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
}

test('primary routes render without application overflow', async ({ page }) => {
  for (const path of ['', 'policies', 'claims', 'customers', 'analytics']) {
    await page.goto(path);
    await ready(page);
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth + 1);
    expect(overflow, `${path || 'overview'} should not overflow the viewport`).toBeFalsy();
  }
});

test('claim detail and create dialog preserve context, lock scroll, and restore focus', async ({ page }, testInfo) => {
  await page.goto('claims'); await ready(page);
  await page.getByText('CLM-10482', { exact: true }).click();
  await expect(page.getByLabel('Claim details')).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath('claim-detail.png'), fullPage: false, animations: 'disabled' });
  const trigger = page.getByRole('button', { name: 'New claim' });
  await trigger.click();
  const dialog = page.getByRole('dialog', { name: 'Create claim' });
  await expect(dialog).toBeVisible();
  await expect(page.locator('body')).toHaveClass(/modal-open/);
  await expect(page.locator('body')).toHaveCSS('position', 'fixed');
  const topBefore = await page.locator('body').evaluate(el => getComputedStyle(el).top);
  if (testInfo.project.name.includes('mobile')) {
    await page.evaluate(() => window.scrollBy(0, 900));
  } else {
    await page.mouse.wheel(0, 900);
  }
  await expect(page.locator('body')).toHaveCSS('top', topBefore);
  await page.screenshot({ path: testInfo.outputPath('new-claim-modal.png'), fullPage: false, animations: 'disabled' });
  await page.keyboard.press('Escape');
  await expect(dialog).toBeHidden();
  await expect(page.locator('body')).not.toHaveClass(/modal-open/);
  await expect(trigger).toBeFocused();
});

test('claim edits persist in session and recalculate overview data', async ({ page }) => {
  await page.goto('claims'); await ready(page);
  await page.getByRole('row').filter({ hasText: 'CLM-10482' }).click();
  await page.getByRole('button', { name: 'Edit claim' }).click();
  const dialog = page.getByRole('dialog', { name: /Edit CLM-10482/i });
  await dialog.getByLabel('Exposure').fill('75000');
  await dialog.getByLabel('Status').selectOption('Open');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(page.getByRole('status')).toContainText('CLM-10482 updated');
  await expect(page.getByLabel('Claim details')).toContainText('$75,000');
  await page.getByRole('button', { name: 'Close claim drawer' }).click();
  await page.getByRole('navigation', { name: 'Primary navigation' }).getByRole('link', { name: 'Overview' }).click();
  await expect(page.getByRole('heading', { name: 'Operations overview' })).toBeVisible();
  await expect(page.locator('.attention-item').filter({ hasText: 'CLM-10482' })).toContainText('$75,000');
  await page.getByRole('navigation', { name: 'Primary navigation' }).getByRole('link', { name: 'Claims' }).click();
  await expect(page.getByRole('row').filter({ hasText: 'CLM-10482' })).toContainText('$75,000');
  await page.reload();
  await expect(page.getByRole('row').filter({ hasText: 'CLM-10482' })).toContainText('$42,850');
});

test('policy maintenance updates premium and status-derived data', async ({ page }) => {
  await page.goto('policies'); await ready(page);
  await page.getByLabel('Search policies').fill('POL-48392');
  await page.getByRole('row').filter({ hasText: 'POL-48392' }).click();
  await page.getByRole('button', { name: 'Edit policy' }).click();
  const dialog = page.getByRole('dialog', { name: /Edit POL-48392/i });
  await dialog.getByLabel('Monthly premium').fill('350');
  await dialog.getByLabel('Status').selectOption('true');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(page.getByRole('status')).toContainText('POL-48392 updated');
  await expect(page.getByLabel('Policy details')).toContainText('$350');
});

test('customer create flow gives visible feedback', async ({ page }, testInfo) => {
  await page.goto('customers'); await ready(page);
  await page.getByRole('button', { name: 'New customer' }).click();
  const dialog = page.getByRole('dialog', { name: 'Create customer' });
  await expect(dialog).toBeVisible();
  await dialog.getByLabel('Full name').fill('Morgan Reed');
  await dialog.getByLabel('Email').fill('morgan.reed@example.com');
  await dialog.getByLabel('State').fill('CO');
  await dialog.getByRole('button', { name: 'Create customer' }).click();
  await expect(page.getByRole('status')).toContainText('Customer created');
  await page.screenshot({ path: testInfo.outputPath('customer-success-feedback.png'), fullPage: false, animations: 'disabled' });
});

test('claim archive and restore lifecycle is recoverable', async ({ page }, testInfo) => {
  await page.goto('claims'); await ready(page);
  await page.getByRole('row').filter({ hasText: 'CLM-10482' }).click();
  await page.getByRole('button', { name: /archive claim/i }).click();
  const confirm = page.getByRole('alertdialog');
  await expect(confirm).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath('archive-confirmation.png'), fullPage: false, animations: 'disabled' });
  await confirm.getByRole('button', { name: /archive claim/i }).click();
  await expect(page.getByRole('status')).toContainText('archived');
  await expect(page.getByLabel('Claim details')).toBeHidden();
  await expect(page.getByRole('row').filter({ hasText: 'CLM-10482' })).toHaveCount(0);
  await page.getByLabel('Filter claim lifecycle').selectOption('archived');
  await page.getByRole('row').filter({ hasText: 'CLM-10482' }).click();
  await page.getByRole('button', { name: /restore claim/i }).click();
  await expect(page.getByRole('status')).toContainText('restored');
});

test('mobile navigation stays in viewport and modal locks the document', async ({ page }, testInfo) => {
  test.skip(!testInfo.project.name.includes('mobile'), 'mobile-specific assertion');
  await page.goto('claims'); await ready(page);
  const nav = page.getByRole('navigation', { name: 'Primary navigation' });
  const navBox = await nav.boundingBox(); const viewport = page.viewportSize();
  expect(navBox && viewport).toBeTruthy();
  if (navBox && viewport) expect(navBox.x + navBox.width).toBeLessThanOrEqual(viewport.width + 1);
  await page.screenshot({ path: testInfo.outputPath('mobile-navigation.png'), fullPage: false, animations: 'disabled' });
  await page.getByRole('button', { name: 'New claim' }).click();
  const dialog = page.getByRole('dialog', { name: 'Create claim' });
  await expect(dialog).toBeVisible();
  await expect(page.locator('body')).toHaveCSS('position', 'fixed');
  const box = await dialog.boundingBox(); expect(box && viewport).toBeTruthy();
  if (box && viewport) { expect(box.x).toBeGreaterThanOrEqual(0); expect(box.y).toBeGreaterThanOrEqual(0); expect(box.x + box.width).toBeLessThanOrEqual(viewport.width + 1); expect(box.y + box.height).toBeLessThanOrEqual(viewport.height + 1); expect(Math.abs((box.y + box.height / 2) - viewport.height / 2)).toBeLessThan(50); }
  await page.screenshot({ path: testInfo.outputPath('mobile-new-claim.png'), fullPage: false, animations: 'disabled' });
});

test('reduced-motion preference disables decorative motion', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('claims'); await ready(page);
  const duration = await page.locator('.page-content').evaluate(el => getComputedStyle(el).animationDuration);
  const seconds = duration.split(',').map(s => s.trim()).map(s => parseFloat(s) / (s.endsWith('ms') ? 1000 : 1));
  expect(seconds.every(s => Number.isFinite(s) && s >= 0 && s <= 0.001)).toBeTruthy();
});

test('policy reassignment uses customer identity and updates activity history', async ({ page }, testInfo) => {
  await page.goto('policies'); await ready(page);
  await page.getByLabel('Search policies').fill('POL-48392');
  const opener = page.getByRole('button', { name: 'View policy POL-48392', exact: true });
  await opener.focus();
  await expect(opener).toBeFocused();
  await opener.press('Enter');
  const initialHistory = page.getByLabel('Policy details').getByRole('region', { name: 'Record activity' });
  await expect(initialHistory).toContainText('No recorded activity yet.');
  await expect(initialHistory).toContainText('Demo session only');
  await page.getByRole('button', { name: 'Edit policy' }).click();
  const dialog = page.getByRole('dialog', { name: /Edit POL-48392/i });
  const customer = dialog.getByRole('combobox', { name: 'Customer', exact: true });
  await expect(customer).toHaveValue('1');
  const option = customer.locator('option[value="2"]');
  const name = (await option.textContent()).split(' · ')[0].trim();
  await customer.selectOption('2');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  const details = page.getByLabel('Policy details');
  await expect(details).toContainText(name);
  const activity = details.getByRole('region', { name: 'Record activity' });
  await expect(activity.getByRole('listitem')).toHaveCount(1);
  await expect(activity.getByRole('listitem')).toContainText('Update');
  await expect(activity.getByRole('listitem')).toContainText('Revision 2');
  await activity.scrollIntoViewIfNeeded();
  await page.screenshot({ path: testInfo.outputPath('policy-activity-history.png'), fullPage: false, animations: 'disabled' });
  await page.reload();
  await page.getByLabel('Search policies').fill('POL-48392');
  await expect(page.getByRole('row').filter({ hasText: 'POL-48392' })).toContainText('Jennifer Hart');
  await page.getByRole('button', { name: 'View policy POL-48392', exact: true }).click();
  await expect(page.getByLabel('Policy details').getByRole('region', { name: 'Record activity' })).toContainText('No recorded activity yet.');
});

test('claim and customer details can be opened with keyboard controls', async ({ page }) => {
  await page.goto('claims'); await ready(page);
  const claim = page.getByRole('button', { name: 'View claim CLM-10482', exact: true });
  await claim.focus();
  await expect(claim).toBeFocused();
  await claim.press('Enter');
  await expect(page.getByLabel('Claim details')).toBeVisible();
  await page.goto('customers'); await ready(page);
  await page.getByLabel('Search customers').fill('jennifer.hart@example.com');
  const customer = page.getByRole('button', { name: /View customer Jennifer Hart/ });
  await customer.focus();
  await expect(customer).toBeFocused();
  await customer.press('Enter');
  await expect(page.getByRole('complementary', { name: 'Customer details', exact: true })).toContainText('Jennifer Hart');
  await expect(page.getByRole('complementary', { name: 'Customer details', exact: true }).getByRole('region', { name: 'Record activity' })).toContainText('No recorded activity yet.');
});
