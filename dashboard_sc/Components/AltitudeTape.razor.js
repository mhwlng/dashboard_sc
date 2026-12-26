
import { createAltitudeTape, updateAltitudeTape } from "/scripts/altitude-tape.js";

export function SetValues(
    id,
    alt,
    radarAlt,
    vsi,
    altText,
    radarAltText,
    vsiText
) {
    if (alt != null && vsi != null) {

        updateAltitudeTape(
            id,
            alt,
            vsi,
         {
            alt: altText,
            radarAlt: radarAltText,
            vsi: vsiText
         });
    }
}

export function Init(
    id
) {

    createAltitudeTape(id);
}