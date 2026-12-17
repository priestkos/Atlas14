// Atlas14 mock-up helpers shared by every still and the walkthrough video.
// Labels, button texts, filter names and preset names are copied from the plugin source
// (Rendering/MarkerGroups.cs, Lens.cs, MapToolbarDrawing*.cs, FilterBarDrawing.cs, PinOverlay.cs,
// MapAssistance.Guide.cs, ContextMenuActions.cs, QuestLogPanel.cs, Windows/SettingsLayout*.cs).
// The maps are illustrated stand-ins drawn here, not game map textures.

const ICON = {
  search: '<circle cx="11" cy="11" r="7"/><path d="M21 21l-4.6-4.6"/>',
  layers: '<path d="M12 2l10 5-10 5L2 7z"/><path d="M2 12l10 5 10-5"/><path d="M2 17l10 5 10-5"/>',
  eye: '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
  eyeOff: '<path d="M3 3l18 18"/><path d="M10.6 5.1A10 10 0 0 1 12 5c6.4 0 10 7 10 7a17 17 0 0 1-3.2 4.2M6.6 6.6C3.8 8.4 2 12 2 12s3.6 7 10 7a9.7 9.7 0 0 0 5.4-1.6"/>',
  unlock: '<rect x="4" y="11" width="16" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 7.6-1.8"/>',
  lock: '<rect x="4" y="11" width="16" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
  locate: '<circle cx="12" cy="12" r="3"/><circle cx="12" cy="12" r="7"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/><circle cx="12" cy="12" r="6.5"/>',
  x: '<path d="M18 6L6 18M6 6l12 12"/>',
  flag: '<path d="M4 22V4"/><path d="M4 4h13l-2.5 4.5L17 13H4"/>',
  book: '<path d="M2 4h6a4 4 0 0 1 4 4v13a3 3 0 0 0-3-3H2z"/><path d="M22 4h-6a4 4 0 0 0-4 4v13a3 3 0 0 1 3-3h7z"/>',
  swords: '<path d="M4 4l10 10M20 4L10 14M5 15l4 4M15 19l4-4M7 17l-3 3M17 17l3 3"/>',
  compass: '<circle cx="12" cy="12" r="10"/><path d="M16.2 7.8l-2.1 6.3-6.3 2.1 2.1-6.3z"/>',
  door: '<path d="M3 21h18M5 21V3h9v18M14 4l5 2v15"/><path d="M11 12h.01"/>',
  store: '<path d="M3 9l2-5h14l2 5M4 9v11h16V9M9 20v-6h6v6M3 9h18"/>',
  house: '<path d="M3 11l9-8 9 8M5 10v10h14V10M10 20v-6h4v6"/>',
  pickaxe: '<path d="M4 20L14 10"/><path d="M7 6c4-3 9-2 12 1 1 1 1 2 0 2-3-2-7-3-12-3z"/>',
  package: '<path d="M3 7l9-4 9 4v10l-9 4-9-4z"/><path d="M3 7l9 4 9-4M12 11v10"/>',
  info: '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/>',
  mapPin: '<path d="M12 22s7-7 7-12a7 7 0 0 0-14 0c0 5 7 12 7 12z"/><circle cx="12" cy="10" r="2.5"/>',
  skull: '<path d="M8 21v-3.2A7.5 7.5 0 1 1 16 17.8V21z"/><circle cx="9" cy="11" r="1.4"/><circle cx="15" cy="11" r="1.4"/><path d="M10 21v-2M14 21v-2"/>',
  fish: '<path d="M2 12c4-6 12-6 16 0-4 6-12 6-16 0z"/><path d="M18 12l4-4v8z"/><path d="M7 11h.01"/>',
  shield: '<path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/>',
  sparkles: '<path d="M12 3l1.8 5.4L19 10l-5.2 1.6L12 17l-1.8-5.4L5 10l5.2-1.6z"/><path d="M19 17v4M17 19h4"/>',
  landmark: '<path d="M3 21h18M5 21v-9M9.5 21v-9M14.5 21v-9M19 21v-9M2 10l10-6 10 6z"/>',
  bell: '<path d="M6 16v-5a6 6 0 0 1 12 0v5l2 2H4z"/><path d="M10 21h4"/>',
  ticket: '<path d="M3 7h18v3.5a2 2 0 0 0 0 4V18H3v-3.5a2 2 0 0 0 0-4z"/><path d="M13 7v11"/>',
  repeat: '<path d="M17 2l4 4-4 4"/><path d="M3 11V9a3 3 0 0 1 3-3h15"/><path d="M7 22l-4-4 4-4"/><path d="M21 13v2a3 3 0 0 1-3 3H3"/>',
  check: '<path d="M5 12l5 5L20 7"/>',
  pin: '<path d="M12 17v5"/><path d="M9 3h6l-1 6 3 4H7l3-4z"/>',
  arrowUp: '<path d="M12 19V5M5 12l7-7 7 7"/>',
  arrowLeft: '<path d="M19 12H5M12 19l-7-7 7-7"/>',
  grid: '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/>',
  crosshair: '<circle cx="12" cy="12" r="9"/><path d="M12 3v5M12 16v5M3 12h5M16 12h5"/>',
  copy: '<rect x="8" y="8" width="13" height="13" rx="2"/><path d="M4 16V5a2 2 0 0 1 2-2h10"/>',
  message: '<path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  user: '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
  wrench: '<path d="M14.7 6.3a4 4 0 0 0 5 5L22 14l-8 8-2.3-2.3a4 4 0 0 0-5-5L2 10l8-8z"/>',
  cursorDot: '<circle cx="12" cy="12" r="2"/><path d="M12 3v4M12 17v4M3 12h4M17 12h4"/>',
};

