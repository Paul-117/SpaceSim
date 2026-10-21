const stage = document.querySelector("#stage");
const stageWrap = document.querySelector("#stage-wrap");
const viewport = document.querySelector("#canvas-viewport");
const objectsRoot = document.querySelector("#objects");
const reference = document.querySelector("#reference");
const stageLayers = document.querySelector("#stage-layers");
const form = document.querySelector("#inspector-form");
const emptyInspector = document.querySelector("#empty-inspector");
const textFields = document.querySelector("#text-fields");
const barFields = document.querySelector("#bar-fields");
const layoutFile = document.querySelector("#layout-file");
const assetDialog = document.querySelector("#asset-dialog");
const assetDialogList = document.querySelector("#asset-dialog-list");
const assetDialogStatus = document.querySelector("#asset-dialog-status");
const bindingFields = document.querySelector("#binding-fields");
const bindingStatus = document.querySelector("#binding-status");
const uiFolder = document.querySelector("#ui-folder");
const canvasSize = document.querySelector("#canvas-size");
const gameWidgetsButton = document.querySelector("#dialog-add-game-widgets");

let currentUi = "Bridge";
let currentFiles = [];
let currentReference = null;
let canvasWidth = 1920;
let canvasHeight = 1080;

function assetPath(file) {
  // Asset catalog entries may live in a UI subfolder, e.g. Overview/hud_chassis.png.
  // Escape each path component while retaining the directory structure.
  const encodedPath = String(file).split("/").map(encodeURIComponent).join("/");
  return `../../UI/${encodeURIComponent(currentUi)}/${encodedPath}`;
}

const fields = {
  name: document.querySelector("#field-name"), x: document.querySelector("#field-x"), y: document.querySelector("#field-y"),
  width: document.querySelector("#field-width"), height: document.querySelector("#field-height"), text: document.querySelector("#field-text"),
  fontSize: document.querySelector("#field-font-size"), color: document.querySelector("#field-color"), lock: document.querySelector("#field-lock"),
  fill: document.querySelector("#field-fill"), segments: document.querySelector("#field-segments"), gap: document.querySelector("#field-gap"),
  segmentWidth: document.querySelector("#field-segment-width"), segmentHeight: document.querySelector("#field-segment-height"), barColor: document.querySelector("#field-bar-color")
};

const assets = [
  ["Main chassis", "Hintergrund-Rahmen.png", 0, 0, 1920, 1080],
  ["Tactical overlay", "Tactical Overlay.png", 0, 0, 1920, 1080],
  ["Ship overview chassis", "Overview/hud_chassis.png", 0, 0, 500, 156],
  ["Warp frame", "Warp-Rahmen.png", 630, 0, 672, 128],
  ["Contacts frame", "Contacts-Rahmen.png", 0, 137, 465, 610],
  ["Systems frame", "Systems-Rahmen.png", 1453, 126, 459, 406],
  ["Energy frame", "Energy-Rahmen.png", 1453, 545, 459, 463],
  ["Flight status frame", "Flight Status Rahmen.png", 448, 827, 1007, 223],
  ["10 segment frame", "1.png", 800, 200, 320, 40],
  ["4 segment frame", "10.png", 800, 260, 180, 38],
  ["Green status point", "17.png", 800, 320, 50, 50],
  ["Yellow status point", "18..png", 870, 320, 50, 50],
  ["Red status point", "19.png", 940, 320, 50, 50],
  ["Wide blue frame", "37.png", 640, 210, 640, 214]
];

// Bridge keeps its named convenience entries. Every selected UI folder is also
// read dynamically, so new PNGs appear in the add dialog without code changes.
const additionalAssets = [
  ["Asset 2", "2.png", 640, 210, 640, 214],
  ["Asset 3", "3.png", 640, 210, 640, 214],
  ["Asset 4", "4.png", 640, 210, 640, 214],
  ["Asset 5", "5.png", 680, 260, 480, 240],
  ["Asset 6", "6.png", 680, 260, 480, 240],
  ["Asset 7", "7.png", 800, 360, 120, 120],
  ["Asset 8", "8.png", 800, 360, 120, 120],
  ["Asset 9", "9.png", 800, 360, 120, 120],
  ["Asset 11", "11.png", 760, 300, 260, 174],
  ["Asset 12", "12.png", 640, 210, 640, 214],
  ["Asset 13", "13.png", 760, 300, 260, 174],
  ["Asset 14", "14.png", 640, 210, 640, 214],
  ["Asset 15", "15.png", 760, 300, 260, 174],
  ["Asset 16", "16.png", 760, 300, 260, 174],
  ["Bridge UI current", "Bridge UI current.png", 0, 0, 1920, 1080],
  ["Bridge UI New", "Bridge UI New.png", 0, 0, 1920, 1080],
  ["Schilde Icon", "Schilde Icon.png", 760, 360, 180, 180]
];

const spriteAssets = [
  ["HUD - crest", "allgemeine HUD-Icons.png", 760, 250, 200, 200, { x: 120, y: 170, width: 300, height: 300 }],
  ["HUD - crosshair", "allgemeine HUD-Icons.png", 760, 250, 205, 205, { x: 480, y: 160, width: 310, height: 315 }],
  ["HUD - gear", "allgemeine HUD-Icons.png", 760, 250, 200, 200, { x: 855, y: 165, width: 280, height: 290 }],
  ["HUD - lightning", "allgemeine HUD-Icons.png", 760, 250, 140, 205, { x: 135, y: 530, width: 200, height: 290 }],
  ["HUD - atom", "allgemeine HUD-Icons.png", 760, 250, 205, 205, { x: 485, y: 520, width: 300, height: 300 }],
  ["HUD - sensor", "allgemeine HUD-Icons.png", 760, 250, 205, 205, { x: 880, y: 530, width: 280, height: 280 }],
  ["HUD - energy bolt", "allgemeine HUD-Icons.png", 760, 250, 145, 205, { x: 110, y: 885, width: 200, height: 280 }],
  ["HUD - gauge", "allgemeine HUD-Icons.png", 760, 250, 205, 205, { x: 370, y: 890, width: 260, height: 260 }],
  ["HUD - rotate", "allgemeine HUD-Icons.png", 760, 250, 205, 205, { x: 700, y: 875, width: 280, height: 270 }],
  ["HUD - rocket", "allgemeine HUD-Icons.png", 760, 250, 105, 220, { x: 1000, y: 850, width: 150, height: 310 }],
  ["Thruster - port", "Thruster-Icons.png", 760, 540, 210, 195, { x: 130, y: 330, width: 280, height: 260 }],
  ["Thruster - starboard", "Thruster-Icons.png", 760, 540, 210, 195, { x: 530, y: 330, width: 280, height: 260 }],
  ["Thruster - reverse", "Thruster-Icons.png", 760, 540, 195, 195, { x: 880, y: 330, width: 260, height: 260 }],
  ["Thruster - forward", "Thruster-Icons.png", 760, 540, 165, 200, { x: 340, y: 680, width: 250, height: 300 }],
  ["Thruster - main", "Thruster-Icons.png", 760, 540, 140, 200, { x: 700, y: 680, width: 210, height: 300 }]
];

