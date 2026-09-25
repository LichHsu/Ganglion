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

    if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
    }

    return ganglionRequest(url, options);
}

function renderLive(read) {
    const root = document.querySelector("#live-state");
    if (!root) return;

    const description = read.description;
    if (!description) {
        root.innerHTML = `<div class="card"><strong>${read.connectionState}</strong><p>No current Equipment description.</p></div>`;
        return;
    }

    const observations = description.equipment?.observations ?? [];
    const conditions = description.equipment?.conditions ?? [];
    const operations = description.equipment?.operations ?? [];

    root.innerHTML = `
        <div class="grid">
            <section class="card">
                <h2>Connection</h2>
                <div class="meta">
                    <span>State</span><strong>${read.connectionState}</strong>
                    <span>Stale</span><strong>${read.isStale}</strong>
                    <span>Host</span><strong>${description.host.state}</strong>
                    <span>Logical time</span><strong>${cell(description.host.logicalTimeNanoseconds)}</strong>
                    <span>Pending</span><strong>${description.host.pendingExecutionCount}</strong>
                </div>
            </section>
            <section class="card">
                <h2>Safety</h2>
                <div class="meta">
                    ${Object.entries(description.safety.facts ?? {})
                        .map(([key, value]) => `<span>${key}</span><strong>${value}</strong>`)
                        .join("")}
                </div>
            </section>
        </div>
        <section class="card">
            <h2>Observations</h2>
            <table><thead><tr><th>ID</th><th>Value</th><th>Quality</th><th>Evidence</th><th>Control</th></tr></thead>
            <tbody>
            ${observations.map(item => `
                <tr>
                    <td>${item.id}</td>
                    <td>${cell(item.value)}</td>
                    <td>${cell(item.quality)}</td>
                    <td>${item.evidenceState}</td>
                    <td>
                        <button data-observation="${item.id}" data-value="true">True</button>
                        <button data-observation="${item.id}" data-value="false">False</button>
                    </td>
                </tr>`).join("")}
            </tbody></table>
        </section>
        <section class="card">
            <h2>Conditions</h2>
            <table><thead><tr><th>ID</th><th>Value</th><th>Quality</th><th>Evidence</th></tr></thead>
            <tbody>
            ${conditions.map(item => `
                <tr><td>${item.id}</td><td>${cell(item.value)}</td><td>${cell(item.quality)}</td><td>${item.evidenceState}</td></tr>`).join("")}
            </tbody></table>
        </section>
        <section class="card">
            <h2>Operations</h2>
            ${operations.map(item => `<button data-operation="${item.id}">${item.id}</button>`).join(" ")}
        </section>
        <section class="card">
            <h2>Recent</h2>
            <pre>${JSON.stringify({
                recentOperation: description.recentOperation,
                recentOutcome: description.recentOutcome,
                lastExecutionId
            }, null, 2)}</pre>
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
