const { unstable_dev } = require("wrangler");
const assert = require("node:assert/strict");
const { execFile } = require("node:child_process");
const run = require("node:util").promisify(execFile);

async function check() {
  const server = await unstable_dev("Tools/cloudflare/worker.mjs", {
    config: "Tools/cloudflare/wrangler.json", local: true,
    vars: { RELEASE: "100-1" }, experimental: { disableExperimentalWarning: true }
  });
  try {
    const url = new URL(`http://${server.address}:${server.port}`);
    const index = await fetch(url);
    assert.equal(index.status, 200);
    assert.match(await index.text(), /base href="\/v\/100-1\/"/);
    const wasm = await fetch(new URL("/v/100-1/Build/web.wasm.unityweb", url), { method: "HEAD" });
    assert.equal(wasm.status, 200);
    assert.equal(wasm.headers.get("content-type"), "application/wasm");
    assert.equal(wasm.headers.get("content-encoding"), "gzip");
    assert.equal((await fetch(new URL("/v/100-1/private", url))).status, 404);
    assert.equal((await fetch(url, { method: "POST" })).status, 405);
    const result = await run(process.execPath, ["Tools/web_smoke.cjs", url.href], { timeout: 150000 });
    console.log(result.stdout);
  } finally {
    await server.stop();
  }
}
check().catch(error => { console.error(error); process.exitCode = 1; });
