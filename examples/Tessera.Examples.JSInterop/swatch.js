export function paintSwatch(field, preview) {
    const color = paintColor(field.value.trim(), preview);
    field.focus();
    if (color) field.value = "";
    return color;
}

export function paintColor(value, preview) {
    const digits = value.replace(/^#/, "");
    if (!/^(?:[\da-f]{3}|[\da-f]{6})$/i.test(digits)) return null;

    const hex = (digits.length === 3
        ? [...digits].map(digit => digit + digit).join("")
        : digits).toUpperCase();
    const [red, green, blue] = hex.match(/../g).map(pair => parseInt(pair, 16));
    const linear = [red, green, blue].map(channel => {
        const s = channel / 255;
        return s <= 0.04045 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
    });
    const luminance = 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2];
    const ink = luminance > 0.179 ? "black" : "white";
    preview.setAttribute("style", `background-color: #${hex}; color: ${ink}`);
    preview.textContent = "#" + hex;
    return { hex: "#" + hex, red, green, blue };
}

export function clearSwatch(preview) {
    preview.setAttribute("style", "background-color: #303440");
    preview.textContent = "No color selected";
}
