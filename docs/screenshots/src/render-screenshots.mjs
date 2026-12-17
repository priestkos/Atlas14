// Renders each mock-up scene to a 1280x720 PNG in docs/screenshots/.
// playwright-core comes from PLAYWRIGHT_CORE (path to the package folder) or a normal import;
// the browser from CHROME_PATH.
import { mkdir } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const outDir = path.resolve(__dirname, "..");

async function loadPlaywright() {
  const dir = process.env.PLAYWRIGHT_CORE;
  if (dir) return import(pathToFileURL(path.join(dir, "index.mjs")).href);
  return import("playwright-core");
}

const scenes = [
  "01-region-map-zone-click",
  "02-search-places",
  "03-filters",
  "04-presets",
  "05-world-pin",
  "06-aethernet-guide-lifestream",
  "07-quest-log",
  "08-settings-text-size",
];

const { chromium } = await loadPlaywright();
await mkdir(outDir, { recursive: true });
const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || undefined });
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });

for (const name of scenes) {
  await page.goto(pathToFileURL(path.join(__dirname, `${name}.html`)).href, { waitUntil: "load" });
  await page.waitForTimeout(100);
  await page.screenshot({ path: path.join(outDir, `${name}.png`), type: "png" });
  console.log("Wrote", `${name}.png`);
}

await browser.close();
