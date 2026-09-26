window.addEventListener("DOMContentLoaded", async () => {
    const matrix = document.querySelector("#binding-matrix");
    const safetySummary = document.querySelector("#safety-summary");
    const localSummary = document.querySelector("#local-summary");
    const vendorAdapter = document.querySelector("#vendor-adapter");
    const bindingCount = document.querySelector("#binding-count");
    const safetyPolicy = document.querySelector("#safety-policy");
    const localPipe = document.querySelector("#local-pipe");

    if (!matrix || !safetySummary || !localSummary || !vendorAdapter ||
        !bindingCount || !safetyPolicy || !localPipe) return;

    let deployment = null;

    function syncAdvancedEditor() {
        const editor = document.querySelector("#section-editor");
        if (editor && deployment) {
            editor.value = JSON.stringify(deployment, null, 2);
        }
    }

    async function commitDeployment(change) {
        const draft = structuredClone(deployment);
        change(draft);

        await ganglionRequest("/api/project/deployment", {
            method: "PUT",
            headers: revisionHeaders(),
            body: JSON.stringify(draft),
        });

        deployment = await ganglionRequest("/api/project/deployment");
        await refreshProjectStatus();
        syncAdvancedEditor();
        render();
    }

    function textCell(value, apply, mono = false) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "matrix-edit" + (mono ? " mono" : "");
        button.textContent = value ?? "—";

        button.addEventListener("click", () => {
            const input = document.createElement("input");
            input.className = "matrix-input";
            input.value = value ?? "";

            const commit = async () => {
                try {
                    await apply(input.value);
                } catch (error) {
                    showError(error);
                    button.replaceWith(input);
                }
            };

            input.addEventListener("keydown", event => {
                if (event.key === "Enter") commit();
                if (event.key === "Escape") input.replaceWith(button);
            });
            input.addEventListener("blur", commit);
            button.replaceWith(input);
            input.focus();
            input.select();
        });

        return button;
    }

    function booleanCell(value, apply) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "matrix-state";
        button.dataset.state = value ? "true" : "false";
        button.textContent = value ? "True" : "False";
        button.addEventListener("click", () =>
            apply(!value).catch(showError));
        return button;
    }

    function qualityCell(value, apply) {
        const host = document.createElement("div");
        host.className = "segmented matrix-quality";

        for (const option of ["Good", "Bad", "Unknown", "Stale"]) {
            const button = document.createElement("button");
            button.type = "button";
            button.textContent = option;
            button.setAttribute("aria-pressed", String(option === value));
            button.addEventListener("click", () => {
                if (option !== value) apply(option).catch(showError);
            });
            host.append(button);
        }

        return host;
    }

    function renderMatrix() {
        matrix.replaceChildren();

        const header = document.createElement("div");
        header.className = "binding-row binding-header";
        ["Observation", "Signal", "Initial", "Quality", "Correlation"]
            .forEach(label => {
                const cell = document.createElement("div");
                cell.textContent = label;
                header.append(cell);
            });
        matrix.append(header);

        for (const binding of deployment.observations ?? []) {
            const row = document.createElement("div");
            row.className = "binding-row";

            const observation = document.createElement("div");
            observation.className = "binding-observation";
            const title = document.createElement("strong");
            title.textContent = binding.observationName;
            observation.append(title);

            const signal = document.createElement("div");
            signal.append(textCell(
                binding.signalId,
                value => commitDeployment(draft => {
                    const target = draft.observations
                        .find(item => item.observationName === binding.observationName);
                    target.signalId = value;
                }),
                true));

            const initial = document.createElement("div");
            initial.append(booleanCell(
                binding.initialValue,
                value => commitDeployment(draft => {
                    const target = draft.observations
                        .find(item => item.observationName === binding.observationName);
                    target.initialValue = value;
                })));

            const quality = document.createElement("div");
            quality.append(qualityCell(
                binding.initialQuality,
                value => commitDeployment(draft => {
                    const target = draft.observations
                        .find(item => item.observationName === binding.observationName);
                    target.initialQuality = value;
                })));

            const correlation = document.createElement("div");
            correlation.append(textCell(
                binding.initialCorrelationSequence == null
                    ? ""
                    : String(binding.initialCorrelationSequence),
                value => commitDeployment(draft => {
                    const target = draft.observations
                        .find(item => item.observationName === binding.observationName);
                    const trimmed = value.trim();
                    target.initialCorrelationSequence =
                        trimmed === "" ? null : Number.parseInt(trimmed, 10);
                }),
                true));

            row.append(observation, signal, initial, quality, correlation);
            matrix.append(row);
        }
    }

    function summaryProperty(label, value, mono = false) {
        const row = document.createElement("div");
        row.className = "summary-property";

        const name = document.createElement("span");
        name.className = "inspector-label";
        name.textContent = label;

        const content = document.createElement("strong");
        if (mono) content.className = "mono";
        content.textContent = value ?? "—";

        row.append(name, content);
        return row;
    }

    function renderSafety() {
        safetySummary.replaceChildren();
        const safety = deployment.safety;
        const context = safety?.context;

        safetySummary.append(
            summaryProperty("Policy", safety?.policyVersion),
            summaryProperty(
                "Required facts",
                (safety?.requiredTrueFacts ?? []).join(", ") || "None"),
            summaryProperty("Mode", context?.operatingMode),
            summaryProperty(
                "Context",
                context?.contextVersion,
                true),
            summaryProperty(
                "Validity",
                context
                    ? `${context.observedAtNanoseconds} → ${context.validUntilNanoseconds}`
                    : "—",
                true)
        );
    }

    function renderLocal() {
        localSummary.replaceChildren();
        const local = deployment.local;

        localSummary.append(
            summaryProperty(
                "Pipe",
                local?.controlPipeName,
                true),
            summaryProperty(
                "Connection generation",
                String(local?.connectionGeneration ?? "—")),
            summaryProperty(
                "Initial logical time",
                String(local?.initialLogicalTimeNanoseconds ?? "—"),
                true),
            summaryProperty(
                "Max timestamp steps",
                String(local?.maxTimestampStepsPerRun ?? "—"))
        );
    }

    function render() {
        vendorAdapter.textContent = deployment.vendorAdapterId ?? "—";
        bindingCount.textContent = String(deployment.observations?.length ?? 0);
        safetyPolicy.textContent = deployment.safety?.policyVersion ?? "—";
        localPipe.textContent = deployment.local?.controlPipeName ?? "—";

        renderMatrix();
        renderSafety();
        renderLocal();
    }

    try {
        deployment = await ganglionRequest("/api/project/deployment");

        if (!deployment) {
            throw new Error("This project has no Deployment section.");
        }

        render();
        syncAdvancedEditor();
    } catch (error) {
        showError(error);
    }
});