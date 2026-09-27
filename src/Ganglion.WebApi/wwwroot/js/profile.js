let capabilityEnvelope = null;

function profileText(value) {
    return value ?? "—";
}

function capabilityState(item) {
    if (item.applicability === "NotApplicable") {
        return "Not applicable";
    }

    if (item.evidenceAvailability === "Unavailable" ||
        item.usage === "Undetermined") {
        return "Undetermined";
    }

    return item.usage === "Used"
        ? "Used"
        : "Not used";
}

function stateClass(state) {
    switch (state) {
        case "Used":
            return "used";
        case "Not used":
            return "not-used";
        case "Not applicable":
            return "not-applicable";
        default:
            return "undetermined";
    }
}

function renderCapabilityInventory(report) {
    const host = document.querySelector("#profile-capabilities");
    host.replaceChildren();

    const header = document.createElement("div");
    header.className = "profile-row profile-header";
    ["State", "Capability", "Occurrences", "Evidence subjects"]
        .forEach(label => {
            const cell = document.createElement("div");
            cell.textContent = label;
            header.append(cell);
        });
    host.append(header);

    for (const item of report.capabilities ?? []) {
        const state = capabilityState(item);
        const row = document.createElement("div");
        row.className = "profile-row";

        const stateCell = document.createElement("div");
        const badge = document.createElement("span");
        badge.className = "profile-state";
        badge.dataset.state = stateClass(state);
        badge.textContent = state;
        stateCell.append(badge);

        const capability = document.createElement("div");
        capability.className = "profile-capability-id";
        capability.textContent = item.capabilityId;

        const count = document.createElement("div");
        count.textContent = String(item.occurrenceCount);

        const evidence = document.createElement("div");
        evidence.className = "profile-evidence";
        evidence.textContent = (item.evidenceSubjects ?? []).length === 0
            ? "—"
            : item.evidenceSubjects.join(", ");

        row.append(stateCell, capability, count, evidence);
        host.append(row);
    }
}

function renderMetrics(report) {
    const host = document.querySelector("#profile-metrics");
    host.replaceChildren();

    for (const metric of report.metrics ?? []) {
        const card = document.createElement("div");
        card.className = "profile-metric";

        const id = document.createElement("span");
        id.textContent = metric.id;

        const value = document.createElement("strong");
        value.textContent = metric.unit === "LogicalNanoseconds"
            ? `${metric.value} ns`
            : String(metric.value);

        card.append(id, value);
        host.append(card);
    }
}

function renderEntities(report) {
    const host = document.querySelector("#profile-entities");
    host.replaceChildren();

    const groups = new Map();

    for (const entity of report.entities ?? []) {
        if (!groups.has(entity.kind)) {
            groups.set(entity.kind, []);
        }

        groups.get(entity.kind).push(entity);
    }

    for (const [kind, entities] of groups) {
        const section = document.createElement("section");
        section.className = "profile-entity-group";

        const heading = document.createElement("div");
        heading.className = "object-group-heading";

        const title = document.createElement("strong");
        title.textContent = kind;

        const count = document.createElement("span");
        count.className = "muted";
        count.textContent = String(entities.length);

        heading.append(title, count);
        section.append(heading);

        const collection = document.createElement("div");
        collection.className = "profile-entity-list";

        for (const entity of entities) {
            const row = document.createElement("div");
            row.className = "object-row";

            const id = document.createElement("div");
            id.className = "object-title";
            id.textContent = entity.id;

            const metrics = document.createElement("div");
            metrics.className = "object-meta";
            metrics.textContent = (entity.metrics ?? [])
                .map(metric => `${metric.id}=${metric.value}`)
                .join(", ");

            row.append(id, metrics);
            collection.append(row);
        }

        section.append(collection);
        host.append(section);
    }
}

function renderRelationships(report) {
    const host = document.querySelector("#profile-relationships");
    host.replaceChildren();

    const header = document.createElement("div");
    header.className = "profile-relationship-row profile-header";
    ["Kind", "Source", "Target", "Position"]
        .forEach(label => {
            const cell = document.createElement("div");
            cell.textContent = label;
            header.append(cell);
        });
    host.append(header);

    for (const relationship of report.relationships ?? []) {
        const row = document.createElement("div");
        row.className = "profile-relationship-row";

        for (const value of [
            relationship.kind,
            relationship.sourceId,
            relationship.targetId,
            relationship.position ?? "—",
        ]) {
            const cell = document.createElement("div");
            cell.textContent = String(value);
            row.append(cell);
        }

        host.append(row);
    }
}

function renderProfile(envelope) {
    capabilityEnvelope = envelope;

    const valid = document.querySelector("#profile-valid");
    const reportHost = document.querySelector("#profile-report");
    const invalidHost = document.querySelector("#profile-invalid");

    valid.textContent = envelope.valid ? "Available" : "Unavailable";

    if (!envelope.valid || !envelope.report) {
        reportHost.hidden = true;
        invalidHost.hidden = false;
        document.querySelector("#profile-input").textContent = "—";
        document.querySelector("#profile-used").textContent = "—";
        document.querySelector("#profile-not-used").textContent = "—";
        document.querySelector("#profile-not-applicable").textContent = "—";
        document.querySelector("#profile-undetermined").textContent = "—";
        document.querySelector("#profile-diagnostics").textContent =
            (envelope.diagnostics ?? [])
                .map(item => `${item.code}: ${item.message}`)
                .join("\n");
        return;
    }

    invalidHost.hidden = true;
    reportHost.hidden = false;

    const report = envelope.report;
    const states = (report.capabilities ?? []).map(capabilityState);

    document.querySelector("#profile-input").textContent =
        profileText(report.inputKind);
    document.querySelector("#profile-used").textContent =
        String(states.filter(item => item === "Used").length);
    document.querySelector("#profile-not-used").textContent =
        String(states.filter(item => item === "Not used").length);
    document.querySelector("#profile-not-applicable").textContent =
        String(states.filter(item => item === "Not applicable").length);
    document.querySelector("#profile-undetermined").textContent =
        String(states.filter(item => item === "Undetermined").length);

    renderCapabilityInventory(report);
    renderMetrics(report);
    renderEntities(report);
    renderRelationships(report);
}

async function refreshCapabilityProfile() {
    const envelope = await ganglionRequest("/api/project/capabilities");
    renderProfile(envelope);
    return envelope;
}

window.addEventListener("DOMContentLoaded", () => {
    refreshCapabilityProfile().catch(showError);
});
