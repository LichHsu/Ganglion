let lastExecutionId = null;
let lastRunEvidence = null;
let selectedSpatialRoleId = null;

function cell(value) {
    if (value === null || value === undefined) return "—";
    return String(value);
}

async function livePost(url, body) {
    const options = {
        method: "POST",
        headers: revisionHeaders(),
    };

    options.headers["Content-Type"] = "application/json";
    options.body = JSON.stringify(body ?? {});

    return ganglionRequest(url, options);
}

function stateTone(value) {
    if (value === true || value === "Good" || value === "Connected" ||
        value === "Ready" || value === "Completed") return "good";
    if (value === "Bad" || value === "Failed" || value === "Denied") return "bad";
    if (value === "Stale") return "stale";
    if (value === false || value === "Unknown" || value == null) return "unknown";
    return "info";
}

function stateTile(label, value, detail = null) {
    const tone = stateTone(value);
    return `
        <section class="runtime-tile" data-state="${tone}">
            <div class="runtime-tile-label">${label}</div>
            <strong>${cell(value)}</strong>
            ${detail ? `<small>${detail}</small>` : ""}
        </section>`;
}

function observationRow(item, controllable = false) {
    return `
        <article class="runtime-state-row">
            <div class="runtime-state-id">
                <span class="state-dot" data-state="${stateTone(item.quality)}"></span>
                <strong>${item.id}</strong>
            </div>
            <div class="runtime-state-value">${cell(item.value)}</div>
            <div class="runtime-state-meta">
                <span class="badge" data-state="${stateTone(item.quality)}">${cell(item.quality)}</span>
                <span class="badge" data-state="${stateTone(item.evidenceState)}">${item.evidenceState}</span>
            </div>
            ${controllable ? `
            <div class="runtime-state-actions segmented">
                <button data-observation="${item.id}" data-value="true">True</button>
                <button data-observation="${item.id}" data-value="false">False</button>
            </div>` : ""}
        </article>`;
}

function operationCard(item) {
    const recent = item.recentExecution ?? null;
    return `
        <article class="operation-card">
            <div>
                <div class="eyebrow">Operation</div>
                <h3>${item.id}</h3>
            </div>
            <div class="operation-state">
                <span class="state-dot" data-state="${stateTone(recent?.status)}"></span>
                <span>${cell(recent?.status ?? "Idle")}</span>
            </div>
            <button data-operation="${item.id}" data-variant="primary">Request</button>
        </article>`;
}

function shortId(id) {
    if (!id) return "—";
    const index = id.lastIndexOf("::");
    return index >= 0 ? id.slice(index + 2) : id;
}

function parseSpatialRoleId(roleId) {
    const name = shortId(roleId);
    const match = /^(.*)_R(\d+)_C(\d+)$/.exec(name);
    if (!match) return null;

    return {
        roleId,
        name,
        face: match[1],
        row: Number.parseInt(match[2], 10),
        column: Number.parseInt(match[3], 10),
    };
}

function runtimeToneForItems(items) {
    const qualities = items
        .map(item => item.quality)
        .filter(value => value != null);
    const evidence = items
        .map(item => item.evidenceState)
        .filter(value => value != null);

    if (qualities.includes("Bad")) return "bad";
    if (evidence.includes("Stale")) return "stale";
    if (qualities.includes("Unknown") ||
        evidence.includes("Unavailable")) return "unknown";
    if (qualities.includes("Good")) return "good";
    return "info";
}

function dominantState(items, property) {
    const values = items
        .map(item => item[property])
        .filter(value => value != null);

    if (!values.length) return "—";

    for (const preferred of ["Bad", "Stale", "Unknown", "Unavailable", "Good", "Current", "Historical"]) {
        if (values.includes(preferred)) return preferred;
    }

    return values[0];
}

