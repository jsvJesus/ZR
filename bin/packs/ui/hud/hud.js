"use strict";

const get = id => document.getElementById(id);

const elements = {
    frame: get("player-frame"),
    name: get("player-name"),
    healthBackground: get("health-background"),
    healthFill: get("health-fill"),
    healthDamage: get("health-damage"),
    healthValue: get("health-value"),
    staminaBackground: get("stamina-background"),
    staminaFill: get("stamina-fill")
};

const effectIcons = {
    bleeding: 10,
    radiation: 123,
    intoxication: 51,
    overload: 39,

    hungerLight: 167,
    hungerMedium: 168,
    hungerHeavy: 169,
    hungerCritical: 170,

    thirstLight: 171,
    thirstMedium: 172,
    thirstHeavy: 173,
    thirstCritical: 174
};

const animation = {
    initialized: false,

    health: 0,
    damage: 0,
    stamina: 0,
    virtualHealth: 0,

    targetHealth: 0,
    targetStamina: 0,
    targetAbsoluteHealth: 0,

    maxHealth: 275,

    healthVelocity: 0,
    damageVelocity: 0,
    staminaVelocity: 0,

    lastFrame: 0,
    request: 0
};

function clamp(value, minimum, maximum) {
    return Math.max(
        minimum,
        Math.min(maximum, value)
    );
}

function ratio(value, maximum) {
    return maximum > 0
        ? clamp(value / maximum, 0, 1)
        : 0;
}

function lerp(from, to, amount) {
    return from + (to - from) * amount;
}

function moveTowards(current, target, maximumDelta) {
    const difference = target - current;

    if (Math.abs(difference) <= maximumDelta) {
        return target;
    }

    return current +
        Math.sign(difference) * maximumDelta;
}

function smoothDamp(
    current,
    target,
    velocity,
    smoothTime,
    deltaTime
) {
    smoothTime = Math.max(0.0001, smoothTime);

    const omega = 2 / smoothTime;
    const x = omega * deltaTime;

    const decay = 1 /
        (1 + x + 0.48 * x * x + 0.235 * x * x * x);

    const change = current - target;

    const temporary =
        (velocity + omega * change) * deltaTime;

    let nextVelocity =
        (velocity - omega * temporary) * decay;

    let result =
        target + (change + temporary) * decay;

    if ((target > current) === (result > target)) {
        result = target;
        nextVelocity = 0;
    }

    if (Math.abs(result - target) < 0.0001 &&
        Math.abs(nextVelocity) < 0.001) {
        result = target;
        nextVelocity = 0;
    }

    return {
        value: result,
        velocity: nextVelocity
    };
}

function setFill(element, value) {
    element.style.transform =
        `scaleX(${clamp(value, 0, 1)})`;
}

function updateBarWidths(maxHealth, maxStamina) {
    const healthRatio = Math.sqrt(
        clamp(
            Math.max(maxHealth - 275, 0) / 213,
            0,
            1
        )
    );

    const staminaRatio = Math.sqrt(
        clamp(
            Math.max(maxStamina - 200, 0) / 209,
            0,
            1
        )
    );

    const healthStretch = lerp(
        1,
        1.27,
        healthRatio
    );

    const staminaStretch = lerp(
        1,
        1.14,
        staminaRatio
    );

    elements.healthBackground.style.width =
        `${300 * healthStretch}px`;

    elements.staminaBackground.style.width =
        `${300 * staminaStretch}px`;
}

function renderValues() {
    setFill(elements.healthFill, animation.health);
    setFill(elements.healthDamage, animation.damage);
    setFill(elements.staminaFill, animation.stamina);

    elements.healthValue.textContent =
        `${Math.trunc(animation.virtualHealth)}/${Math.trunc(animation.maxHealth)}`;
}

