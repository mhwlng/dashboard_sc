
import { createPipGrid, updatePipGrid } from "/scripts/pip-grid.js";

export function SetValues(
    id,
    current,
    label,
    text
) {
    
    if (current != null) {
        updatePipGrid(
            id,
            current,
            label,
            text
         );
    }
}

export function Init(
    id
) {
    createPipGrid(id);
}