assets.push(...additionalAssets, ...spriteAssets);

// The new top-left ship overview is built from the supplied scene bundle.
// Keep the parts separate so their values and spacing remain editable in the
// viewer instead of flattening the entire HUD into one non-editable image.
const shipOverviewSourceSize = { width: 2047, height: 639 };
const shipOverviewRect = { x: 0, y: 0, width: 500, height: 156 };

function shipOverviewTransform(rect) {
  const scaleX = shipOverviewRect.width / shipOverviewSourceSize.width;
  const scaleY = shipOverviewRect.height / shipOverviewSourceSize.height;
  return {
    x: Math.round(shipOverviewRect.x + rect.x * scaleX),
    y: Math.round(shipOverviewRect.y + rect.y * scaleY),
    width: Math.max(1, Math.round(rect.width * scaleX)),
    height: Math.max(1, Math.round(rect.height * scaleY))
  };
}

function shipOverviewAsset(id, name, file, rect) {
  return { id, type: "asset", name, file: `Overview/${file}`, ...shipOverviewTransform(rect), parentId: "ship-overview" };
}

function shipOverviewText(id, name, text, rect, fontSize, color) {
  return {
    id, type: "text", name, text, ...shipOverviewTransform(rect),
    fontSize, color, parentId: "ship-overview"
  };
}

function createShipOverviewObjects() {
  const overview = [{
    id: "ship-overview", type: "asset", name: "Ship overview frame", file: "Overview/hud_chassis.png",
    ...shipOverviewRect
  }];
  overview.push(
    shipOverviewAsset("ship-overview-fuel", "Overview fuel frame", "fuel_panel_fitted.png", { x: 399, y: 197, width: 321, height: 207 }),
    shipOverviewAsset("ship-overview-hull", "Overview hull frame", "hull_frame.png", { x: 761, y: 195, width: 707, height: 217 }),
    shipOverviewAsset("ship-overview-hull-empty", "Overview empty hull slots", "hull_bar_empty.png", { x: 770, y: 248, width: 681, height: 132 }),
    shipOverviewAsset("ship-overview-credits", "Overview credits frame", "credits_panel_fitted.png", { x: 1519, y: 196, width: 412, height: 207 }),
    shipOverviewText("ship-overview-fuel-current", "Overview fuel current", "100", { x: 579, y: 273, width: 119, height: 58 }, 11, "#b9f2ff"),
    shipOverviewText("ship-overview-fuel-capacity", "Overview fuel capacity", "/ 100", { x: 581, y: 334, width: 126, height: 39 }, 7, "#5488a4"),
    shipOverviewText("ship-overview-hull-percent", "Overview hull percentage", "100%", { x: 1326, y: 345, width: 133, height: 58 }, 10, "#c0f8ff"),
    shipOverviewText("ship-overview-credits-value", "Overview credits", "100", { x: 1692, y: 288, width: 232, height: 62 }, 10, "#c6f6ff")
  );
  const hullMeter = shipOverviewTransform({ x: 791, y: 275, width: 647, height: 84 });
  overview.push({
    id: "ship-overview-hull-bar", type: "bar", name: "Overview hull integrity", ...hullMeter,
    segments: 26, fill: 1, color: "#35f27c", gap: 1, parentId: "ship-overview"
  });
  return overview;
}

const gameWidgets = [
  { id: "warp-title", type: "text", name: "Warp label", text: "WARP", x: 755, y: 18, width: 135, height: 30, fontSize: 28, color: "#8eb7d2" },
  { id: "drive-title", type: "text", name: "Drive label", text: "DRIVE", x: 755, y: 50, width: 135, height: 30, fontSize: 28, color: "#8eb7d2" },
  { id: "warp-state", type: "text", name: "Warp status", text: "CHARGING", x: 930, y: 18, width: 160, height: 30, fontSize: 26, color: "#ff7440" },
  { id: "warp-percent", type: "text", name: "Warp percentage", text: "75%", x: 1230, y: 50, width: 90, height: 34, fontSize: 34, color: "#e8f5ff" },
  { id: "warp-bar", type: "bar", name: "Warp charge bar", x: 820, y: 82, width: 340, height: 22, segments: 10, fill: 0.7, color: "#ff7440" },
  { id: "energy-bar", type: "bar", name: "Energy bar", x: 1568, y: 720, width: 205, height: 18, segments: 10, fill: 0.6, color: "#ffcf5c" },
  { id: "thrust-bar", type: "bar", name: "Thrust bar", x: 1116, y: 925, width: 180, height: 20, segments: 4, fill: 0.75, color: "#8bdcff" },
  { id: "ship-hull-bar", type: "bar", name: "Ship hull bar", x: 1562, y: 480, width: 260, height: 22, segments: 3, fill: 1, color: "#65eca8" },
  { id: "contact-hull-bar", type: "bar", name: "Contact hull bar", x: 245, y: 548, width: 145, height: 18, segments: 4, fill: 0.5, color: "#65eca8" },
  { id: "port-thruster-label", type: "text", name: "Port thrusters label", text: "Port Thrusters:", x: 1580, y: 820, width: 210, height: 25, fontSize: 20, color: "#8eb7d2" },
  { id: "port-thruster-state", type: "text", name: "Port thrusters status", text: "ONLINE", x: 1780, y: 820, width: 95, height: 25, fontSize: 20, color: "#65eca8" },
  { id: "reverse-thruster-label", type: "text", name: "Reverse thrusters label", text: "Reverse Thrusters:", x: 1580, y: 870, width: 210, height: 25, fontSize: 20, color: "#8eb7d2" },
  { id: "reverse-thruster-state", type: "text", name: "Reverse thrusters status", text: "ONLINE", x: 1780, y: 870, width: 95, height: 25, fontSize: 20, color: "#65eca8" },
  { id: "main-thruster-label", type: "text", name: "Main thrusters label", text: "Main Thrusters:", x: 1580, y: 920, width: 210, height: 25, fontSize: 20, color: "#8eb7d2" },
  { id: "main-thruster-state", type: "text", name: "Main thrusters status", text: "ONLINE", x: 1780, y: 920, width: 95, height: 25, fontSize: 20, color: "#65eca8" }
];

