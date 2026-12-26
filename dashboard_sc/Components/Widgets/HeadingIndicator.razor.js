
import { createHeadingIndicator, updateHeadingIndicator } from "/scripts/heading-indicator.js";
export function SetValues(
    id,
    headingDeg,
    text
) {
    if (headingDeg != null) {

        updateHeadingIndicator(
            id,
            headingDeg,
            text
        );
    }
}

export function Init(
    id
) {
    createHeadingIndicator(id);
}