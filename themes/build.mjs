/*
 * Generates the theme files for Roblox Account Manager.
 *
 * The app reads exactly one file, `RAMTheme.ini`, from its own working
 * directory, and keys every colour off the section named after its assembly
 * ("RBX Alt Manager"). There is no theme folder and no theme picker beyond the
 * built-in editor, so a theme is that file's contents.
 *
 *   node themes/build.mjs           write every .ini
 *   node themes/build.mjs --check   fail if any file is out of date
 *
 * Every theme carries all sixteen keys, not just the ones the app would
 * default. ThemeEditor.LoadTheme only assigns a value when the key exists, so a
 * partial file silently inherits whatever the previous theme left in memory.
 */
import { writeFileSync, readFileSync, existsSync, readdirSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));

/* The section name is Assembly.GetExecutingAssembly().GetName().Name in the
   app's own source. The project file is RBX Alt Manager.csproj but its
   AssemblyName is "Roblox Account Manager", which is what the assembly reports
   and therefore what LoadTheme looks for. If that ever changes, LoadTheme finds
   no section and every colour falls back to the WinForms default, so the test
   pins it and reads it back out of the .csproj when a checkout is present. */
export const SECTION = "Roblox Account Manager";

/* FlatStyle values the app accepts. Standard is the old square look, Flat and
   Popup are the ones that read as a themed control. */
export const BUTTON_STYLES = ["Flat", "Popup", "Standard"];

/**
 * Palette shape. Every colour is #RRGGBB; the app parses with
 * ColorTranslator.FromHtml, which accepts named colours too but not alpha.
 */
export const PALETTES = {
    midnight: {
        name: "Midnight",
        note: "The stock dark theme with the washed-out greys replaced by blue-black, and Roblox red kept for buttons.",
        accountsBG: "#15161D",
        accountsFG: "#F2F3F7",
        buttonsBG: "#C8322B",
        buttonsFG: "#FFFFFF",
        buttonsBC: "#A52721",
        buttonStyle: "Flat",
        formsBG: "#1C1E27",
        formsFG: "#F2F3F7",
        darkTopBar: true,
        showHeaders: true,
        textBoxesBG: "#232634",
        textBoxesFG: "#F2F3F7",
        textBoxesBC: "#33374A",
        labelsBC: "#1C1E27",
        labelsFC: "#B9BDCC",
        labelsTransparent: true,
        lightImages: true
    },
    obsidian: {
        name: "Obsidian",
        note: "True black panels for OLED screens. Every surface is #000 or within a few points of it, so nothing glows where it should not.",
        accountsBG: "#000000",
        accountsFG: "#E8E8E8",
        buttonsBG: "#7A1F1F",
        buttonsFG: "#FFFFFF",
        buttonsBC: "#000000",
        buttonStyle: "Flat",
        formsBG: "#0A0A0A",
        formsFG: "#E8E8E8",
        darkTopBar: true,
        showHeaders: true,
        textBoxesBG: "#141414",
        textBoxesFG: "#E8E8E8",
        textBoxesBC: "#1F1F1F",
        labelsBC: "#0A0A0A",
        labelsFC: "#A8A8A8",
        labelsTransparent: true,
        lightImages: true
    },
    nord: {
        name: "Nord",
        note: "Polar grey-blue surfaces with frost accents. The calmest of the dark set, and the easiest on long sessions.",
        accountsBG: "#2E3440",
        accountsFG: "#ECEFF4",
        buttonsBG: "#44618A",
        buttonsFG: "#ECEFF4",
        buttonsBC: "#3A5478",
        buttonStyle: "Flat",
        formsBG: "#3B4252",
        formsFG: "#ECEFF4",
        darkTopBar: true,
        showHeaders: true,
        textBoxesBG: "#434C5E",
        textBoxesFG: "#ECEFF4",
        textBoxesBC: "#4C566A",
        labelsBC: "#3B4252",
        labelsFC: "#D8DEE9",
        labelsTransparent: true,
        lightImages: true
    },
    gruvbox: {
        name: "Gruvbox",
        note: "Warm retro browns with amber buttons. Reads like a terminal that happens to manage Roblox accounts.",
        accountsBG: "#1D2021",
        accountsFG: "#EBDBB2",
        buttonsBG: "#D79921",
        buttonsFG: "#1D2021",
        buttonsBC: "#B57614",
        buttonStyle: "Flat",
        formsBG: "#282828",
        formsFG: "#EBDBB2",
        darkTopBar: true,
        showHeaders: true,
        textBoxesBG: "#3C3836",
        textBoxesFG: "#EBDBB2",
        textBoxesBC: "#504945",
        labelsBC: "#282828",
        labelsFC: "#D5C4A1",
        labelsTransparent: true,
        lightImages: true
    },
    mocha: {
        name: "Mocha",
        note: "Catppuccin mocha. Muted mauve surfaces, pink buttons, low glare.",
        accountsBG: "#181825",
        accountsFG: "#CDD6F4",
        buttonsBG: "#CBA6F7",
        buttonsFG: "#1E1E2E",
        buttonsBC: "#B4A0E5",
        buttonStyle: "Flat",
        formsBG: "#1E1E2E",
        formsFG: "#CDD6F4",
        darkTopBar: true,
        showHeaders: true,
        textBoxesBG: "#313244",
        textBoxesFG: "#CDD6F4",
        textBoxesBC: "#45475A",
        labelsBC: "#1E1E2E",
        labelsFC: "#BAC2DE",
        labelsTransparent: true,
        lightImages: true
    },
    paper: {
        name: "Paper",
        note: "A real light theme. The app supports it - LightImages goes false so the white icon set is used and the title bar stays light.",
        accountsBG: "#FFFFFF",
        accountsFG: "#1B1D22",
        buttonsBG: "#1F6FEB",
        buttonsFG: "#FFFFFF",
        buttonsBC: "#1A5FCC",
        buttonStyle: "Flat",
        formsBG: "#F4F5F7",
        formsFG: "#1B1D22",
        darkTopBar: false,
        showHeaders: true,
        textBoxesBG: "#FFFFFF",
        textBoxesFG: "#1B1D22",
        textBoxesBC: "#CBD0D8",
        labelsBC: "#F4F5F7",
        labelsFC: "#4A5160",
        labelsTransparent: true,
        lightImages: false
    }
};

