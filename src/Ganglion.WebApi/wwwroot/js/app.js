let ganglionStatus = null;

async function ganglionRequest(url, options = {}) {
    const response = await fetch(url, options);
    const text = await response.text();
    let body = null;

    if (text) {
        try {
            body = JSON.parse(text);
        } catch {
            body = text;
        }
    }

    if (!response.ok) {
        const message = body?.message ?? text ?? response.statusText;
        throw new Error(message);
    }

    return body;
}

async function refreshProjectStatus() {
    ganglionStatus = await ganglionRequest("/api/project");
    document.querySelectorAll("[data-project-name]")
        .forEach(node => node.textContent = ganglionStatus.equipmentName);
    document.querySelectorAll("[data-project-path]")
        .forEach(node => node.textContent = ganglionStatus.path);
    document.querySelectorAll("[data-project-revision]")
        .forEach(node => node.textContent = ganglionStatus.revision);
    document.querySelectorAll("[data-project-dirty]")
        .forEach(node => node.textContent = ganglionStatus.dirty ? "Unsaved" : "Saved");
    document.querySelectorAll("[data-build-state]")
        .forEach(node => node.textContent = ganglionStatus.buildState);
    document.querySelectorAll("[data-project-valid]")
        .forEach(node => node.textContent = ganglionStatus.valid ? "Valid" : "Invalid");
    document.querySelectorAll("[data-diagnostics]")
        .forEach(node => node.textContent =
            (ganglionStatus.diagnostics ?? [])
                .map(item => `${item.code}: ${item.message}`)
                .join("\n"));
    return ganglionStatus;
}

function revisionHeaders() {
    if (!ganglionStatus) {
        throw new Error("Project status has not been loaded.");
    }

    return {
        "Content-Type": "application/json",
        "If-Match": String(ganglionStatus.revision),
    };
}

async function saveProject() {
    await ganglionRequest("/api/project/save", {
        method: "POST",
        headers: revisionHeaders(),
        body: JSON.stringify({}),
    });
    await refreshProjectStatus();
}

async function saveProjectAs() {
    const path = window.prompt("Save As path");
    if (!path) return;

    await ganglionRequest("/api/project/save-as", {
        method: "POST",
        headers: revisionHeaders(),
        body: JSON.stringify({ path }),
    });
    await refreshProjectStatus();
}

async function buildProject() {
    await ganglionRequest("/api/build", {
        method: "POST",
        headers: revisionHeaders(),
        body: JSON.stringify({}),
    });
    await refreshProjectStatus();
}

function showError(error) {
    const node = document.querySelector("[data-error]");
    if (node) node.textContent = error?.message ?? String(error);
}

window.addEventListener("DOMContentLoaded", async () => {
    try {
        await refreshProjectStatus();

        document.querySelector("[data-action='save']")
            ?.addEventListener("click", () => saveProject().catch(showError));
        document.querySelector("[data-action='save-as']")
            ?.addEventListener("click", () => saveProjectAs().catch(showError));
        document.querySelector("[data-action='build']")
            ?.addEventListener("click", () => buildProject().catch(showError));
    } catch (error) {
        showError(error);
    }
});
