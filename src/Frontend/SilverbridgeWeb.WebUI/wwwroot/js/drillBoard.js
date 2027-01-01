// Draws a drill on a pitch, for the drill builder, the drill page and the small pictures in the library. It owns
// everything inside the element it is given, and all drawing happens in the browser, so dragging never waits for the
// server. The limits match DrillDiagram in the Coaching module, which checks them again.

const MAX_STEPS = 12;
const MAX_TOKENS = 60;
const MAX_LINES = 40;
const MAX_NOTE = 500;
const MAX_LABEL = 3;
const MAX_UNDO = 100;

const SVG = "http://www.w3.org/2000/svg";

// Pitch sizes in metres, so the markings and the run lengths are in proportion.
const PITCHES = {
    Full: { name: "Full pitch", width: 140, height: 90 },
    Half: { name: "Half pitch", width: 90, height: 75 },
    Grid: { name: "Plain grid", width: 100, height: 70 }
};

const TOKENS = {
    Player: { name: "Player", plural: "players", labelled: true },
    Opponent: { name: "Opponent", plural: "opponents", labelled: true },
    Coach: { name: "Coach", plural: "coaches", labelled: true },
    Ball: { name: "Ball", plural: "balls" },
    Cone: { name: "Cone", plural: "cones" },
    Goal: { name: "Goal", plural: "goals" }
};

// The dark ones have a white edge, so that they stand out from the grass.
const CONE_COLOURS = {
    Orange: { fill: "#ff8a1f", edge: "#18213b" },
    Yellow: { fill: "#ffe600", edge: "#18213b" },
    Red: { fill: "#d3202f", edge: "#fff" },
    Blue: { fill: "#1d6fe0", edge: "#fff" },
    White: { fill: "#fff", edge: "#18213b" }
};

const SCREEN = {
    grass: "#2f6d3c", marks: "#fff", edge: "#fff",
    lines: { Run: "#fff", Pass: "#ffe066", Solo: "#fff", Shot: "#ffb15c" }
};

// Dark on white, to save ink. Cones get a letter, because their colours look alike in black and white.
const PAPER = {
    grass: "#fff", marks: "#555", edge: "#111", isPaper: true,
    lines: { Run: "#111", Pass: "#111", Solo: "#111", Shot: "#111" }
};

const LINES = {
    Run: { name: "Run", meaning: "run without the ball" },
    Pass: { name: "Pass", meaning: "pass" },
    Solo: { name: "Solo", meaning: "run with the ball" },
    Shot: { name: "Shot", meaning: "shot" }
};

export function mount(root, diagram, options = {}, dotNet = null) {
    return new DrillBoard(root, diagram, options, dotNet);
}

class DrillBoard {
    constructor(root, diagram, { mode = "view", label = "Drill diagram" } = {}, dotNet) {
        this.root = root;
        this.mode = mode;
        this.label = label;
        this.dotNet = dotNet;
        this.diagram = readDiagram(diagram);
        this.stepIndex = 0;
        this.tool = "Move";
        this.coneColour = "Orange";
        this.selected = null;
        this.pendingStart = null;
        this.preview = null;
        this.cursor = null;
        this.held = false;
        this.undoStack = [];
        this.redoStack = [];
        this.isDirty = false;
        this.runs = 0;
        this.playing = 0;
        this.ink = mode === "print" ? PAPER : SCREEN;

        root.replaceChildren();
        if (mode === "print") {
            this.buildPrint();
            return;
        }

        this.svg = svg("svg", { class: "drill-board__pitch", focusable: "false" });

        if (mode === "thumbnail") {
            this.svg.setAttribute("aria-hidden", "true");
            root.append(this.svg);
        } else if (mode === "edit") {
            this.buildEditor();
        } else {
            this.buildViewer();
        }

        this.draw();
    }

    get step() {
        return this.diagram.steps[this.stepIndex];
    }

    get pitch() {
        return PITCHES[this.diagram.pitch];
    }

    /** The size of a player on the pitch, in metres. Larger than life, so that it can be read and tapped on a phone. */
    get radius() {
        return this.pitch.width * 0.027;
    }

    /** UTF-8 JSON, so that .NET can stream it: a big drawing is over SignalR's message limit. "null" for an empty one. */
    getDiagram() {
        const isEmpty = this.diagram.steps.every(step => !step.tokens.length && !step.lines.length && !step.note?.trim());
        const steps = this.diagram.steps.map(step => ({ ...step, note: step.note?.trim() || null }));
        return new TextEncoder().encode(JSON.stringify(isEmpty ? null : { pitch: this.diagram.pitch, steps }));
    }

    dispose() {
        this.stop();
        this.root.replaceChildren();
    }

    // ---- Page elements ----

    buildViewer() {
        this.svg.setAttribute("role", "img");
        this.root.append(this.svg);

        if (this.diagram.steps.length > 1) {
            this.root.append(this.buildPlayback());
        }

        this.notes = html("ol", { class: "drill-board__notes" });
        this.diagram.steps.forEach((step, index) => {
            const item = html("li", {}, step.note || (this.diagram.steps.length > 1 ? "No note for this step" : ""));
            item.addEventListener("click", () => { this.stop(); this.goTo(index); });
            this.notes.append(item);
        });

        if (this.diagram.steps.some(step => step.note)) {
            this.root.append(this.notes);
        }

        this.root.append(this.buildLegend());
    }