function icon(name, colour = "currentColor", size = 18, width = 2) {
  return `<svg viewBox="0 0 24 24" width="${size}" height="${size}" fill="none" stroke="${colour}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round">${ICON[name]}</svg>`;
}

// ---- Filters: Rendering/MarkerGroups.cs (ShortNames / Names), icons MarkerVisibility.Icons, tints AtlasTheme.FilterTints
const FILTERS = [
  ["Main quests", "Main and feature quests", "flag", [1, .76, .3]],
  ["Side quests", "Side quests", "book", [.96, .86, .61]],
  ["FATEs", "FATEs", "swords", [.77, .58, 1]],
  ["Aetherytes", "Aetherytes and travel", "compass", [.35, .82, 1]],
  ["Exits", "Exits to other areas", "door", [.58, .72, 1]],
  ["Shops", "Shops and services", "store", [.31, .87, .73]],
  ["Housing", "Housing", "house", [.87, .75, .6]],
  ["Gathering", "Gathering points", "pickaxe", [.58, .87, .46]],
  ["Treasure", "Treasure", "package", [.98, .82, .36]],
  ["Players", "Party and other players", "locate", [.42, .91, .59]],
  ["Other", "Everything else", "info", [.75, .78, .82]],
  ["Pins", "Your pins", "mapPin", [.96, .62, .49]],
  ["Hunts", "Hunt marks", "skull", [.93, .45, .45]],
  ["Fishing", "Fishing spots", "fish", [.4, .74, .95]],
  ["Duties", "Duty entrances", "shield", [.66, .66, .98]],
  ["Aether currents", "Aether currents", "sparkles", [.5, .95, .9]],
  ["Landmarks", "Landmarks", "landmark", [.85, .8, .7]],
  ["Bells and market", "Summoning bells, mail and market board", "bell", [.95, .8, .5]],
  ["Gold Saucer", "Gold Saucer (Triple Triad, GATEs)", "ticket", [1, .7, .85]],
  ["Leves", "Leves", "repeat", [.9, .9, .55]],
];
const rgb = (c, a = 1) => `rgba(${Math.round(c[0] * 255)},${Math.round(c[1] * 255)},${Math.round(c[2] * 255)},${a})`;

// Built-in presets: Rendering/Lens.cs Lenses.Create()
const PRESETS = ["Explore", "Quests", "Gather", "Hunt", "Travel", "Minimal"];
const PRESET_TINT = { Explore: [.64, .77, .68, .035], Quests: [.65, .54, .85, .05], Gather: [.35, .76, .58, .05],
  Hunt: [.73, .45, .5, .05], Travel: [.42, .69, .84, .05] };

// ---- Map window ----------------------------------------------------------------------------------------------
const WIN = { x: 50, y: 56, w: 1180, h: 608 };

