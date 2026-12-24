// Usage: node measure.js <base URL> <sender command...>
// The sender command replays protocol-3-trade-routes.jsonl into the server at speed 10 (a tick about every 10 s) and prints the profile id first.
// Prints per case each state of the chart with the distance in pixels from the controls to what follows the chart.
const { chromium } = require('/opt/node22/lib/node_modules/playwright');
const { spawn } = require('child_process');

const [base, command, ...args] = process.argv.slice(2);
const island = 'islands/149679/7/1';
const pages = { island, good: `${island}/goods/151678` };

function record() {
    window.log = [];
    window.drawings = 0;
    let last = '';
    let drawn = null;
    const sample = () => {
        const below = document.querySelector('.mud-simple-table') ?? document.querySelectorAll('.censio-frame h2')[1];
        const chart = document.querySelector('.censio-chart, .censio-chart-loading');
        if (below && chart) {
            const state = chart.className === 'censio-chart' ? 'chart' : 'loading';
            const entry = `${state} ${Math.round(below.getBoundingClientRect().top - chart.getBoundingClientRect().top)}`;
            if (state === 'chart' && chart !== drawn) {
                drawn = chart;
                window.drawings++;
            }
            if (entry !== last) {
                window.log.push(last = entry);
            }
        }
        requestAnimationFrame(sample);
    };
    sample();
}

(async () => {
    const sender = spawn(command, args);
    const profile = await new Promise(resolve => sender.stdout.once('data', data => resolve(String(data).trim().split(/\s/)[0])));
    const browser = await chromium.launch();
    let failed = false;
    const report = async (page, name) => {
        const [log, drawings] = await page.evaluate(() => { const all = window.log.slice(); window.log.splice(0, window.log.length - 1); return [all, window.drawings]; });
        await page.evaluate(() => { window.drawings = 0; });
        const distances = new Set(log.map(entry => entry.split(' ')[1]));
        failed ||= distances.size > 1;
        console.log(`${distances.size > 1 ? 'FAIL' : 'PASS'} ${name}: ${log.join(', ') || 'no change'} (${drawings} new drawings)`);
    };

    await new Promise(resolve => setTimeout(resolve, 22000));
    for (const width of [1280, 700, 500]) {
        for (const [name, address] of Object.entries(pages)) {
            const page = await (await browser.newContext({ viewport: { width, height: 900 } })).newPage();
            await page.addInitScript(record);
            await page.goto(`${base}/profiles/${profile}/${address}`);
            await page.waitForTimeout(1000);
            await page.reload();
            await page.waitForTimeout(1000);
            await report(page, `${name} ${width} reload`);
            await page.waitForTimeout(11000);
            await report(page, `${name} ${width} live ticks`);
            await page.locator('.mud-toggle-item').nth(2).click();
            await page.waitForTimeout(1000);
            await report(page, `${name} ${width} range`);
            await page.locator('.mud-toggle-item').nth(5).click();
            await page.waitForTimeout(1000);
            await report(page, `${name} ${width} axis`);
        }
    }
    sender.kill();
    await browser.close();
    process.exitCode = failed ? 1 : 0;
})();