    /** Every step next to each other, and a key for what is drawn. */
    buildPrint() {
        const steps = this.diagram.steps;
        const figures = html("div", { class: "drill-board__figures" });
        steps.forEach((step, index) => {
            this.stepIndex = index;
            const name = steps.length > 1 ? `Step ${index + 1}` : "";
            this.svg = svg("svg", {
                class: "drill-board__pitch", focusable: "false", role: "img",
                "aria-label": `${[this.label, name].filter(Boolean).join(", ")}. ${this.summary()}`
            });
            this.drawPitch();
            const figure = html("figure", {}, this.svg);
            const caption = [name, step.note].filter(Boolean).join(": ");
            if (caption) {
                figure.append(html("figcaption", {}, caption));
            }
            figures.append(figure);
        });

        const tokens = steps.flatMap(step => step.tokens);
        const lines = steps.flatMap(step => step.lines);
        const key = html("ul", { class: "drill-board__legend", "aria-label": "Key" });
        const add = (kind, text, colour) => key.append(html("li", {}, icon(kind, colour, PAPER), text));
        for (const [kind, { name }] of Object.entries(TOKENS).filter(([kind]) => tokens.some(token => token.kind === kind))) {
            if (kind === "Cone") {
                Object.keys(CONE_COLOURS)
                    .filter(colour => tokens.some(token => token.kind === kind && coneColourOf(token) === colour))
                    .forEach(colour => add(kind, `${colour} cone`, colour));
            } else {
                add(kind, name);
            }
        }
        Object.entries(LINES).filter(([kind]) => lines.some(line => line.kind === kind)).forEach(([kind, { name }]) => add(kind, name));
        this.root.append(figures, key);
    }

    buildEditor() {
        const pitchPicker = html("select", { "aria-label": "Pitch" });
        for (const [key, pitch] of Object.entries(PITCHES)) {
            pitchPicker.append(html("option", { value: key }, pitch.name));
        }
        pitchPicker.addEventListener("change", () => this.change(() => { this.diagram.pitch = pitchPicker.value; }));
        this.pitchPicker = pitchPicker;

        this.toolButtons = {};
        const toolButton = (key, name, title) => {
            const button = this.button(name, () => this.selectTool(key), { "aria-pressed": "false", title });
            button.prepend(icon(key));
            this.toolButtons[key] = button;
            return button;
        };

        this.undoButton = this.button("Undo", () => this.undo());
        this.redoButton = this.button("Redo", () => this.redo());
        this.deleteButton = this.button("Delete", () => this.deleteSelected());
        this.labelInput = html("input", { type: "text", maxlength: MAX_LABEL, size: 4, autocomplete: "off" });
        this.labelInput.addEventListener("input", () => this.relabel(this.labelInput.value));
        this.labelInput.addEventListener("change", () => { this.labelSnapshotTaken = false; });
        this.labelField = html("label", { class: "drill-board__label" }, "Number or letters ", this.labelInput);

        this.colourButtons = {};
        this.colourGroup = group("Cone colour", ...Object.keys(CONE_COLOURS).map(colour => {
            const button = this.button(colour, () => this.chooseConeColour(colour));
            button.prepend(icon("Cone", colour));
            this.colourButtons[colour] = button;
            return button;
        }));

        this.root.append(
            html("div", { class: "drill-board__tools" },
                group("Pitch", pitchPicker),
                group("Place", ...Object.entries(TOKENS).map(([key, token]) => toolButton(key, token.name))),
                group("Draw", ...Object.entries(LINES).map(([key, line]) => toolButton(key, line.name, `Draw a ${line.meaning}`))),
                group("Change", toolButton("Move", "Move"), this.deleteButton, this.undoButton, this.redoButton, this.labelField),
                this.colourGroup));

        this.hint = html("p", { class: "drill-board__hint", role: "status" });
        this.root.append(this.hint);

        this.svg.setAttribute("tabindex", "0");
        this.svg.setAttribute("role", "application");
        this.svg.setAttribute("aria-roledescription", "drill drawing");
        this.svg.classList.add("drill-board__pitch--editable");
        this.svg.addEventListener("pointerdown", event => this.pointerDown(event));
        this.svg.addEventListener("pointermove", event => this.pointerMove(event));
        this.svg.addEventListener("pointerup", event => this.pointerUp(event));
        this.svg.addEventListener("pointercancel", () => this.cancelPointer());
        this.svg.addEventListener("keydown", event => this.keyDown(event));
        this.svg.addEventListener("focus", () => this.focused());
        this.svg.addEventListener("blur", () => { this.cursor = null; this.held = false; this.draw(); });
        this.root.append(this.svg);

        this.stepButtons = html("div", { class: "drill-board__step-buttons" });
        this.addStepButton = this.button("Add step", () => this.addStep());
        this.removeStepButton = this.button("Remove step", () => this.removeStep());
        this.note = html("textarea", { rows: 2, maxlength: MAX_NOTE });
        this.note.addEventListener("input", () => {
            if (!this.noteSnapshotTaken) {
                this.remember();
                this.noteSnapshotTaken = true;
            }
            this.step.note = this.note.value;
            this.refreshButtons();
        });
        this.note.addEventListener("change", () => { this.noteSnapshotTaken = false; });

        this.root.append(
            html("div", { class: "drill-board__steps" },
                group("Steps", this.stepButtons, this.addStepButton, this.removeStepButton),
                this.buildPlayback()),
            html("label", { class: "drill-board__note" }, "What happens in this step", this.note),
            this.buildLegend());

        this.selectTool("Player");
    }

    buildPlayback() {
        this.playButton = this.button("Play", () => (this.playing ? this.stop() : this.play()));
        this.previousButton = this.button("Previous", () => { this.stop(); this.goTo(this.stepIndex - 1); });
        this.nextButton = this.button("Next", () => { this.stop(); this.goTo(this.stepIndex + 1); });
        this.position = html("span", { class: "drill-board__position", "aria-live": "polite" });
        const playback = html("div", { class: "drill-board__playback", role: "group", "aria-label": "Play the drill" });
        playback.append(this.previousButton, this.playButton, this.nextButton, this.position);
        return playback;
    }