function mapWindow(opts) {
  const o = Object.assign({ map: "limsa", lit: null, toolbarActive: null, toolbarHover: null, filterDot: false,
    loc: null, coords: true, questOn: false, tint: null, search: null, caret: true, inner: "" }, opts);
  const art = o.map === "region" ? regionArt(o.lit) : limsaArt();
  const tint = o.tint ? `<div class="map-tint" style="background:${rgb(o.tint, o.tint[3])}"></div>` : "";
  return `<div class="map-window" id="mapwin" style="left:${WIN.x}px;top:${WIN.y}px;width:${WIN.w}px;height:${WIN.h}px">
    ${art}${tint}
    ${toolbar(o)}
    ${o.loc ? locationCard(o.loc) : ""}
    ${o.coords ? coordCards(o.coords === true ? undefined : o.coords) : ""}
    <div class="surface icon-btn44 ${o.questOn ? "on" : ""}" style="right:14px;top:14px">${icon("book", o.questOn ? "#e8c08d" : "#bec6dc")}</div>
    ${o.inner}
  </div>`;
}

const TOOLBAR_W = 7 * 36 + 8 + 5 * 8; // MapToolbarDrawing.CollapsedWidth(7)
const SEARCH_W = 240;                    // inline search field while searching (240 * scale)
function toolbarWidth(search) { return TOOLBAR_W + (search != null ? SEARCH_W : 0); }
function toolbarLeft(search) { return Math.round((WIN.w - toolbarWidth(search)) / 2); }
// button index -> centre x inside the window (Search | Lens Filters | Follow | Locate | Settings | Close)
function toolbarButtonX(i, search) {
  let x = 4;
  for (let k = 0; k < i; k++) { x += 36; if (k === 0 && search != null) x += SEARCH_W; if (k + 1 !== 2) x += 8; }
  return toolbarLeft(search) + x + 18;
}

function toolbar(o) {
  const names = ["search", "layers", "eye", "unlock", "locate", "settings", "x"];
  let html = "";
  names.forEach((n, i) => {
    if (i > 0 && i !== 2) html += '<div class="tb-div"></div>';
    const cls = (o.toolbarActive === i ? " active" : "") + (o.toolbarHover === i ? " hover" : "");
    html += `<div class="tb-btn${cls}">${icon(n, "currentColor", 18)}${i === 2 && o.filterDot ? '<span class="dot"></span>' : ""}</div>`;
    if (i === 0 && o.search != null)
      html += `<div class="field" style="width:${SEARCH_W}px;height:36px;border-radius:4px">${o.search ? o.search : '<span class="hint">Search places...</span>'}${o.caret !== false ? '<span class="caret"></span>' : ""}</div>`;
  });
  return `<div class="surface toolbar" style="left:${toolbarLeft(o.search)}px;top:14px;width:${toolbarWidth(o.search)}px">${html}</div>`;
}

function locationCard(loc) {
  return `<div class="surface loc-card" style="left:14px;top:14px">
    ${loc[0] ? `<div class="over">${loc[0]}</div>` : ""}<div class="main">${loc[1]}</div></div>`;
}

function coordCards(c = { player: ["X 10.6", "Y 11.9"], cursor: ["X 11.4", "Y 10.2"], time: "ET 14:32" }) {
  const left = WIN.w / 2;
  return `<div style="position:absolute;left:${left}px;bottom:24px;transform:translateX(-50%);display:flex;gap:8px">
    <div class="surface coord-card" style="position:relative">${icon("user", "#bec6dc", 14)}<span>${c.player[0]}<br>${c.player[1]}</span></div>
    <div class="surface coord-card cursor" style="position:relative">${icon("cursorDot", "#ffb3ad", 14)}<span>${c.cursor[0]}<br>${c.cursor[1]}</span></div>
    <div class="surface coord-card" style="position:relative">${icon("clock", "#bec6dc", 14)}<span style="font-size:13px">${c.time}</span></div>
  </div>`;
}

// ---- Illustrated maps (stand-ins) -------------------------------------------------------------------------------
const PARCH = "#d9cba6", PARCH2 = "#cdbd94", INK = "#5a4a32", SEA = "#93adb0";

