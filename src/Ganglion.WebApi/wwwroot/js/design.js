window.addEventListener("DOMContentLoaded", async () => {
    const collection = document.querySelector("#object-collection");
    const flow = document.querySelector("#semantic-flow");
    const inspector = document.querySelector("#design-inspector");
    const search = document.querySelector("#design-search");
    const equipmentName = document.querySelector("#equipment-name");
    const spatial = document.querySelector("#spatial-role-view");
    const flowViewButton = document.querySelector("#view-flow");
    const spatialViewButton = document.querySelector("#view-spatial");

    if (!collection || !flow || !inspector || !search || !equipmentName ||
        !spatial || !flowViewButton || !spatialViewButton) return;

    let equipment = null;
    let selectedKey = null;
    let activeView = "flow";

    const objectKey = (type, name) => `${type}:${name}`;

    function allObjects() {
        if (!equipment) return [];

        return [
            ...(equipment.roles ?? []).map(name => ({
                key: objectKey("Role", name),
                type: "Role",
                name,
            })),
            ...(equipment.observations ?? []).map(item => ({
                key: objectKey("Observation", item.name),
                type: "Observation",
                name: item.name,
                item,
            })),
            ...(equipment.conditions ?? []).map(item => ({
                key: objectKey("Condition", item.name),
                type: "Condition",
                name: item.name,
                item,
            })),
            ...(equipment.operations ?? []).map(item => ({
                key: objectKey("Operation", item.name),
                type: "Operation",
                name: item.name,
                item,
            })),
        ];
    }

    function objectByKey(key) {
        return allObjects().find(item => item.key === key) ?? null;
    }

    function select(key) {
        selectedKey = key;
        render();
    }

    function makeObjectButton(object) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "object-row design-object-row";
        button.dataset.objectKey = object.key;
        button.dataset.selected = String(object.key === selectedKey);
        button.setAttribute("aria-selected", String(object.key === selectedKey));

        const identity = document.createElement("span");
        identity.className = "object-identity";

        const name = document.createElement("span");
        name.className = "object-title";
        name.textContent = object.name;

        const type = document.createElement("span");
        type.className = "object-meta";
        type.textContent = object.type;

        identity.append(name, type);
        button.append(identity);
        button.addEventListener("click", () => select(object.key));
        return button;
    }

    function defaultRoleName() {
        const selected = objectByKey(selectedKey);
        if (selected?.type === "Role") return selected.name;
        if (selected?.type === "Observation" || selected?.type === "Operation") return selected.item.roleName;
        return equipment.roles?.[0] ?? null;
    }

    function defaultObservationName() {
        const selected = objectByKey(selectedKey);
        if (selected?.type === "Observation") return selected.name;
        if (selected?.type === "Condition") return selected.item.observationName;
        return equipment.observations?.[0]?.name ?? null;
    }

    async function createObject(type, name) {
        const trimmed = name.trim();
        if (!trimmed) throw new Error("Name is required.");
        if (allObjects().some(item => item.name === trimmed)) {
            throw new Error(`Object '${trimmed}' already exists.`);
        }

        const roleName = defaultRoleName();
        const observationName = defaultObservationName();

        if ((type === "Observation" || type === "Operation") && !roleName) {
            throw new Error("Create a Role first.");
        }

        if (type === "Condition" && !observationName) {
            throw new Error("Create an Observation first.");
        }

        await commitEquipment(draft => {
            if (type === "Role") {
                draft.roles.push(trimmed);
            }

            if (type === "Observation") {
                draft.observations.push({
                    name: trimmed,
                    roleName,
                    semantics: "Level",
                });
            }

            if (type === "Condition") {
                draft.conditions.push({
                    name: trimmed,
                    observationName,
                });
            }

            if (type === "Operation") {
                draft.operations.push({
                    name: trimmed,
                    roleName,
                    intentType: "Operation",
                    resource: roleName,
                    payload: trimmed,
                    priority: 0,
                });
            }
        });

        selectedKey = objectKey(type, trimmed);
        render();
    }

    function beginQuickAdd(type, host) {
        host.replaceChildren();

        const form = document.createElement("form");
        form.className = "quick-add";

        const input = document.createElement("input");
        input.type = "text";
        input.placeholder = `New ${type} name`;
        input.setAttribute("aria-label", `New ${type} name`);

        const add = document.createElement("button");
        add.type = "submit";
        add.textContent = "Add";
        add.dataset.variant = "primary";

        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.textContent = "Cancel";
        cancel.addEventListener("click", renderCollection);

        form.append(input, add, cancel);
        form.addEventListener("submit", async event => {
            event.preventDefault();
            try {
                await createObject(type, input.value);
            } catch (error) {
                showError(error);
            }
        });

        host.append(form);
        requestAnimationFrame(() => input.focus());
    }

    function renderCollection() {
        collection.replaceChildren();
        const term = search.value.trim().toLocaleLowerCase();

        const groups = ["Role", "Observation", "Condition", "Operation"];
        for (const group of groups) {
            const objects = allObjects().filter(item =>
                item.type === group &&
                (!term || item.name.toLocaleLowerCase().includes(term)));

            const section = document.createElement("section");
            section.className = "object-group";

            const heading = document.createElement("div");
            heading.className = "object-group-heading";

            const label = document.createElement("span");
            label.textContent = group + (objects.length === 1 ? "" : "s");

            const add = document.createElement("button");
            add.type = "button";
            add.className = "icon-button object-add";
            add.textContent = "+";
            add.title = `Add ${group}`;

            const quickAddHost = document.createElement("div");
            quickAddHost.className = "quick-add-host";

            add.addEventListener("click", () => beginQuickAdd(group, quickAddHost));

            heading.append(label, add);
            section.append(heading, quickAddHost);
            objects.forEach(object => section.append(makeObjectButton(object)));
            collection.append(section);
        }
    }

    function relatedKeys() {
        const keys = new Set();
        const selected = objectByKey(selectedKey);
        if (!selected || !equipment) return keys;

        keys.add(selected.key);

        if (selected.type === "Role") {
            for (const observation of equipment.observations ?? []) {
                if (observation.roleName === selected.name) {
                    keys.add(objectKey("Observation", observation.name));
                    for (const condition of equipment.conditions ?? []) {
                        if (condition.observationName === observation.name) {
                            keys.add(objectKey("Condition", condition.name));
                        }
                    }
                }
            }

            for (const operation of equipment.operations ?? []) {
                if (operation.roleName === selected.name) {
                    keys.add(objectKey("Operation", operation.name));
                }
            }
        }

        if (selected.type === "Observation") {
            keys.add(objectKey("Role", selected.item.roleName));
            for (const condition of equipment.conditions ?? []) {
                if (condition.observationName === selected.name) {
                    keys.add(objectKey("Condition", condition.name));
                }
            }
        }

        if (selected.type === "Condition") {
            const observation = (equipment.observations ?? [])
                .find(item => item.name === selected.item.observationName);
            keys.add(objectKey("Observation", selected.item.observationName));
            if (observation) keys.add(objectKey("Role", observation.roleName));
        }

        if (selected.type === "Operation") {
            keys.add(objectKey("Role", selected.item.roleName));
        }

        return keys;
    }

    function node(type, name, meta = "") {
        const key = objectKey(type, name);
        const button = document.createElement("button");
        button.type = "button";
        button.className = "visual-node semantic-node";

        const related = relatedKeys();
        button.dataset.focus =
            key === selectedKey
                ? "primary"
                : related.has(key)
                    ? "context"
                    : "background";
        button.dataset.objectKey = key;

        const typeLabel = document.createElement("span");
        typeLabel.className = "semantic-node-type";
        typeLabel.textContent = type;

        const title = document.createElement("strong");
        title.textContent = name;

        button.append(typeLabel, title);

        if (meta) {
            const detail = document.createElement("span");
            detail.className = "object-meta";
            detail.textContent = meta;
            button.append(detail);
        }

        button.addEventListener("click", () => select(key));
        return button;
    }

    function arrow(kind = "runtime") {
        const connector = document.createElement("span");
        connector.className = "semantic-arrow";
        connector.dataset.kind = kind;
        connector.setAttribute("aria-hidden", "true");
        connector.textContent = "→";
        return connector;
    }

    function renderFlow() {
        flow.replaceChildren();

        const conditionsByObservation = new Map();
        for (const condition of equipment.conditions ?? []) {
            const list = conditionsByObservation.get(condition.observationName) ?? [];
            list.push(condition);
            conditionsByObservation.set(condition.observationName, list);
        }

        const observationsByRole = new Map();
        for (const observation of equipment.observations ?? []) {
            const list = observationsByRole.get(observation.roleName) ?? [];
            list.push(observation);
            observationsByRole.set(observation.roleName, list);
        }

        const operationsByRole = new Map();
        for (const operation of equipment.operations ?? []) {
            const list = operationsByRole.get(operation.roleName) ?? [];
            list.push(operation);
            operationsByRole.set(operation.roleName, list);
        }

        for (const roleName of equipment.roles ?? []) {
            const group = document.createElement("section");
            group.className = "semantic-role-group";

            const hub = document.createElement("div");
            hub.className = "semantic-role-hub";
            hub.append(node("Role", roleName));

            const branches = document.createElement("div");
            branches.className = "semantic-branches";

            const observations = observationsByRole.get(roleName) ?? [];
            if (observations.length) {
                const section = document.createElement("section");
                section.className = "semantic-branch-group";

                const label = document.createElement("div");
                label.className = "semantic-branch-label";
                label.textContent = "Observations";

                const lanes = document.createElement("div");
                lanes.className = "semantic-lanes";

                for (const observation of observations) {
                    const lane = document.createElement("div");
                    lane.className = "semantic-lane";
                    lane.append(
                        arrow("structural"),
                        node("Observation", observation.name, observation.semantics)
                    );

                    for (const condition of conditionsByObservation.get(observation.name) ?? []) {
                        lane.append(
                            arrow("causal"),
                            node("Condition", condition.name)
                        );
                    }

                    lanes.append(lane);
                }

                section.append(label, lanes);
                branches.append(section);
            }

            const operations = operationsByRole.get(roleName) ?? [];
            if (operations.length) {
                const section = document.createElement("section");
                section.className = "semantic-branch-group";

                const label = document.createElement("div");
                label.className = "semantic-branch-label";
                label.textContent = "Operations";

                const lanes = document.createElement("div");
                lanes.className = "semantic-lanes";

                for (const operation of operations) {
                    const lane = document.createElement("div");
                    lane.className = "semantic-lane";
                    lane.append(
                        arrow("structural"),
                        node("Operation", operation.name, operation.intentType)
                    );
                    lanes.append(lane);
                }

                section.append(label, lanes);
                branches.append(section);
            }

            if (!branches.childElementCount) {
                const empty = document.createElement("p");
                empty.className = "muted";
                empty.textContent = "No semantic relationships for this Role.";
                branches.append(empty);
            }

            group.append(hub, branches);
            flow.append(group);
        }
    }

    function syncAdvancedEditor() {
        const editor = document.querySelector("#section-editor");
        if (editor && equipment) {
            editor.value = JSON.stringify(equipment, null, 2);
        }
    }

    async function commitEquipment(change) {
        const draft = structuredClone(equipment);
        change(draft);

        await ganglionRequest("/api/project/equipment", {
            method: "PUT",
            headers: revisionHeaders(),
            body: JSON.stringify(draft),
        });

        equipment = await ganglionRequest("/api/project/equipment");
        await refreshProjectStatus();
        syncAdvancedEditor();
        render();
    }

    function validateRename(object, value) {
        const name = value.trim();
        if (!name) throw new Error("Name is required.");
        if (name === object.name) return name;

        if (allObjects().some(item => item.name === name)) {
            throw new Error(`Object '${name}' already exists.`);
        }

        return name;
    }

    function renameInEquipment(draft, object, newName) {
        const oldName = object.name;

        if (object.type === "Role") {
            draft.roles = draft.roles.map(name =>
                name === oldName ? newName : name);

            for (const observation of draft.observations ?? []) {
                if (observation.roleName === oldName) {
                    observation.roleName = newName;
                }
            }

            for (const operation of draft.operations ?? []) {
                if (operation.roleName === oldName) {
                    operation.roleName = newName;
                }
            }
        }

        if (object.type === "Observation") {
            const target = draft.observations
                .find(item => item.name === oldName);
            target.name = newName;

            for (const condition of draft.conditions ?? []) {
                if (condition.observationName === oldName) {
                    condition.observationName = newName;
                }
            }
        }

        if (object.type === "Condition") {
            const target = draft.conditions
                .find(item => item.name === oldName);
            target.name = newName;
        }

        if (object.type === "Operation") {
            const target = draft.operations
                .find(item => item.name === oldName);
            target.name = newName;
        }
    }

    async function renameObject(object, value) {
        const newName = validateRename(object, value);
        if (newName === object.name) return;

        let deployment = null;
        if (object.type === "Observation") {
            deployment = await ganglionRequest("/api/project/deployment");
        }

        const draft = structuredClone(equipment);
        renameInEquipment(draft, object, newName);

        await ganglionRequest("/api/project/equipment", {
            method: "PUT",
            headers: revisionHeaders(),
            body: JSON.stringify(draft),
        });

        await refreshProjectStatus();

        if (deployment && Array.isArray(deployment.observations)) {
            const deploymentDraft = structuredClone(deployment);
            let changed = false;

            for (const binding of deploymentDraft.observations) {
                if (binding.observationName === object.name) {
                    binding.observationName = newName;
                    changed = true;
                }
            }

            if (changed) {
                await ganglionRequest("/api/project/deployment", {
                    method: "PUT",
                    headers: revisionHeaders(),
                    body: JSON.stringify(deploymentDraft),
                });
                await refreshProjectStatus();
            }
        }

        equipment = await ganglionRequest("/api/project/equipment");
        selectedKey = objectKey(object.type, newName);
        syncAdvancedEditor();
        render();
    }

    function property(label, value, mono = false) {
        const section = document.createElement("section");
        section.className = "inspector-section";

        const name = document.createElement("div");
        name.className = "inspector-label";
        name.textContent = label;

        const content = document.createElement("div");
        content.className = "inspector-value" + (mono ? " mono" : "");
        content.textContent = value ?? "—";

        section.append(name, content);
        return section;
    }

    function editableProperty(label, value, editorFactory, mono = false) {
        const section = document.createElement("section");
        section.className = "inspector-section inspector-editable";

        const name = document.createElement("div");
        name.className = "inspector-label";
        name.textContent = label;

        const valueHost = document.createElement("div");
        valueHost.className = "inspector-edit-host";

        const showValue = () => {
            valueHost.replaceChildren();

            const trigger = document.createElement("button");
            trigger.type = "button";
            trigger.className = "inspector-edit-trigger" + (mono ? " mono" : "");
            trigger.textContent = value ?? "—";
            trigger.title = `Edit ${label}`;
            trigger.addEventListener("click", () => {
                valueHost.replaceChildren(editorFactory(showValue));
            });

            valueHost.append(trigger);
        };

        showValue();
        section.append(name, valueHost);
        return section;
    }

    function segmentedEditor(options, current, apply, cancel) {
        const host = document.createElement("div");
        host.className = "segmented inspector-segmented";

        for (const option of options) {
            const button = document.createElement("button");
            button.type = "button";
            button.textContent = option;
            button.setAttribute("aria-pressed", String(option === current));
            button.addEventListener("click", async () => {
                if (option === current) {
                    cancel();
                    return;
                }

                try {
                    await apply(option);
                } catch (error) {
                    showError(error);
                    cancel();
                }
            });
            host.append(button);
        }

        return host;
    }

    function objectPickerEditor(values, current, apply, cancel) {
        const host = document.createElement("div");
        host.className = "object-picker popover";

        const search = document.createElement("input");
        search.type = "search";
        search.placeholder = "Find Role";
        search.className = "object-picker-search";

        const list = document.createElement("div");
        list.className = "object-picker-list";

        const renderChoices = () => {
            const term = search.value.trim().toLocaleLowerCase();
            list.replaceChildren();

            for (const value of values.filter(item =>
                !term || item.toLocaleLowerCase().includes(term))) {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "object-row object-picker-choice";
                button.dataset.selected = String(value === current);
                button.textContent = value;
                button.addEventListener("click", async () => {
                    if (value === current) {
                        cancel();
                        return;
                    }

                    try {
                        await apply(value);
                    } catch (error) {
                        showError(error);
                        cancel();
                    }
                });
                list.append(button);
            }
        };

        search.addEventListener("input", renderChoices);
        search.addEventListener("keydown", event => {
            if (event.key === "Escape") cancel();
        });

        host.append(search, list);
        renderChoices();
        requestAnimationFrame(() => search.focus());
        return host;
    }

    function inlineTextEditor(current, apply, cancel, type = "text") {
        const form = document.createElement("form");
        form.className = "inline-editor";

        const input = document.createElement("input");
        input.type = type;
        input.value = current ?? "";
        input.className = "inline-editor-input";

        const save = document.createElement("button");
        save.type = "submit";
        save.textContent = "Apply";
        save.dataset.variant = "primary";

        const dismiss = document.createElement("button");
        dismiss.type = "button";
        dismiss.textContent = "Cancel";
        dismiss.addEventListener("click", cancel);

        form.append(input, save, dismiss);
        form.addEventListener("submit", async event => {
            event.preventDefault();

            try {
                const value = type === "number"
                    ? Number.parseInt(input.value, 10)
                    : input.value;

                if (type === "number" && !Number.isFinite(value)) {
                    throw new Error("Priority must be an integer.");
                }

                await apply(value);
            } catch (error) {
                showError(error);
            }
        });

        input.addEventListener("keydown", event => {
            if (event.key === "Escape") cancel();
        });

        requestAnimationFrame(() => {
            input.focus();
            input.select();
        });

        return form;
    }

    function parseSpatialRole(name) {
        const match = /^(.*)_R(\d+)_C(\d+)$/.exec(name);
        if (!match) return null;

        return {
            face: match[1],
            row: Number.parseInt(match[2], 10),
            column: Number.parseInt(match[3], 10),
            name,
        };
    }

    function spatialRoleGroups() {
        const groups = new Map();

        for (const roleName of equipment.roles ?? []) {
            const parsed = parseSpatialRole(roleName);
            if (!parsed) continue;

            const group = groups.get(parsed.face) ?? [];
            group.push(parsed);
            groups.set(parsed.face, group);
        }

        return [...groups.entries()]
            .map(([face, slots]) => ({
                face,
                slots: slots.sort((a, b) =>
                    a.row - b.row || a.column - b.column),
            }))
            .sort((a, b) => a.face.localeCompare(b.face));
    }

    function roleSemanticPath(roleName) {
        const observations = (equipment.observations ?? [])
            .filter(item => item.roleName === roleName);

        const observationNames = new Set(
            observations.map(item => item.name));

        const conditions = (equipment.conditions ?? [])
            .filter(item => observationNames.has(item.observationName));

        const operations = (equipment.operations ?? [])
            .filter(item => item.roleName === roleName);

        return { observations, conditions, operations };
    }

    function makePathChip(type, name) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "chip path-chip";
        button.textContent = name;
        button.title = `Open ${type} '${name}' in Flow`;
        button.addEventListener("click", () => {
            selectedKey = objectKey(type, name);
            setActiveView("flow");
            render();
        });
        return button;
    }

    function renderSpatialSelectionSummary() {
        const selected = objectByKey(selectedKey);
        if (selected?.type !== "Role" || !parseSpatialRole(selected.name)) {
            return null;
        }

        const path = roleSemanticPath(selected.name);
        const panel = document.createElement("section");
        panel.className = "spatial-selection-summary";

        const header = document.createElement("div");
        header.className = "spatial-summary-header";

        const identity = document.createElement("div");
        const eyebrow = document.createElement("div");
        eyebrow.className = "eyebrow";
        eyebrow.textContent = "Selected slot";
        const title = document.createElement("h3");
        title.textContent = selected.name;
        identity.append(eyebrow, title);

        const openFlow = document.createElement("button");
        openFlow.type = "button";
        openFlow.textContent = "Open in Flow";
        openFlow.dataset.variant = "primary";
        openFlow.addEventListener("click", () => setActiveView("flow"));

        header.append(identity, openFlow);
        panel.append(header);

        const rows = [
            ["Observations", "Observation", path.observations.map(item => item.name)],
            ["Conditions", "Condition", path.conditions.map(item => item.name)],
            ["Operations", "Operation", path.operations.map(item => item.name)],
        ];

        for (const [label, type, names] of rows) {
            const row = document.createElement("div");
            row.className = "spatial-summary-row";

            const rowLabel = document.createElement("span");
            rowLabel.className = "inspector-label";
            rowLabel.textContent = label;

            const values = document.createElement("div");
            values.className = "spatial-summary-values";

            if (!names.length) {
                const empty = document.createElement("span");
                empty.className = "muted";
                empty.textContent = "None";
                values.append(empty);
            } else {
                names.forEach(name => values.append(makePathChip(type, name)));
            }

            row.append(rowLabel, values);
            panel.append(row);
        }

        return panel;
    }

    function renderSpatialView() {
        spatial.replaceChildren();
        const groups = spatialRoleGroups();

        const summary = renderSpatialSelectionSummary();
        if (summary) spatial.append(summary);

        if (!groups.length) {
            const empty = document.createElement("p");
            empty.className = "muted";
            empty.textContent = "No spatial Role naming pattern detected.";
            spatial.append(empty);
            return;
        }

        for (const group of groups) {
            const section = document.createElement("section");
            section.className = "spatial-face";

            const heading = document.createElement("div");
            heading.className = "spatial-face-heading";

            const label = document.createElement("h3");
            label.textContent = group.face;

            const meta = document.createElement("span");
            meta.className = "object-meta";
            meta.textContent = `${group.slots.length} slots`;

            heading.append(label, meta);

            const maxRow = Math.max(...group.slots.map(item => item.row));
            const maxColumn = Math.max(...group.slots.map(item => item.column));

            const grid = document.createElement("div");
            grid.className = "slot-grid";
            grid.style.setProperty("--slot-columns", String(maxColumn));

            const byPosition = new Map(
                group.slots.map(item => [`${item.row}:${item.column}`, item]));

            for (let row = 1; row <= maxRow; row += 1) {
                for (let column = 1; column <= maxColumn; column += 1) {
                    const slot = byPosition.get(`${row}:${column}`);
                    const cell = document.createElement(slot ? "button" : "span");
                    cell.className = "slot-cell";

                    if (!slot) {
                        cell.classList.add("slot-empty");
                        cell.setAttribute("aria-hidden", "true");
                        grid.append(cell);
                        continue;
                    }

                    cell.type = "button";
                    cell.dataset.objectKey = objectKey("Role", slot.name);
                    cell.dataset.selected = String(
                        selectedKey === objectKey("Role", slot.name));
                    cell.title = slot.name;

                    const coordinate = document.createElement("span");
                    coordinate.className = "slot-coordinate";
                    coordinate.textContent = `R${row} · C${column}`;

                    const name = document.createElement("strong");
                    name.textContent = slot.name;

                    cell.append(coordinate, name);
                    cell.addEventListener("click", () =>
                        select(objectKey("Role", slot.name)));
                    grid.append(cell);
                }
            }

            section.append(heading, grid);
            spatial.append(section);
        }
    }

    function setActiveView(view) {
        activeView = view;
        const isFlow = view === "flow";

        flow.hidden = !isFlow;
        spatial.hidden = isFlow;
        flowViewButton.setAttribute("aria-pressed", String(isFlow));
        spatialViewButton.setAttribute("aria-pressed", String(!isFlow));

        if (!isFlow) {
            renderSpatialView();
        } else {
            requestAnimationFrame(() => {
                const selected = flow.querySelector(
                    `[data-object-key="${CSS.escape(selectedKey ?? "")}"]`);
                selected?.scrollIntoView({
                    block: "center",
                    inline: "center",
                    behavior: "smooth",
                });
            });
        }
    }

    function renderInspector() {
        const object = objectByKey(selectedKey);
        inspector.replaceChildren();

        if (!object) {
            const empty = document.createElement("p");
            empty.className = "muted";
            empty.textContent = "Select an object to inspect its semantic properties and relationships.";
            inspector.append(empty);
            return;
        }

        const heading = document.createElement("div");
        heading.className = "inspector-heading";

        const title = document.createElement("h3");
        title.textContent = object.name;

        const type = document.createElement("span");
        type.className = "badge";
        type.textContent = object.type;

        const actions = document.createElement("div");
        actions.className = "inspector-actions";

        const remove = document.createElement("button");
        remove.type = "button";
        remove.className = "inspector-delete";
        remove.textContent = "Delete";
        const blocked = deletionBlockReason(object);
        remove.disabled = Boolean(blocked);
        remove.title = blocked ?? `Delete ${object.type}`;
        remove.addEventListener("click", () =>
            deleteSelectedObject().catch(showError));

        actions.append(type, remove);
        heading.append(title, actions);
        inspector.append(heading);

        inspector.append(
            editableProperty(
                "Name",
                object.name,
                cancel => inlineTextEditor(
                    object.name,
                    value => renameObject(object, value),
                    cancel))
        );

        if (object.type === "Role") {
            const observations = (equipment.observations ?? [])
                .filter(item => item.roleName === object.name)
                .map(item => item.name);
            const operations = (equipment.operations ?? [])
                .filter(item => item.roleName === object.name)
                .map(item => item.name);

            inspector.append(
                property("Observations", observations.join(", ") || "None"),
                property("Operations", operations.join(", ") || "None")
            );
        }

        if (object.type === "Observation") {
            const item = object.item;
            const conditions = (equipment.conditions ?? [])
                .filter(condition => condition.observationName === item.name)
                .map(condition => condition.name);

            inspector.append(
                editableProperty(
                    "Semantics",
                    item.semantics,
                    cancel => segmentedEditor(
                        ["Level", "Edge"],
                        item.semantics,
                        value => commitEquipment(draft => {
                            const target = draft.observations
                                .find(candidate => candidate.name === item.name);
                            target.semantics = value;
                        }),
                        cancel)),
                editableProperty(
                    "Role",
                    item.roleName,
                    cancel => objectPickerEditor(
                        equipment.roles ?? [],
                        item.roleName,
                        value => commitEquipment(draft => {
                            const target = draft.observations
                                .find(candidate => candidate.name === item.name);
                            target.roleName = value;
                        }),
                        cancel)),
                property("Used by", conditions.join(", ") || "None")
            );
        }

        if (object.type === "Condition") {
            const item = object.item;
            inspector.append(
                editableProperty(
                    "Observation",
                    item.observationName,
                    cancel => objectPickerEditor(
                        (equipment.observations ?? []).map(candidate => candidate.name),
                        item.observationName,
                        value => commitEquipment(draft => {
                            const target = draft.conditions
                                .find(candidate => candidate.name === item.name);
                            target.observationName = value;
                        }),
                        cancel))
            );
        }

        if (object.type === "Operation") {
            const item = object.item;

            inspector.append(
                editableProperty(
                    "Role",
                    item.roleName,
                    cancel => objectPickerEditor(
                        equipment.roles ?? [],
                        item.roleName,
                        value => commitEquipment(draft => {
                            const target = draft.operations
                                .find(candidate => candidate.name === item.name);
                            target.roleName = value;
                        }),
                        cancel)),
                editableProperty(
                    "Intent",
                    item.intentType,
                    cancel => inlineTextEditor(
                        item.intentType,
                        value => commitEquipment(draft => {
                            const target = draft.operations
                                .find(candidate => candidate.name === item.name);
                            target.intentType = value;
                        }),
                        cancel)),
                editableProperty(
                    "Resource",
                    item.resource,
                    cancel => inlineTextEditor(
                        item.resource,
                        value => commitEquipment(draft => {
                            const target = draft.operations
                                .find(candidate => candidate.name === item.name);
                            target.resource = value;
                        }),
                        cancel),
                    true),
                editableProperty(
                    "Payload",
                    item.payload,
                    cancel => inlineTextEditor(
                        item.payload,
                        value => commitEquipment(draft => {
                            const target = draft.operations
                                .find(candidate => candidate.name === item.name);
                            target.payload = value;
                        }),
                        cancel),
                    true),
                editableProperty(
                    "Priority",
                    String(item.priority),
                    cancel => inlineTextEditor(
                        String(item.priority),
                        value => commitEquipment(draft => {
                            const target = draft.operations
                                .find(candidate => candidate.name === item.name);
                            target.priority = value;
                        }),
                        cancel,
                        "number"))
            );
        }
    }

    function deletionBlockReason(object) {
        if (object.type === "Role") {
            const observations = (equipment.observations ?? [])
                .filter(item => item.roleName === object.name);
            const operations = (equipment.operations ?? [])
                .filter(item => item.roleName === object.name);
            if (observations.length || operations.length) {
                return "Reassign dependent Observations and Operations first.";
            }
        }

        if (object.type === "Observation") {
            const conditions = (equipment.conditions ?? [])
                .filter(item => item.observationName === object.name);
            if (conditions.length) {
                return "Reassign dependent Conditions first.";
            }
        }

        return null;
    }

    async function deleteSelectedObject() {
        const object = objectByKey(selectedKey);
        if (!object) return;

        const blocked = deletionBlockReason(object);
        if (blocked) {
            throw new Error(blocked);
        }

        const confirmed = window.confirm(`Delete ${object.type} '${object.name}'?`);
        if (!confirmed) return;

        await commitEquipment(draft => {
            if (object.type === "Role") {
                draft.roles = draft.roles.filter(name => name !== object.name);
            }
            if (object.type === "Observation") {
                draft.observations = draft.observations
                    .filter(item => item.name !== object.name);
            }
            if (object.type === "Condition") {
                draft.conditions = draft.conditions
                    .filter(item => item.name !== object.name);
            }
            if (object.type === "Operation") {
                draft.operations = draft.operations
                    .filter(item => item.name !== object.name);
            }
        });

        selectedKey = allObjects()[0]?.key ?? null;
        render();
    }

    function renderEquipmentName() {
        equipmentName.replaceChildren();

        const button = document.createElement("button");
        button.type = "button";
        button.className = "heading-edit-trigger";
        button.textContent = equipment.name;
        button.title = "Edit Equipment name";

        button.addEventListener("click", () => {
            equipmentName.replaceChildren(
                inlineTextEditor(
                    equipment.name,
                    value => {
                        const name = String(value).trim();
                        if (!name) throw new Error("Equipment name is required.");

                        return commitEquipment(draft => {
                            draft.name = name;
                        });
                    },
                    renderEquipmentName));
        });

        equipmentName.append(button);
    }

    function render() {
        renderEquipmentName();
        renderCollection();
        renderFlow();
        renderSpatialView();
        renderInspector();
        setActiveView(activeView);
    }

    search.addEventListener("input", renderCollection);
    flowViewButton.addEventListener("click", () => setActiveView("flow"));
    spatialViewButton.addEventListener("click", () => setActiveView("spatial"));

    try {
        equipment = await ganglionRequest("/api/project/equipment");

        const objects = allObjects();
        selectedKey = objects[0]?.key ?? null;
        render();
    } catch (error) {
        showError(error);
    }
});