    buildLegend() {
        const legend = html("ul", { class: "drill-board__legend", "aria-label": "What the lines mean" });
        for (const [key, line] of Object.entries(LINES)) {
            legend.append(html("li", {}, icon(key), `${line.name}: ${line.meaning}`));
        }
        return legend;
    }

    button(text, action, attributes = {}) {
        const button = html("button", { type: "button", ...attributes }, text);
        button.addEventListener("click", action);
        return button;
    }

    // ---- Changes ----

    remember() {
        this.undoStack.push(this.snapshot());
        if (this.undoStack.length > MAX_UNDO) {
            this.undoStack.shift();
        }
        this.redoStack = [];

        if (!this.isDirty) {
            this.isDirty = true;
            this.dotNet?.invokeMethodAsync("OnDrawingChanged");
        }
    }

    change(action) {
        this.stop();
        this.remember();
        action();
        this.draw();
    }

    snapshot() {
        return JSON.stringify({ diagram: this.diagram, stepIndex: this.stepIndex });
    }

    restore(from, to) {
        if (!from.length) {
            return;
        }
        this.stop();
        to.push(this.snapshot());
        Object.assign(this, JSON.parse(from.pop()));
        this.clearTransient();
        this.draw();
    }

    undo() {
        this.restore(this.undoStack, this.redoStack);
    }

    redo() {
        this.restore(this.redoStack, this.undoStack);
    }

    clearTransient() {
        this.selected = null;
        this.pendingStart = null;
        this.preview = null;
        this.held = false;
        this.drag = null;
        this.noteSnapshotTaken = false;
        this.labelSnapshotTaken = false;
    }

    selectTool(tool) {
        this.stop();
        this.tool = tool;
        this.clearTransient();
        for (const [key, button] of Object.entries(this.toolButtons)) {
            button.setAttribute("aria-pressed", String(key === tool));
        }
        this.say(tool === "Move"
            ? "Drag anything to move it, or tap it to select it."
            : tool in LINES
                ? `Drag from where the ${LINES[tool].name.toLowerCase()} starts to where it ends, or tap both ends.`
                : `Tap the pitch to place a ${TOKENS[tool].name.toLowerCase()}. Drag to move one.`);
        this.draw();
    }

    placeToken(kind, point) {
        if (this.step.tokens.length >= MAX_TOKENS) {
            this.say(`A step can have up to ${MAX_TOKENS} players and items.`);
            return;
        }
        this.change(() => {
            const token = { id: this.newId(), kind, label: this.newLabel(kind), x: round(point.x), y: round(point.y) };
            if (kind === "Cone") {
                token.colour = this.coneColour;
            }
            this.step.tokens.push(token);
            this.selected = { token: token.id, isNew: true };
        });
    }

    newId() {
        const used = this.diagram.steps.flatMap(step => step.tokens).map(token => Number(/^t(\d+)$/.exec(token.id)?.[1] ?? 0));
        return `t${Math.max(0, ...used) + 1}`;
    }

    newLabel(kind) {
        if (kind === "Coach") {
            return "C";
        }
        if (!TOKENS[kind].labelled) {
            return null;
        }
        const used = new Set(this.step.tokens.filter(token => token.kind === kind).map(token => token.label));
        let number = 1;
        while (used.has(String(number))) {
            number++;
        }
        return String(number);
    }

    relabel(value) {
        const token = this.selectedToken();
        if (!token) {
            return;
        }
        if (!this.labelSnapshotTaken) {
            this.remember();
            this.labelSnapshotTaken = true;
        }
        // A player keeps their number for the whole drill.
        for (const step of this.diagram.steps) {
            const same = step.tokens.find(candidate => candidate.id === token.id);
            if (same) {
                same.label = value.trim().slice(0, MAX_LABEL) || null;
            }
        }
        this.drawPitch();
        this.refreshButtons();
    }

    /**
     * Sets the colour of the next cones, and of a cone that was tapped. A cone that was only just placed keeps its colour,
     * so that a coach can put down a few of one colour and then a few of another.
     */
    chooseConeColour(colour) {
        this.coneColour = colour;
        const token = this.selectedToken();
        if (token?.kind === "Cone" && !this.selected.isNew) {
            this.change(() => {
                // Like a player's number, a cone's colour is the same for the whole drill.
                for (const step of this.diagram.steps) {
                    const same = step.tokens.find(candidate => candidate.id === token.id);
                    if (same) {
                        same.colour = colour;
                    }
                }
            });
            this.say(`Changed to a ${describe(token)}.`);
        } else {
            this.selected = null;
            this.draw();
            this.say(`The next cones will be ${colour.toLowerCase()}. Tap a cone to change its colour.`);
        }
    }

    addLine(kind, start, end) {
        if (this.step.lines.length >= MAX_LINES) {
            this.say(`A step can have up to ${MAX_LINES} lines.`);
            return;
        }
        this.change(() => {
            const from = this.snap(start);
            const to = this.snap(end);
            this.step.lines.push({ kind, x1: round(from.x), y1: round(from.y), x2: round(to.x), y2: round(to.y) });
            this.selected = { line: this.step.lines.length - 1 };
        });
    }

    deleteSelected() {
        if (!this.selected) {
            return;
        }
        this.change(() => {
            if (this.selected.token) {
                this.step.tokens = this.step.tokens.filter(token => token.id !== this.selected.token);
            } else {
                this.step.lines.splice(this.selected.line, 1);
            }
            this.selected = null;
            this.held = false;
        });
        this.say("Deleted.");
    }

