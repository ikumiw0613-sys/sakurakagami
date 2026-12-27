import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fileURLToPath } from "node:url";

const [cli, folder, release, mode] = process.argv.slice(2);
if (!/^[0-9]+-[0-9]+$/.test(release) || !["--local", "--remote"].includes(mode)) {
  throw new Error("Expected: <wrangler.js> <web directory> <run-id>-<attempt> --local|--remote");
}
const config = fileURLToPath(new URL("wrangler.json", import.meta.url));
const bucket = JSON.parse(readFileSync(config, "utf8")).r2_buckets[0].bucket_name;
function run(...args) {
  execFileSync(process.execPath, [cli, ...args, "--config", config], { stdio: "inherit" });
}
const files = ["Build/web.loader.js", "Build/web.data.unityweb", "Build/web.framework.js.unityweb",
               "Build/web.wasm.unityweb", "index.html"];
if (!readFileSync(resolve(folder, "index.html"), "utf8").includes("<head>")) {
  throw new Error("Expected the Sakura template with <head> for versioned asset URLs");
}
for (const file of files) {
  run("r2", "object", "put", `${bucket}/v/${release}/${file}`, "--file", resolve(folder, file), mode);
}
if (mode === "--remote") run("deploy", "--var", `RELEASE:${release}`);
