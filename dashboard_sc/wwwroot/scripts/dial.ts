// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms

import { colors, alpha, fontMono } from "./theme.js";
import { fitCanvasDPR } from "./hidpi.js";
import { drawMiniDial } from "./mini-dial.js";
import type { Gauge } from "./mini-dial.js";

export function createDial(id : string) : void {

    const container = document.createElement("div");
    container.className = "instr-block";
    
    const canvas = document.createElement("canvas");

    canvas.style.width = '100%';
    canvas.width = canvas.offsetWidth;
    canvas.style.height = "160" + "px";
    canvas.height = canvas.offsetHeight;

    //canvas.width = 95;
    //canvas.height = 100;
    //canvas.style.width = "95" + "px";
    //canvas.style.height = "100" + "px";
    //canvas.className = "block";
    canvas.id = id + "canvas";
    container.appendChild(canvas);

    var element = document.getElementById(id);
    if (element != null) {
        element.appendChild(container);
    }
}

export function updateDial(gauge: Gauge): void {

    var canvas = document.getElementById(gauge.id + "canvas") as HTMLCanvasElement;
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
        
    drawMiniDial(ctx, 0, 0, w, gauge);

    
}
