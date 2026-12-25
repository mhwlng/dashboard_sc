
import { createDial, updateDial } from "/scripts/dial.js";

export function SetValues(
    id,
    current,
    max,
    bodyTemp,
    label,
    text
) {
    
    if (current != null && max != null && updateDial != null) {
        updateDial(
            {
                id: id,
                current: current,
                max: max,
                bodyTemp: bodyTemp,
                label: label,
                text: text
            }           
         );
    }
}

export function Init(
    id
) {
    createDial(id);
}