const defaultObjects = [
  { id: "chassis", type: "asset", name: "Main chassis", file: "Hintergrund-Rahmen.png", x: 0, y: 0, width: 1920, height: 1080, locked: true },
  { id: "tactical", type: "asset", name: "Tactical overlay", file: "Tactical Overlay.png", x: 0, y: 0, width: 1920, height: 1080, locked: true },
  ...createShipOverviewObjects(),
  { id: "warp", type: "asset", name: "Warp frame", file: "Warp-Rahmen.png", x: 630, y: 0, width: 672, height: 128 },
  { id: "contacts", type: "asset", name: "Contacts frame", file: "Contacts-Rahmen.png", x: 0, y: 137, width: 465, height: 610 },
  { id: "systems", type: "asset", name: "Systems frame", file: "Systems-Rahmen.png", x: 1453, y: 126, width: 459, height: 406 },
  { id: "energy", type: "asset", name: "Energy frame", file: "Energy-Rahmen.png", x: 1453, y: 545, width: 459, height: 463 },
  { id: "flight", type: "asset", name: "Flight status frame", file: "Flight Status Rahmen.png", x: 448, y: 827, width: 1007, height: 223 },
  { id: "contacts-title", type: "text", name: "Contacts title", text: "CONTACTS", x: 121, y: 163, width: 230, height: 35, fontSize: 29, color: "#8bdcff" },
  { id: "systems-title", type: "text", name: "Systems title", text: "SYSTEMS", x: 1545, y: 154, width: 230, height: 34, fontSize: 29, color: "#8bdcff" },
  { id: "energy-title", type: "text", name: "Energy title", text: "ENERGY", x: 1546, y: 572, width: 220, height: 35, fontSize: 29, color: "#8bdcff" },
  { id: "flight-title", type: "text", name: "Flight title", text: "FLIGHT STATUS", x: 542, y: 851, width: 260, height: 35, fontSize: 29, color: "#8bdcff" }
];

function defaultText(id, name, text, x, y, width = 180, fontSize = 17, color = "#8eb7d2") {
  return { id, type: "text", name, text, x, y, width, height: Math.max(24, fontSize + 8), fontSize, color };
}

// These are deliberately individual objects instead of one text block. This
// lets the final positions of labels and live values be tuned independently.
defaultObjects.push(...[
  defaultText("contact-name-label", "Contact label: Name", "Name:", 42, 233, 120),
  defaultText("contact-name-value", "Contact value: Name", "Cetus-01", 190, 233, 160, 17, "#e8f5ff"),
  defaultText("contact-class-label", "Contact label: Class", "Class:", 42, 284, 120),
  defaultText("contact-class-value", "Contact value: Class", "Corvette", 190, 284, 160, 17, "#e8f5ff"),
  defaultText("contact-distance-label", "Contact label: Distance", "Distance:", 42, 335, 130),
  defaultText("contact-distance-value", "Contact value: Distance", "5542 m", 190, 335, 160, 17, "#e8f5ff"),
  defaultText("contact-velocity-label", "Contact label: Rel velocity", "Rel Velocity:", 42, 386, 140),
  defaultText("contact-velocity-value", "Contact value: Rel velocity", "100.0 m/s", 190, 386, 160, 17, "#e8f5ff"),
  defaultText("contact-reactor-label", "Contact label: Reactor", "Reactor:", 42, 437, 120),
  defaultText("contact-reactor-value", "Contact value: Reactor", "50%", 190, 437, 160, 17, "#e8f5ff"),
  defaultText("contact-shields-label", "Contact label: Shields", "Shields:", 42, 488, 120),
  defaultText("contact-shields-value", "Contact value: Shields", "Offline", 190, 488, 160, 17, "#ff7777"),
  defaultText("contact-weapons-label", "Contact label: Weapons", "Weapons:", 42, 539, 120),
  defaultText("contact-weapons-value", "Contact value: Weapons", "Charging", 190, 539, 160, 17, "#ffbe67"),
  defaultText("contact-hull-label", "Contact label: Hull integrity", "Hull Integrity:", 42, 590, 145),
  defaultText("contact-hull-value", "Contact value: Hull integrity", "3/3", 190, 590, 160, 17, "#e8f5ff"),

  defaultText("systems-amarium-label", "Systems label: Amarium", "Amarium:", 1540, 233, 165),
  defaultText("systems-amarium-value", "Systems value: Amarium", "ONLINE", 1765, 233, 110, 17, "#65eca8"),
  defaultText("systems-sensorium-label", "Systems label: Sensorium", "Sensorium:", 1540, 294, 165),
  defaultText("systems-sensorium-value", "Systems value: Sensorium", "ONLINE", 1765, 294, 110, 17, "#65eca8"),
  defaultText("systems-voltarium-label", "Systems label: Voltarium", "Voltarium:", 1540, 355, 165),
  defaultText("systems-voltarium-value", "Systems value: Voltarium", "LIMITED", 1765, 355, 110, 17, "#ffcf5c"),
  defaultText("systems-hull-value", "Systems value: Hull integrity", "Hull Integrity: 100%", 1540, 416, 245),

  defaultText("energy-label", "Energy label", "Available Energy:", 1492, 635, 190),
  defaultText("energy-value", "Energy live value", "500.0 PU", 1772, 676, 120, 17, "#e8f5ff"),
  defaultText("energy-thruster-label", "Energy label: Starboard thrusters", "Starboard Thrusters:", 1492, 748, 210),
  defaultText("energy-thruster-value", "Energy value: Starboard thrusters", "ONLINE", 1792, 748, 95, 17, "#65eca8"),

  defaultText("flight-velocity-label", "Flight label: Velocity", "Velocity:", 560, 902, 120),
  defaultText("flight-velocity-value", "Flight value: Velocity", "0.0 m/s", 560, 946, 150, 23, "#e8f5ff"),
  defaultText("flight-angular-label", "Flight label: Angular velocity", "Angular Velocity:", 850, 902, 180),
  defaultText("flight-angular-value", "Flight value: Angular velocity", "0.000 rad/s", 850, 946, 180, 23, "#e8f5ff"),
  defaultText("flight-thrust-label", "Flight label: Thrust", "Thrust:", 1185, 902, 100),
  defaultText("flight-thrust-value", "Flight value: Thrust", "0%", 1410, 946, 70, 23, "#e8f5ff")
]);

function loadoutText(id, name, text, x, y, width, fontSize = 18, color = "#b9e8ff") {
  return { id, type: "text", name, text, x, y, width, height: Math.max(24, fontSize + 8), fontSize, color };
}

function addLoadoutPanel(items, id, frame, title, titlePosition, rows, labelX, valueX, firstRowY, rowSpacing = 30) {
  items.push({ id: `${id}-frame`, type: "asset", name: `${title} frame`, file: "Rahmen.png", ...frame });
  items.push(loadoutText(`${id}-title`, `${title} title`, title, titlePosition.x, titlePosition.y, 270, 26, "#f1fbff"));
  rows.forEach(([label, value], index) => {
    const y = firstRowY + index * rowSpacing;
    items.push(loadoutText(`${id}-label-${index}`, `${title}: ${label}`, label, labelX, y, Math.max(140, valueX - labelX - 10)));
    items.push(loadoutText(`${id}-value-${index}`, `${title}: ${label} value`, value, valueX, y, 180, 19, "#f4fbff"));
  });
}

