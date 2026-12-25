
import { createHeadingIndicator, updateHeadingIndicator } from "/scripts/heading-indicator.js";
export function SetValues(
    id,
    headingDeg
) {
    if (headingDeg != null) {

        updateHeadingIndicator(id, headingDeg, `${headingDeg.toFixed(1)}°`);
    }
}

export function Init(
    id
) {
    createHeadingIndicator(id);
}