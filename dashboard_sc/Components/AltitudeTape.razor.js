
import { createAltitudeTape } from "/scripts/altitude-tape.js";

let altitudeTape = null;

export function SetValues(
    alt,
    radarAlt,
    vsi
) {
    if (alt != null && vsi != null && altitudeTape != null) {

        altitudeTape.update(alt, vsi, {
            alt: alt.toFixed(0),
            radarAlt: radarAlt.toFixed(1),
            vsi: (vsi + 0.001).toFixed(1)
         });
    }
}

export function Init(
    id
) {

    altitudeTape = createAltitudeTape();

    if (id != null && altitudeTape != null) {

        document.getElementById(id).appendChild(altitudeTape.element);

    }
}