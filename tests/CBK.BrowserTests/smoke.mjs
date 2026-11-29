import assert from 'node:assert/strict';
import { mkdir } from 'node:fs/promises';
import { chromium } from 'playwright';

const base = 'https://127.0.0.1:5443';
const password = process.env.CBK_UI_PASSWORD;
assert.ok(password, 'CI-only bootstrap password is required');
const screenshots = new URL('./screenshots/', import.meta.url);
await mkdir(screenshots, { recursive: true });
const browser = await chromium.launch({ headless: true });
const context = await browser.newContext({ ignoreHTTPSErrors: true, viewport: { width: 1440, height: 900 } });
const page = await context.newPage();
const errors = [];
page.on('pageerror', error => errors.push(error.message));

async function visit(path) {
    const response = await page.goto(base + path);
    assert.ok(response?.ok(), path + ' returned ' + response?.status());
    assert.equal(new URL(page.url()).pathname.toLowerCase().includes('/account/login'), path === '/Account/Login',
        'Unexpected authentication redirect for ' + path);
}
async function login(email) {
    await visit('/Account/Login');
    await page.locator('#Email').fill(email);
    await page.locator('#Password').fill(password);
    await Promise.all([
        page.waitForURL(url => !url.pathname.toLowerCase().includes('/account/login')),
        page.locator('form.form button[type=submit]').click()
    ]);
    await page.locator('.app-shell').waitFor();
}
async function language(code) {
    await Promise.all([
        page.waitForNavigation(),
        page.locator('.language-switch button[value="' + code + '"]').click()
    ]);
    assert.equal(await page.locator('html').getAttribute('lang'), code);
    assert.equal(await page.locator('html').getAttribute('dir'), code === 'ar' ? 'rtl' : 'ltr');
}
async function save(name) {
    await page.screenshot({ path: new URL(name + '.png', screenshots).pathname, fullPage: true });
}
async function submit(selector, expectedPath) {
    await Promise.all([
        page.waitForURL(url => new RegExp(expectedPath, 'i').test(url.pathname)),
        page.locator(selector).click()
    ]);
}
async function checkLayout(path, width, lang) {
    await visit(path);
    await page.locator('#main-content h1').waitFor();
    const dimensions = await page.evaluate(() => ({
        width: document.documentElement.clientWidth, content: document.documentElement.scrollWidth
    }));
    assert.ok(dimensions.content <= dimensions.width + 2,
        lang + ' ' + width + 'px ' + path + ' page overflow: ' + JSON.stringify(dimensions));
}
try {
    await login('browser-admin@example.invalid');
    assert.equal(await page.locator('html').getAttribute('dir'), 'ltr');
    // Integration checks populated the disposable database with IT and HR in the same branch.
    await visit('/Stock');
    await page.locator('#BranchDepartmentId').selectOption({ label: 'Branch / HR' });
    await Promise.all([page.waitForNavigation(), page.locator('form.filter-bar button[type=submit]').click()]);
    assert.equal(await page.locator('table.data-table tbody tr').count(), 1);
    const stockRow = await page.locator('table.data-table tbody tr').innerText();
    assert.match(stockRow, /Branch \/ HR/);
    assert.match(stockRow, /9\.000/);
    await visit('/Reports/Detail?type=stock');
    await page.locator('#Filters_BranchDepartmentId').selectOption({ label: 'Branch / HR' });
    await Promise.all([
        page.waitForNavigation(),
        page.locator('button[name=generate]').click()
    ]);
    const reportRow = await page.locator('table.data-table tbody tr').allTextContents();
    assert.equal(reportRow.length, 1);
    assert.match(reportRow[0], /Branch \/ HR/);
    assert.equal((await page.locator('table.data-table tbody tr td').last().innerText()).trim(), '9');

    await visit('/Transfers/Create');
    await page.locator('#ToLocationId').selectOption({ label: 'Branch' });
    assert.deepEqual((await page.locator('#BranchDepartmentId option').allTextContents()).map(x => x.trim()).slice(1).sort(), ['HR','IT']);
    await page.locator('#BranchDepartmentId').selectOption({ label: 'IT' });
    const row = page.locator('#transfer-lines tr[data-entry-row]').first();
    await row.locator('input[name$=".ItemCode"]').fill('ITEM-001');
    await page.waitForFunction(() => document.querySelector('#transfer-lines [data-entry-row]').dataset.stockStatus === 'ready');
    await row.locator('input[name$=".Quantity"]').fill('1');
    assert.equal(await page.locator('form.transaction-form button[type=submit]').isDisabled(), true,
        'Zero main stock must prevent transfer');
    await visit('/StockAdjustments/Create');
    await page.locator('#LocationId').selectOption({ label: 'Branch' });
    await page.locator('#BranchDepartmentId').selectOption({ label: 'HR' });
    const adjustment = page.locator('#adjustment-lines tr[data-entry-row]').first();
    await adjustment.locator('input[name$=".ItemCode"]').fill('ITEM-001');
    await page.waitForFunction(() => document.querySelector('#adjustment-lines [data-entry-row]').dataset.state === 'ready');
    assert.equal(await adjustment.locator('[data-expected-stock]').inputValue(), '9');
    await adjustment.locator('input[name$=".Quantity"]').fill('8');
    assert.equal((await adjustment.locator('[data-difference]').innerText()).trim(), '-1');
    console.log('PASS: Real browser department stock, report filter, transfer validation, adjustment count.');

    // Master availability: new branch, exclusions, and reactivation through the UI.
    const availabilitySite = 'UI Availability Site';
    await visit('/Locations/Create');
    const departmentCheckbox = name => page.locator('label.check')
        .filter({ hasText: new RegExp('^\\s*' + name + '\\s* '/Departments/Create', '/Items', '/Users',
        '/PurchaseOrders', '/Receivings', '/OpeningStock', '/Transfers/Create', '/Approvals',
        '/Stock', '/StockAdjustments/Create', '/Reports/Detail?type=stock'];
    for (const lang of ['en', 'ar']) {
        await language(lang);
        for (const width of [1440, 1024, 768, 360]) {
            await page.setViewportSize({ width, height: 900 });
            for (const path of paths) await checkLayout(path, width, lang);
            await visit('/Transfers/Create');
            await save('transfer-' + lang + '-' + width);
            await visit('/');
            await save('dashboard-' + lang + '-' + width);
            console.log('PASS: ' + lang + ' ' + width + 'px, ' + paths.length + ' authenticated pages.');
        }
    }
    await page.setViewportSize({ width: 1440, height: 900 });
    await language('en');
    await visit('/Users/Create');
    await page.locator('#Email').fill('browser-manager@example.invalid');
    await page.locator('#Password').fill(password);
    await page.locator('#Role').selectOption('LocationManager');
    await page.locator('#IsActive').check();
    await page.locator('label.filter-field').filter({ hasText: /(?:^|\s|-|—)Branch\s*$/ }).filter({ hasNotText: 'Legacy' }).locator('input[name=LocationIds]').check();
    await submit('form.transaction-form button[type=submit]', '^/Users(?:/Index)?$');
    await Promise.all([page.waitForURL(/Account\/Login/i), page.locator('form[action*="Logout"] button').click()]);
    await login('browser-manager@example.invalid');
    assert.equal(await page.locator('nav.side-nav a[href*="/Users"]').count(), 0);
    assert.equal(await page.locator('nav.side-nav a[href*="/PurchaseOrders"]').count(), 0);
    const denied = await page.goto(base + '/Users');
    assert.ok(denied?.ok());
    assert.match(page.url(), /Account\/Denied/i);
    await visit('/Stock');
    assert.equal(await page.locator('#LocationId option').count(), 2);
    console.log('PASS: Existing Location Manager login, assigned branch filter, Admin access denied.');
    assert.deepEqual(errors, [], 'Browser JavaScript errors');
} catch (error) {
    await save('failure').catch(() => {});
    throw error;
} finally {
    await browser.close();
}
) })
        .locator('input[name=DepartmentIds]');
    const it = departmentCheckbox('IT');
    const hr = departmentCheckbox('HR');
    assert.equal(await it.isChecked(), true);
    assert.equal(await hr.isChecked(), true);
    await page.locator('#EnglishName').fill(availabilitySite);
    await page.locator('#ArabicName').fill('موقع اختبار الأقسام');
    await hr.uncheck();
    await submit('form.form button[type=submit]', '^/Locations(?:/Index)? '/Departments/Create', '/Items', '/Users',
        '/PurchaseOrders', '/Receivings', '/OpeningStock', '/Transfers/Create', '/Approvals',
        '/Stock', '/StockAdjustments/Create', '/Reports/Detail?type=stock'];
    for (const lang of ['en', 'ar']) {
        await language(lang);
        for (const width of [1440, 1024, 768, 360]) {
            await page.setViewportSize({ width, height: 900 });
            for (const path of paths) await checkLayout(path, width, lang);
            await visit('/Transfers/Create');
            await save('transfer-' + lang + '-' + width);
            await visit('/');
            await save('dashboard-' + lang + '-' + width);
            console.log('PASS: ' + lang + ' ' + width + 'px, ' + paths.length + ' authenticated pages.');
        }
    }
    await page.setViewportSize({ width: 1440, height: 900 });
    await language('en');
    await visit('/Users/Create');
    await page.locator('#Email').fill('browser-manager@example.invalid');
    await page.locator('#Password').fill(password);
    await page.locator('#Role').selectOption('LocationManager');
    await page.locator('#IsActive').check();
    await page.locator('label.filter-field').filter({ hasText: /(?:^|\s|-|—)Branch\s*$/ }).filter({ hasNotText: 'Legacy' }).locator('input[name=LocationIds]').check();
    await submit('form.transaction-form button[type=submit]', '^/Users(?:/Index)?$');
    await Promise.all([page.waitForURL(/Account\/Login/i), page.locator('form[action*="Logout"] button').click()]);
    await login('browser-manager@example.invalid');
    assert.equal(await page.locator('nav.side-nav a[href*="/Users"]').count(), 0);
    assert.equal(await page.locator('nav.side-nav a[href*="/PurchaseOrders"]').count(), 0);
    const denied = await page.goto(base + '/Users');
    assert.ok(denied?.ok());
    assert.match(page.url(), /Account\/Denied/i);
    await visit('/Stock');
    assert.equal(await page.locator('#LocationId option').count(), 2);
    console.log('PASS: Existing Location Manager login, assigned branch filter, Admin access denied.');
    assert.deepEqual(errors, [], 'Browser JavaScript errors');
} catch (error) {
    await save('failure').catch(() => {});
    throw error;
} finally {
    await browser.close();
}
);

    async function assertAvailability(expected) {
        await visit('/Transfers/Create');
        await page.locator('#ToLocationId').selectOption({ label: availabilitySite });
        const options = await page.locator('#BranchDepartmentId option').allTextContents();
        assert.deepEqual(options.map(x => x.trim()).filter(x => x === 'IT' || x === 'HR').sort(), expected);
    }

    await assertAvailability(['IT']);
    await visit('/Locations?q=' + encodeURIComponent(availabilitySite));
    const editLink = await page.locator('table.data-table tbody tr')
        .filter({ hasText: availabilitySite }).locator('a').getAttribute('href');
    assert.ok(editLink);
    await visit(editLink);
    assert.equal(await it.isChecked(), true);
    assert.equal(await hr.isChecked(), false);
    await hr.check();
    await submit('form.form button[type=submit]', '^/Locations(?:/Index)? '/Departments/Create', '/Items', '/Users',
        '/PurchaseOrders', '/Receivings', '/OpeningStock', '/Transfers/Create', '/Approvals',
        '/Stock', '/StockAdjustments/Create', '/Reports/Detail?type=stock'];
    for (const lang of ['en', 'ar']) {
        await language(lang);
        for (const width of [1440, 1024, 768, 360]) {
            await page.setViewportSize({ width, height: 900 });
            for (const path of paths) await checkLayout(path, width, lang);
            await visit('/Transfers/Create');
            await save('transfer-' + lang + '-' + width);
            await visit('/');
            await save('dashboard-' + lang + '-' + width);
            console.log('PASS: ' + lang + ' ' + width + 'px, ' + paths.length + ' authenticated pages.');
        }
    }
    await page.setViewportSize({ width: 1440, height: 900 });
    await language('en');
    await visit('/Users/Create');
    await page.locator('#Email').fill('browser-manager@example.invalid');
    await page.locator('#Password').fill(password);
    await page.locator('#Role').selectOption('LocationManager');
    await page.locator('#IsActive').check();
    await page.locator('label.filter-field').filter({ hasText: /(?:^|\s|-|—)Branch\s*$/ }).filter({ hasNotText: 'Legacy' }).locator('input[name=LocationIds]').check();
    await submit('form.transaction-form button[type=submit]', '^/Users(?:/Index)?$');
    await Promise.all([page.waitForURL(/Account\/Login/i), page.locator('form[action*="Logout"] button').click()]);
    await login('browser-manager@example.invalid');
    assert.equal(await page.locator('nav.side-nav a[href*="/Users"]').count(), 0);
    assert.equal(await page.locator('nav.side-nav a[href*="/PurchaseOrders"]').count(), 0);
    const denied = await page.goto(base + '/Users');
    assert.ok(denied?.ok());
    assert.match(page.url(), /Account\/Denied/i);
    await visit('/Stock');
    assert.equal(await page.locator('#LocationId option').count(), 2);
    console.log('PASS: Existing Location Manager login, assigned branch filter, Admin access denied.');
    assert.deepEqual(errors, [], 'Browser JavaScript errors');
} catch (error) {
    await save('failure').catch(() => {});
    throw error;
} finally {
    await browser.close();
}
);
    await assertAvailability(['HR', 'IT']);
    await visit(editLink);
    assert.equal(await hr.isChecked(), true);
    await hr.uncheck();
    await submit('form.form button[type=submit]', '^/Locations(?:/Index)? '/Departments/Create', '/Items', '/Users',
        '/PurchaseOrders', '/Receivings', '/OpeningStock', '/Transfers/Create', '/Approvals',
        '/Stock', '/StockAdjustments/Create', '/Reports/Detail?type=stock'];
    for (const lang of ['en', 'ar']) {
        await language(lang);
        for (const width of [1440, 1024, 768, 360]) {
            await page.setViewportSize({ width, height: 900 });
            for (const path of paths) await checkLayout(path, width, lang);
            await visit('/Transfers/Create');
            await save('transfer-' + lang + '-' + width);
            await visit('/');
            await save('dashboard-' + lang + '-' + width);
            console.log('PASS: ' + lang + ' ' + width + 'px, ' + paths.length + ' authenticated pages.');
        }
    }
    await page.setViewportSize({ width: 1440, height: 900 });
    await language('en');
    await visit('/Users/Create');
    await page.locator('#Email').fill('browser-manager@example.invalid');
    await page.locator('#Password').fill(password);
    await page.locator('#Role').selectOption('LocationManager');
    await page.locator('#IsActive').check();
    await page.locator('label.filter-field').filter({ hasText: /(?:^|\s|-|—)Branch\s*$/ }).filter({ hasNotText: 'Legacy' }).locator('input[name=LocationIds]').check();
    await submit('form.transaction-form button[type=submit]', '^/Users(?:/Index)?$');
    await Promise.all([page.waitForURL(/Account\/Login/i), page.locator('form[action*="Logout"] button').click()]);
    await login('browser-manager@example.invalid');
    assert.equal(await page.locator('nav.side-nav a[href*="/Users"]').count(), 0);
    assert.equal(await page.locator('nav.side-nav a[href*="/PurchaseOrders"]').count(), 0);
    const denied = await page.goto(base + '/Users');
    assert.ok(denied?.ok());
    assert.match(page.url(), /Account\/Denied/i);
    await visit('/Stock');
    assert.equal(await page.locator('#LocationId option').count(), 2);
    console.log('PASS: Existing Location Manager login, assigned branch filter, Admin access denied.');
    assert.deepEqual(errors, [], 'Browser JavaScript errors');
} catch (error) {
    await save('failure').catch(() => {});
    throw error;
} finally {
    await browser.close();
}
);
    await assertAvailability(['IT']);
    console.log('PASS: Location department default selection, saved exclusion, re-enable and disable.');

    const paths = ['/', '/Locations', '/Locations/Create', editLink, '/Departments', '/Departments/Create', '/Items', '/Users',
        '/PurchaseOrders', '/Receivings', '/OpeningStock', '/Transfers/Create', '/Approvals',
        '/Stock', '/StockAdjustments/Create', '/Reports/Detail?type=stock'];
    for (const lang of ['en', 'ar']) {
        await language(lang);
        for (const width of [1440, 1024, 768, 360]) {
            await page.setViewportSize({ width, height: 900 });
            for (const path of paths) await checkLayout(path, width, lang);
            await visit('/Transfers/Create');
            await save('transfer-' + lang + '-' + width);
            await visit('/');
            await save('dashboard-' + lang + '-' + width);
            console.log('PASS: ' + lang + ' ' + width + 'px, ' + paths.length + ' authenticated pages.');
        }
    }
    await page.setViewportSize({ width: 1440, height: 900 });
    await language('en');
    await visit('/Users/Create');
    await page.locator('#Email').fill('browser-manager@example.invalid');
    await page.locator('#Password').fill(password);
    await page.locator('#Role').selectOption('LocationManager');
    await page.locator('#IsActive').check();
    await page.locator('label.filter-field').filter({ hasText: /(?:^|\s|-|—)Branch\s*$/ }).filter({ hasNotText: 'Legacy' }).locator('input[name=LocationIds]').check();
    await submit('form.transaction-form button[type=submit]', '^/Users(?:/Index)?$');
    await Promise.all([page.waitForURL(/Account\/Login/i), page.locator('form[action*="Logout"] button').click()]);
    await login('browser-manager@example.invalid');
    assert.equal(await page.locator('nav.side-nav a[href*="/Users"]').count(), 0);
    assert.equal(await page.locator('nav.side-nav a[href*="/PurchaseOrders"]').count(), 0);
    const denied = await page.goto(base + '/Users');
    assert.ok(denied?.ok());
    assert.match(page.url(), /Account\/Denied/i);
    await visit('/Stock');
    assert.equal(await page.locator('#LocationId option').count(), 2);
    console.log('PASS: Existing Location Manager login, assigned branch filter, Admin access denied.');
    assert.deepEqual(errors, [], 'Browser JavaScript errors');
} catch (error) {
    await save('failure').catch(() => {});
    throw error;
} finally {
    await browser.close();
}
