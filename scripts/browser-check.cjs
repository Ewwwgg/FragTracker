'use strict';
// Playwright smoke suite for the running LOCAL MVC application and its real SQL connection.
// This suite creates and deletes three temporary, clearly fictional players.
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');
const assert = require('node:assert/strict');
const { mkdirSync } = require('node:fs');
const path = require('node:path');
const base = new URL(process.env.FRAG_TEST_URL || 'http://127.0.0.1:5080');
if (!['127.0.0.1', '::1', '[::1]', 'localhost'].includes(base.hostname)) {
    throw Error('Smoke test requires a loopback interface.');
}
const out = process.env.FRAG_SCREENSHOTS || path.join(__dirname, '..', 'Screenshots');
const fixtureToken = process.env.Steam__WebHookToken || process.env.FRAG_TEST_STEAM_TOKEN;
const tournament = process.env.Tournament__Name || process.env.FRAG_TEST_TOURNAMENT;
const environment = process.env.Server__Environment || process.env.FRAG_TEST_ENVIRONMENT;
const legacy = process.env.FRAG_LEGACY_NICKNAME;
const root = new URL('/', base).href;
const playerUrl = (action, id) => new URL('/Players/' + action + (id ? '/' + id : ''), base).href;
const rows = '.player-table .player-row:not(.row-head)';
const unique = ' FT' + Date.now().toString().slice(-6);
const first = 'Орбіта' + unique, second = 'Маяк' + unique, third = 'Імпульс' + unique;
const sharedTeam = 'Навчальна команда' + unique;
const rivalTeam = 'Тестова команда' + unique;
const renamed = 'Світанок' + unique;

(async function main() {
    mkdirSync(out, { recursive: true });
    const browser = await chromium.launch({ headless: true,
        executablePath: process.env.CHROME_BIN || undefined, args: ['--no-sandbox'] });
    let phase = 'відкриття сторінки';
    const desktop = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
    const page = await desktop.newPage();
    const created = new Set();
    const errors = [];
    page.on('pageerror', e => errors.push(e.name));

    async function save(name, viewport = page) {
        await viewport.screenshot({ path: path.join(out, name), fullPage: true, animations: 'disabled' });
    }

    async function verifyRedaction(target) {
        if (fixtureToken) {
            const html = await target.content();
            assert.equal(html.includes(fixtureToken) || html.includes(encodeURIComponent(fixtureToken)), false);
            await target.getByText('Steam Token: [ПРИХОВАНО]', { exact: false }).waitFor();
        }
    }

    async function create(nick, team, game, rating) {
        await page.goto(playerUrl('Create'));
        await page.getByLabel('Нікнейм').fill(nick);
        await page.getByLabel('Команда').fill(team);
        await page.getByLabel('Дисципліна').selectOption(game);
        await page.getByLabel('Рейтинг ELO').fill(String(rating));
        await page.getByRole('button', { name: 'Зберегти гравця' }).click();
        await page.getByRole('status').waitFor();
        const entry = page.getByRole('link', { name: nick, exact: true });
        const link = new URL(await entry.getAttribute('href'), base);
        const id = /\/(\d+)$/.exec(link.pathname)?.[1];
        assert.ok(id);
        created.add(id);
        return id;
    }

    async function removePage(playerId) {
        const response = await page.goto(playerUrl('Delete', playerId));
        if (response?.status() === 404) { created.delete(playerId); return; }
        await page.getByRole('button', { name: 'Видалити гравця', exact: true }).click();
        await page.getByRole('status').waitFor();
        created.delete(playerId);
    }

    async function apply(q, game, team) {
        await page.goto(root);
        await page.getByLabel('Пошук за ніком').fill(q);
        await page.getByLabel('Дисципліна').selectOption(game);
        await page.getByLabel('Команда').selectOption(team);
        await page.getByRole('button', { name: 'Застосувати' }).click();
        await page.locator('#catalog').waitFor();
        return page.locator(rows).locator('.player-name a').allTextContents();
    }

    try {
        assert.equal((await page.goto(root)).status(), 200);
        assert.equal(await page.locator('html').getAttribute('lang'), 'uk');
        if (tournament) await page.getByRole('heading', { name: tournament, exact: true }).waitFor();
        if (environment) await page.getByText('Середовище: ' + environment, { exact: true }).waitFor();
        if (legacy) await page.getByRole('link', { name: legacy, exact: true }).waitFor();
        await verifyRedaction(page);
        console.log('PASS: dashboard language and configured display; Steam value not embedded');

        phase = 'створення гравців';
        const firstId = await create(first, sharedTeam, 'CS2', 3240);
        await create(second, sharedTeam, 'Dota 2', 2840);
        await create(third, rivalTeam, 'CS2', 2630);
        await page.goto(root);
        await save('Local-UI.png');
        phase = 'пошук і фільтри';
        assert.deepEqual(await apply(first, '', ''), [first]);
        assert.deepEqual((await apply(unique.trim(), 'CS2', '')).sort(), [first, third].sort());
        assert.deepEqual((await apply(unique.trim(), '', sharedTeam)).sort(), [first, second].sort());
        assert.deepEqual(await apply(unique.trim(), 'Dota 2', sharedTeam), [second]);
        console.log('PASS: create, nickname search, game / team filters, combined filter');

        phase = 'редагування';
        await page.goto(playerUrl('Details', firstId));
        await page.getByRole('heading', { name: first, exact: true }).waitFor();
        await page.getByRole('link', { name: 'Редагувати', exact: true }).click();
        await page.getByLabel('Нікнейм').fill(renamed);
        await page.getByLabel('Рейтинг ELO').fill('3560');
        await page.getByRole('button', { name: 'Зберегти зміни' }).click();
        await page.getByRole('heading', { name: renamed, exact: true }).waitFor();
        await page.locator('.summary').getByText('3560', { exact: true }).waitFor();
        await verifyRedaction(page);
        await save('Local-CRUD.png');

        phase = 'мобільна версія';
        const phone = await browser.newContext({ viewport: { width: 390, height: 844 }, isMobile: true, deviceScaleFactor: 1, hasTouch: true });
        const mobile = await phone.newPage();
        await mobile.goto(root);
        assert.equal(await mobile.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth), true);
        await mobile.getByRole('heading', { name: 'Гравці', exact: true }).waitFor();
        await verifyRedaction(mobile);
        await save('Local-Mobile.png', mobile);
        await phone.close();
        console.log('PASS: edit saved; desktop/mobile render; 390px view has no horizontal overflow');

        phase = 'видалення';
        await removePage(firstId);
        const removed = await page.goto(playerUrl('Details', firstId));
        assert.equal(removed.status(), 404);
        assert.deepEqual(errors, []);
        if (legacy) {
            await page.goto(root);
            await page.getByRole('link', { name: legacy, exact: true }).waitFor();
        }
        console.log('PASS: delete removes player; deleted details return 404; no page errors');
    } catch (error) {
        // Avoid outputting request data or test secret even on a failing assertion.
        console.error('FAIL:', phase, error.name, String(error.stack || '').split('\n')
            .filter(line => line.includes('browser-check.cjs') && !line.includes('http')).slice(0, 3).join('\n'));
        process.exitCode = 1;
    } finally {
        for (const id of created) {
            try { await removePage(id); }
            catch { console.error('Тимчасовий тестовий запис не видалено, ID:', id); process.exitCode = 1; }
        }
        await browser.close();
    }
})();