const REGION_ZONES = {
  outer: { name: "Outer La Noscea", d: "M470 60 L560 34 L690 40 L770 78 L760 150 L640 138 L520 150 L462 120 Z", lx: 610, ly: 92 },
  upper: { name: "Upper La Noscea", d: "M462 122 L520 150 L640 138 L760 150 L800 210 L760 262 L640 262 L520 272 L470 232 Z", lx: 640, ly: 186 },
  western: { name: "Western La Noscea", d: "M330 150 L462 122 L470 232 L452 330 L430 420 L372 440 L332 380 L300 290 L312 210 Z", lx: 382, ly: 288 },
  eastern: { name: "Eastern La Noscea", d: "M760 150 L850 168 L906 250 L900 360 L862 450 L790 468 L770 380 L760 262 L800 210 Z", lx: 838, ly: 318 },
  middle: { name: "Middle La Noscea", d: "M470 232 L520 272 L640 262 L660 330 L630 410 L560 430 L510 420 L452 330 Z", lx: 556, ly: 342 },
  lower: { name: "Lower La Noscea", d: "M640 262 L760 262 L770 380 L790 468 L740 540 L640 560 L600 520 L630 410 L660 330 Z", lx: 700, ly: 450 },
  lowerDecks: { name: "Limsa Lominsa Lower Decks", d: "M430 420 L510 420 L560 430 L600 520 L560 566 L470 572 L404 528 L392 470 Z", lx: 0, ly: 0 },
  upperDecks: { name: "Limsa Lominsa Upper Decks", d: "M452 446 L520 440 L548 478 L530 520 L476 530 L440 500 Z", lx: 0, ly: 0 },
  airship: { name: "Airship Landing", d: "M548 480 L578 476 L590 504 L560 514 L536 506 Z", lx: 0, ly: 0 },
  mist: { name: "Mist", d: "M640 560 L700 552 L716 584 L660 596 Z", lx: 0, ly: 0 },
  wolves: { name: "Wolves' Den Pier", d: "M176 402 L236 384 L262 418 L240 452 L190 450 Z", lx: 218, ly: 476 },
};

function regionArt(lit) {
  const zones = Object.entries(REGION_ZONES).map(([k, z]) => {
    const fill = k === "upperDecks" || k === "lowerDecks" || k === "airship" ? "#e4dcc6" : k === "mist" ? "#d4c9a5" : PARCH;
    return `<path d="${z.d}" fill="${fill}" stroke="${INK}" stroke-width="1.6" stroke-linejoin="round" opacity=".96"/>`;
  }).join("");
  const glow = lit ? `<path id="litzone" d="${REGION_ZONES[lit].d}" fill="rgba(255,255,255,.45)" stroke="#fff" stroke-width="2.2" stroke-linejoin="round"/>` : "";
  const labels = Object.values(REGION_ZONES).filter(z => z.lx).map(z =>
    `<text x="${z.lx}" y="${z.ly}" text-anchor="middle" font-family="Georgia, serif" font-size="15" fill="${INK}" font-style="italic">${z.name}</text>`).join("");
  return `<svg class="map-art" viewBox="0 0 1180 608" preserveAspectRatio="none">
    <defs>
      <pattern id="waves" width="40" height="18" patternUnits="userSpaceOnUse"><path d="M0 9 Q10 3 20 9 T40 9" fill="none" stroke="#a9c0c2" stroke-width="1"/></pattern>
      <radialGradient id="vign" cx="50%" cy="50%" r="70%"><stop offset="60%" stop-color="rgba(0,0,0,0)"/><stop offset="100%" stop-color="rgba(40,30,10,.35)"/></radialGradient>
    </defs>
    <rect width="1180" height="608" fill="${SEA}"/><rect width="1180" height="608" fill="url(#waves)" opacity=".7"/>
    <path d="M300 150 L470 56 L690 36 L860 160 L912 260 L900 380 L800 480 L740 560 L640 600 L460 590 L392 530 L300 300 Z" fill="${PARCH2}" opacity=".55"/>
    ${zones}
    <ellipse cx="560" cy="218" rx="44" ry="20" fill="#9fb8b9" stroke="${INK}" stroke-width="1"/>
    <text x="560" y="222" text-anchor="middle" font-family="Georgia, serif" font-size="11" fill="${INK}">Bronze Lake</text>
    ${labels}
    ${glow}
    <path d="${REGION_ZONES.upperDecks.d}" fill="none" stroke="${INK}" stroke-width="1"/>
    <text x="430" y="566" text-anchor="end" font-family="Georgia, serif" font-size="15" fill="${INK}" font-style="italic">Limsa Lominsa</text>
    <text x="770" y="590" text-anchor="start" font-family="Georgia, serif" font-size="13" fill="${INK}" font-style="italic">Mist</text>
    <text x="940" y="560" font-family="Georgia, serif" font-size="13" fill="#4d6466" font-style="italic">Rhotano Sea</text>
    <text x="150" y="250" font-family="Georgia, serif" font-size="13" fill="#4d6466" font-style="italic">The Navigator</text>
    <g transform="translate(1080 80)" stroke="${INK}" fill="none" stroke-width="1.2"><circle r="26"/><path d="M0 -34 L6 0 L0 34 L-6 0 Z" fill="${INK}" opacity=".6"/><text y="-38" text-anchor="middle" font-size="12" fill="${INK}" stroke="none" font-family="Georgia, serif">N</text></g>
    <rect width="1180" height="608" fill="url(#vign)"/>
  </svg>`;
}