function createLoadoutDefaultLayout() {
  const items = [
    { id: "loadout-background", type: "asset", name: "Background", file: "Background.png", x: 0, y: 0, width: 1448, height: 1086, locked: true },
    loadoutText("loadout-heading", "Screen title", "SHIP SYSTEMS", 33, 35, 370, 43, "#f4fbff"),
    loadoutText("loadout-subheading", "Screen subtitle", "- EQUIP AND REVIEW YOUR SHIP", 22, 82, 470, 27, "#8ee5ff"),
    { id: "loadout-nomad", type: "asset", name: "Nomad ship", file: "Nomad-transparent.png", x: 180, y: 300, width: 1100, height: 550 }
  ];

  // The frame PNG contains transparent padding. These dimensions align its visible border with the reference.
  addLoadoutPanel(items, "booster", { x: 19, y: 52, width: 361, height: 383 }, "MAIN BOOSTER", { x: 63, y: 145 }, [
    ["Name:", "Atlas M-100"], ["Leistung:", "100 kN"], ["Ramp-up:", "10 s"], ["Max Velocity:", "100 m/s"], ["Draw:", "30 PU"]
  ], 56, 212, 193);
  addLoadoutPanel(items, "reactor", { x: 369, y: 52, width: 361, height: 383 }, "REAKTOR", { x: 413, y: 145 }, [
    ["Name:", "CORE-X125"], ["Max Output:", "125 PU"], ["Fuel Usage Max:", "7,0 U/min"], ["Ramp Up (0-100 %):", "60 s"]
  ], 406, 580, 193);
  addLoadoutPanel(items, "sensor", { x: 719, y: 52, width: 361, height: 383 }, "SENSOR", { x: 763, y: 145 }, [
    ["Name:", "ARGUS S-200"], ["Min. Reichweite:", "1.000 m"], ["Max. Reichweite:", "2.500 m"], ["Bedarf:", "20 PU"]
  ], 756, 928, 193);
  addLoadoutPanel(items, "weapon", { x: 1069, y: 41, width: 361, height: 438 }, "BUGWAFFE", { x: 1113, y: 145 }, [
    ["Name:", "PEREGRINE L-1000"], ["Schaden:", "20"], ["Reichweite:", "1.000 m"], ["Ladezeit:", "5,0 s"], ["DPS:", "4,00"], ["Schwenkfenster:", "+/- 5°"], ["Schwenkrate:", "3,33°/s"], ["Leistung:", "40 PU"]
  ], 1106, 1244, 193, 24);
  addLoadoutPanel(items, "shields", { x: 227, y: 672, width: 479, height: 408 }, "SCHILDE", { x: 282, y: 769 }, [
    ["Name:", "GUARDIAN S-20"], ["Schild-HP:", "20"], ["Aufladezeit:", "5,0 s"], ["Reboot:", "10 s"], ["Leistung:", "30 PU"]
  ], 282, 474, 811, 31);
  addLoadoutPanel(items, "computer", { x: 741, y: 672, width: 480, height: 408 }, "BOARDCOMPUTER", { x: 800, y: 769 }, [
    ["Type:", "CIVILIAN"], ["Mk:", "I"], ["Command-Intervall:", "6 Ticks"], ["Delay:", "12 Ticks"], ["Fehlertoleranz:", "8.10 Grad"], ["Schubabweichung:", "+/- 30.0 %"], ["Yaw:", "55.0 %"]
  ], 808, 1018, 811, 26);
  return items;
}

let objects = [];
let selectedId = null;
let action = null;
let snapEnabled = true;
const snapSize = 10;
let zoomFactor = 1;
const panKeys = new Set();
let panAnimationFrame = null;
const collapsedGroups = new Set();
let copiedText = null;
let textCopyIndex = 0;
// A drag updates existing DOM nodes directly. Recreating the complete preview
// and layer list is deliberately deferred until the drag has finished.

function clone(value) { return JSON.parse(JSON.stringify(value)); }
function layoutKey() {
  return currentUi === "Bridge" ? "spacesim-bridge-layout-editor-v2" : `spacesim-ui-layout-editor-v3-${currentUi}`;
}
function defaultLayout() {
  if (currentUi === "Bridge") return clone(defaultObjects);
  if (currentUi === "Loadout") return createLoadoutDefaultLayout();
  return [];
}

function migrateBridgeHeaderToShipOverview(layout) {
  if (currentUi !== "Bridge" || layout.some(item => item.id === "ship-overview")) return layout;
  const headerIndex = layout.findIndex(item => item.id === "header");
  if (headerIndex < 0) return layout;

  // The former header carried these three text elements. The replacement is a
  // self-contained ship overview, so remove the old header and its readouts.
  const obsolete = new Set(["header", "game-name", "encounter", "version"]);
  const retained = layout.filter(item => !obsolete.has(item.id) && item.parentId !== "header");
  const insertionIndex = Math.min(headerIndex, retained.length);
  retained.splice(insertionIndex, 0, ...createShipOverviewObjects());
  return retained;
}

async function loadLayout() {
  try {
    const stored = JSON.parse(localStorage.getItem(layoutKey()));
    if (Array.isArray(stored)) {
      const layout = migrateBridgeHeaderToShipOverview(stored);
      reconcileBindings(layout);
      return layout;
    }

    // The checked-in Bridge JSON is the initial source of truth. A new browser
    // profile therefore opens the exact current UI layout without a separate
    // import or reset step; browser edits continue to use local Save Layout.
    if (currentUi === "Bridge") {
      const response = await fetch(assetPath("bridge-layout.json"), { cache: "no-store" });
      if (response.ok) {
        const layout = migrateBridgeHeaderToShipOverview(await response.json());
        reconcileBindings(layout);
        return layout;
      }
    }
  }
  catch {
    // Fall through to the built-in layout if the local UI file is unavailable.
  }
  return defaultLayout();
}

function render() {
  objectsRoot.innerHTML = "";
  objects.forEach((item, index) => {
    if (item.type === "bar") normalizeBar(item);
    const node = document.createElement("div");
    node.className = `layout-object ${item.type === "text" ? "text" : item.type === "bar" ? "bar" : "asset"}${item.locked ? " locked" : ""}${item.id === selectedId ? " selected" : ""}`;
    node.dataset.id = item.id;
    node.dataset.name = item.name;
    node.style.left = `${item.x}px`;
    node.style.top = `${item.y}px`;
    node.style.width = `${item.width}px`;
    node.style.height = `${item.height}px`;
    node.style.zIndex = index + 1;
    if (item.type === "asset") {
      const image = document.createElement("img");
      image.src = assetPath(item.file);
      image.alt = item.name;
      node.append(image);
    } else if (item.type === "sprite") {
      const image = document.createElement("img");
      const scaleX = item.width / item.crop.width;
      const scaleY = item.height / item.crop.height;
      image.src = assetPath(item.file);
      image.alt = item.name;
      image.style.position = "absolute";
      image.style.width = `${1254 * scaleX}px`;
      image.style.height = `${1254 * scaleY}px`;
      image.style.left = `${-item.crop.x * scaleX}px`;
      image.style.top = `${-item.crop.y * scaleY}px`;
      node.style.overflow = "hidden";
      node.append(image);
    } else if (item.type === "bar") {
      const activeSegments = Math.round((item.fill ?? 0) * item.segments);
      for (let segment = 0; segment < item.segments; segment++) {
        const part = document.createElement("div");
        part.className = `bar-segment${segment < activeSegments ? " active" : ""}`;
        if (segment < activeSegments) part.style.background = item.color;
        part.style.left = `${segment * (item.segmentWidth + item.gap)}px`;
        part.style.width = `${item.segmentWidth}px`;
        part.style.height = `${item.segmentHeight}px`;
        node.append(part);
      }
    } else {
      node.textContent = item.text;
      node.style.color = item.color;
      node.style.fontSize = `${item.fontSize}px`;
    }
    if (item.id === selectedId && !item.locked) {
      const handle = document.createElement("div");
      handle.className = "resize-handle";
      node.append(handle);
    }
    node.addEventListener("pointerdown", pointerDown);
    objectsRoot.append(node);
  });
  renderLayerList();
  updateInspector();
}