    /** The next step starts where this one ends: runners are at the end of their run, the ball is where it was played. */
    addStep() {
        if (this.diagram.steps.length >= MAX_STEPS) {
            this.say(`A drill can have up to ${MAX_STEPS} steps.`);
            return;
        }
        this.change(() => {
            const tokens = structuredClone(this.step.tokens);
            const moved = new Set();
            const isNear = kind => token => (kind === "Ball" ? token.kind === "Ball" : ["Player", "Opponent", "Coach"].includes(token.kind));
            for (const line of this.step.lines) {
                const start = { x: line.x1, y: line.y1 };
                const carriesBall = line.kind !== "Run";
                const moves = line.kind === "Run" ? ["Person"] : line.kind === "Solo" ? ["Person", "Ball"] : ["Ball"];
                for (const mover of moves) {
                    const token = this.nearest(this.step.tokens.filter(isNear(mover)), start, this.radius * (carriesBall ? 3.5 : 1.5));
                    if (token && !moved.has(token.id)) {
                        moved.add(token.id);
                        const copy = tokens.find(candidate => candidate.id === token.id);
                        const offset = mover === "Ball" && line.kind === "Solo" ? { x: token.x - line.x1, y: token.y - line.y1 } : { x: 0, y: 0 };
                        copy.x = round(clamp(line.x2 + offset.x));
                        copy.y = round(clamp(line.y2 + offset.y));
                    }
                }
            }
            this.diagram.steps.splice(this.stepIndex + 1, 0, { note: null, tokens, lines: [] });
            this.stepIndex++;
            this.clearTransient();
        });
        this.say(`Step ${this.stepIndex + 1} added. Everyone starts it where the last step ended.`);
    }

    removeStep() {
        if (this.diagram.steps.length === 1) {
            return;
        }
        this.change(() => {
            this.diagram.steps.splice(this.stepIndex, 1);
            this.stepIndex = Math.min(this.stepIndex, this.diagram.steps.length - 1);
            this.clearTransient();
        });
        this.say("Step removed. Undo brings it back.");
    }

    goTo(index) {
        this.stepIndex = Math.max(0, Math.min(index, this.diagram.steps.length - 1));
        this.clearTransient();
        this.draw();
    }

    // ---- Mouse and touch ----

    pointerDown(event) {
        if (event.button !== 0 || this.drag) {
            return;
        }
        this.stop();
        const point = this.toPoint(event);
        this.cursor = null;
        this.held = false;
        this.drag = { pointer: event.pointerId, from: point, moved: false };
        this.svg.setPointerCapture(event.pointerId);

        if (this.tool in LINES) {
            this.drag.line = true;
            return;
        }

        const token = this.tokenAt(point, event.pointerType === "mouse" ? 1.2 : 1.8);
        if (token) {
            this.selected = { token: token.id };
            this.drag.token = token;
            this.drag.offset = { x: token.x - point.x, y: token.y - point.y };
        } else if (this.tool === "Move") {
            const line = this.lineAt(point);
            this.selected = line < 0 ? null : { line };
            this.drag.grip = line < 0 ? null : this.grip(line, point);
        } else {
            this.drag.place = true;
        }
        this.draw();
    }

    pointerMove(event) {
        const drag = this.drag;
        if (!drag || drag.pointer !== event.pointerId) {
            return;
        }
        const point = this.toPoint(event);
        if (!drag.moved && this.distance(drag.from, point) < this.radius * 0.4) {
            return;
        }

        if (drag.token) {
            if (!drag.moved) {
                this.remember();
            }
            drag.token.x = round(clamp(point.x + drag.offset.x));
            drag.token.y = round(clamp(point.y + drag.offset.y));
        } else if (drag.grip) {
            if (!drag.moved) {
                this.remember();
            }
            this.moveLine(drag.grip, point);
        } else if (drag.line) {
            this.preview = { kind: this.tool, from: this.snap(drag.from), to: this.snap(point) };
        }
        drag.moved = true;
        this.drawPitch();
    }

    pointerUp(event) {
        const drag = this.drag;
        if (!drag || drag.pointer !== event.pointerId) {
            return;
        }
        const point = this.toPoint(event);
        this.drag = null;
        this.preview = null;

        if (drag.place) {
            this.placeToken(this.tool, point);
        } else if (drag.line && drag.moved) {
            this.pendingStart = null;
            this.addLine(this.tool, drag.from, point);
        } else if (drag.line) {
            this.lineTap(point);
        }
        this.draw();
    }

    cancelPointer() {
        this.drag = null;
        this.preview = null;
        this.draw();
    }

    lineTap(point) {
        if (!this.pendingStart) {
            this.pendingStart = this.snap(point);
            this.say(`Now choose where the ${LINES[this.tool].name.toLowerCase()} ends.`);
        } else if (this.distance(this.pendingStart, point) > this.radius) {
            const start = this.pendingStart;
            this.pendingStart = null;
            this.addLine(this.tool, start, point);
        }
    }

    // ---- Keyboard ----

    focused() {
        if (this.svg.matches(":focus-visible") && !this.drag) {
            this.cursor = { x: 50, y: 50 };
            this.say("Use the arrow keys to move around the pitch and Enter to place, draw or pick up. Delete removes, Escape cancels.");
            this.draw();
        }
    }

