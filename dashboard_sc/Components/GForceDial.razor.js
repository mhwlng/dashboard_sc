
import { createGForceDial, updateGForceDial } from "/scripts/gforce-dial.js";

export function SetValues(
    id,
    current,
    peak,
    currentstr,
    peakstr
) {
    
    if (current != null) {
        updateGForceDial(
            id,
            current,
            peak,
            currentstr,
            peakstr  
         );
    }
}

export function Init(
    id
) {
    createGForceDial(id);
}