function renderLayerList() {
  stageLayers.innerHTML = "";
  const knownIds = new Set(objects.map(item => item.id));
  [...objects].reverse().filter(item => !item.parentId || !knownIds.has(item.parentId)).forEach(item => renderLayerItem(item, stageLayers));
}

function renderLayerItem(item, target) {
  const children = objects.filter(entry => entry.parentId === item.id).reverse();
  const entry = document.createElement("div");
  entry.className = "layer-entry";
  const button = document.createElement("button");
  button.type = "button";
  button.className = `layer-button${item.id === selectedId ? " selected" : ""}`;
  button.dataset.id = item.id;
  const label = document.createElement("span");
  label.className = "layer-label";
  if (children.length > 0) {
    const toggle = document.createElement("span");
    toggle.className = "group-toggle";
    toggle.textContent = collapsedGroups.has(item.id) ? "▸" : "▾";
    toggle.addEventListener("click", event => {
      event.stopPropagation();
      if (collapsedGroups.has(item.id)) collapsedGroups.delete(item.id);
      else collapsedGroups.add(item.id);
      renderLayerList();
    });
    button.append(toggle);
  }
  label.textContent = item.name;
  button.append(label);
  if (item.locked) {
    const state = document.createElement("span");
    state.className = "locked-state";
    state.textContent = "LOCK";
    button.append(state);
  } else if (children.length > 0) {
    const state = document.createElement("span");
    state.className = "locked-state";
    state.textContent = `${children.length}`;
    button.append(state);
  }
  button.addEventListener("click", () => selectItem(item.id));
  entry.append(button);
  if (children.length > 0 && !collapsedGroups.has(item.id)) {
    const list = document.createElement("div");
    list.className = "layer-children";
    children.forEach(child => renderLayerItem(child, list));
    entry.append(list);
  }
  if (target) target.append(entry);
  return entry;
}

function isContainer(item) {
  return item?.type === "asset" && !item.locked;
}

function childrenOf(item) {
  return objects.filter(entry => entry.parentId === item.id);
}

function centerIsInside(child, parent) {
  const centerX = child.x + child.width / 2;
  const centerY = child.y + child.height / 2;
  return centerX >= parent.x && centerX <= parent.x + parent.width && centerY >= parent.y && centerY <= parent.y + parent.height;
}

function isAncestor(candidate, item) {
  let current = item;
  while (current?.parentId) {
    if (current.parentId === candidate.id) return true;
    current = objects.find(entry => entry.id === current.parentId);
  }
  return false;
}

function captureRelative(child, parent) {
  child.relativeX = (child.x - parent.x) / parent.width;
  child.relativeY = (child.y - parent.y) / parent.height;
  child.relativeWidth = child.width / parent.width;
  child.relativeHeight = child.height / parent.height;
  if (child.type === "text") child.relativeFontSize = child.fontSize / parent.height;
}

function applyRelative(child, parent) {
  child.x = Math.round(parent.x + child.relativeX * parent.width);
  child.y = Math.round(parent.y + child.relativeY * parent.height);
  child.width = Math.max(10, Math.round(child.relativeWidth * parent.width));
  child.height = Math.max(10, Math.round(child.relativeHeight * parent.height));
  if (child.type === "text" && Number.isFinite(child.relativeFontSize)) {
    child.fontSize = Math.max(8, Math.round(child.relativeFontSize * parent.height));
  }
  if (child.type === "bar") {
    child.segmentWidth = (child.width - child.gap * (child.segments - 1)) / child.segments;
    child.segmentHeight = child.height;
    normalizeBar(child);
  }
  syncBoundChildren(child);
}

function syncBoundChildren(parent) {
  childrenOf(parent).forEach(child => applyRelative(child, parent));
}

function geometryChanged(item, syncContents = false) {
  const parent = objects.find(entry => entry.id === item.parentId);
  if (parent) captureRelative(item, parent);
  if (syncContents) syncBoundChildren(item);
}

function reconcileBindings(layout = objects) {
  const byId = new Map(layout.map(item => [item.id, item]));
  layout.forEach(item => {
    const parent = byId.get(item.parentId);
    if (!parent) {
      delete item.parentId;
      return;
    }
    if (![item.relativeX, item.relativeY, item.relativeWidth, item.relativeHeight].every(Number.isFinite)) {
      item.relativeX = (item.x - parent.x) / parent.width;
      item.relativeY = (item.y - parent.y) / parent.height;
      item.relativeWidth = item.width / parent.width;
      item.relativeHeight = item.height / parent.height;
      if (item.type === "text") item.relativeFontSize = item.fontSize / parent.height;
    }
  });
}

function bindContent(parent) {
  const candidates = objects.filter(child =>
    child !== parent && !child.locked && !isAncestor(child, parent) && centerIsInside(child, parent));
  candidates.forEach(child => {
    child.parentId = parent.id;
    captureRelative(child, parent);
  });
  collapsedGroups.delete(parent.id);
  renderLayerList();
  updateInspector();
}

function unbindContent(parent) {
  childrenOf(parent).forEach(child => {
    delete child.parentId;
    delete child.relativeX;
    delete child.relativeY;
    delete child.relativeWidth;
    delete child.relativeHeight;
    delete child.relativeFontSize;
  });
  renderLayerList();
  updateInspector();
}

function selected() { return objects.find(item => item.id === selectedId); }

function addResizeHandle(node, item) {
  if (!node || item.locked || node.querySelector(".resize-handle")) return;
  const handle = document.createElement("div");
  handle.className = "resize-handle";
  node.append(handle);
}

function selectItem(id) {
  if (selectedId === id) return;

  const previousId = selectedId;
  selectedId = id;
  const previousNode = previousId ? nodeFor({ id: previousId }) : null;
  const currentItem = selected();
  const currentNode = currentItem ? nodeFor(currentItem) : null;

  if (previousNode) {
    previousNode.classList.remove("selected");
    previousNode.querySelector(".resize-handle")?.remove();
  }
  if (currentNode) {
    currentNode.classList.add("selected");
    addResizeHandle(currentNode, currentItem);
  }

  if (previousId) stageLayers.querySelector(`[data-id="${CSS.escape(previousId)}"]`)?.classList.remove("selected");
  if (id) stageLayers.querySelector(`[data-id="${CSS.escape(id)}"]`)?.classList.add("selected");
  updateInspector();
}

function pointerDown(event) {
  const item = objects.find(entry => entry.id === event.currentTarget.dataset.id);
  selectItem(item.id);
  if (!item.locked) {
    const point = stagePoint(event);
    action = event.target.classList.contains("resize-handle")
      ? { type: "resize", id: item.id, point, width: item.width, height: item.height, dirty: false }
      : { type: "move", id: item.id, point, x: item.x, y: item.y, dirty: false };
    event.currentTarget.setPointerCapture(event.pointerId);
    action.node = event.currentTarget;
  }
}

