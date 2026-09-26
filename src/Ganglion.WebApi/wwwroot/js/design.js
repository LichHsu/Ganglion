window.addEventListener("DOMContentLoaded", async () => {
    const collection = document.querySelector("#object-collection");
    const flow = document.querySelector("#semantic-flow");
    const inspector = document.querySelector("#design-inspector");
    const search = document.querySelector("#design-search");
    const equipmentName = document.querySelector("#equipment-name");

    if (!collection || !flow || !inspector || !search || !equipmentName) return;

    let equipment = null;
    let selectedKey = null;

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

    function renderCollection() {
        collection.replaceChildren();
        const term = search.value.trim().toLocaleLowerCase();

        const groups = ["Role", "Observation", "Condition", "Operation"];
        for (const group of groups) {
            const objects = allObjects().filter(item =>
                item.type === group &&
                (!term || item.name.toLocaleLowerCase().includes(term)));

            if (!objects.length) continue;

            const section = document.createElement("section");
            section.className = "object-group";

            const heading = document.createElement("div");
            heading.className = "object-group-heading";
            heading.textContent = group + (objects.length === 1 ? "" : "s");

            section.append(heading);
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

        heading.append(title, type);
        inspector.append(heading);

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
                property("Semantics", item.semantics),
                property("Role", item.roleName),
                property("Used by", conditions.join(", ") || "None")
            );
        }

        if (object.type === "Condition") {
            inspector.append(
                property("Observation", object.item.observationName)
            );
        }

        if (object.type === "Operation") {
            const item = object.item;
            inspector.append(
                property("Role", item.roleName),
                property("Intent", item.intentType),
                property("Resource", item.resource, true),
                property("Payload", item.payload, true),
                property("Priority", String(item.priority))
            );
        }
    }

    function render() {
        renderCollection();
        renderFlow();
        renderInspector();
    }

    search.addEventListener("input", renderCollection);

    try {
        equipment = await ganglionRequest("/api/project/equipment");
        equipmentName.textContent = equipment.name;

        const objects = allObjects();
        selectedKey = objects[0]?.key ?? null;
        render();
    } catch (error) {
        showError(error);
    }
});