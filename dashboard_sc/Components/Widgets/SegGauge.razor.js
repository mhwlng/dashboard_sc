
import { createSegGauge, updateSegGauge } from "/scripts/seg-gauge.js";

export function SetValues(
    id,
    value,
    text,
    scale

) {
    
    if (value != null) {
        updateSegGauge(
            id,
            value,
            text,
            scale
         );
    }
}

export function Init(
    id,
    label
) {
    createSegGauge(id, label);
}