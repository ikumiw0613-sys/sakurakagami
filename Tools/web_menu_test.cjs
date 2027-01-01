// 起動画面の「続きから／初めから」の回帰テスト: node Tools/web_menu_test.cjs
// index.html の中のスクリプトをそのまま動かし、画面と Unity だけを小さな代わりに差し替える(ビルドもブラウザも要らない)
const assert = require("node:assert/strict"), fs = require("node:fs"), path = require("node:path"), vm = require("node:vm");
const html = fs.readFileSync(process.argv[2] || path.join(__dirname, "../Assets/WebGLTemplates/Sakura/index.html"), "utf8");
const code = html.match(/<script>([\s\S]*)<\/script>/)[1];
const tick = (ms = 0) => new Promise(r => setTimeout(r, ms));

function element() {
  const on = new Set();
  return {
    style: {}, dataset: {}, attrs: {}, textContent: "", firstChild: { textContent: "" }, parentNode: { style: {} },
    classList: { add: c => on.add(c), remove: c => on.delete(c), toggle: c => on.has(c) ? !on.delete(c) : !!on.add(c) },
    setAttribute(k, v) { this.attrs[k] = String(v) }, addEventListener() { }, focus() { }, requestPointerLock: async () => { }, getContext: () => null,
  };
}

async function open(saved, search = "") {
  const ids = {}, sent = [], data = new Map(Object.entries(saved)), groups = {};
  const $ = id => ids[id] ??= element();
  for (const g of ["n", "w", "o", "q", "h"]) groups[g] = [...html.matchAll(new RegExp(`data-${g}="(\\d)"`, "g"))].map(m => Object.assign(element(), { dataset: { [g]: m[1] } }));
  let box;
  const game = { SendMessage(to, what, v) {
    sent.push([to, what, v].filter(x => x !== undefined).join(" "));
    // 章を選ぶと、Unity はその場面を読み込み、場面の番号と、保存した幕を知らせてくる
    if (what === "Choose" && v > 1) setTimeout(() => { box.onScene(v); box.onResume(+data.get(v === 3 ? "sk_act3" : "sk_act") || 0) });
  } };
  box = {
    console, setTimeout, performance, URLSearchParams, location: { search }, innerWidth: 1280, innerHeight: 720, devicePixelRatio: 1,
    localStorage: { getItem: k => data.get(k) ?? null, setItem: (k, v) => data.set(k, String(v)) },
    matchMedia: () => ({ matches: false }), requestAnimationFrame: () => 1, cancelAnimationFrame() { }, addEventListener() { }, MouseEvent: class { },
    createUnityInstance: async () => game,
    document: {
      getElementById: $, addEventListener() { }, exitPointerLock() { }, hidden: false, pointerLockElement: null,
      querySelector: () => $("keys"), querySelectorAll: s => groups[s.match(/^#(\w) button$/)[1]],
      createElement: t => Object.assign(element(), t === "canvas" ? { getContext: () => ({ getExtension: () => null, getParameter: () => "GeForce" }) } : {}),
      body: { appendChild: s => s.onload() },
    },
  };
  box.window = box; vm.createContext(box); vm.runInContext(code, box); await tick(20);
  const click = (g, v) => $(g).onclick({ target: { dataset: { [g]: String(v) } } });
  return {
    chapter: v => click("n", v), pick: v => click("w", v), sent,
    get shown() { return $("where").style.display === "none" ? null : $("where").firstChild.textContent + (groups.w.find(b => b.attrs["aria-pressed"] === "true").dataset.w === "1" ? "続きから" : "初めから") },
    get restarts() { return sent.filter(s => s.endsWith(" Restart")) },
    go: async () => { $("go").onclick(); await tick(150) },
  };
}

const both = { sk_ch: "2", sk_act: "3", sk_act3: "8" }, CONTINUE = 1, FRESH = 0;
const cases = {
  "第二章で「初めから」→ 第三章は「続きから」のまま": async () => {
    const m = await open(both); m.pick(FRESH); assert.equal(m.shown, "第二章初めから");
    m.chapter(3); assert.equal(m.shown, "第三章続きから"); await m.go();
    assert.ok(m.sent.includes("Prologue Choose 3")); assert.ok(m.sent.includes("Tsugumi Begin")); assert.deepEqual(m.restarts, []);
  },
  "第三章で「初めから」→ 第二章は「続きから」のまま": async () => {
    const m = await open({ ...both, sk_ch: "3" }); m.pick(FRESH); assert.equal(m.shown, "第三章初めから");
    m.chapter(2); assert.equal(m.shown, "第二章続きから"); await m.go();
    assert.ok(m.sent.includes("Prologue Choose 2")); assert.ok(m.sent.includes("Tsugumi Begin")); assert.deepEqual(m.restarts, []);
  },
  "往復しても、選んだ章だけが初めからになる": async () => {
    for (const [a, b, name, story] of [[2, 3, "第二章", "SuikyoStory"], [3, 2, "第三章", "HyakkiStory"]]) {
      const m = await open({ ...both, sk_ch: String(a) }); m.pick(FRESH); m.chapter(b); m.chapter(a);
      assert.equal(m.shown, name + "初めから"); await m.go(); assert.deepEqual(m.restarts, [story + " Restart"]);
    }
  },
  "「初めから」を「続きから」に戻せる": async () => {
    const m = await open(both); m.pick(FRESH); m.pick(CONTINUE); assert.equal(m.shown, "第二章続きから"); await m.go(); assert.deepEqual(m.restarts, []);
  },
  "読み込み中に触っても、選びは変わらない": async () => {
    const m = await open(both); const going = m.go(); m.pick(FRESH); m.chapter(3); assert.equal(m.shown, "第二章続きから"); await going; assert.deepEqual(m.restarts, []);
  },
  "保存のない第三章では、選ぶ欄を出さずに始める": async () => {
    const m = await open({ sk_ch: "2", sk_act: "3" }); m.pick(FRESH); m.chapter(3); assert.equal(m.shown, null); await m.go(); assert.deepEqual(m.restarts, []);
  },
  "?ch=3 でじかに開いても、表示どおりに送る": async () => {
    const m = await open(both, "?ch=3"); await tick(50); assert.equal(m.shown, "第三章続きから"); m.pick(FRESH); assert.equal(m.shown, "第三章初めから");
    await m.go(); assert.deepEqual(m.restarts, ["HyakkiStory Restart"]);
  },
};
(async () => { for (const [name, run] of Object.entries(cases)) { await run(); console.log("OK   " + name) } })().catch(e => { console.error(e); process.exitCode = 1 });