    keyDown(event) {
        const command = event.ctrlKey || event.metaKey;
        if (command && event.key.toLowerCase() === "z") {
            event.preventDefault();
            (event.shiftKey ? this.redo() : this.undo());
            return;
        }
        if (command && event.key.toLowerCase() === "y") {
            event.preventDefault();
            this.redo();
            return;
        }
        if (command || event.altKey) {
            return;
        }

        const distance = event.shiftKey ? 10 : 2;
        const move = { ArrowLeft: [-distance, 0], ArrowRight: [distance, 0], ArrowUp: [0, -distance], ArrowDown: [0, distance] }[event.key];
        if (move) {
            event.preventDefault();
            this.stop();
            this.cursor ??= { x: 50, y: 50 };
            this.cursor = { x: clamp(this.cursor.x + move[0]), y: clamp(this.cursor.y + move[1]) };
            const token = this.held && this.selectedToken();
            if (token) {
                token.x = round(this.cursor.x);
                token.y = round(this.cursor.y);
            } else if (this.held) {
                this.moveLine(this.heldLine, this.cursor);
            }
            this.preview = this.pendingStart ? { kind: this.tool, from: this.pendingStart, to: this.cursor } : null;
            this.drawPitch();
            this.sayPosition();
        } else if (event.key === "Enter" || event.key === " ") {
            event.preventDefault();
            this.cursor ??= { x: 50, y: 50 };
            this.keyAction();
        } else if (event.key === "Delete" || event.key === "Backspace") {
            event.preventDefault();
            this.deleteSelected();
        } else if (event.key === "Escape" && (this.pendingStart || this.held || this.selected)) {
            event.preventDefault();
            this.clearTransient();
            this.draw();
        }
    }

    keyAction() {
        if (this.held) {
            this.held = false;
            this.say("Put down.");
        } else if (this.tool in LINES) {
            this.preview = null;
            this.lineTap(this.cursor);
        } else if (this.tool === "Move") {
            const token = this.tokenAt(this.cursor, 1.5);
            const line = token ? -1 : this.lineAt(this.cursor);
            this.selected = token ? { token: token.id } : line < 0 ? null : { line };
            if (token) {
                this.remember();
                this.held = true;
                this.cursor = { x: token.x, y: token.y };
                this.say(`Picked up ${describe(token)}. Move it with the arrow keys, then press Enter.`);
            } else if (line >= 0) {
                this.remember();
                this.held = true;
                this.heldLine = this.grip(line, this.cursor);
                this.say(`Picked up a ${LINES[this.step.lines[line].kind].name.toLowerCase()}. Move it with the arrow keys, then press Enter. Delete removes it.`);
            } else {
                this.say("Nothing here.");
            }
        } else {
            const count = this.step.tokens.length;
            this.placeToken(this.tool, this.cursor);
            if (this.step.tokens.length > count) {
                this.say(`Placed ${describe(this.step.tokens.at(-1))}.`);
            }
        }
        this.draw();
    }

    /** Remembers a line and where it was picked up. */
    grip(index, from) {
        const line = this.step.lines[index];
        return { line, start: { ...line }, from };
    }

    /** Moves both ends by the same amount, and keeps both on the pitch. */
    moveLine({ line, start, from }, to) {
        const shift = (a, b, by) => Math.max(-Math.min(a, b), Math.min(100 - Math.max(a, b), by));
        const x = shift(start.x1, start.x2, to.x - from.x);
        const y = shift(start.y1, start.y2, to.y - from.y);
        Object.assign(line, {
            x1: round(start.x1 + x), y1: round(start.y1 + y), x2: round(start.x2 + x), y2: round(start.y2 + y)
        });
    }

    sayPosition() {
        const token = this.held ? null : this.tokenAt(this.cursor, 1.2);
        this.say(token ? `On ${describe(token)}.` : `${Math.round(this.cursor.x)}% across, ${Math.round(this.cursor.y)}% down.`);
    }

    say(text) {
        if (this.hint) {
            this.hint.textContent = text;
        }
    }

    // ---- Finding things ----

    toPoint(event) {
        const matrix = this.svg.getScreenCTM().inverse();
        const point = new DOMPoint(event.clientX, event.clientY).matrixTransform(matrix);
        return { x: clamp(point.x / this.pitch.width * 100), y: clamp(point.y / this.pitch.height * 100) };
    }

    toMetres(point) {
        return { x: point.x / 100 * this.pitch.width, y: point.y / 100 * this.pitch.height };
    }

    distance(a, b) {
        const from = this.toMetres(a);
        const to = this.toMetres(b);
        return Math.hypot(from.x - to.x, from.y - to.y);
    }

    nearest(tokens, point, within) {
        let best = null;
        let bestDistance = within;
        for (const token of tokens) {
            const distance = this.distance(token, point);
            if (distance <= bestDistance) {
                best = token;
                bestDistance = distance;
            }
        }
        return best;
    }

    tokenAt(point, reach) {
        return this.nearest(this.step.tokens, point, this.radius * reach);
    }

    lineAt(point) {
        const at = this.toMetres(point);
        let best = -1;
        let bestDistance = this.radius;
        this.step.lines.forEach((line, index) => {
            const from = this.toMetres({ x: line.x1, y: line.y1 });
            const to = this.toMetres({ x: line.x2, y: line.y2 });
            const length = (to.x - from.x) ** 2 + (to.y - from.y) ** 2 || 1;
            const along = Math.max(0, Math.min(1, ((at.x - from.x) * (to.x - from.x) + (at.y - from.y) * (to.y - from.y)) / length));
            const distance = Math.hypot(at.x - from.x - along * (to.x - from.x), at.y - from.y - along * (to.y - from.y));
            if (distance <= bestDistance) {
                best = index;
                bestDistance = distance;
            }
        });
        return best;
    }

    /** A line drawn to or from a player joins them exactly. */
    snap(point) {
        const token = this.nearest(this.step.tokens.filter(candidate => candidate.kind !== "Goal"), point, this.radius * 1.2);
        return token ? { x: token.x, y: token.y } : point;
    }

    selectedToken() {
        return this.selected?.token ? this.step.tokens.find(token => token.id === this.selected.token) : null;
    }

    // ---- Playback ----

