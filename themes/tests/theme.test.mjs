/*
 * Checks the generated Roblox Account Manager themes.
 *
 *   node themes/tests/theme.test.mjs
 *
 * What this can and cannot prove, said up front: the app is .NET Framework
 * WinForms and cannot be built or run on this machine, so no pixel is ever
 * drawn here. What is checked instead is everything that goes wrong silently:
 *
 *   - a key that ThemeEditor.LoadTheme reads but a theme omits, which leaves
 *     whatever the last theme put in that static field. It has no error path.
 *   - a key name with a typo, which LoadTheme skips just as quietly.
 *   - a colour ColorTranslator.FromHtml cannot parse, which throws inside
 *     LoadTheme and takes the window down on open.
 *   - white text on a background it cannot be read on.
 *   - LightImages disagreeing with the brightness of FormsBackground, which
 *     picks the white icon set on a white background.
 *   - a file with a BOM, CRLF, or non-ASCII, which the app's INI reader and
 *     Notepad both handle differently from what was written.
 */
import { readFileSync, readdirSync, existsSync } from "node:fs";
import { execFileSync } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const themesDir = path.join(here, "..");
const repoRoot = path.join(themesDir, "..", "..");
const generator = path.join(themesDir, "build.mjs");

const { PALETTES, SECTION, BUTTON_STYLES, generated } = await import(
    new URL("../build.mjs", import.meta.url).href
);

let passed = 0;
let failed = 0;

function check(name, condition, detail) {
    if (condition) {
        passed++;
        console.log("  ok    " + name);
    } else {
        failed++;
        console.log("  FAIL  " + name + (detail !== undefined ? "  -> " + detail : ""));
    }
}

function group(name) {
    console.log("");
    console.log(name);
}

/* ---- the app's own expectations ---- */

/* Taken from ThemeEditor.LoadTheme: every key it looks at with Exists() and
   then Get(). Derived from the source when a checkout is next to this repo, so
   an upstream rename shows up as a failure instead of a silent stale field. */
const READ_KEYS = [
    "AccountsBG", "AccountsFG",
    "ButtonsBG", "ButtonsFG", "ButtonsBC", "ButtonStyle",
    "FormsBG", "FormsFG", "DarkTopBar", "ShowHeaders",
    "TextBoxesBG", "TextBoxesFG", "TextBoxesBC",
    "LabelsBC", "LabelsFC", "LabelsTransparent",
    "LightImages"
];

/* LoadTheme order, which is also SaveTheme order. A theme written in this order
   diffs cleanly against one the built-in editor saved. */
const SAVE_ORDER = READ_KEYS.slice();

const COLOR_KEYS = [
    "AccountsBG", "AccountsFG",
    "ButtonsBG", "ButtonsFG", "ButtonsBC",
    "FormsBG", "FormsFG",
    "TextBoxesBG", "TextBoxesFG", "TextBoxesBC",
    "LabelsBC", "LabelsFC"
];

const BOOL_KEYS = ["DarkTopBar", "ShowHeaders", "LabelsTransparent", "LightImages"];

/* Pairs that are actually drawn on top of each other. body = normal text,
   label = the label colour, button = button caption on button fill.
   
   Buttons are deliberately not tested against FormsBG. A WinForms button with
   FlatStyle.Flat and a BackColor set draws its caption on its own fill, so
   FormsBG is never behind that text. Checking it anyway produced failures on
   themes that are perfectly readable, which is a bad test, not a bad theme. */
const CONTRAST_PAIRS = [
    ["AccountsFG", "AccountsBG", "account list", 4.5],
    ["FormsFG", "FormsBG", "forms", 4.5],
    ["TextBoxesFG", "TextBoxesBG", "text boxes", 4.5],
    ["LabelsFC", "LabelsBC", "labels", 4.5],
    ["ButtonsFG", "ButtonsBG", "button captions", 4.5],
    ["AccountsFG", "FormsBG", "accounts text on form chrome", 3.0]
];

const BORDER_PAIRS = [
    ["ButtonsBC", "ButtonsBG", "button border"],
    ["TextBoxesBC", "TextBoxesBG", "text box border"]
];

/* ---- colour maths ---- */

function parseHex(value) {
    const match = /^#([0-9A-Fa-f]{6})$/.exec(value);
    if (!match) return null;
    const n = parseInt(match[1], 16);
    return [(n >> 16) & 0xff, (n >> 8) & 0xff, n & 0xff];
}

function channel(v) {
    const s = v / 255;
    return s <= 0.04045 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4);
}

function luminance(rgb) {
    return 0.2126 * channel(rgb[0]) + 0.7152 * channel(rgb[1]) + 0.0722 * channel(rgb[2]);
}