function nodeFor(item) {
  return objectsRoot.querySelector(`[data-id="${CSS.escape(item.id)}"]`);
}

function rebuildBarNode(node, item) {
  node.querySelectorAll(".bar-segment").forEach(segment => segment.remove());
  const activeSegments = Math.round((item.fill ?? 0) * item.segments);
  for (let segment = 0; segment < item.segments; segment++) {
    const part = document.createElement("div");
    part.className = `bar-segment${segment < activeSegments ? " active" : ""}`;
    if (segment < activeSegments) part.style.background = item.color;
    part.style.left = `${segment * (item.segmentWidth + item.gap)}px`;
    part.style.width = `${item.segmentWidth}px`;
    part.style.height = `${item.segmentHeight}px`;
    node.append(part);
  }
  if (item.id === selectedId && !item.locked && !node.querySelector(".resize-handle")) {
    const handle = document.createElement("div");
    handle.className = "resize-handle";
    node.append(handle);
  }
}

function updateRenderedItem(item, renderedNode = null) {
  const node = renderedNode ?? nodeFor(item);
  if (node) {
    node.dataset.name = item.name;
    node.style.left = `${item.x}px`;
    node.style.top = `${item.y}px`;
    node.style.width = `${item.width}px`;
    node.style.height = `${item.height}px`;
    if (item.type === "text") {
      if (node.firstChild?.nodeType === Node.TEXT_NODE) node.firstChild.nodeValue = item.text;
      node.style.color = item.color;
      node.style.fontSize = `${item.fontSize}px`;
    }
    if (item.type === "sprite") {
      const image = node.querySelector("img");
      if (image) {
        const scaleX = item.width / item.crop.width;
        const scaleY = item.height / item.crop.height;
        image.style.width = `${1254 * scaleX}px`;
        image.style.height = `${1254 * scaleY}px`;
        image.style.left = `${-item.crop.x * scaleX}px`;
        image.style.top = `${-item.crop.y * scaleY}px`;
      }
    }
    if (item.type === "bar") rebuildBarNode(node, item);
  }
}

function updateLayerLabel(item) {
  const button = stageLayers.querySelector(`[data-id="${CSS.escape(item.id)}"]`);
  if (button) button.querySelector(".layer-label").textContent = item.name;
}

function updateLockState(item) {
  const node = nodeFor(item);
  if (!node) return;
  node.classList.toggle("locked", !!item.locked);
  if (item.locked) node.querySelector(".resize-handle")?.remove();
  else if (item.id === selectedId) addResizeHandle(node, item);
  renderLayerList();
}

function updateRenderedTree(item, renderedNode = null) {
  updateRenderedItem(item, renderedNode);
  childrenOf(item).forEach(child => updateRenderedTree(child));
}

function finishInteraction() {
  const changed = action?.dirty;
  action = null;
  if (changed) updateInspector();
}

function stagePoint(event) {
  const rect = stage.getBoundingClientRect();
  return { x: (event.clientX - rect.left) * canvasWidth / rect.width, y: (event.clientY - rect.top) * canvasHeight / rect.height };
}

function snap(value) {
  return snapEnabled ? Math.round(value / snapSize) * snapSize : value;
}

window.addEventListener("pointermove", event => {
  if (!action) return;
  const item = objects.find(entry => entry.id === action.id);
  const point = stagePoint(event);
  if (action.type === "move") {
    item.x = snap(Math.round(action.x + point.x - action.point.x));
    item.y = snap(Math.round(action.y + point.y - action.point.y));
  } else {
    const width = Math.max(10, snap(Math.round(action.width + point.x - action.point.x)));
    const height = Math.max(10, snap(Math.round(action.height + point.y - action.point.y)));
    if (item.type === "bar") {
      item.segmentWidth = (width - item.gap * (item.segments - 1)) / item.segments;
      item.segmentHeight = height;
      normalizeBar(item);
    } else {
      item.width = width;
      item.height = height;
    }
  }
  // Keep the data model and bound children current, then update only the
  // existing nodes affected by this drag. No canvas/list rebuild happens here.
  geometryChanged(item, true);
  action.dirty = true;
  updateRenderedTree(item, action.node);
});
window.addEventListener("pointerup", () => { if (action) finishInteraction(); });
window.addEventListener("pointercancel", () => { if (action) finishInteraction(); });

function updateInspector() {
  const item = selected();
  emptyInspector.hidden = !!item;
  form.hidden = !item;
  if (!item) return;
  fields.name.value = item.name;
  fields.x.value = item.x;
  fields.y.value = item.y;
  fields.width.value = item.width;
  fields.height.value = item.height;
  fields.lock.checked = !!item.locked;
  textFields.hidden = item.type !== "text";
  barFields.hidden = item.type !== "bar";
  bindingFields.hidden = !isContainer(item);
  if (isContainer(item)) {
    const count = childrenOf(item).length;
    bindingStatus.textContent = count === 0 ? "Noch keine Inhalte gebunden." : `${count} Inhalt${count === 1 ? "" : "e"} gebunden.`;
    document.querySelector("#unbind-content").disabled = count === 0;
  }
  if (item.type === "text") {
    fields.text.value = item.text;
    fields.fontSize.value = item.fontSize;
    fields.color.value = item.color;
  }
  if (item.type === "bar") {
    normalizeBar(item);
    fields.fill.value = String(Math.round(item.fill * 100));
    fields.segments.value = item.segments;
    fields.gap.value = item.gap;
    fields.segmentWidth.value = item.segmentWidth;
    fields.segmentHeight.value = item.segmentHeight;
    fields.barColor.value = item.color;
  }
}

form.addEventListener("input", event => {
  const item = selected();
  if (!item) return;
  const id = event.target.id;
  const map = { "field-name": "name", "field-x": "x", "field-y": "y", "field-width": "width", "field-height": "height", "field-text": "text", "field-font-size": "fontSize", "field-color": "color" };
  if (id === "field-lock") item.locked = event.target.checked;
  else if (id === "field-fill" && item.type === "bar") item.fill = Math.max(0, Math.min(1, Number(event.target.value) / 100));
  else if (id === "field-segments" && item.type === "bar") item.segments = Number(event.target.value);
  else if (id === "field-gap" && item.type === "bar") item.gap = Number(event.target.value);
  else if (id === "field-segment-width" && item.type === "bar") item.segmentWidth = Number(event.target.value);
  else if (id === "field-segment-height" && item.type === "bar") item.segmentHeight = Number(event.target.value);
  else if (id === "field-bar-color" && item.type === "bar") item.color = event.target.value;
  else if (map[id]) {
    const property = map[id];
    item[property] = ["x", "y", "width", "height", "fontSize"].includes(property) ? Number(event.target.value) : event.target.value;
    if (item.type === "bar" && property === "width") item.segmentWidth = (item.width - item.gap * (item.segments - 1)) / item.segments;
    if (item.type === "bar" && property === "height") item.segmentHeight = item.height;
  }
  if (item.type === "bar") normalizeBar(item);
  geometryChanged(item, true);
  updateRenderedTree(item);
  if (id === "field-name") updateLayerLabel(item);
  if (id === "field-lock") updateLockState(item);
});