    async play() {
        const run = this.playing = ++this.runs;
        const isCurrent = () => this.playing === run;
        if (this.stepIndex === this.diagram.steps.length - 1) {
            this.stepIndex = 0;
        }
        this.clearTransient();
        this.draw();
        this.setPlayLabel();

        while (isCurrent() && this.stepIndex < this.diagram.steps.length - 1) {
            await wait(900);
            if (!isCurrent()) {
                return;
            }
            await this.animateToNext(isCurrent);
            if (!isCurrent()) {
                return;
            }
            this.stepIndex++;
            this.draw();
        }

        if (isCurrent()) {
            this.stop();
        }
    }

    stop() {
        if (this.playing) {
            this.playing = 0;
            this.setPlayLabel();
            this.drawPitch();
        }
    }

    setPlayLabel() {
        if (this.playButton) {
            this.playButton.textContent = this.playing ? "Stop" : "Play";
        }
    }

    animateToNext(isCurrent) {
        if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
            return Promise.resolve();
        }
        const next = new Map(this.diagram.steps[this.stepIndex + 1].tokens.map(token => [token.id, token]));
        const duration = 1100;
        return new Promise(resolve => {
            let started;
            const frame = now => {
                if (!isCurrent()) {
                    resolve();
                    return;
                }
                started ??= now;
                const progress = Math.min(1, (now - started) / duration);
                const eased = progress * progress * (3 - 2 * progress);
                this.drawPitch(this.step.tokens.map(token => {
                    const target = next.get(token.id) ?? token;
                    return { ...token, x: token.x + (target.x - token.x) * eased, y: token.y + (target.y - token.y) * eased };
                }));
                if (progress < 1) {
                    requestAnimationFrame(frame);
                } else {
                    resolve();
                }
            };
            requestAnimationFrame(frame);
        });
    }

    // ---- Drawing ----

    draw() {
        this.drawPitch();

        if (this.mode === "thumbnail") {
            return;
        }

        const count = this.diagram.steps.length;
        const summary = `${this.label}. ${count > 1 ? `Step ${this.stepIndex + 1} of ${count}. ` : ""}${this.summary()}`;
        this.svg.setAttribute("aria-label", summary);

        if (this.position) {
            this.position.textContent = `Step ${this.stepIndex + 1} of ${count}`;
            this.previousButton.disabled = this.stepIndex === 0;
            this.nextButton.disabled = this.stepIndex === count - 1;
            this.playButton.disabled = count === 1;
        }

        this.notes?.childNodes.forEach((note, index) => note.toggleAttribute("data-current", index === this.stepIndex && count > 1));

        if (this.mode === "edit") {
            this.pitchPicker.value = this.diagram.pitch;
            if (this.note !== document.activeElement || this.note.value !== (this.step.note ?? "")) {
                this.note.value = this.step.note ?? "";
            }
            this.stepButtons.replaceChildren(...this.diagram.steps.map((_, index) => this.button(
                String(index + 1),
                () => { this.stop(); this.goTo(index); this.stepButtons.children[index].focus(); },
                { "aria-label": `Step ${index + 1}`, "aria-pressed": String(index === this.stepIndex) })));
            this.addStepButton.disabled = count >= MAX_STEPS;
            this.removeStepButton.disabled = count === 1;
            this.refreshButtons();
        }
    }

    refreshButtons() {
        this.undoButton.disabled = !this.undoStack.length;
        this.redoButton.disabled = !this.redoStack.length;
        this.deleteButton.disabled = !this.selected;
        const token = this.selectedToken();
        this.labelField.hidden = !token || !TOKENS[token.kind].labelled;
        if (token && this.labelInput !== document.activeElement) {
            this.labelInput.value = token.label ?? "";
        }

        // Not during a drag: showing the colours moves the pitch.
        const isCone = token?.kind === "Cone";
        if (!this.drag) {
            this.colourGroup.hidden = !isCone && this.tool !== "Cone";
        }
        const colour = isCone && !this.selected.isNew ? coneColourOf(token) : this.coneColour;
        for (const [key, button] of Object.entries(this.colourButtons)) {
            button.setAttribute("aria-pressed", String(key === colour));
        }
    }

    summary() {
        const parts = Object.entries(TOKENS).flatMap(([kind, { name, plural }]) => {
            const tokens = this.step.tokens.filter(token => token.kind === kind);
            const count = (matching, description = "") =>
                matching.length ? [`${matching.length} ${description}${matching.length === 1 ? name.toLowerCase() : plural}`] : [];
            return kind === "Cone"
                ? Object.keys(CONE_COLOURS).flatMap(colour => count(tokens.filter(token => coneColourOf(token) === colour), `${colour.toLowerCase()} `))
                : count(tokens);
        });
        const lines = this.step.lines.length;
        if (lines) {
            parts.push(`${lines} ${lines === 1 ? "movement" : "movements"}`);
        }
        return parts.length ? `Shows ${parts.join(", ")}.` : "Nothing drawn yet.";
    }

    drawPitch(tokens = this.step.tokens) {
        const { width, height } = this.pitch;
        const margin = this.radius * 0.8;
        this.svg.setAttribute("viewBox", `${-margin} ${-margin} ${width + margin * 2} ${height + margin * 2}`);

        this.svg.style.setProperty("--pitch-ratio", (width + margin * 2) / (height + margin * 2));

        const lines = this.step.lines.map((line, index) => drawLine(
            line.kind,
            this.toMetres({ x: line.x1, y: line.y1 }),
            this.toMetres({ x: line.x2, y: line.y2 }),
            this.radius,
            this.isOnToken({ x: line.x2, y: line.y2 }),
            this.selected?.line === index,
            this.ink));

        const drawn = [
            svg("rect", { x: -margin, y: -margin, width: width + margin * 2, height: height + margin * 2, fill: this.ink.grass }),
            ...drawMarkings(this.diagram.pitch, width, height, this.ink),
            ...lines,
            ...tokens.map(token => drawToken(token, this.toMetres(token), this.radius, this.selected?.token === token.id, this.ink))
        ];

        if (this.preview) {
            const preview = drawLine(this.preview.kind, this.toMetres(this.preview.from), this.toMetres(this.preview.to), this.radius, false, false);
            preview.setAttribute("opacity", "0.7");
            drawn.push(preview);
        }
        if (this.pendingStart) {
            const { x, y } = this.toMetres(this.pendingStart);
            drawn.push(svg("circle", { cx: x, cy: y, r: this.radius * 1.3, fill: "none", stroke: "#fccf02", "stroke-width": this.radius * 0.25 }));
        }
        if (this.cursor) {
            const { x, y } = this.toMetres(this.cursor);
            const size = this.radius * 1.6;
            drawn.push(svg("path", {
                class: "drill-board__cursor",
                d: `M${x - size} ${y}H${x + size}M${x} ${y - size}V${y + size}`,
                stroke: "#fccf02", "stroke-width": this.radius * 0.25
            }));
        }
        this.svg.replaceChildren(...drawn);
    }

    isOnToken(point) {
        return this.step.tokens.some(token => token.kind !== "Ball" && token.kind !== "Goal" && this.distance(token, point) < this.radius * 0.5);
    }
}

