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
export function createSegGauge(id, label) {
    const row = document.createElement("div");
    row.id = id + "div";
    row.className = "seg-gauge";
    const lbl = document.createElement("span");
    lbl.className = "seg-gauge-label";
    lbl.textContent = label;
    const trackWrap = document.createElement("div");
    trackWrap.className = "seg-gauge-track-wrap";
    const track = document.createElement("div");
    track.className = "seg-gauge-track";
    // Build individual segments
    for (let i = 0; i < NUM_SEGMENTS; i++) {
        const seg = document.createElement("span");
        seg.className = "seg-gauge-seg";
        seg.id = id + "seg" + i;
        track.appendChild(seg);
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
    val.id = id + "text";
    val.textContent = "\u2014";
    row.appendChild(lbl);
    row.appendChild(trackWrap);
    row.appendChild(val);
    var element = document.getElementById(id);
    if (element != null) {
        element.appendChild(row);
    }
}
export function updateSegGauge(id, value, text, scale = "level") {
    var row = document.getElementById(id + "div");
    var val = document.getElementById(id + "text");
    if (row == null || val == null) {
        return;
    }
    val.textContent = text;
    const clamped = Math.min(Math.max(value, 0), 1);
    const filled = Math.round(clamped * NUM_SEGMENTS);
    const color = fillColor(scale, clamped);
    for (let i = 0; i < NUM_SEGMENTS; i++) {
        var segment = document.getElementById(id + "seg" + i);
        if (segment != null) {
            if (i < filled) {
                segment.style.background = color;
                segment.style.boxShadow = `0 0 3px ${color}40`;
            }
            else {
                segment.style.background = "";
                segment.style.boxShadow = "";
            }
        }
    }
}
//# sourceMappingURL=seg-gauge.js.map