
import { createHeartRate, updateHeartRate } from "/scripts/heartrate.js";

export function SetValues(
    id,
    heartrate,
    text
) {
    
    if (heartrate != null) {
        updateHeartRate(
            id,
            heartrate,
            text
         );
    }
}

export function Init(
    id
) {
    createHeartRate(id);
}