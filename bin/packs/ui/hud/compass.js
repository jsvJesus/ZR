"use strict";

(() => {
    const frame = document.getElementById("compass-frame");
    const strip = document.getElementById("compass-strip");

    const textureWidth = 1536;
    const viewportWidth = 450;
    const fullRotation = Math.PI * 2;

    const northPosition = 768;

    let previousYaw = null;

    window.updateCompass = function (yaw) {
        if (!Number.isFinite(yaw)) {
            return;
        }

        const normalizedYaw =
            ((yaw % fullRotation) + fullRotation) %
            fullRotation;

        if (previousYaw === normalizedYaw) {
            return;
        }

        previousYaw = normalizedYaw;

        const offset =
            normalizedYaw / fullRotation * textureWidth;

        const position =
            viewportWidth * 0.5 -
            northPosition -
            offset;

        strip.style.backgroundPosition =
            `${position}px 0px`;

        frame.classList.add("ready");
    };
})();