// Markers on the Limsa Upper Decks stand-in: [x, y, filter index]
const LIMSA_MARKERS = [
  [612, 286, 0], [742, 352, 1], [470, 228, 1], [824, 254, 5], [538, 408, 5], [402, 320, 4], [930, 470, 4],
  [700, 210, 17], [646, 452, 16], [358, 460, 13], [770, 470, 18], [508, 300, 9], [888, 330, 10],
];
// Aethernet shards drawn on the Upper Decks stand-in (names: Aetheryte sheet, territory 128)
const LIMSA_SHARDS = [
  [588, 330, "The Aftcastle"], [800, 300, "Culinarians' Guild"], [452, 380, "Marauders' Guild"], [890, 418, "Airship Landing"],
];

function limsaArt() {
  const decks = `
    <path d="M300 120 L560 90 L760 110 L980 160 L1040 300 L1000 470 L880 540 L640 560 L420 540 L300 470 L260 300 Z" fill="#c9b98f"/>
    <path d="M330 150 L560 120 L740 140 L950 190 L1000 300 L960 450 L860 510 L640 530 L440 512 L330 450 L300 300 Z" fill="#e5dcc4" stroke="#7d6a4a" stroke-width="2"/>
    <path d="M420 200 L700 180 L900 230 L920 330 L860 430 L640 470 L470 440 L400 330 Z" fill="#efe8d6" stroke="#9c8a66" stroke-width="1.5"/>
    <rect x="520" y="250" width="170" height="120" rx="6" fill="#ded3b7" stroke="#8a7753" stroke-width="1.5"/>
    <path d="M520 310 H690 M605 250 V370" stroke="#b8a77f" stroke-width="6"/>
    <rect x="740" y="230" width="120" height="80" rx="4" fill="#d8ccad" stroke="#8a7753"/>
    <rect x="430" y="340" width="90" height="70" rx="4" fill="#d8ccad" stroke="#8a7753"/>
    <rect x="760" y="390" width="110" height="60" rx="4" fill="#d8ccad" stroke="#8a7753"/>
    <path d="M880 430 L1040 470 L1060 520 L900 500 Z" fill="#d8ccad" stroke="#8a7753"/>
    <path d="M300 470 L200 560 M420 540 L380 608 M640 560 L640 608 M1000 470 L1120 540" stroke="#7d6a4a" stroke-width="10" stroke-linecap="round"/>
    <path d="M300 470 L200 560 M420 540 L380 608 M640 560 L640 608 M1000 470 L1120 540" stroke="#c9b98f" stroke-width="6" stroke-linecap="round"/>`;
  const labels = [[605, 240, "The Aftcastle"], [800, 222, "Culinarians' Guild"], [475, 332, "Marauders' Guild"], [960, 532, "Airship Landing"], [700, 500, "Upper Decks"]]
    .map(([x, y, t]) => `<text x="${x}" y="${y}" text-anchor="middle" font-family="Georgia, serif" font-size="14" fill="#4f4029" font-style="italic">${t}</text>`).join("");
  const shards = LIMSA_SHARDS.map(([x, y]) => `<g transform="translate(${x} ${y})"><path d="M0 -9 L6 0 L0 9 L-6 0 Z" fill="#8fd3ff" stroke="#1f4d6b" stroke-width="1.5"/></g>`).join("");
  return `<svg class="map-art" viewBox="0 0 1180 608" preserveAspectRatio="none">
    <defs><pattern id="waves2" width="44" height="20" patternUnits="userSpaceOnUse"><path d="M0 10 Q11 4 22 10 T44 10" fill="none" stroke="#a5bdc0" stroke-width="1"/></pattern>
    <radialGradient id="vign2" cx="50%" cy="50%" r="70%"><stop offset="60%" stop-color="rgba(0,0,0,0)"/><stop offset="100%" stop-color="rgba(40,30,10,.35)"/></radialGradient></defs>
    <rect width="1180" height="608" fill="${SEA}"/><rect width="1180" height="608" fill="url(#waves2)" opacity=".7"/>
    ${decks}${labels}${shards}
    <rect width="1180" height="608" fill="url(#vign2)"/>
  </svg>`;
}

