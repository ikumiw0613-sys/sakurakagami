import { execFileSync } from "node:child_process";
import { readFileSync, writeFileSync, mkdirSync } from "node:fs";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

const [cli, folder, release, mode] = process.argv.slice(2);
if (!/^[0-9]+-[0-9]+$/.test(release) || !["--local", "--remote"].includes(mode)) {
  throw new Error("Expected: <wrangler.js> <web directory> <run-id>-<attempt> --local|--remote");
}
const config = fileURLToPath(new URL("wrangler.json", import.meta.url));
const dest = fileURLToPath(new URL("../../Builds/static-game/", import.meta.url));
mkdirSync(dest, { recursive: true });
const html = readFileSync(resolve(folder, "index.html"), "utf8");
if (!html.includes("<head>")) throw new Error("Missing HTML head");
writeFileSync(resolve(dest, "game.bin"), html.replace("<head>", `<head><base href="/v/${release}/">`));
const counts = {};
const limit = 16 * 1024 * 1024;
for (const file of ["web.loader.js", "web.data.unityweb", "web.framework.js.unityweb", "web.wasm.unityweb"]) {
  const data = readFileSync(resolve(folder, "Build", file));
  counts[file] = Math.ceil(data.length / limit);
  if (!data.length) throw new Error("Empty " + file);
  for (let i = 0; i < counts[file]; i++) {
    writeFileSync(resolve(dest, file + "." + i + ".bin"), data.subarray(i * limit, (i+1) * limit));
  }
}
writeFileSync(new URL("../../Builds/parts.json", import.meta.url), JSON.stringify({ release, counts }));
console.log({ release, counts });
if (mode === "--remote") {
  execFileSync(process.execPath, [cli, "deploy", "--config", config], { stdio: "inherit" });
}