function normalizeBar(item) {
  item.segments = Math.max(1, Math.round(Number(item.segments) || 1));
  item.fill = Math.max(0, Math.min(1, Number(item.fill) || 0));
  item.gap = Math.max(0, Number(item.gap) || 3);
  item.segmentWidth = Math.max(1, Number(item.segmentWidth) || (item.width - item.gap * (item.segments - 1)) / item.segments);
  item.segmentHeight = Math.max(1, Number(item.segmentHeight) || item.height);
  item.width = item.segmentWidth * item.segments + item.gap * (item.segments - 1);
  item.height = item.segmentHeight;
}

window.addEventListener("keydown", event => {
  const item = selected();
  if (!item || item.locked || document.activeElement.tagName === "INPUT") return;
  const delta = event.shiftKey ? (snapEnabled ? 50 : 10) : (snapEnabled ? snapSize : 1);
  const movement = { ArrowLeft: [-delta, 0], ArrowRight: [delta, 0], ArrowUp: [0, -delta], ArrowDown: [0, delta] }[event.key];
  if (movement) {
    item.x += movement[0];
    item.y += movement[1];
    geometryChanged(item, true);
    updateRenderedTree(item);
    fields.x.value = item.x;
    fields.y.value = item.y;
    event.preventDefault();
  }
  if (event.key === "Delete") {
    unbindContent(item);
    objects = objects.filter(entry => entry.id !== item.id);
    selectedId = null;
    render();
  }
});

function panViewport() {
  panAnimationFrame = null;
  const step = panKeys.has("ShiftLeft") || panKeys.has("ShiftRight") ? 28 : 10;
  if (panKeys.has("KeyW")) viewport.scrollTop -= step;
  if (panKeys.has("KeyS")) viewport.scrollTop += step;
  if (panKeys.has("KeyA")) viewport.scrollLeft -= step;
  if (panKeys.has("KeyD")) viewport.scrollLeft += step;
  if (panKeys.size > 0) panAnimationFrame = requestAnimationFrame(panViewport);
}

window.addEventListener("keydown", event => {
  const focused = document.activeElement;
  const isEditingText = focused.matches("textarea, select, input:not([type='range']):not([type='color'])");
  if (isEditingText) return;
  if (!["KeyW", "KeyA", "KeyS", "KeyD", "ShiftLeft", "ShiftRight"].includes(event.code)) return;
  panKeys.add(event.code);
  event.preventDefault();
  if (!panAnimationFrame) panAnimationFrame = requestAnimationFrame(panViewport);
});

window.addEventListener("keyup", event => {
  panKeys.delete(event.code);
});

window.addEventListener("blur", () => {
  panKeys.clear();
  if (action) finishInteraction();
});

window.addEventListener("keydown", event => {
  if (!(event.ctrlKey || event.metaKey)) return;
  const focused = document.activeElement;
  if (focused.matches("input, textarea, select")) return;
  if (event.code === "KeyC" && copySelectedText()) event.preventDefault();
  if (event.code === "KeyV" && pasteCopiedText()) event.preventDefault();
});

function addAsset([name, file, x, y, width, height, crop]) {
  const id = `asset-${Date.now()}`;
  objects.push({ id, type: crop ? "sprite" : "asset", name, file, x, y, width, height, ...(crop ? { crop } : {}) });
  selectedId = id;
  render();
}

function addText() {
  const id = `text-${Date.now()}`;
  objects.push({ id, type: "text", name: "New text", text: "NEW TEXT", x: Math.round(canvasWidth * .42), y: Math.round(canvasHeight * .46), width: 260, height: 44, fontSize: 30, color: "#8bdcff" });
  selectedId = id;
  render();
}

function copySelectedText() {
  const item = selected();
  if (!item || item.type !== "text") return false;
  copiedText = clone(item);
  return true;
}

function pasteCopiedText() {
  if (!copiedText) return false;
  const item = clone(copiedText);
  item.id = `text-${Date.now()}-${++textCopyIndex}`;
  item.name = `${item.name} copy`;
  item.x += 20;
  item.y += 20;
  // A duplicate starts as a free, editable element rather than inheriting the
  // original's frame binding.
  delete item.parentId;
  delete item.relativeX;
  delete item.relativeY;
  delete item.relativeWidth;
  delete item.relativeHeight;
  delete item.relativeFontSize;
  delete item.locked;
  objects.push(item);
  selectedId = item.id;
  render();
  return true;
}

function openAddElementDialog() {
  assetDialog.showModal();
  refreshAssetCatalog();
}

function defaultAssetForFile(file) {
  if (file === currentReference) return ["Reference image", file, 0, 0, canvasWidth, canvasHeight];
  if (/^(background|rahmen|frame)/i.test(file)) return [file.replace(/\.[^.]+$/, ""), file, 0, 0, canvasWidth, canvasHeight];
  if (/nomad|ship/i.test(file)) return [file.replace(/\.[^.]+$/, ""), file, Math.round(canvasWidth * .3), Math.round(canvasHeight * .3), Math.round(canvasWidth * .4), Math.round(canvasHeight * .2)];
  const known = assets.find(asset => asset[1] === file);
  return known ?? [`Neue Datei: ${file}`, file, Math.round(canvasWidth * .4), Math.round(canvasHeight * .35), 280, 140];
}

function renderAssetCatalog(files) {
  assetDialogList.innerHTML = "";
  [...new Set(files)].sort((left, right) => left.localeCompare(right, "de")).forEach(file => {
    const asset = defaultAssetForFile(file);
    const button = document.createElement("button");
    button.type = "button";
    button.className = "asset-button";
    button.innerHTML = `<span>${asset[0]}</span><b>+</b>`;
    button.title = file;
    button.addEventListener("click", () => {
      addAsset(asset);
      assetDialog.close();
    });
    assetDialogList.append(button);
  });
}

async function refreshAssetCatalog() {
  assetDialogStatus.textContent = `Durchsuche UI/${currentUi} ...`;
  try {
    const response = await fetch(new URL(`../../api/ui-assets?ui=${encodeURIComponent(currentUi)}`, window.location.href), { cache: "no-store" });
    if (!response.ok) throw new Error("Asset API unavailable");
    const catalog = await response.json();
    if (!Array.isArray(catalog.files)) throw new Error("Invalid asset response");
    currentFiles = catalog.files;
    renderAssetCatalog(currentFiles);
    assetDialogStatus.textContent = `${currentFiles.length} Dateien aus UI/${currentUi} - automatisch aktualisiert`;
  } catch {
    renderAssetCatalog(currentFiles.length > 0 ? currentFiles : assets.map(asset => asset[1]));
    assetDialogStatus.textContent = "Lokaler Server nicht aktiv - zeige bekannten Asset-Katalog.";
  }
}