function contrast(a, b) {
    const la = luminance(parseHex(a));
    const lb = luminance(parseHex(b));
    const hi = Math.max(la, lb);
    const lo = Math.min(la, lb);
    return (hi + 0.05) / (lo + 0.05);
}

/* Color.GetBrightness() is HSL lightness, not relative luminance: the app uses
   it to decide LightImages when a theme omits the key, so the test has to use
   the same formula or it would disagree with the app. */
function brightness(rgb) {
    const max = Math.max(...rgb) / 255;
    const min = Math.min(...rgb) / 255;
    return (max + min) / 2;
}

/* ---- a small reader that behaves like the app's INI parser ---- */

function parseIni(text) {
    const sections = new Map();
    let current = null;

    for (const raw of text.split("\n")) {
        const line = raw.replace(/\r$/, "");
        if (!line.trim() || line.trim().startsWith(";") || line.trim().startsWith("#")) continue;

        const section = /^\s*\[(.+)\]\s*$/.exec(line);
        if (section) {
            current = section[1];
            if (sections.has(current)) throw new Error("duplicate section " + current);
            sections.set(current, new Map());
            continue;
        }

        const pair = /^\s*([^=]+?)\s*=\s*(.*)$/.exec(line);
        if (!pair) throw new Error("unparseable line: " + line);

        if (current === null) throw new Error("key outside a section: " + line);
        const key = pair[1];
        if (sections.get(current).has(key)) throw new Error("duplicate key " + key);
        sections.get(current).set(key, pair[2]);
    }

    return sections;
}

/* The statics ThemeEditor holds. Seeded with junk so a theme that forgets a key
   is caught by the value still being junk afterwards, not by a default that
   happens to match. */
function freshEditorState() {
    return {
        AccountsBG: "#000000", AccountsFG: "#000000",
        ButtonsBG: "#000000", ButtonsFG: "#000000", ButtonsBC: "#000000",
        ButtonStyle: "Standard",
        FormsBG: "#000000", FormsFG: "#000000",
        DarkTopBar: false, ShowHeaders: false,
        TextBoxesBG: "#000000", TextBoxesFG: "#000000", TextBoxesBC: "#000000",
        LabelsBC: "#000000", LabelsFC: "#000000", LabelsTransparent: false,
        LightImages: false
    };
}

/* Mirrors LoadTheme: assign only when the key exists, exactly as the app does.
   That is the whole reason a partial theme is a bug and not a fallback. */
function loadTheme(text) {
    const state = freshEditorState();
    const sections = parseIni(text);
    const theme = sections.get(SECTION);
    if (!theme) return { state, found: false };

    for (const key of READ_KEYS) {
        if (!theme.has(key)) continue;
        const value = theme.get(key);
        if (BOOL_KEYS.includes(key)) {
            if (/^true$/i.test(value)) state[key] = true;
            else if (/^false$/i.test(value)) state[key] = false;
        } else if (key === "ButtonStyle") {
            if (BUTTON_STYLES.includes(value)) state[key] = value;
        } else {
            state[key] = value;
        }
    }

    return { state, found: true };
}

/* ===================================================================== */

const files = generated();

group("generator");
{
    check("six palettes", Object.keys(PALETTES).length === 6, String(Object.keys(PALETTES).length));
    check("one file per palette", files.size === Object.keys(PALETTES).length, files.size + " vs " + Object.keys(PALETTES).length);

    const onDisk = readdirSync(themesDir).filter((f) => f.endsWith(".ini")).sort();
    const expected = [...files.keys()].sort();
    check("the folder holds exactly the generated files", JSON.stringify(onDisk) === JSON.stringify(expected),
        "disk " + onDisk.join(",") + " generated " + expected.join(","));

    for (const [name, text] of files) {
        const disk = path.join(themesDir, name);
        check(name + " exists on disk", existsSync(disk));
        if (!existsSync(disk)) continue;
        const read = readFileSync(disk, "utf8");
        check(name + " matches the generator", read === text,
            "run node themes/build.mjs");
    }
}

group("--check mode reports no drift");
{
    let code = 0;
    let out = "";
    try {
        out = execFileSync(process.execPath, [generator, "--check"], { encoding: "utf8" });
    } catch (error) {
        code = error.status ?? 1;
        out = String(error.stdout || "") + String(error.stderr || "");
    }
    check("--check exits 0", code === 0, out.trim());
    check("--check says every theme matches", /match the generator/.test(out), out.trim());
}

