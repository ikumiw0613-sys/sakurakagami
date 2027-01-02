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

const MODES = ["初めから", "続きから", "城の前夜から"];
/** broken: 起動画面には前夜の目印があるのに、Unity では前夜の保存を読めない */
async function open(saved, search = "", broken = false) {
  const ids = {}, sent = [], data = new Map(Object.entries(saved)), groups = {};
  const $ = id => ids[id] ??= element();
  for (const g of ["n", "w", "o", "q", "h", "k"]) groups[g] = [...html.matchAll(new RegExp(`data-${g}="(\\d)"`, "g"))].map(m => Object.assign(element(), { dataset: { [g]: m[1] } }));
  $("w").lastElementChild = groups.w.at(-1);
  let box;
  const game = { SendMessage(to, what, v) {
    sent.push([to, what, v].filter(x => x !== undefined).join(" "));
    // 章を選ぶと、Unity はその場面を読み込み、場面の番号と、保存した幕と、前夜の保存の有無を知らせてくる
    if (what === "Choose" && v > 1) setTimeout(() => { box.onScene(v); box.onResume(+data.get(v === 3 ? "sk_act3" : "sk_act") || 0); if (v === 3) box.onEve(+data.get("sk_eve") || 0) });
    if (what === "FromEve" && broken) box.onEve(0);   // Unity からの知らせは、SendMessage の中で返ってくる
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
    get shown() { return $("where").style.display === "none" ? null : $("where").firstChild.textContent + groups.w.filter(b => b.attrs["aria-pressed"] === "true").map(b => MODES[b.dataset.w]).join("と") },
    get choices() { return $("where").style.display === "none" ? [] : groups.w.filter(b => b.style.display !== "none").map(b => MODES[b.dataset.w]) },
    get asking() { return $("sure").style.display === "" },
    get lost() { return $("lost").style.display === "" },
    get eves() { return sent.filter(s => s.endsWith(" FromEve")) },
    yes: async () => { $("sureYes").onclick(); await tick(150) }, no: () => $("sureNo").onclick(),
    get restarts() { return sent.filter(s => s.endsWith(" Restart")) },
    go: async () => { $("go").onclick(); await tick(150) },
  };
}

const both = { sk_ch: "2", sk_act: "3", sk_act3: "8" }, CONTINUE = 1, FRESH = 0, EVE = 2, all = { ...both, sk_eve: "1" };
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
  "通常保存と前夜保存の有無4通りで、選べるものだけが出る": async () => {
    for (const [act3, eve, choices, shown] of [
      ["0", "0", [], null],
      ["8", "0", ["続きから", "初めから"], "第三章続きから"],
      ["0", "1", ["初めから", "城の前夜から"], "第三章初めから"],
      ["8", "1", ["続きから", "初めから", "城の前夜から"], "第三章続きから"],
    ]) {
      const m = await open({ sk_ch: "3", sk_act: "3", sk_act3: act3, sk_eve: eve }), name = `通常 ${act3} 前夜 ${eve}`;
      assert.deepEqual(m.choices, choices, name); assert.equal(m.shown, shown, name);
      if (eve === "1") { m.pick(EVE); assert.equal(m.shown, "第三章城の前夜から", name); await m.go(); await m.yes(); assert.deepEqual(m.eves, ["HyakkiStory FromEve"], name) }
      else { await m.go(); assert.equal(m.asking, false, name); assert.deepEqual(m.eves, [], name) }
      assert.deepEqual(m.restarts, [], name); assert.ok(m.sent.includes("Tsugumi Begin"), name);
    }
  },
  "第二章では前夜を出さず、往復しても章ごとの選びが残る": async () => {
    const m = await open(all); assert.deepEqual(m.choices, ["続きから", "初めから"]);
    m.chapter(3); m.pick(EVE); m.chapter(2); assert.deepEqual(m.choices, ["続きから", "初めから"]); assert.equal(m.shown, "第二章続きから");
    m.chapter(3); assert.equal(m.shown, "第三章城の前夜から"); m.chapter(2); await m.go();
    assert.equal(m.asking, false); assert.deepEqual(m.eves, []); assert.ok(m.sent.includes("Prologue Choose 2"));
  },
  "第二章の保存がなければ、前夜保存があっても第二章の欄は出ない": async () => {
    const m = await open({ sk_ch: "2", sk_eve: "1" }); assert.equal(m.shown, null); m.chapter(3); assert.deepEqual(m.choices, ["初めから", "城の前夜から"]);
  },
  "前夜は確かめてから、始める合図の前に一度だけ送る": async () => {
    const m = await open({ ...all, sk_ch: "3" }); m.pick(EVE); const before = m.sent.length; await m.go(); assert.equal(m.asking, true); assert.equal(m.sent.length, before);
    await m.yes(); assert.equal(m.asking, false); assert.deepEqual(m.eves, ["HyakkiStory FromEve"]); assert.deepEqual(m.restarts, []);
    assert.ok(m.sent.indexOf("HyakkiStory FromEve") < m.sent.indexOf("Tsugumi Begin"));
  },
  "前夜をやめると何も送らず、ほかの始め方を選べる": async () => {
    const m = await open({ ...all, sk_ch: "3" }); m.pick(EVE); const before = m.sent.length; await m.go(); m.no(); assert.equal(m.asking, false); assert.equal(m.sent.length, before);
    await m.go(); assert.equal(m.asking, true); m.pick(CONTINUE); assert.equal(m.asking, false); await m.go();
    assert.deepEqual(m.eves, []); assert.deepEqual(m.restarts, []); assert.ok(m.sent.includes("Tsugumi Begin"));
  },
  "前夜の保存を読めなければ、始めずに起動画面へ戻す": async () => {
    const m = await open({ ...all, sk_ch: "3" }, "", true); m.pick(EVE); await m.go(); await m.yes();
    assert.equal(m.lost, true); assert.ok(!m.sent.includes("Tsugumi Begin")); assert.deepEqual(m.choices, ["続きから", "初めから"]); assert.equal(m.shown, "第三章続きから");
    await m.go(); assert.equal(m.lost, false); assert.ok(m.sent.includes("Tsugumi Begin")); assert.equal(m.eves.length, 1); assert.deepEqual(m.restarts, []);
  },
  "?ch=3 でじかに開いても、前夜を確かめてから送る": async () => {
    const m = await open(all, "?ch=3"); await tick(50); m.pick(EVE); await m.go(); assert.equal(m.asking, true); assert.deepEqual(m.eves, []);
    await m.yes(); assert.deepEqual(m.eves, ["HyakkiStory FromEve"]); assert.ok(m.sent.includes("Tsugumi Begin"));
  },
};
(async () => { for (const [name, run] of Object.entries(cases)) { await run(); console.log("OK   " + name) } })().catch(e => { console.error(e); process.exitCode = 1 });