function addMissingGameWidgets() {
  const existingIds = new Set(objects.map(item => item.id));
  const additions = gameWidgets.filter(item => !existingIds.has(item.id)).map(clone);
  objects.push(...additions);
  return additions;
}
document.querySelector("#dialog-add-game-widgets").addEventListener("click", () => {
  if (currentUi !== "Bridge") return;
  const additions = addMissingGameWidgets();
  selectedId = additions.at(-1)?.id ?? selectedId;
  assetDialog.close();
  render();
});
document.querySelector("#dialog-add-text").addEventListener("click", () => {
  addText();
  assetDialog.close();
});
document.querySelector("#add-element").addEventListener("click", openAddElementDialog);
document.querySelector("#add-element-side").addEventListener("click", openAddElementDialog);
document.querySelector("#bind-content").addEventListener("click", () => {
  const item = selected();
  if (isContainer(item)) bindContent(item);
});
document.querySelector("#unbind-content").addEventListener("click", () => {
  const item = selected();
  if (isContainer(item)) unbindContent(item);
});
document.querySelector("#import-layout").addEventListener("click", () => layoutFile.click());
layoutFile.addEventListener("change", async event => {
  const [file] = event.target.files;
  if (!file) return;
  try {
    const imported = JSON.parse(await file.text());
    if (!Array.isArray(imported)) throw new Error("Layout is not an array.");
    objects = imported;
    reconcileBindings();
    const additions = currentUi === "Bridge" ? addMissingGameWidgets() : [];
    selectedId = additions.at(-1)?.id ?? null;
    render();
  } catch {
    alert("Die JSON-Datei konnte nicht als UI-Layout gelesen werden.");
  } finally {
    layoutFile.value = "";
  }
});
document.querySelector("#reference-toggle").addEventListener("click", event => {
  reference.classList.toggle("hidden");
  event.currentTarget.textContent = reference.classList.contains("hidden") ? "Reference: Off" : "Reference: On";
});
document.querySelector("#grid-toggle").addEventListener("click", event => {
  stage.classList.toggle("show-grid");
  event.currentTarget.textContent = stage.classList.contains("show-grid") ? "Grid: On" : "Grid: Off";
});
document.querySelector("#snap-toggle").addEventListener("click", event => {
  snapEnabled = !snapEnabled;
  event.currentTarget.textContent = snapEnabled ? "Snap: 10 px" : "Snap: Off";
});
const zoomControl = document.querySelector("#zoom-control");
const zoomValue = document.querySelector("#zoom-value");
function setZoom(value) {
  zoomFactor = Number(value) / 100;
  zoomControl.value = String(value);
  zoomValue.textContent = `${value}%`;
  resizeStage();
}
zoomControl.addEventListener("input", event => setZoom(event.target.value));
document.querySelector("#zoom-fit").addEventListener("click", () => setZoom(100));
document.querySelector("#bring-front").addEventListener("click", () => {
  const item = selected();
  if (!item) return;
  objects = objects.filter(entry => entry !== item);
  objects.push(item);
  render();
});
document.querySelector("#delete-selected").addEventListener("click", () => {
  const item = selected();
  if (!item || item.locked) return;
  unbindContent(item);
  objects = objects.filter(entry => entry !== item);
  selectedId = null;
  render();
});
document.querySelector("#save-layout").addEventListener("click", () => localStorage.setItem(layoutKey(), JSON.stringify(objects)));
document.querySelector("#reset-layout").addEventListener("click", () => { objects = defaultLayout(); selectedId = null; render(); });
document.querySelector("#export-layout").addEventListener("click", () => {
  const blob = new Blob([JSON.stringify(objects, null, 2)], { type: "application/json" });
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = `${currentUi.toLowerCase()}-layout.json`;
  link.click();
  URL.revokeObjectURL(url);
});

function resizeStage() {
  const availableWidth = viewport.clientWidth - 36;
  const availableHeight = viewport.clientHeight - 36;
  const fitScale = Math.min(availableWidth / canvasWidth, availableHeight / canvasHeight, 1);
  const scale = fitScale * zoomFactor;
  stage.style.setProperty("--scale", scale);
  stageWrap.style.width = `${canvasWidth * scale}px`;
  stageWrap.style.height = `${canvasHeight * scale}px`;
  stageWrap.style.marginLeft = `${Math.max(0, (availableWidth - canvasWidth * scale) / 2)}px`;
  stageWrap.style.marginTop = `${Math.max(0, (availableHeight - canvasHeight * scale) / 2)}px`;
}

function setCanvasSize(width, height) {
  canvasWidth = Math.max(1, Math.round(width));
  canvasHeight = Math.max(1, Math.round(height));
  stage.style.setProperty("--stage-width", `${canvasWidth}px`);
  stage.style.setProperty("--stage-height", `${canvasHeight}px`);
  canvasSize.textContent = `${canvasWidth} x ${canvasHeight}`;
  resizeStage();
}

function configureReference(file) {
  currentReference = file;
  if (!file) {
    reference.removeAttribute("src");
    reference.classList.add("hidden");
    return;
  }

  reference.classList.remove("hidden");
  reference.src = assetPath(file);
}

async function loadUiCatalog(name) {
  const response = await fetch(new URL(`../../api/ui-assets?ui=${encodeURIComponent(name)}`, window.location.href), { cache: "no-store" });
  if (!response.ok) throw new Error("UI folder unavailable");
  const catalog = await response.json();
  if (!Array.isArray(catalog.files)) throw new Error("Invalid UI catalog");
  return catalog;
}

async function selectUi(name) {
  currentUi = name;
  localStorage.setItem("spacesim-ui-layout-editor-selected", currentUi);
  uiFolder.value = currentUi;
  document.title = `SpaceSim ${currentUi} UI Layout Editor`;
  gameWidgetsButton.hidden = currentUi !== "Bridge";
  try {
    const catalog = await loadUiCatalog(currentUi);
    currentFiles = catalog.files;
    configureReference(catalog.reference);
  } catch {
    currentFiles = currentUi === "Bridge" ? assets.map(asset => asset[1]) : [];
    configureReference(null);
  }
  objects = await loadLayout();
  selectedId = null;
  render();
}

async function initializeEditor() {
  let folders = ["Bridge"];
  try {
    const response = await fetch(new URL("../../api/ui-folders", window.location.href), { cache: "no-store" });
    const value = await response.json();
    if (Array.isArray(value) && value.length > 0) folders = value;
  } catch {
    // The Bridge editor can still open from a static file with its known assets.
  }
  uiFolder.innerHTML = "";
  folders.forEach(folder => {
    const option = document.createElement("option");
    option.value = folder;
    option.textContent = folder;
    uiFolder.append(option);
  });
  const requested = new URLSearchParams(window.location.search).get("ui");
  const saved = localStorage.getItem("spacesim-ui-layout-editor-selected");
  const initial = [requested, saved, "Bridge"].find(folder => folder && folders.includes(folder)) ?? folders[0];
  await selectUi(initial);
}

uiFolder.addEventListener("change", event => selectUi(event.target.value));
new ResizeObserver(resizeStage).observe(viewport);
setCanvasSize(1920, 1080);
initializeEditor();