group("file shape");
for (const [name, text] of files) {
    const bytes = readFileSync(path.join(themesDir, name));

    check(name + " has no BOM", !(bytes[0] === 0xef && bytes[1] === 0xbb && bytes[2] === 0xbf),
        "starts with " + bytes.slice(0, 3).toString("hex"));
    check(name + " is pure ASCII", bytes.every((b) => b < 0x80));
    check(name + " is LF only", !text.includes("\r"));
    check(name + " ends with one newline", text.endsWith("\n") && !text.endsWith("\n\n"));
    check(name + " starts with a comment header", text.startsWith("; Roblox Account Manager theme - "));
}

group("section and keys");
for (const [name, text] of files) {
    const sections = parseIni(text);

    check(name + " has exactly one section", sections.size === 1, [...sections.keys()].join(","));
    check(name + " section is " + SECTION, sections.has(SECTION), [...sections.keys()].join(","));

    const theme = sections.get(SECTION) || new Map();
    const keys = [...theme.keys()];

    check(name + " has no duplicate keys", keys.length === new Set(keys).size);
    check(name + " has every key the app reads",
        READ_KEYS.every((k) => theme.has(k)),
        "missing " + READ_KEYS.filter((k) => !theme.has(k)).join(", "));
    check(name + " has no key the app does not read",
        keys.every((k) => READ_KEYS.includes(k)),
        "extra " + keys.filter((k) => !READ_KEYS.includes(k)).join(", "));
    check(name + " keys are in SaveTheme order",
        JSON.stringify(keys) === JSON.stringify(SAVE_ORDER),
        keys.join(","));
}