function readDiagram(diagram) {
    const steps = (diagram?.steps ?? []).map(step => ({
        note: step.note ?? null,
        tokens: step.tokens.map(token => ({ ...token })),
        lines: step.lines.map(line => ({ ...line }))
    }));
    return {
        pitch: diagram?.pitch in PITCHES ? diagram.pitch : "Half",
        steps: steps.length ? steps : [{ note: null, tokens: [], lines: [] }]
    };
}

/** Gaelic pitch markings. `at` turns metres from the end line and metres across the pitch into a place in the drawing. */
function drawMarkings(pitch, width, height, ink) {
    const style = { fill: "none", stroke: ink.marks, "stroke-opacity": 0.5, "stroke-width": 0.35 };
    const marks = [svg("rect", { x: 0, y: 0, width, height, ...style })];
    const path = points => marks.push(svg("path", { d: `M${points.map(([x, y]) => `${x.toFixed(2)} ${y.toFixed(2)}`).join("L")}`, ...style }));

    if (pitch === "Grid") {
        for (let x = 10; x < width; x += 10) {
            path([[x, 0], [x, height]]);
        }
        for (let y = 10; y < height; y += 10) {
            path([[0, y], [width, y]]);
        }
        marks.forEach(mark => mark.setAttribute("stroke-opacity", "0.28"));
        return marks;
    }

    const across = pitch === "Full" ? height : width;
    const middle = across / 2;
    const end = at => {
        for (const distance of [13, 20, 45, 65]) {
            path([at(distance, 0), at(distance, across)]);
        }
        for (const [depth, size] of [[4.5, 14], [13, 19]]) {
            path([at(0, middle - size / 2), at(depth, middle - size / 2), at(depth, middle + size / 2), at(0, middle + size / 2)]);
        }
        path(arc(at, 20, 13, 0, middle));
        path(arc(at, 0, 40, 20, middle));
        for (const post of [-3.25, 3.25]) {
            const [x, y] = at(0, middle + post);
            marks.push(svg("circle", { cx: x, cy: y, r: 0.7, fill: ink.marks }));
        }
    };

    if (pitch === "Full") {
        end((distance, side) => [distance, side]);
        end((distance, side) => [width - distance, side]);
        path([[width / 2, 0], [width / 2, height]]);
    } else {
        end((distance, side) => [side, distance]);
        path([[0, 70], [width, 70]]);
    }
    return marks;
}

/** The part of a circle, centred on the middle of the pitch, that is more than `from` metres from the end line. */
function arc(at, centre, radius, from, middle) {
    const limit = Math.acos(Math.max(-1, Math.min(1, (Math.max(from, centre) - centre) / radius)));
    return Array.from({ length: 33 }, (_, index) => {
        const angle = -limit + (2 * limit * index) / 32;
        return at(centre + radius * Math.cos(angle), middle + radius * Math.sin(angle));
    });
}

function drawToken(token, { x, y }, radius, isSelected, ink = SCREEN) {
    const drawn = svg("g", { transform: `translate(${x.toFixed(2)} ${y.toFixed(2)})`, "data-token": token.id });
    const outline = { stroke: ink.edge, "stroke-width": radius * 0.14 };
    const r = radius;

    if (isSelected) {
        drawn.append(svg("circle", { r: r * 1.5, fill: "none", stroke: "#fccf02", "stroke-width": r * 0.25 }));
    }

    switch (token.kind) {
        case "Player":
            drawn.append(svg("circle", { r, fill: "#263c9f", ...outline }));
            break;
        case "Opponent":
            drawn.append(svg("rect", { x: -r * 0.9, y: -r * 0.9, width: r * 1.8, height: r * 1.8, fill: "#a51d2d", ...outline }));
            break;
        case "Coach":
            drawn.append(svg("path", { d: `M0 ${-r * 1.25}L${r * 1.25} 0L0 ${r * 1.25}L${-r * 1.25} 0Z`, fill: "#18213b", ...outline }));
            break;
        case "Ball":
            drawn.append(svg("circle", { r: r * 0.5, fill: "#fff", stroke: "#18213b", "stroke-width": r * 0.18 }));
            break;
        case "Cone": {
            const { fill, edge } = CONE_COLOURS[coneColourOf(token)];
            const letter = { x: r * 0.75, y: r * 0.5, fill: ink.edge, stroke: "#fff", "stroke-width": r * 0.25, "paint-order": "stroke" };
            drawn.append(svg("path", { d: `M0 ${-r * 0.7}L${r * 0.65} ${r * 0.55}H${-r * 0.65}Z`, fill, stroke: ink.isPaper ? ink.edge : edge, "stroke-width": r * 0.1 }));
            if (ink.isPaper) {
                drawn.append(svg("text", { ...letter, "font-size": r * 1.2, "font-weight": 700, "font-family": "Inter, sans-serif" }, coneColourOf(token)[0]));
            }
            break;
        }
        case "Goal":
            drawn.append(svg("path", { d: `M${-r * 1.3} ${-r * 1.2}V${r}M${r * 1.3} ${-r * 1.2}V${r}M${-r * 1.3} 0H${r * 1.3}`, fill: "none", stroke: ink.edge, "stroke-width": r * 0.3 }));
            break;
    }

    if (token.label) {
        const size = token.label.length > 2 ? 0.85 : 1.15;
        drawn.append(svg("text", {
            "text-anchor": "middle", "dominant-baseline": "central", fill: "#fff",
            "font-size": r * size, "font-weight": 700, "font-family": "Inter, sans-serif"
        }, token.label));
    }
    return drawn;
}

