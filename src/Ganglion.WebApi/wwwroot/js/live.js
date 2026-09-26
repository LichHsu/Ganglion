let lastExecutionId = null;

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

        <section class="runtime-section">
            <div class="workspace-heading">
                <div>
                    <div class="eyebrow">Recent execution</div>
                    <h2>Lifecycle trace</h2>
                </div>
            </div>
            <div class="runtime-timeline">
                <div class="timeline-step" data-state="${recentOperation ? "complete" : "pending"}">
                    <span class="timeline-dot"></span>
                    <div>
                        <strong>Requested</strong>
                        <p>${recentOperation ? cell(recentOperation.operationId ?? recentOperation.id ?? recentOperation) : "No recent operation"}</p>
                    </div>
                </div>
                <div class="timeline-step" data-state="${lastExecutionId ? "complete" : "pending"}">
                    <span class="timeline-dot"></span>
                    <div>
                        <strong>Execution</strong>
                        <p class="mono">${cell(lastExecutionId)}</p>
                    </div>
                </div>
                <div class="timeline-step" data-state="${recentOutcome ? "complete" : "pending"}">
                    <span class="timeline-dot"></span>
                    <div>
                        <strong>Outcome</strong>
                        <p>${recentOutcome ? cell(recentOutcome.status ?? recentOutcome) : "Pending"}</p>
                    </div>
                </div>
            </div>
        </section>
    `;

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
            lastExecutionId = result?.result?.lastExecutionId ?? lastExecutionId;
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