function animate(time) {
    animation.request = 0;

    const deltaTime = animation.lastFrame > 0
        ? clamp((time - animation.lastFrame) / 1000, 0, 0.1)
        : 1 / 30;

    animation.lastFrame = time;

    const health = smoothDamp(
        animation.health,
        animation.targetHealth,
        animation.healthVelocity,
        0.1,
        deltaTime
    );

    animation.health = health.value;
    animation.healthVelocity = health.velocity;

    const damage = smoothDamp(
        animation.damage,
        animation.targetHealth,
        animation.damageVelocity,
        0.5,
        deltaTime
    );

    animation.damage = damage.value;
    animation.damageVelocity = damage.velocity;

    const stamina = smoothDamp(
        animation.stamina,
        animation.targetStamina,
        animation.staminaVelocity,
        0.5,
        deltaTime
    );

    animation.stamina = stamina.value;
    animation.staminaVelocity = stamina.velocity;

    const healthTextSpeed = Math.max(
        200,
        Math.abs(
            animation.virtualHealth -
            animation.targetAbsoluteHealth
        ) * 5
    );

    animation.virtualHealth = moveTowards(
        animation.virtualHealth,
        animation.targetAbsoluteHealth,
        healthTextSpeed * deltaTime
    );

    renderValues();

    const moving =
        animation.health !== animation.targetHealth ||
        animation.damage !== animation.targetHealth ||
        animation.stamina !== animation.targetStamina ||
        animation.virtualHealth !== animation.targetAbsoluteHealth;

    if (moving) {
        animation.request = requestAnimationFrame(animate);
    } else {
        animation.lastFrame = 0;
    }
}

function setEffect(name, visible, iconId, stacks = 0) {
    const element = get(`effect-${name}`);

    element.hidden = !visible;

    if (!visible) {
        return;
    }

    const column = iconId % 16;
    const row = Math.floor(iconId / 16);

    const x = column * 32;
    const y = row * 32;

    element.querySelector(".effect-icon")
        .style.backgroundPosition = `-${x}px -${y}px`;

    element.querySelector(".effect-stacks")
        .textContent = stacks > 0 ? String(stacks) : "";
}

function resolveSurvivalIcon(
    value,
    light,
    medium,
    heavy,
    critical
) {
    if (value <= 0) {
        return critical;
    }

    if (value <= 0.10) {
        return heavy;
    }

    if (value <= 0.25) {
        return medium;
    }

    if (value <= 0.50) {
        return light;
    }

    return -1;
}

function updateEffects(state) {
    const hunger = resolveSurvivalIcon(
        state.satiety,
        effectIcons.hungerLight,
        effectIcons.hungerMedium,
        effectIcons.hungerHeavy,
        effectIcons.hungerCritical
    );

    const thirst = resolveSurvivalIcon(
        state.hydration,
        effectIcons.thirstLight,
        effectIcons.thirstMedium,
        effectIcons.thirstHeavy,
        effectIcons.thirstCritical
    );

    setEffect(
        "hunger",
        hunger >= 0,
        hunger
    );

    setEffect(
        "thirst",
        thirst >= 0,
        thirst
    );

    setEffect(
        "bleeding",
        state.bleedingStacks > 0,
        effectIcons.bleeding,
        state.bleedingStacks
    );

    setEffect(
        "radiation",
        state.radiationStacks > 0,
        effectIcons.radiation,
        state.radiationStacks
    );

    setEffect(
        "intoxication",
        state.intoxicationStacks > 0,
        effectIcons.intoxication,
        state.intoxicationStacks
    );

    setEffect(
        "overload",
        state.isOverloaded,
        effectIcons.overload
    );
}

window.updateHud = function (state, playerName) {
    if (!state) {
        return;
    }

    elements.name.textContent =
        playerName || "ZSV JESUS";

    updateBarWidths(
        state.maxHitPoints,
        state.maxStamina
    );

    animation.maxHealth = state.maxHitPoints;

    animation.targetHealth = ratio(
        state.hitPoints,
        state.maxHitPoints
    );

    animation.targetStamina = ratio(
        state.stamina,
        state.maxStamina
    );

    animation.targetAbsoluteHealth = state.hitPoints;

    if (!animation.initialized) {
        animation.initialized = true;

        animation.health = animation.targetHealth;
        animation.damage = animation.targetHealth;
        animation.stamina = animation.targetStamina;
        animation.virtualHealth = state.hitPoints;

        renderValues();
    }

    updateEffects(state);

    elements.frame.classList.add("ready");

    if (!animation.request) {
        animation.request = requestAnimationFrame(animate);
    }
};