/** Each kind has its own pattern as well as colour, so the drawing also works in black and white. */
function drawLine(kind, from, to, radius, endsOnToken, isSelected, ink = SCREEN) {
    const length = Math.hypot(to.x - from.x, to.y - from.y) || 0.01;
    const direction = { x: (to.x - from.x) / length, y: (to.y - from.y) / length };
    const tip = Math.max(length * 0.4, endsOnToken ? length - radius * 1.15 : length);
    const head = Math.min(radius * 0.9, tip * 0.5);
    const place = (along, side) => `${(from.x + direction.x * along - direction.y * side).toFixed(2)} ${(from.y + direction.y * along + direction.x * side).toFixed(2)}`;

    let d = `M${place(0, 0)}L${place(tip - head * 0.8, 0)}`;
    if (kind === "Solo") {
        const wave = radius * 1.7;
        const end = tip - head;
        const points = [];
        for (let along = 0; along < end; along += wave / 12) {
            const fade = Math.min(1, (end - along) / wave);
            points.push(place(along, Math.sin(along / wave * 2 * Math.PI) * radius * 0.4 * fade));
        }
        d = `M${points.length ? points.join("L") : place(0, 0)}L${place(end, 0)}`;
    }

    const colour = ink.lines[kind];
    const width = radius * (kind === "Shot" ? 0.42 : 0.24);
    const drawn = svg("g", { "data-line": kind });
    if (isSelected) {
        drawn.append(svg("path", { d, fill: "none", stroke: "#fccf02", "stroke-width": width + radius * 0.5, "stroke-opacity": 0.6, "stroke-linecap": "round" }));
    }
    drawn.append(
        svg("path", {
            d, fill: "none", stroke: colour, "stroke-width": width, "stroke-linejoin": "round",
            ...(kind === "Pass" ? { "stroke-dasharray": `${radius * 0.8} ${radius * 0.5}` } : {})
        }),
        svg("path", { d: `M${place(tip, 0)}L${place(tip - head, head * 0.55)}L${place(tip - head, -head * 0.55)}Z`, fill: colour }));
    return drawn;
}

/** The same drawing as on the pitch, for the buttons and the legend. */
function icon(key, colour, ink = SCREEN) {
    const drawing = svg("svg", { viewBox: "0 0 24 24", class: "drill-board__icon", "aria-hidden": "true", focusable: "false" });
    drawing.append(svg("rect", { width: 24, height: 24, rx: 4, fill: ink.grass }));
    if (key in LINES) {
        drawing.append(drawLine(key, { x: 2, y: 12 }, { x: 22, y: 12 }, 6, false, false, ink));
    } else if (key in TOKENS) {
        drawing.append(drawToken({ id: "icon", kind: key, label: null, colour }, { x: ink.isPaper && key === "Cone" ? 8 : 12, y: 12 }, 7, false, ink));
    } else {
        drawing.append(svg("path", { d: "M12 3V21M3 12H21M9 6L12 3L15 6M9 18L12 21L15 18M6 9L3 12L6 15M18 9L21 12L18 15", fill: "none", stroke: "#fff", "stroke-width": 1.6 }));
    }
    return drawing;
}

/** Cones drawn before they had colours are orange. */
function coneColourOf(token) {
    return token.colour in CONE_COLOURS ? token.colour : "Orange";
}

function describe(token) {
    if (token.kind === "Cone") {
        return `${coneColourOf(token).toLowerCase()} cone`;
    }
    return `${TOKENS[token.kind].name.toLowerCase()}${token.label && token.kind !== "Coach" ? ` ${token.label}` : ""}`;
}

function group(name, ...children) {
    return html("div", { class: "drill-board__group", role: "group", "aria-label": name }, ...children);
}

function html(name, attributes = {}, ...children) {
    return build(document.createElement(name), attributes, children);
}

function svg(name, attributes = {}, ...children) {
    return build(document.createElementNS(SVG, name), attributes, children);
}

function build(element, attributes, children) {
    for (const [key, value] of Object.entries(attributes)) {
        if (value !== undefined && value !== null) {
            element.setAttribute(key, value);
        }
    }
    element.append(...children);
    return element;
}

function clamp(percentage) {
    return Math.max(0, Math.min(100, percentage));
}

function round(percentage) {
    return Math.round(percentage * 10) / 10;
}

function wait(milliseconds) {
    return new Promise(resolve => { setTimeout(resolve, milliseconds); });
}
