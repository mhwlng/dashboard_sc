// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms
import { colors } from "./theme.js";

const NUM_SEGMENTS = 20;
function fillColor(scale, v) {
    switch (scale) {
        case "level":
            return v > 0.6 ? colors.nominal : v > 0.3 ? colors.caution : colors.warning;
        case "load":
            return v < 0.6 ? colors.nominal : v < 0.85 ? colors.caution : colors.warning;
        case "progress":
            return v >= 0.999 ? colors.nominal : colors.caution;
    }
}
/** Segmented notched gauge — military/tactical style discrete block bar. */
export function createSegGauge(label, scale = "level") {
    const row = document.createElement("div");
    row.className = "seg-gauge";
    const lbl = document.createElement("span");
    lbl.className = "seg-gauge-label";
    lbl.textContent = label;
    const trackWrap = document.createElement("div");
    trackWrap.className = "seg-gauge-track-wrap";
    const track = document.createElement("div");
    track.className = "seg-gauge-track";
    // Build individual segments
    const segments = [];
    for (let i = 0; i < NUM_SEGMENTS; i++) {
        const seg = document.createElement("span");
        seg.className = "seg-gauge-seg";
        track.appendChild(seg);
        segments.push(seg);
    }
    // Tick marks row beneath the bar
    const ticks = document.createElement("div");
    ticks.className = "seg-gauge-ticks";
    for (let i = 0; i <= NUM_SEGMENTS; i++) {
        const tick = document.createElement("span");
        tick.className = i % 5 === 0 ? "seg-gauge-tick seg-gauge-tick--major" : "seg-gauge-tick";
        ticks.appendChild(tick);
    }
    trackWrap.appendChild(track);
    trackWrap.appendChild(ticks);
    const val = document.createElement("span");
    val.className = "seg-gauge-value";
    val.textContent = "\u2014";
    row.appendChild(lbl);
    row.appendChild(trackWrap);
    row.appendChild(val);
    function update(value, text) {
        const clamped = Math.min(Math.max(value, 0), 1);
        const filled = Math.round(clamped * NUM_SEGMENTS);
        const color = fillColor(scale, clamped);
        for (let i = 0; i < NUM_SEGMENTS; i++) {
            if (i < filled) {
                segments[i].style.background = color;
                segments[i].style.boxShadow = `0 0 3px ${color}40`;
            }
            else {
                segments[i].style.background = "";
                segments[i].style.boxShadow = "";
            }
        }
        val.textContent = text;
    }
    return { element: row, update };
}
//# sourceMappingURL=seg-gauge.js.map