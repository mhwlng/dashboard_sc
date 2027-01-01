// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms

import { colors, alpha, fontMono, zoneColor } from "./theme.js";
import { fitCanvasDPR } from "./hidpi.js";

// ---------------------------------------------------------------------------
// ECG waveform generator
// ---------------------------------------------------------------------------

const ECG_BUFFER_SIZE = 200;

const buffer: Float32Array = new Float32Array(ECG_BUFFER_SIZE);
const output: Float32Array = new Float32Array(ECG_BUFFER_SIZE);
let writePos = 0;
let phase = 0;

function ecgBeat(t: number): number {
    const p = 0.15 * Math.exp(-Math.pow((t - 0.1) / 0.03, 2));
    const q = -0.08 * Math.exp(-Math.pow((t - 0.27) / 0.012, 2));
    const r = 1.0 * Math.exp(-Math.pow((t - 0.3) / 0.015, 2));
    const s = -0.15 * Math.exp(-Math.pow((t - 0.33) / 0.012, 2));
    const tw = 0.2 * Math.exp(-Math.pow((t - 0.55) / 0.05, 2));
    return p + q + r + s + tw;
}

function ecgTick(bpm: number): void {
    const beatsPerSec = Math.max(bpm, 1) / 60;
    const phaseStep = beatsPerSec / 40;
    phase += phaseStep;
    if(phase >= 1) phase -= 1;
    buffer[writePos] = ecgBeat(phase);
    writePos = (writePos + 1) % ECG_BUFFER_SIZE;
}

function ecgGetOrdered(): Float32Array {
    const start = writePos;
    for (let i = 0; i < ECG_BUFFER_SIZE; i++) {
        output[i] = buffer[(start + i) % ECG_BUFFER_SIZE];
    }
    return output;
}

// ---------------------------------------------------------------------------
// ECG trace painter
// ---------------------------------------------------------------------------

function drawEcg(
    c: CanvasRenderingContext2D,
    x: number,
    y: number,
    w: number,
    h: number,
    data: Float32Array,
    bpmText: string,
): void {
    //c.fillStyle = alpha(colors.nominal, 0.02);
    //c.fillStyle = colors.glass;
    //c.fillRect(x, y, w, h);

    //c.strokeStyle = alpha(colors.nominal, 0.10);
    //c.lineWidth = 1;
    //c.strokeRect(x + 0.5, y + 0.5, w - 1, h - 1);

    c.font = `bold 9px ${fontMono}`;
    c.fillStyle = alpha(colors.warning, 0.7);
    c.textAlign = "left";
    c.textBaseline = "top";
    c.fillText("\u2665", x + 4, y + 3);

    c.fillStyle = colors.nominal;
    c.textAlign = "right";
    c.fillText(bpmText, x + w - 4, y + 3);

    const traceY = y + 14;
    const traceH = h - 18;
    const baseline = traceY + traceH * 0.7;
    const amplitude = traceH * 0.6;
    const step = w / data.length;

    c.beginPath();
    for (let i = 0; i < data.length; i++) {
        const px = x + i * step;
        const py = baseline - data[i] * amplitude;
        if (i === 0) c.moveTo(px, py);
        else c.lineTo(px, py);
    }
    c.strokeStyle = alpha(colors.nominal, 0.2);
    c.lineWidth = 3;
    c.stroke();

    c.beginPath();
    for (let i = 0; i < data.length; i++) {
        const px = x + i * step;
        const py = baseline - data[i] * amplitude;
        if (i === 0) c.moveTo(px, py);
        else c.lineTo(px, py);
    }
    c.strokeStyle = colors.nominal;
    c.lineWidth = 1.5;
    c.stroke();

    c.beginPath();
    c.moveTo(x, baseline);
    c.lineTo(x + w, baseline);
    c.strokeStyle = alpha(colors.nominal, 0.06);
    c.lineWidth = 1;
    c.stroke();
}

export function createHeartRate(id : string) : void {

    const container = document.createElement("div");
    container.className = "instr-block";
    
    const canvas = document.createElement("canvas");

    canvas.style.width = '100%';
    canvas.width = canvas.offsetWidth;

    canvas.style.height = "50" + "px";
    canvas.height = canvas.offsetHeight;


    //canvas.width = 348;
    //canvas.height = 50;
    //canvas.style.width = "348" + "px";
    //canvas.style.height = "50" + "px";
    //canvas.className = "block";
    canvas.id = id + "canvas";
    container.appendChild(canvas);

    var element = document.getElementById(id);
    if (element != null) {
        element.appendChild(container);
    }
}

export function updateHeartRate(
    id : string,
    heartrate: number,
    text: string): void {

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

    ecgTick(heartrate);

    drawEcg(ctx, 0, 0, w, h, ecgGetOrdered(), text);
    
}