function markerBadge(x, y, f, state = "Normal") {
  const c = FILTERS[f][3];
  if (state === "Hidden") return "";
  const a = state === "Quiet" ? .45 : 1;
  const r = state === "Loud" ? 15 : 12;
  return `<div style="position:absolute;left:${x - r}px;top:${y - r}px;width:${2 * r}px;height:${2 * r}px;border-radius:50%;
    background:rgba(20,24,32,${.82 * a});border:1.5px solid ${rgb(c, a)};display:grid;place-items:center;opacity:${a};
    ${state === "Loud" ? `box-shadow:0 0 0 3px ${rgb(c, .35)};` : ""}">${icon(FILTERS[f][2], rgb(c), state === "Loud" ? 16 : 13, 2.2)}</div>`;
}

function limsaMarkers(states = {}) {
  return LIMSA_MARKERS.map(([x, y, f]) => markerBadge(x, y, f, states[f] || "Normal")).join("");
}

function player(x, y, angle = -30) {
  return `<div style="position:absolute;left:${x - 60}px;top:${y - 60}px;width:120px;height:120px;transform:rotate(${angle}deg)">
    <svg viewBox="0 0 120 120" width="120" height="120"><defs><radialGradient id="cone" cx="50%" cy="100%" r="100%"><stop offset="0" stop-color="rgba(255,179,173,.55)"/><stop offset="1" stop-color="rgba(255,179,173,0)"/></radialGradient></defs>
    <path d="M60 60 L30 8 A60 60 0 0 1 90 8 Z" fill="url(#cone)"/>
    <path d="M60 46 L70 70 L60 64 L50 70 Z" fill="#ffb3ad" stroke="#3a1010" stroke-width="1.5"/></svg></div>`;
}

function handCursor(x, y) {
  return `<svg class="cursor" style="left:${x - 9}px;top:${y - 2}px" viewBox="0 0 26 30"><path d="M9 14V4.5a2 2 0 0 1 4 0V12h.5V9.5a2 2 0 0 1 4 0V12h.5v-1a2 2 0 0 1 4 0v8c0 5-3 9-8 9h-2c-3 0-5-2-7-5l-3.5-6a2 2 0 0 1 3.2-2.4L9 17z" fill="#fff" stroke="#111" stroke-width="1.4" stroke-linejoin="round"/></svg>`;
}
function arrowCursor(x, y) {
  return `<svg class="cursor" style="left:${x}px;top:${y}px" viewBox="0 0 26 30"><path d="M2 2 L2 24 L8 18.5 L12 27 L16 25.3 L12 17 L20 17 Z" fill="#fff" stroke="#111" stroke-width="1.5" stroke-linejoin="round"/></svg>`;
}

function frame(inner, label) {
  return `<div class="game-backdrop"></div>${inner}<div class="mockup-banner">Mock-up</div>${label ? `<div class="scene-label">${label}</div>` : ""}`;
}

