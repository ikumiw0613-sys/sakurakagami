const {chromium} = require("playwright");
const assert = require("node:assert/strict");

async function main() {
  const browser = await chromium.launch({
    channel: process.env.SAKURA_BROWSER || undefined,
    args: ["--enable-unsafe-swiftshader"]
  });
  try {
    const page = await browser.newPage({viewport: {width: 720, height: 405}});
    const errors = [];
    page.on("pageerror", err => errors.push(err.message));
    page.on("console", m => { if (m.type() === "error") console.warn(m.text().slice(0, 300)); });
    await page.goto(process.argv[2]);
    await page.waitForSelector("#go:enabled, #err:visible", {timeout: 90000});
    assert.equal(await page.locator("#err").textContent(), "");
    await page.click("#go");
    await page.waitForFunction(() => window.sakura && Number.isFinite(window.sakura.z));
    // 最初の会話を Enter で飛ばすと、歩けるようになる
    await page.waitForFunction(() => window.sakura?.state === "Talk", null, {timeout: 15000});
    for (let i = 0; i < 20 && await page.evaluate(() => sakura.state === "Talk"); i++) { await page.keyboard.press("Enter", {delay: 120}); await page.waitForTimeout(400); }
    assert.notEqual(await page.evaluate(() => sakura.state), "Talk");
    const origin = await page.evaluate(() => window.sakura);
    await page.keyboard.down("w");
    await page.waitForFunction(p => Math.hypot(sakura.x-p.x, sakura.z-p.z) > 0.5, origin);
    await page.keyboard.up("w");
    await page.keyboard.press("Escape");
    await page.waitForSelector("#title:not(.off)");
    await page.waitForFunction(() => window.sakura?.playing === false, null, {timeout: 6000});
    await page.waitForFunction(() => !document.pointerLockElement, null, {timeout: 6000});
    const paused = await page.evaluate(() => window.sakura);
    await page.waitForTimeout(800);
    const after = await page.evaluate(() => window.sakura);
    assert.ok(Math.hypot(after.x-paused.x, after.y-paused.y, after.z-paused.z) < 0.01);
    await page.click("#go");
    await page.waitForFunction(() => window.sakura?.playing === true, null, {timeout: 6000});
    assert.deepEqual(errors, []);
    console.log("PASS: WebGL startup, movement, pause, cursor release and resume");
  } finally {
    await browser.close();
  }
}
main().catch(err => { console.error(err); process.exitCode = 1; });
