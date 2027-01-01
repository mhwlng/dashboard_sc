// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms

import { colors, alpha, fontMono, zoneColor } from "./theme.js";
import { fitCanvasDPR } from "./hidpi.js";
import { valueToAngle, drawArcDial } from "./arc-dial.js";
import type { ZoneDef } from "./arc-dial.js";

const HISTORY_SIZE = 150;

const historyBuffer = new Float64Array(HISTORY_SIZE);
let historyWritePos = 0;
let historyCount = 0;

export function createGForceDial(id : string) : void {

    const container = document.createElement("div");
    container.className = "instr-block";
    
    const canvas = document.createElement("canvas");

    canvas.style.width = '100%';
    canvas.width = canvas.offsetWidth;

    canvas.style.height = "220" + "px";
    canvas.height = canvas.offsetHeight;


    //canvas.width = 348;
    //canvas.height = 220;
    //canvas.style.width = "348" + "px";
    //canvas.style.height = "220" + "px";
    //canvas.className = "block";
    canvas.id = id + "canvas";
    container.appendChild(canvas);

    var element = document.getElementById(id);
    if (element != null) {
        element.appendChild(container);
    }
}

export function updateGForceDial(
    id : string,
    current: number,
    peak: number,
    currentstr: string,
    peakstr : string): void {


    historyBuffer[historyWritePos] = current;
    historyWritePos = (historyWritePos + 1) % HISTORY_SIZE;
    if (historyCount < HISTORY_SIZE) historyCount++;


    const MIN_G = -3;
    const MAX_G = 9;
    const RANGE = MAX_G - MIN_G;

    const ZONES: ZoneDef[] = [
        { min: -3, max: -1, color: colors.warning },
        { min: -1, max: 0, color: colors.caution },
        { min: 0, max: 3, color: colors.nominal },
        { min: 3, max: 6, color: colors.caution },
        { min: 6, max: 9, color: colors.warning },
    ];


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
    //ctx.fillStyle = colors.glass;
    //ctx.fillRect(0, 0, w, h);

    // Border
    //ctx.strokeStyle = alpha(colors.accent, 0.15);
    //ctx.lineWidth = 1;
    //ctx.strokeRect(0.5, 0.5, w - 1, h - 1);


    // Label
    ctx.font = `bold 9px ${fontMono}`;
    ctx.fillStyle = alpha(colors.textPrimary, 0.75);
    ctx.textAlign = "left";
    ctx.textBaseline = "top";
    ctx.fillText("G-FORCE", 4, 3);

    // Peak label top-right
    ctx.font = `bold 9px ${fontMono}`;
    ctx.fillStyle = alpha(colors.accent, 0.45);
    ctx.textAlign = "right";
    ctx.textBaseline = "top";
    ctx.fillText("PEAK " + peakstr, w - 6, 3);

    // ── ARC DIAL ──
    const dialRegionH = 140;
    const dialSize = Math.min(w - 16, dialRegionH - 20);
    const radius = dialSize / 2;
    const cx = w / 2;
    const cy = 16 + dialRegionH / 2 + 4;
    const trackW = 8;

    drawArcDial(
        ctx, cx, cy,
        {
            radius,
            trackWidth: trackW,
            minValue: MIN_G,
            maxValue: MAX_G,
            zones: ZONES,
            showTicks: true,
            tickStep: 1,
            majorTickStep: 3,
            dotRadius: 5,
            innerDot: true,
        },
        current,
        zoneColor,
    );

    // Peak marker — small triangle outside arc
    const clampedPeak = Math.min(Math.max(peak, MIN_G), MAX_G);
    const peakAngle = valueToAngle(clampedPeak, MIN_G, MAX_G);
    const markerR = radius + trackW / 2 + 1;
    const triH = 5;
    const triW = 3;
    // Triangle pointing inward
    const pmx = cx + markerR * Math.cos(peakAngle);
    const pmy = cy + markerR * Math.sin(peakAngle);
    const perpX = -Math.sin(peakAngle);
    const perpY = Math.cos(peakAngle);

    ctx.beginPath();
    ctx.moveTo(pmx, pmy);
    ctx.lineTo(
        pmx - triH * Math.cos(peakAngle) + triW * perpX,
        pmy - triH * Math.sin(peakAngle) + triW * perpY,
    );
    ctx.lineTo(
        pmx - triH * Math.cos(peakAngle) - triW * perpX,
        pmy - triH * Math.sin(peakAngle) - triW * perpY,
    );
    ctx.closePath();
    ctx.fillStyle = alpha(colors.accent, 0.6);
    ctx.fill();

    // Zero reference line on arc
    const zeroAngle = valueToAngle(0, MIN_G, MAX_G);
    const zInner = radius - trackW / 2 - 2;
    const zOuter = radius + trackW / 2 + 2;
    ctx.beginPath();
    ctx.moveTo(cx + zInner * Math.cos(zeroAngle), cy + zInner * Math.sin(zeroAngle));
    ctx.lineTo(cx + zOuter * Math.cos(zeroAngle), cy + zOuter * Math.sin(zeroAngle));
    ctx.strokeStyle = alpha(colors.accent, 0.4);
    ctx.lineWidth = 1.5;
    ctx.stroke();

    // Center readout — large G value
    ctx.font = `bold 24px ${fontMono}`;
    ctx.fillStyle = colors.accent;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    // The "G" below is the unit, so the readout is the catalog text without it.
    ctx.fillText(currentstr, cx, cy - 4);

    ctx.font = `bold 10px ${fontMono}`;
    ctx.fillStyle = alpha(colors.accent, 0.50);
    ctx.textAlign = "center";
    ctx.textBaseline = "top";
    ctx.fillText("G", cx, cy + 10);

    // ── BOTTOM: Mini sparkline ──
    const traceTop = dialRegionH + 4;
    const traceBottom = h - 4;
    const traceH = traceBottom - traceTop;
    const traceLeft = 12;
    const traceRight = w - 12;
    const traceW = traceRight - traceLeft;

    // Trace background
    ctx.fillStyle = alpha(colors.accent, 0.03);
    ctx.fillRect(traceLeft, traceTop, traceW, traceH);

    // Zone bands in trace
    for (const zone of ZONES) {
        const t0 = (zone.max - MIN_G) / RANGE;
        const t1 = (zone.min - MIN_G) / RANGE;
        const y0 = traceTop + traceH - t0 * traceH;
        const y1 = traceTop + traceH - t1 * traceH;
        ctx.fillStyle = alpha(zone.color, 0.04);
        ctx.fillRect(traceLeft, y0, traceW, y1 - y0);
    }

    // Zero line in trace
    const zeroTraceY = traceTop + traceH - ((0 - MIN_G) / RANGE) * traceH;
    ctx.beginPath();
    ctx.moveTo(traceLeft, zeroTraceY);
    ctx.lineTo(traceRight, zeroTraceY);
    ctx.strokeStyle = alpha(colors.accent, 0.12);
    ctx.lineWidth = 1;
    ctx.stroke();

    // Waveform
    if (historyCount > 1) {
        const step = traceW / (HISTORY_SIZE - 1);
        const offset = HISTORY_SIZE - historyCount;
        const startIdx = historyCount < HISTORY_SIZE ? 0 : historyWritePos;

        // Glow pass
        ctx.beginPath();
        for (let i = 0; i < historyCount; i++) {
            const val = historyBuffer[(startIdx + i) % HISTORY_SIZE];
            const x = traceLeft + (offset + i) * step;
            const t = (Math.min(Math.max(val, MIN_G), MAX_G) - MIN_G) / RANGE;
            const y = traceTop + traceH - t * traceH;
            if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
        }
        ctx.strokeStyle = alpha(colors.accent, 0.2);
        ctx.lineWidth = 3;
        ctx.stroke();

        // Main trace pass
        ctx.beginPath();
        for (let i = 0; i < historyCount; i++) {
            const val = historyBuffer[(startIdx + i) % HISTORY_SIZE];
            const x = traceLeft + (offset + i) * step;
            const t = (Math.min(Math.max(val, MIN_G), MAX_G) - MIN_G) / RANGE;
            const y = traceTop + traceH - t * traceH;
            if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
        }
        ctx.strokeStyle = colors.accent;
        ctx.lineWidth = 1;
        ctx.stroke();
    }
    
}
