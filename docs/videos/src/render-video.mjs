// Renders walkthrough.html frame by frame (30 fps, 15 s) and encodes MP4 + GIF into docs/videos/.
// playwright-core comes from PLAYWRIGHT_CORE (path to the package folder) or a normal import;
// the browser from CHROME_PATH. ffmpeg must be on PATH.
import { mkdir, rm } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import { spawnSync } from "node:child_process";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const outDir = path.resolve(__dirname, "..");
const framesDir = path.join(__dirname, "frames");

const FPS = 30;
const DURATION_SEC = 15;
const FRAME_COUNT = FPS * DURATION_SEC;

async function loadPlaywright() {
  const dir = process.env.PLAYWRIGHT_CORE;
  if (dir) return import(pathToFileURL(path.join(dir, "index.mjs")).href);
  return import("playwright-core");
}

await rm(framesDir, { recursive: true, force: true });
await mkdir(framesDir, { recursive: true });

const { chromium } = await loadPlaywright();
const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || undefined });
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
await page.goto(pathToFileURL(path.join(__dirname, "walkthrough.html")).href, { waitUntil: "load" });

for (let i = 0; i < FRAME_COUNT; i++) {
  await page.evaluate((sec) => window.seekWalkthrough(sec), i / FPS);
  await page.screenshot({ path: path.join(framesDir, `frame-${String(i).padStart(5, "0")}.png`), type: "png" });
  if (i % 90 === 0) console.log(`Frame ${i}/${FRAME_COUNT}`);
}
await browser.close();

const mp4Path = path.join(outDir, "mockup-walkthrough.mp4");
const gifPath = path.join(outDir, "mockup-walkthrough.gif");

const mp4 = spawnSync("ffmpeg", ["-y", "-framerate", String(FPS), "-i", path.join(framesDir, "frame-%05d.png"),
  "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "28", "-movflags", "+faststart", mp4Path], { stdio: "inherit" });
if (mp4.status !== 0) process.exit(mp4.status ?? 1);

const gif = spawnSync("ffmpeg", ["-y", "-i", mp4Path, "-vf",
  "fps=12,scale=640:-1:flags=lanczos,split[s0][s1];[s0]palettegen=max_colors=128[p];[s1][p]paletteuse=dither=bayer",
  gifPath], { stdio: "inherit" });
if (gif.status !== 0) process.exit(gif.status ?? 1);

console.log("Wrote", mp4Path);
console.log("Wrote", gifPath);
await rm(framesDir, { recursive: true, force: true });
