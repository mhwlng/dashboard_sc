
import { createHeadingIndicator } from "/scripts/heading-indicator.js";

let headingIndicator = null;

export function SetValues(
    id,
    headingDeg
) {
    if (headingDeg != null && headingIndicator != null) {

        headingIndicator.update(headingDeg, `${headingDeg.toFixed(1)}°`);
    }
}

export function Init(
    id
) {

    headingIndicator = createHeadingIndicator(id, 450);

    if (id != null && headingIndicator != null) {

        document.getElementById(id).appendChild(headingIndicator.element);

    }
}