function renderSpatialRuntime(description) {
    const roles = (description.equipment?.roles ?? [])
        .map(role => parseSpatialRoleId(role.id))
        .filter(Boolean);

    if (!roles.length) return "";

    const observations = description.equipment?.observations ?? [];
    const conditions = description.equipment?.conditions ?? [];
    const groups = new Map();

    for (const role of roles) {
        const group = groups.get(role.face) ?? [];
        group.push(role);
        groups.set(role.face, group);
    }

    const selected = selectedSpatialRoleId
        ? roles.find(role => role.roleId === selectedSpatialRoleId)
        : null;

    let detail = "";
    if (selected) {
        const relatedObservations = observations
            .filter(item => item.roleId === selected.roleId);
        const observationIds = new Set(
            relatedObservations.map(item => item.id));
        const relatedConditions = conditions
            .filter(item => observationIds.has(item.sourceObservationId));

        detail = `
            <section class="runtime-spatial-detail">
                <div class="workspace-heading">
                    <div>
                        <div class="eyebrow">Selected slot</div>
                        <h3>${selected.name}</h3>
                    </div>
                    <button type="button" data-clear-spatial>Clear</button>
                </div>
                <div class="runtime-state-list">
                    ${relatedObservations.map(item => observationRow(item, true)).join("")}
                    ${relatedConditions.map(item => observationRow(item, false)).join("")}
                </div>
            </section>`;
    }

    const faces = [...groups.entries()]
        .sort(([a], [b]) => a.localeCompare(b))
        .map(([face, slots]) => {
            slots.sort((a, b) => a.row - b.row || a.column - b.column);
            const maxRow = Math.max(...slots.map(item => item.row));
            const maxColumn = Math.max(...slots.map(item => item.column));
            const byPosition = new Map(
                slots.map(item => [`${item.row}:${item.column}`, item]));

            let cells = "";
            for (let row = 1; row <= maxRow; row += 1) {
                for (let column = 1; column <= maxColumn; column += 1) {
                    const slot = byPosition.get(`${row}:${column}`);

                    if (!slot) {
                        cells += `<span class="runtime-slot runtime-slot-empty" aria-hidden="true"></span>`;
                        continue;
                    }

                    const relatedObservations = observations
                        .filter(item => item.roleId === slot.roleId);
                    const observationIds = new Set(
                        relatedObservations.map(item => item.id));
                    const relatedConditions = conditions
                        .filter(item => observationIds.has(item.sourceObservationId));
                    const related = [...relatedObservations, ...relatedConditions];
                    const tone = runtimeToneForItems(related);
                    const quality = dominantState(related, "quality");
                    const evidence = dominantState(related, "evidenceState");

                    cells += `
                        <button
                            type="button"
                            class="runtime-slot"
                            data-state="${tone}"
                            data-spatial-role="${slot.roleId}"
                            data-selected="${slot.roleId === selectedSpatialRoleId}">
                            <span class="slot-coordinate">R${row} · C${column}</span>
                            <strong>${slot.name}</strong>
                            <span class="runtime-slot-meta">${relatedObservations.length} obs · ${relatedConditions.length} cond</span>
                            <span class="runtime-slot-states">
                                <span>${quality}</span>
                                <span>${evidence}</span>
                            </span>
                        </button>`;
                }
            }

            return `
                <section class="runtime-face">
                    <div class="spatial-face-heading">
                        <h3>${face}</h3>
                        <span class="object-meta">${slots.length} slots</span>
                    </div>
                    <div class="runtime-slot-grid" style="--slot-columns:${maxColumn}">
                        ${cells}
                    </div>
                </section>`;
        })
        .join("");

    return `
        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Spatial runtime</div>
                    <h2>Role state projection</h2>
                </div>
            </div>
            ${detail}
            <div class="runtime-spatial-faces">${faces}</div>
        </section>`;
}

function lifecycleStep(label, state, primary, detail = null, meta = null) {
    return `
        <article class="lifecycle-step" data-state="${state}">
            <span class="lifecycle-marker"></span>
            <div class="lifecycle-step-body">
                <div class="lifecycle-step-heading">
                    <span class="eyebrow">${label}</span>
                    <span class="badge" data-state="${stateTone(primary)}">${cell(primary)}</span>
                </div>
                ${detail ? `<strong>${detail}</strong>` : ""}
                ${meta ? `<p class="mono">${meta}</p>` : ""}
            </div>
        </article>`;
}

function renderOperationLifecycle(description) {
    const recentOperation = description.recentOperation;
    const recentOutcome = description.recentOutcome;
    const run = lastRunEvidence;

    const safetyKnown = run?.safetyAllowed !== undefined;
    const safetyAllowed = run?.safetyAllowed === true ||
        run?.safetyAllowed === "true";
    const safetyState = !safetyKnown
        ? "pending"
        : safetyAllowed
            ? "complete"
            : "failed";

    const dispatchState = run?.lastExecutionId
        ? "complete"
        : safetyKnown && !safetyAllowed
            ? "blocked"
            : "pending";

    const outcomeState = recentOutcome
        ? recentOutcome.status === "Completed"
            ? "complete"
            : "failed"
        : "pending";

    return `
        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Operation lifecycle</div>
                    <h2>Request → Safety → Dispatch → Outcome</h2>
                </div>
            </div>
            <div class="lifecycle-trace">
                ${lifecycleStep(
                    "Request",
                    recentOperation ? "complete" : "pending",
                    recentOperation ? "Admitted" : "Pending",
                    recentOperation?.operationId ?? "No recent operation",
                    recentOperation?.operationInvocationId ?? null)}
                ${lifecycleStep(
                    "Safety",
                    safetyState,
                    safetyKnown
                        ? safetyAllowed ? "Allowed" : "Denied"
                        : "Pending",
                    run?.safetyReasons || (safetyKnown ? "No reasons" : "No run evidence"),
                    run?.safetyDecisionId ?? null)}
                ${lifecycleStep(
                    "Dispatch",
                    dispatchState,
                    run?.lastExecutionId
                        ? "Dispatched"
                        : dispatchState === "blocked" ? "Blocked" : "Pending",
                    run?.lastIntentId ?? "No dispatch receipt",
                    run?.lastExecutionId ?? null)}
                ${lifecycleStep(
                    "Outcome",
                    outcomeState,
                    recentOutcome?.status ?? "Pending",
                    recentOutcome?.intentId ?? "No outcome",
                    recentOutcome?.executionId ?? null)}
            </div>
            <div class="lifecycle-evidence-grid">
                ${stateTile(
                    "Control state",
                    run?.controlState ?? description.host.controlState ?? "—")}
                ${stateTile(
                    "Run steps",
                    run?.stepCount ?? "—")}
                ${stateTile(
                    "Correlation",
                    run?.lastCorrelationSequence ?? recentOutcome?.correlationSequence ?? "—")}
                ${stateTile(
                    "Logical time",
                    recentOutcome?.logicalTimestampNanoseconds ??
                        recentOperation?.logicalTimestampNanoseconds ??
                        description.host.logicalTimeNanoseconds)}
            </div>
        </section>`;
}

