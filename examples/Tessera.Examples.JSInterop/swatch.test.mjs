import assert from "node:assert/strict";
import test from "node:test";
import { clearSwatch, paintColor, paintSwatch } from "./swatch.js";

function createPreview() {
    return {
        style: "",
        textContent: "",
        setAttribute(name, value) {
            assert.equal(name, "style");
            this.style = value;
        },
    };
}

test("accepts spaces, a leading hash, and mixed-case short hex input", () => {
    const preview = createPreview();
    assert.deepEqual(paintColor("  #aBc  ", preview),
        { hex: "#AABBCC", red: 170, green: 187, blue: 204 });
    assert.equal(preview.textContent, "#AABBCC");
    assert.equal(preview.style, "background-color: #AABBCC; color: black");
});

test("clears valid input and returns focus after painting", () => {
    const preview = createPreview();
    let focused = false;
    const field = { value: "  0012ab ", focus() { focused = true; } };
    assert.deepEqual(paintSwatch(field, preview),
        { hex: "#0012AB", red: 0, green: 18, blue: 171 });
    assert.equal(preview.style, "background-color: #0012AB; color: white");
    assert.equal(field.value, "");
    assert.equal(focused, true);
});

test("keeps invalid input available for correction without clearing the preview", () => {
    const preview = createPreview();
    paintColor("fff", preview);
    for (const value of ["", "#1234", "12 3456", "xyz", "##abc"]) {
        let focused = false;
        const field = { value, focus() { focused = true; } };
        assert.equal(paintSwatch(field, preview), null);
        assert.equal(field.value, value);
        assert.equal(focused, true);
        assert.equal(preview.textContent, "#FFFFFF");
        assert.equal(preview.style, "background-color: #FFFFFF; color: black");
    }
});

test("chooses readable text for saturated colors and near the contrast crossover", () => {
    for (const [hex, ink] of [
        ["#FF0000", "black"],
        ["#008000", "white"],
        ["#0000FF", "white"],
        ["#757575", "white"],
        ["#777777", "black"],
    ]) {
        const preview = createPreview();
        paintColor(hex, preview);
        assert.equal(preview.style, `background-color: ${hex}; color: ${ink}`, hex);
    }
});

test("clears the preview without keeping the previous text colour", () => {
    const preview = createPreview();
    paintColor("fff", preview);
    clearSwatch(preview);
    assert.equal(preview.textContent, "No color selected");
    assert.equal(preview.style, "background-color: #303440");
});
