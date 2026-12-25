// SPDX-FileCopyrightText: Cloud Imperium Games
//
// SPDX-License-Identifier: LicenseRef-StarCitizen-Developer-Terms

import { colors, alpha, fontMono, vitalColor, bodyTempColor } from "./theme.js";
import { fitCanvasDPR } from "./hidpi.js";
import { drawArcDial } from "./arc-dial.js";

// ---------------------------------------------------------------------------
// Mini arc dial painter
// ---------------------------------------------------------------------------

export interface Gauge {
    id: string,
    current: number;
    max: number;
    bodyTemp: boolean;
    label: string;
    text: string;
}

export function drawMiniDial(
    c: CanvasRenderingContext2D,
    x: number,
    y: number,
    size: number,
    gauge: Gauge,
): void {

    const cx = x + size / 2;
    const cy = y + size / 2 + 2;
    const radius = size / 2 - 8;
    const trackW = 5;

    // Normalize gauge to a [0, 1] ratio for the shared arc dial.
    // minValue=0 means fill starts from ARC_START (ratio=0 side), matching the
    // original behaviour where the arc fills from the left edge toward the value.
    const ratio = gauge.max > 0 ? gauge.current / gauge.max : 0;
    const colorFn = gauge.bodyTemp
        ? (v: number) => bodyTempColor(v)
        : (v: number) => vitalColor(v);
        
    drawArcDial(
        c, cx, cy,
        {
            radius,
            trackWidth: trackW,
            minValue: 0,
            maxValue: 1,
            dotRadius: 3,
            innerDot: false,
        },
        ratio,
        colorFn,
    );

    // Center readout and label (dial-specific, not part of the shared widget)
    const clamped = Math.min(Math.max(ratio, 0), 1);
    const col = clamped > 0
        ? colorFn(clamped)
        : alpha(colors.textPrimary, 0.3);

    c.font = `bold 12px ${fontMono}`;
    c.fillStyle = col;
    c.textAlign = "center";
    c.textBaseline = "middle";
    c.fillText(gauge.text, cx, cy);

    c.font = `bold 9px ${fontMono}`;
    c.fillStyle = alpha(colors.textPrimary, 0.55);
    c.textAlign = "center";
    c.textBaseline = "top";
    // In the gap at the bottom of the arc, so the label stays inside the dial's row.
    c.fillText(gauge.label, cx, cy + radius - 6);

}