function renderLive(read) {
    const root = document.querySelector("#live-state");
    if (!root) return;

    const description = read.description;
    if (!description) {
        root.innerHTML = `
            <section class="runtime-empty">
                ${stateTile("Connection", read.connectionState)}
                <p>No current Equipment description.</p>
            </section>`;
        return;
    }

    const observations = description.equipment?.observations ?? [];
    const conditions = description.equipment?.conditions ?? [];
    const operations = description.equipment?.operations ?? [];
    const recentOperation = description.recentOperation;
    const recentOutcome = description.recentOutcome;

    root.innerHTML = `
        <section class="runtime-overview">
            ${stateTile("Connection", read.connectionState)}
            ${stateTile("Host", description.host.state)}
            ${stateTile(
                "Freshness",
                read.isStale ? "Stale" : "Current",
                `Logical time ${cell(description.host.logicalTimeNanoseconds)}`)}
            ${stateTile(
                "Pending",
                description.host.pendingExecutionCount,
                "execution(s)")}
        </section>

        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Safety</div>
                    <h2>Context facts</h2>
                </div>
            </div>
            <div class="safety-fact-grid">
                ${Object.entries(description.safety.facts ?? {})
                    .map(([key, value]) => stateTile(key, value))
                    .join("")}
            </div>
        </section>

        ${renderSpatialRuntime(description)}

        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Observations</div>
                    <h2>Value · Quality · Evidence</h2>
                </div>
            </div>
            <div class="runtime-state-list">
                ${observations.map(item => observationRow(item, true)).join("")}
            </div>
        </section>

        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Conditions</div>
                    <h2>Resolved state</h2>
                </div>
            </div>
            <div class="runtime-state-list">
                ${conditions.map(item => observationRow(item, false)).join("")}
            </div>
        </section>

        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Operations</div>
                    <h2>Lifecycle</h2>
                </div>
            </div>
            <div class="operation-grid">
                ${operations.map(operationCard).join("")}
            </div>
        </section>

        ${renderOperationLifecycle(description)}
    `;

    root.querySelectorAll("[data-spatial-role]").forEach(button => {
        button.addEventListener("click", () => {
            selectedSpatialRoleId = button.dataset.spatialRole;
            renderLive(read);
        });
    });

    root.querySelector("[data-clear-spatial]")?.addEventListener("click", () => {
        selectedSpatialRoleId = null;
        renderLive(read);
    });

    root.querySelectorAll("[data-observation]").forEach(button => {
        button.addEventListener("click", async () => {
            try {
                await livePost("/api/live/observation", {
                    observationId: button.dataset.observation,
                    value: button.dataset.value === "true",
                    quality: "Good",
                });
                await refreshLive();
            } catch (error) {
                showError(error);
            }
        });
    });

    root.querySelectorAll("[data-operation]").forEach(button => {
        button.addEventListener("click", async () => {
            try {
                await livePost("/api/live/operation", {
                    operationId: button.dataset.operation,
                });
                await refreshLive();
            } catch (error) {
                showError(error);
            }
        });
    });
}

async function refreshLive() {
    await refreshProjectStatus();
    const read = await ganglionRequest("/api/live/describe");
    renderLive(read);
}

window.addEventListener("DOMContentLoaded", async () => {
    document.querySelector("#run")?.addEventListener("click", async () => {
        try {
            const result = await livePost("/api/live/run");
            lastRunEvidence = result?.result ?? null;
            lastExecutionId = lastRunEvidence?.lastExecutionId ?? lastExecutionId;
            await refreshLive();
        } catch (error) {
            showError(error);
        }
    });

    document.querySelector("#complete")?.addEventListener("click", async () => {
        try {
            if (!lastExecutionId) throw new Error("No recent execution ID is available.");
            await livePost("/api/live/outcome", {
                executionId: lastExecutionId,
                status: "Completed",
            });
            await refreshLive();
        } catch (error) {
            showError(error);
        }
    });

    document.querySelector("#reconcile")?.addEventListener("click", async () => {
        try {
            await livePost("/api/live/reconcile");
            await refreshLive();
        } catch (error) {
            showError(error);
        }
    });

    try {
        await refreshLive();
    } catch (error) {
        showError(error);
    }

    window.setInterval(() => refreshLive().catch(showError), 1000);
});
