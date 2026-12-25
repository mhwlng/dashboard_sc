
import { createAltitudeTape, updateAltitudeTape } from "/scripts/altitude-tape.js";

export function SetValues(
    id,
    alt,
    radarAlt,
    vsi
) {
    if (alt != null && vsi != null) {

        updateAltitudeTape(
            id,
            alt, vsi, {
            alt: alt.toFixed(0),
            radarAlt: radarAlt.toFixed(1),
            vsi: (vsi + 0.001).toFixed(1)
         });
    }
}

export function Init(
    id
) {

    createAltitudeTape(id);
}