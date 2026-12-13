// Loads a `graph view` page in a headless Chromium browser (Edge or Chrome), replays input steps, saves
// screenshots and reports every console error and uncaught exception. Exit code 1 when any were seen.
//
//   node tools/check-viewer.mjs <page.html or http(s) URL> <screenshot-prefix> '<steps-json>' [width height [reducedMotion]]
//
// Steps run in order; each may combine: {"wait": ms}, {"eval": "js"}, {"click": [x, y]}, {"clickVertex": "label"},
// {"wheel": [x, y, deltaY]}, {"drag": [x1, y1, x2, y2]}, {"keys": "text"}, {"shot": "name"}, {"fps": ms},
// {"profile": ms} (prints the functions with the most self time).
import { spawn } from "node:child_process";
import { existsSync, mkdtempSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

const [html, out, stepsJson = "[]", width = "1440", height = "900", reduced = ""] = process.argv.slice(2);
const steps = JSON.parse(stepsJson);
const candidates = [
  process.env.BROWSER,
  "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe",
  "C:/Program Files/Google/Chrome/Application/chrome.exe",
  "/usr/bin/google-chrome", "/usr/bin/chromium", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
].filter(Boolean);
const browserPath = candidates.find(existsSync);
if (!browserPath) { console.error("No Chromium-based browser found; set BROWSER."); process.exit(2); }

const port = 9300 + Math.floor(Math.random() * 500);
// The browser must not outlive this script, also when it fails or is interrupted.
const browser = spawn(browserPath, ["--headless=new", "--use-angle=d3d11", "--enable-gpu", "--ignore-gpu-blocklist", `--remote-debugging-port=${port}`, `--user-data-dir=${mkdtempSync(join(tmpdir(), "viewer-"))}`, "about:blank"], { stdio: "ignore" });
const stopBrowser = () => { if (process.platform === "win32") spawn("taskkill", ["/PID", String(browser.pid), "/T", "/F"], { stdio: "ignore" }); else browser.kill(); };
for (const signal of ["SIGINT", "SIGTERM"]) process.on(signal, () => { stopBrowser(); process.exit(130); });
process.on("uncaughtException", error => { console.error(error); stopBrowser(); process.exit(2); });
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
let target;
for (let i = 0; i < 50 && !target; i++) {
  await sleep(200);
  try { target = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(t => t.type === "page"); } catch { /* not up yet */ }
}
const ws = new WebSocket(target.webSocketDebuggerUrl);
await new Promise(resolve => ws.addEventListener("open", resolve));
let id = 0;
const pending = new Map(), problems = [];
ws.addEventListener("message", event => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) { pending.get(message.id)(message); pending.delete(message.id); }
  if (message.method === "Runtime.exceptionThrown") problems.push(`exception: ${message.params.exceptionDetails.exception?.description ?? message.params.exceptionDetails.text}`);
  if (message.method === "Runtime.consoleAPICalled" && ["error", "warning"].includes(message.params.type)) problems.push(`console: ${message.params.args.map(a => a.value ?? a.description).join(" ")}`);
  if (message.method === "Log.entryAdded" && message.params.entry.level === "error") problems.push(`log: ${message.params.entry.text}`);
});
const send = (method, params = {}) => new Promise(resolve => { const i = ++id; pending.set(i, resolve); ws.send(JSON.stringify({ id: i, method, params })); });
const evaluate = async expression => {
  const response = await send("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
  if (response.result?.exceptionDetails) { problems.push(`eval: ${response.result.exceptionDetails.exception?.description}`); return undefined; }
  return response.result?.result?.value;
};
const mouse = (type, x, y, extra = {}) => send("Input.dispatchMouseEvent", { type, x, y, button: "left", clickCount: 1, ...extra });

await send("Runtime.enable"); await send("Log.enable"); await send("Page.enable");
await send("Emulation.setDeviceMetricsOverride", { width: +width, height: +height, deviceScaleFactor: 1, mobile: +width < 720 });
if (reduced) await send("Emulation.setEmulatedMedia", { features: [{ name: "prefers-reduced-motion", value: "reduce" }] });
await send("Page.navigate", { url: /^https?:/.test(html) ? html : pathToFileURL(html).href });

let shot = 0;
for (const step of steps) {
  if (step.wait) await sleep(step.wait);
  if (step.eval) { const value = await evaluate(step.eval); if (value !== undefined) console.log("eval:", JSON.stringify(value)); }
  if (step.click) { await mouse("mouseMoved", ...step.click); await mouse("mousePressed", ...step.click); await mouse("mouseReleased", ...step.click); }
  if (step.clickVertex) {
    const [x, y] = await evaluate(`graphView.screenOf(graphView.data.labels.indexOf(${JSON.stringify(step.clickVertex)}))`);
    await mouse("mouseMoved", x, y); await mouse("mousePressed", x, y); await mouse("mouseReleased", x, y);
  }
  if (step.wheel) await send("Input.dispatchMouseEvent", { type: "mouseWheel", x: step.wheel[0], y: step.wheel[1], deltaX: 0, deltaY: step.wheel[2] });
  if (step.drag) {
    const [x1, y1, x2, y2] = step.drag;
    await mouse("mouseMoved", x1, y1); await mouse("mousePressed", x1, y1);
    for (let i = 1; i <= 8; i++) await mouse("mouseMoved", x1 + (x2 - x1) * i / 8, y1 + (y2 - y1) * i / 8, { buttons: 1 });
    await mouse("mouseReleased", x2, y2);
  }
  if (step.keys) for (const ch of step.keys) {
    const special = { "\n": "Enter", "\u001b": "Escape" }[ch];
    if (special) { await send("Input.dispatchKeyEvent", { type: "keyDown", key: special, windowsVirtualKeyCode: special === "Enter" ? 13 : 27 }); await send("Input.dispatchKeyEvent", { type: "keyUp", key: special }); }
    else { await send("Input.dispatchKeyEvent", { type: "keyDown", key: ch, text: ch }); await send("Input.dispatchKeyEvent", { type: "keyUp", key: ch }); }
  }
  if (step.fps) console.log("fps:", await evaluate(`new Promise(r => { let f = 0; const t0 = performance.now(); const c = () => { f++; if (performance.now() - t0 < ${step.fps}) requestAnimationFrame(c); else r(Math.round(f * 1000 / (performance.now() - t0))); }; requestAnimationFrame(c); })`));
  if (step.profile) {
    await send("Profiler.enable"); await send("Profiler.start"); await sleep(step.profile);
    const { nodes, samples, timeDeltas } = (await send("Profiler.stop")).result.profile;
    const byId = new Map(nodes.map(node => [node.id, node])), self = new Map();
    samples.forEach((sample, i) => { const f = byId.get(sample).callFrame; const key = `${f.functionName || "(anonymous)"}:${f.lineNumber + 1}`; self.set(key, (self.get(key) ?? 0) + timeDeltas[i] / 1000); });
    for (const [name, ms] of [...self].sort((p, q) => q[1] - p[1]).slice(0, 12)) console.log(`profile: ${ms.toFixed(0).padStart(6)} ms  ${name}`);
  }
  if (step.shot) {
    const response = await send("Page.captureScreenshot", { format: "png" });
    const file = `${out}-${++shot}-${step.shot}.png`;
    writeFileSync(file, Buffer.from(response.result.data, "base64"));
    console.log("shot:", file);
  }
}
console.log(problems.length ? problems.join("\n") : "no console errors");
ws.close(); stopBrowser();
await sleep(300);
process.exit(problems.length ? 1 : 0);