/** The exact key order SaveTheme writes, so a generated file and an edited one
 *  diff cleanly against each other. */
const KEYS = [
    "AccountsBG", "AccountsFG",
    "ButtonsBG", "ButtonsFG", "ButtonsBC", "ButtonStyle",
    "FormsBG", "FormsFG", "DarkTopBar", "ShowHeaders",
    "TextBoxesBG", "TextBoxesFG", "TextBoxesBC",
    "LabelsBC", "LabelsFC", "LabelsTransparent",
    "LightImages"
];

/** Hand-written header so a theme is readable and self-documenting in Notepad. */
function render(key, palette) {
    const lines = [
        "; Roblox Account Manager theme - " + palette.name,
        "; " + palette.note,
        ";",
        "; Rename this file to RAMTheme.ini and put it next to RBX Alt Manager.exe,",
        "; or leave your current one backed up first.",
        ";",
        "; Keys and values are the ones ThemeEditor.LoadTheme reads.",
        "; Colours are #RRGGBB with no alpha. ButtonStyle is Flat, Popup or Standard.",
        "",
        "[" + SECTION + "]"
    ];

    for (const field of KEYS) {
        lines.push(field + "=" + valueOf(palette, field));
    }

    lines.push("");
    return lines.join("\n");
}

/* The app writes uppercase hex from ToHexString, and a generated file that
   diffs cleanly against one saved by the built-in editor is worth the two
   lines. ColorTranslator.FromHtml does not care about case; the diff does. */
function upper(value) {
    return typeof value === "string" && value.startsWith("#") ? value.toUpperCase() : value;
}

function valueOf(palette, field) {
    const map = {
        AccountsBG: palette.accountsBG,
        AccountsFG: palette.accountsFG,
        ButtonsBG: palette.buttonsBG,
        ButtonsFG: palette.buttonsFG,
        ButtonsBC: palette.buttonsBC,
        ButtonStyle: palette.buttonStyle,
        FormsBG: palette.formsBG,
        FormsFG: palette.formsFG,
        DarkTopBar: String(palette.darkTopBar),
        ShowHeaders: String(palette.showHeaders),
        TextBoxesBG: palette.textBoxesBG,
        TextBoxesFG: palette.textBoxesFG,
        TextBoxesBC: palette.textBoxesBC,
        LabelsBC: palette.labelsBC,
        LabelsFC: palette.labelsFC,
        LabelsTransparent: String(palette.labelsTransparent),
        LightImages: String(palette.lightImages)
    };
    if (!(field in map)) throw new Error("no mapping for " + field);
    return upper(map[field]);
}

export function generated() {
    const out = new Map();
    for (const [key, palette] of Object.entries(PALETTES)) {
        out.set(key + ".ini", render(key, palette));
    }
    return out;
}

function main() {
    const check = process.argv.includes("--check");
    const files = generated();
    let drift = 0;

    for (const [name, text] of files) {
        const target = path.join(here, name);

        if (check) {
            if (!existsSync(target)) {
                console.log("  missing " + name);
                drift++;
                continue;
            }
            const onDisk = readFileSync(target, "utf8");
            if (onDisk !== text) {
                console.log("  stale   " + name);
                drift++;
            }
            continue;
        }

        writeFileSync(target, text, { encoding: "utf8" });
        console.log("  wrote   " + name + "  " + Buffer.byteLength(text) + " bytes");
    }

    if (check) {
        const extra = readdirSync(here)
            .filter((f) => f.endsWith(".ini"))
            .filter((f) => !files.has(f));
        for (const name of extra) {
            console.log("  extra   " + name + " (no palette generates it)");
            drift++;
        }

        if (drift) {
            console.log("\n" + drift + " file(s) out of date - run: node themes/build.mjs");
            process.exit(1);
        }
        console.log("all " + files.size + " themes match the generator");
    }
}

if (process.argv[1] && path.resolve(process.argv[1]) === path.resolve(fileURLToPath(import.meta.url))) {
    main();
}
