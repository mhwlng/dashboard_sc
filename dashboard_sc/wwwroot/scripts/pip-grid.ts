// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms

import { colors, alpha, fontMono } from "./theme.js";
import { fitCanvasDPR } from "./hidpi.js";


const COLS = 20;
const ROWS = 4;
const TOTAL_PIPS = COLS * ROWS;
const PIP_GAP = 2;

function zoneColor(fill: number): string {
    if (fill > 0.5) return colors.nominal;
    if (fill > 0.2) return colors.caution;
    return colors.warning;
}


export function createPipGrid(id: string): void {

    const container = document.createElement("div");
    container.className = "instr-block";

    const canvas = document.createElement("canvas");

    canvas.width = 348;
    canvas.height = 80;
    canvas.style.width = "348" + "px";
    canvas.style.height = "80" + "px";
    canvas.className = "block";
    canvas.id = id + "canvas";
    container.appendChild(canvas);

    var element = document.getElementById(id);
    if (element != null) {
        element.appendChild(container);
    }
}

export function updatePipGrid(id: string, value: number, label: string, text:string): void {

    var canvas = document.getElementById(id + "canvas") as HTMLCanvasElement;
    if (canvas == null) {
        return;
    }

    const ctx = canvas.getContext("2d")!;

    const rect = canvas.getBoundingClientRect();
    const w = rect.width;
    const h = rect.height;

    fitCanvasDPR(canvas, ctx, w, h);

    ctx.clearRect(0, 0, w, h);

    // Background
    ctx.fillStyle = colors.glass;
    ctx.fillRect(0, 0, w, h);

    // Border
    //ctx.strokeStyle = alpha(colors.accent, 0.15);
    //ctx.lineWidth = 1;
    //ctx.strokeRect(0.5, 0.5, w - 1, h - 1);

    const clamped = Math.min(Math.max(value, 0), 1);
    const color = zoneColor(clamped);
    const isLow = clamped <= 0.2;
    const litPips = Math.round(clamped * TOTAL_PIPS);

    ctx.clearRect(0, 0, w, h);
    ctx.fillStyle = colors.glass;
    ctx.fillRect(0, 0, w, h);
    ctx.strokeStyle = alpha(colors.accent, 0.15);
    ctx.lineWidth = 1;
    ctx.strokeRect(0.5, 0.5, w - 1, h - 1);

    // Label top-left
    ctx.font = `bold 9px ${fontMono}`;
    ctx.fillStyle = alpha(colors.textPrimary, 0.55);
    ctx.textAlign = "left";
    ctx.textBaseline = "top";
    ctx.fillText(label, 6, 5);

    // Percentage top-right
    ctx.font = `bold 18px ${fontMono}`;
    ctx.fillStyle = isLow ? colors.warning : colors.accent;
    ctx.textAlign = "right";
    ctx.textBaseline = "top";
    ctx.fillText(text, w - 8, 3);

    // Pip grid area
    const gridTop = 22;
    const gridLeft = 6;
    const gridRight = w - 6;
    const gridBottom = h - 6;
    const gridW = gridRight - gridLeft;
    const gridH = gridBottom - gridTop;

    const pipW = (gridW - (COLS - 1) * PIP_GAP) / COLS;
    const pipH = (gridH - (ROWS - 1) * PIP_GAP) / ROWS;

    // Pips fill left-to-right, bottom-to-top (like a tank filling up)
    for (let row = 0; row < ROWS; row++) {
        for (let col = 0; col < COLS; col++) {
            const pipIndex = (ROWS - 1 - row) * COLS + col;
            const x = gridLeft + col * (pipW + PIP_GAP);
            const y = gridTop + row * (pipH + PIP_GAP);

            if (pipIndex < litPips) {
                // Lit pip
                ctx.fillStyle = color;
                ctx.globalAlpha = 0.8;
                ctx.fillRect(x, y, pipW, pipH);

                // Subtle glow
                ctx.globalAlpha = 0.15;
                ctx.shadowColor = color;
                ctx.shadowBlur = 3;
                ctx.fillRect(x, y, pipW, pipH);
                ctx.shadowBlur = 0;
                ctx.globalAlpha = 1;
            } else {
                // Unlit pip
                ctx.fillStyle = "#181513"; // alpha(colors.accent, 0.04);
                ctx.fillRect(x, y, pipW, pipH);
            }
        }
    }

}