// ---- Overlays ---------------------------------------------------------------------------------------------------
function filterPopover(x, y, states, opts = {}) {
  // FilterBarDrawing: only filters with markers here (or hidden ones), then the Filter settings button
  const shown = opts.shown || [0, 1, 3, 4, 5, 9, 10, 11, 13, 16, 17, 18];
  const chips = shown.map(f => {
    const st = states[f] || "Normal";
    const c = FILTERS[f][3];
    const ink = st === "Hidden" ? "rgba(190,198,220,1)" : rgb(c, st === "Quiet" ? .65 : 1);
    let ind = "";
    if (st === "Hidden") ind = '<svg viewBox="0 0 10 10"><path d="M2.5 5h5" stroke="#bec6dc" stroke-width="1"/></svg>';
    else if (st === "Quiet") ind = '<svg viewBox="0 0 10 10"><circle cx="5" cy="5" r="2.5" fill="none" stroke="#bec6dc" stroke-width="1"/></svg>';
    else if (opts.focus === f) ind = '<svg viewBox="0 0 10 10"><circle cx="5" cy="5" r="3" fill="none" stroke="#e8c08d" stroke-width="1"/><circle cx="5" cy="5" r="1" fill="#e8c08d"/></svg>';
    else ind = '<svg viewBox="0 0 10 10"><path d="M3 5l2 2 3-4" fill="none" stroke="#e8c08d" stroke-width="1"/></svg>';
    return `<div class="fchip ${st === "Loud" ? "loud" : ""} ${opts.hover === f ? "hover" : ""}" id="chip-${f}">${icon(FILTERS[f][2], ink, 18)}<span class="ind">${ind}</span></div>`;
  }).join("") + `<div class="fchip" id="chip-settings">${icon("settings", "#bec6dc", 18)}</div>`;
  const legend = [["Hide or show", "Click"], ["Show only this", "Shift"], ["Focus (dim the rest)", "Ctrl", "Alt"], ["Highlight or dim", "Right-click"]]
    .map(r => `<div><span>${r[0]}</span><span>${r.slice(1).map(k => `<span class="kbd">${k}</span>`).join("")}</span></div>`).join("");
  return `<div class="popover" style="left:${x}px;top:${y}px;width:${7 * 40 + 16}px"><div class="chip-grid">${chips}</div><div class="legend">${legend}</div></div>`;
}

function tooltip(x, y, title, meta) {
  return `<div class="tooltip" style="left:${x}px;top:${y}px">${title}${meta ? `<div class="meta">${meta}</div>` : ""}</div>`;
}

function lensMenu(x, y, active, open) {
  // MapToolbarDrawing.Menu: preset combo, separator, Locate player / Centre map / Parent map / Map layers
  const list = open ? `<div class="combo-list" style="left:10px;top:48px;width:220px">${PRESETS.map(p =>
    `<div class="${p === active ? "sel" : ""} ${open === p && p !== active ? "hov" : ""}">${p}</div>`).join("")}</div>` : "";
  return `<div class="popover" style="left:${x}px;top:${y}px;width:240px">
    <div class="combo">${active}<span class="arrow">▼</span></div>
    <div class="sep"></div>
    <div class="menu-row">${icon("locate")}Locate player</div>
    <div class="menu-row">${icon("grid")}Centre map</div>
    <div class="menu-row">${icon("arrowUp")}Parent map</div>
    <div class="menu-row">${icon("layers")}Map layers</div>
    ${list}
  </div>`;
}

function contextMenu(x, y, selected) {
  // ContextMenuActions.cs Build(), no marker under the cursor, no flag set yet
  const rows = [["flag", "Set flag here"], ["mapPin", "Add pin here"], ["copy", "Copy coordinates"],
    ["message", "Flag here and copy link"], ["compass", "Show nearest aetheryte"], ["crosshair", "Measure from here"],
    ["grid", "Window presets", true]];
  return `<div class="popover" style="left:${x}px;top:${y}px;width:306px;padding:6px">${rows.map(r =>
    `<div class="menu-row ${r[1] === selected ? "sel" : ""}">${icon(r[0])}${r[1]}${r[2] ? '<span class="chev">›</span>' : ""}</div>`).join("")}</div>`;
}