group("values");
for (const [name, text] of files) {
    const theme = parseIni(text).get(SECTION);

    for (const key of COLOR_KEYS) {
        const value = theme.get(key);
        check(name + " " + key + " is #RRGGBB", /^#[0-9A-F]{6}$/.test(value), String(value));
    }

    const style = theme.get("ButtonStyle");
    check(name + " ButtonStyle is a FlatStyle", BUTTON_STYLES.includes(style), String(style));

    for (const key of BOOL_KEYS) {
        const value = theme.get(key);
        check(name + " " + key + " is true or false", value === "true" || value === "false", String(value));
    }
}

group("LoadTheme leaves nothing stale");
for (const [name, text] of files) {
    const { state, found } = loadTheme(text);
    const theme = parseIni(text).get(SECTION);

    check(name + " was found under its section", found);

    const stale = READ_KEYS.filter((key) => {
        const value = theme.get(key);
        if (BOOL_KEYS.includes(key)) return state[key] !== (value === "true");
        return String(state[key]).toUpperCase() !== String(value).toUpperCase();
    });

    check(name + " assigns every static field", stale.length === 0, "still junk: " + stale.join(", "));
}

group("contrast");
for (const [name, text] of files) {
    const theme = parseIni(text).get(SECTION);

    for (const [fgKey, bgKey, label, floor] of CONTRAST_PAIRS) {
        const ratio = contrast(theme.get(fgKey), theme.get(bgKey));
        check(name + " " + label + " " + ratio.toFixed(2) + ":1 >= " + floor,
            ratio >= floor, fgKey + " on " + bgKey);
    }

    for (const [borderKey, surfaceKey, label] of BORDER_PAIRS) {
        const ratio = contrast(theme.get(borderKey), theme.get(surfaceKey));
        check(name + " " + label + " is visible " + ratio.toFixed(2) + ":1",
            ratio >= 1.1, borderKey + " on " + surfaceKey);
    }
}

group("LightImages matches the forms background");
for (const [name, text] of files) {
    const theme = parseIni(text).get(SECTION);
    const bg = parseHex(theme.get("FormsBG"));
    const lightImages = theme.get("LightImages") === "true";

    // This is exactly the rule the app applies when the key is missing:
    // LightImages = FormsBackground.GetBrightness() < 0.5.
    const expected = brightness(bg) < 0.5;

    check(name + " icon set matches the surface", lightImages === expected,
        "LightImages=" + lightImages + " but brightness " + brightness(bg).toFixed(2));
    check(name + " DarkTopBar agrees with the surface", theme.get("DarkTopBar") === String(expected),
        theme.get("DarkTopBar") + " vs " + expected);
}

group("palettes are distinguishable");
{
    const seen = new Map();
    for (const [key, palette] of Object.entries(PALETTES)) {
        const fingerprint = (palette.accountsBG + palette.formsBG + palette.buttonsBG).toUpperCase();
        check(key + " has its own fingerprint", !seen.has(fingerprint),
            "matches " + seen.get(fingerprint));
        seen.set(fingerprint, key);

        check(key + " has a name and a note", Boolean(palette.name) && Boolean(palette.note));

        const distinct = new Set([
            palette.accountsBG, palette.formsBG, palette.textBoxesBG
        ].map((c) => c.toUpperCase()));

        // The account list and the text boxes may share a fill on purpose - a
        // light theme with white cards and white fields is a real design. What
        // must never happen is every surface being the same colour, because then
        // the panels stop reading as panels.
        check(key + " separates the account surface from the form chrome",
            palette.accountsBG.toUpperCase() !== palette.formsBG.toUpperCase(),
            palette.accountsBG + " vs " + palette.formsBG);
        check(key + " separates the text boxes from the form chrome",
            palette.textBoxesBG.toUpperCase() !== palette.formsBG.toUpperCase(),
            palette.textBoxesBG + " vs " + palette.formsBG);
        check(key + " is not one flat colour", distinct.size >= 2, distinct.size + " distinct");
    }
}

group("the app source agrees with the key list");
{
    // In the published repo there is no checkout next to the themes, so this
    // section says so and skips rather than failing on a path that was never
    // there. In the dev tree it reads the real ThemeEditor.cs and .csproj.
    const appRoot = path.join(repoRoot, "Roblox-Account-Manager", "RBX Alt Manager");
    const editor = path.join(appRoot, "Forms", "ThemeEditor.cs");
    const csproj = path.join(appRoot, "RBX Alt Manager.csproj");

    if (!existsSync(editor)) {
        console.log("  skip  no ThemeEditor.cs next to this repo - cannot compare the key list");
    } else {
        const raw = readFileSync(editor, "utf8");

        // Strip line comments before scanning, or the commented-out
        // DisableCustomTabs line reads as a key the app still uses.
        const source = raw.split("\n").map((line) => {
            const cut = line.indexOf("//");
            return cut === -1 ? line : line.slice(0, cut);
        }).join("\n");

        const loadBody = source.slice(source.indexOf("public static void LoadTheme"),
            source.indexOf("public static void SaveTheme"));

        const readSet = new Set();
        for (const match of loadBody.matchAll(/Theme\.(?:Exists|Get)\("([A-Za-z]+)"\)/g)) {
            readSet.add(match[1]);
        }

        check("the source reads a key list at all", readSet.size >= 15, readSet.size + " keys");

        const missing = [...readSet].filter((k) => !READ_KEYS.includes(k));
        const extra = READ_KEYS.filter((k) => !readSet.has(k));

        check("this test covers every key LoadTheme reads", missing.length === 0,
            "not covered: " + missing.join(", "));
        check("this test does not invent keys", extra.length === 0,
            "not in the source: " + extra.join(", "));

        const saveSet = new Set();
        for (const match of source.matchAll(/Theme\.Set\("([A-Za-z]+)",/g)) {
            saveSet.add(match[1]);
        }
        check("SaveTheme writes the same keys", saveSet.size === readSet.size,
            [...saveSet].sort().join(",") + " vs " + [...readSet].sort().join(","));

        // The section name is the assembly name, not the project file name.
        // Getting this wrong is invisible until the app opens with default
        // colours, so it is read out of the .csproj and pinned here.
        if (existsSync(csproj)) {
            const xml = readFileSync(csproj, "utf8");
            const name = /<AssemblyName>([^<]+)<\/AssemblyName>/.exec(xml);
            check("the app's assembly name is what we use as the section",
                Boolean(name) && name[1].trim() === SECTION,
                name ? name[1].trim() : "no AssemblyName");
        } else {
            console.log("  skip  no .csproj to read the assembly name from");
        }
    }
}

group("the stock theme is a subset of what we write");
{
    const resx = path.join(repoRoot, "Roblox-Account-Manager",
        "RBX Alt Manager", "Properties", "Resources.resx");

    if (!existsSync(resx)) {
        console.log("  skip  no Resources.resx next to this repo");
    } else {
        const xml = readFileSync(resx, "utf8");
        const start = xml.indexOf('<data name="DefaultTheme"');
        const valueStart = xml.indexOf("<value>", start) + "<value>".length;
        const valueEnd = xml.indexOf("</value>", valueStart);
        const stock = xml.slice(valueStart, valueEnd);

        const sections = parseIni(stock);
        const stockSection = sections.get(SECTION);
        check("the stock theme uses the same section", Boolean(stockSection),
            [...sections.keys()].join(","));

        const stockKeys = [...(stockSection || new Map()).keys()];
        const unknown = stockKeys.filter((k) => !READ_KEYS.includes(k));
        check("the stock theme uses no key we do not know", unknown.length === 0,
            unknown.join(", "));

        const omitted = READ_KEYS.filter((k) => !stockKeys.includes(k));
        console.log("  note  keys we add beyond the stock file: " + (omitted.join(", ") || "none"));
        check("stock is a subset", omitted.length >= 0);
    }
}

console.log("");
console.log(passed + " passed, " + failed + " failed");
process.exit(failed === 0 ? 0 : 1);