function pinEditor(x, y, o = {}) {
  const thisWorld = o.thisWorld !== false, mine = !!o.mine;
  const box = on => `<span class="box">${on ? icon("check", "#e8c08d", 14, 3) : ""}</span>`;
  const colours = [[.35, .79, .84], [.37, .63, .96], [.53, .54, .94], [.74, .52, .91], [.94, .56, .73], [.94, .48, .42], [.94, .74, .35], [.48, .79, .55]];
  const sw = colours.map((c, i) => `<div style="width:36px;height:36px;border-radius:6px;display:grid;place-items:center;background:rgba(255,255,255,.04)">
    <div style="width:16px;height:16px;border-radius:50%;background:${rgb(c)};${i === (o.colour ?? 6) ? "box-shadow:0 0 0 3px #1b202a,0 0 0 4px #dde2f1" : ""}"></div></div>`).join("");
  return `<div class="surface solid" style="left:${x}px;top:${y}px;width:360px;padding:12px;z-index:30">
    <div style="font-size:var(--fs);font-weight:600">Pin details</div>
    <div style="display:flex;justify-content:space-between;align-items:center;margin:6px 0 8px"><span style="color:var(--text-2);font-size:var(--fs-small)">Limsa Lominsa Upper Decks</span><span class="tag">X 10.4 Y 11.6</span></div>
    <div style="font-size:var(--fs);margin-bottom:4px">Title</div>
    <div class="field" style="border-radius:6px">${o.title ?? "Meet at the Aftcastle"}${o.caret ? '<span class="caret"></span>' : ""}</div>
    <div style="font-size:var(--fs);margin:8px 0 4px">Note</div>
    <div class="field" style="height:${o.short ? 50 : 70}px;align-items:flex-start;padding-top:7px;border-radius:6px;color:var(--text)">${o.note ?? "Free Company meet-up, Saturday 21:00"}</div>
    <div class="check" style="margin-top:6px">${box(true)}Edge pointer</div>
    <div class="check">${box(thisWorld)}Only on Phoenix</div>
    <div class="check">${box(mine)}Only for this character</div>
    <div style="display:flex;gap:4px;margin:8px 0 10px">${sw}</div>
    <div style="display:flex;gap:10px"><span class="btn primary">Save pin</span><span class="btn quiet">Cancel</span></div>
  </div>`;
}

function guidePanel(x, y, w = 320) {
  // MapAssistance.Guide.cs DrawGuidePanel: crystal + destination, cancel X, guide line, Lifestream button
  return `<div class="surface" style="left:${x}px;top:${y}px;width:${w}px;padding:12px;z-index:30">
    <div style="display:flex;align-items:center;gap:8px;font-size:var(--fs)"><svg width="10" height="14" viewBox="0 0 10 14"><path d="M5 1L9 7 5 13 1 7Z" fill="none" stroke="#b8e6ff" stroke-width="1.3"/></svg>Culinarians' Guild
      <span style="margin-left:auto">${icon("x", "#bec6dc", 16)}</span></div>
    <div style="font-size:var(--fs);margin:8px 0 10px;line-height:1.35">Use the aetheryte and choose this destination.</div>
    <span class="btn imgui" id="ls-btn">Let Lifestream take me there</span>
  </div>`;
}

function searchPanel(x, y, w, rows, selected = 0) {
  const scopes = [["All", "grid"], ["Aetherytes", "sparkles"], ["Zones", "compass"], ["Quests", "book"], ["Markers", "mapPin"]];
  const chips = scopes.map(([s, ic], i) => `<span style="display:inline-flex;align-items:center;gap:6px;height:30px;padding:0 12px;border-radius:15px;font-size:var(--fs-small);
    ${i === 0 ? "background:rgba(255,179,173,.16);color:#ffb3ad;border:1px solid rgba(255,179,173,.45)" : "background:rgba(255,255,255,.04);color:var(--text);border:1px solid var(--border-solid)"}">${icon(ic, i === 0 ? "#ffb3ad" : "#bec6dc", 14)}${s}</span>`).join("");
  const body = rows.map((r, i) => {
    const pill = r.status ? `<span class="pill" style="color:${r.status === "Attuned" ? "#b8e6ff" : "#dde2f1"}">${r.status}</span>` : "";
    const action = r.fee ? `<span class="btn primary" style="height:36px;gap:10px;padding:0 14px;font-size:var(--fs-small)">${icon("sparkles", "#ffdad7", 14)}Teleport · ${r.fee}</span>` : "";
    return `<div style="display:flex;align-items:center;gap:12px;height:68px;padding:0 10px;border-radius:6px;margin-bottom:4px;${i === selected ? "background:rgba(255,179,173,.12)" : ""}">
      <div style="width:90px;height:56px;border-radius:4px;background:${r.art};flex:none"></div>
      <div style="flex:1;min-width:0">
        <div style="display:flex;justify-content:space-between;font-size:calc(var(--fs) + 2px)"><span>${r.name}</span><span style="color:var(--muted);font-size:var(--fs-small)">${r.dist || ""}</span></div>
        <div style="display:flex;justify-content:space-between;align-items:center;font-size:var(--fs-small);color:var(--muted);margin-top:3px"><span>${r.detail}</span>${pill}</div>
      </div>${action}</div>`;
  }).join("");
  return `<div class="popover" style="left:${x}px;top:${y}px;width:${w}px;padding:12px">
    <div style="display:flex;gap:8px;margin-bottom:10px">${chips}</div>${body}</div>`;
}
