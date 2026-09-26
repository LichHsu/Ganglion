window.addEventListener("DOMContentLoaded", async () => {
    const matrix = document.querySelector("#binding-matrix");
    const addBindingButton = document.querySelector("#add-binding");
    const bindingCreateHost = document.querySelector("#binding-create");
    const safetySummary = document.querySelector("#safety-summary");
    const localSummary = document.querySelector("#local-summary");
    const vendorAdapter = document.querySelector("#vendor-adapter");
    const bindingCount = document.querySelector("#binding-count");
    const safetyPolicy = document.querySelector("#safety-policy");
    const localPipe = document.querySelector("#local-pipe");

    if (!matrix || !safetySummary || !localSummary || !vendorAdapter ||
        !bindingCount || !safetyPolicy || !localPipe) return;

    let deployment = null;
    let equipment = null;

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

    function unboundObservations() {
        const bound = new Set(
            (deployment.observations ?? [])
                .map(item => item.observationName));

        return (equipment?.observations ?? [])
            .map(item => item.name)
            .filter(name => !bound.has(name))
            .sort((a, b) => a.localeCompare(b));
    }

    function beginCreateBinding() {
        bindingCreateHost.replaceChildren();

        const available = unboundObservations();
        if (!available.length) {
            const empty = document.createElement("p");
            empty.className = "muted";
            empty.textContent = "All Equipment observations are already bound.";
            bindingCreateHost.append(empty);
            return;
        }

        const form = document.createElement("form");
        form.className = "binding-create-form";

        const observation = document.createElement("select");
        observation.setAttribute("aria-label", "Observation");

        for (const name of available) {
            const option = document.createElement("option");
            option.value = name;
            option.textContent = name;
            observation.append(option);
        }

        const signal = document.createElement("input");
        signal.placeholder = "Signal ID";
        signal.setAttribute("aria-label", "Signal ID");

        const actions = document.createElement("div");
        actions.className = "binding-create-actions";

        const create = document.createElement("button");
        create.type = "submit";
        create.textContent = "Create Binding";
        create.dataset.variant = "primary";

        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.textContent = "Cancel";
        cancel.addEventListener(
            "click",
            () => bindingCreateHost.replaceChildren());

        actions.append(create, cancel);
        form.append(observation, signal, actions);

        form.addEventListener("submit", event => {
            event.preventDefault();

            const signalId = signal.value.trim();
            if (!signalId) {
                showError(new Error("Signal ID is required."));
                return;
            }

            const observationName = observation.value;

            commitDeployment(draft => {
                draft.observations.push({
                    observationName,
                    signalId,
                    initialValue: false,
                    initialQuality: "Good",
                    initialCorrelationSequence: null,
                });

                draft.observations.sort(
                    (a, b) =>
                        a.observationName.localeCompare(
                            b.observationName));
            }).then(() => {
                bindingCreateHost.replaceChildren();
            }).catch(showError);
        });

        bindingCreateHost.append(form);
        requestAnimationFrame(() => signal.focus());
    }

    async function removeBinding(binding) {
        if (!window.confirm(
            `Remove binding for '${binding.observationName}'?`)) {
            return;
        }

        await commitDeployment(draft => {
            draft.observations = draft.observations
                .filter(
                    item =>
                        item.observationName !==
                        binding.observationName);
        });
    }

    function renderMatrix() {
        matrix.replaceChildren();

        const header = document.createElement("div");
        header.className = "binding-row binding-header";
        ["Observation", "Signal", "Initial", "Quality", "Correlation", ""]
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

            const actions = document.createElement("div");
            actions.className = "binding-actions";

            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "binding-remove";
            remove.textContent = "Remove";
            remove.addEventListener("click", () =>
                removeBinding(binding).catch(showError));

            actions.append(remove);

            row.append(
                observation,
                signal,
                initial,
                quality,
                correlation,
                actions);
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

    function editableSummaryProperty(label, value, apply, options = {}) {
        const row = document.createElement("div");
        row.className = "summary-property summary-editable";

        const name = document.createElement("span");
        name.className = "inspector-label";
        name.textContent = label;

        const host = document.createElement("div");
        host.className = "summary-edit-host";

        const showValue = () => {
            host.replaceChildren();

            const button = document.createElement("button");
            button.type = "button";
            button.className = "summary-edit-trigger" + (options.mono ? " mono" : "");
            button.textContent = String(value ?? "—");
            button.title = `Edit ${label}`;

            button.addEventListener("click", () => {
                host.replaceChildren();

                const form = document.createElement("form");
                form.className = "summary-inline-editor";

                const input = document.createElement("input");
                input.type = options.type ?? "text";
                input.value = String(value ?? "");
                input.className = "summary-inline-input";

                const save = document.createElement("button");
                save.type = "submit";
                save.textContent = "Apply";
                save.dataset.variant = "primary";

                const cancel = document.createElement("button");
                cancel.type = "button";
                cancel.textContent = "Cancel";
                cancel.addEventListener("click", showValue);

                form.append(input, save, cancel);

                form.addEventListener("submit", async event => {
                    event.preventDefault();
                    try {
                        let next = input.value;

                        if (options.type === "number") {
                            next = Number.parseInt(input.value, 10);
                            if (!Number.isFinite(next)) {
                                throw new Error(`${label} must be an integer.`);
                            }
                        }

                        await apply(next);
                    } catch (error) {
                        showError(error);
                    }
                });

                input.addEventListener("keydown", event => {
                    if (event.key === "Escape") showValue();
                });

                host.append(form);
                requestAnimationFrame(() => {
                    input.focus();
                    input.select();
                });
            });

            host.append(button);
        };

        showValue();
        row.append(name, host);
        return row;
    }

    function renderRequiredFacts(safety) {
        const section = document.createElement("section");
        section.className = "summary-block";

        const label = document.createElement("div");
        label.className = "inspector-label";
        label.textContent = "Required facts";

        const values = document.createElement("div");
        values.className = "required-facts";

        const factNames = Object.keys(safety.context?.facts ?? {})
            .sort((a, b) => a.localeCompare(b));
        const required = new Set(safety.requiredTrueFacts ?? []);

        if (!factNames.length) {
            const empty = document.createElement("span");
            empty.className = "muted";
            empty.textContent = "No context facts";
            values.append(empty);
        }

        for (const factName of factNames) {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "chip required-fact";
            button.setAttribute("aria-pressed", String(required.has(factName)));
            button.textContent = factName;

            button.addEventListener("click", () =>
                commitDeployment(draft => {
                    const current = new Set(draft.safety.requiredTrueFacts ?? []);
                    if (current.has(factName)) {
                        current.delete(factName);
                    } else {
                        current.add(factName);
                    }
                    draft.safety.requiredTrueFacts = [...current]
                        .sort((a, b) => a.localeCompare(b));
                }).catch(showError));

            values.append(button);
        }

        section.append(label, values);
        return section;
    }

    function renderContextFacts(context) {
        const section = document.createElement("section");
        section.className = "summary-block";

        const label = document.createElement("div");
        label.className = "inspector-label";
        label.textContent = "Context facts";

        const facts = document.createElement("div");
        facts.className = "context-facts";

        for (const [factName, factValue] of Object.entries(context?.facts ?? {})
            .sort(([a], [b]) => a.localeCompare(b))) {
            const row = document.createElement("div");
            row.className = "context-fact-row";

            const name = document.createElement("strong");
            name.textContent = factName;

            const toggle = document.createElement("button");
            toggle.type = "button";
            toggle.className = "matrix-state";
            toggle.dataset.state = factValue ? "true" : "false";
            toggle.textContent = factValue ? "True" : "False";
            toggle.addEventListener("click", () =>
                commitDeployment(draft => {
                    draft.safety.context.facts[factName] = !factValue;
                }).catch(showError));

            row.append(name, toggle);
            facts.append(row);
        }

        section.append(label, facts);
        return section;
    }

    function renderSummaryValueEditor(host, value, label, apply) {
        host.replaceChildren();

        const button = document.createElement("button");
        button.type = "button";
        button.className = "summary-value-edit";
        button.textContent = value ?? "—";
        button.title = `Edit ${label}`;

        button.addEventListener("click", () => {
            host.replaceChildren();

            const form = document.createElement("form");
            form.className = "summary-inline-editor";

            const input = document.createElement("input");
            input.value = value ?? "";
            input.className = "summary-inline-input";

            const save = document.createElement("button");
            save.type = "submit";
            save.textContent = "Apply";
            save.dataset.variant = "primary";

            const cancel = document.createElement("button");
            cancel.type = "button";
            cancel.textContent = "Cancel";
            cancel.addEventListener("click", () =>
                renderSummaryValueEditor(host, value, label, apply));

            form.append(input, save, cancel);

            form.addEventListener("submit", async event => {
                event.preventDefault();
                try {
                    const next = input.value.trim();
                    if (!next) throw new Error(`${label} is required.`);
                    await apply(next);
                } catch (error) {
                    showError(error);
                }
            });

            input.addEventListener("keydown", event => {
                if (event.key === "Escape") {
                    renderSummaryValueEditor(host, value, label, apply);
                }
            });

            host.append(form);
            requestAnimationFrame(() => {
                input.focus();
                input.select();
            });
        });

        host.append(button);
    }

    function renderSafety() {
        safetySummary.replaceChildren();
        const safety = deployment.safety;
        const context = safety?.context;
        if (!safety || !context) return;

        safetySummary.append(
            editableSummaryProperty(
                "Policy",
                safety.policyVersion,
                value => commitDeployment(draft => {
                    draft.safety.policyVersion = value;
                })),
            renderRequiredFacts(safety),
            editableSummaryProperty(
                "Mode",
                context.operatingMode,
                value => commitDeployment(draft => {
                    draft.safety.context.operatingMode = value;
                })),
            editableSummaryProperty(
                "Context",
                context.contextVersion,
                value => commitDeployment(draft => {
                    draft.safety.context.contextVersion = value;
                }),
                { mono: true }),
            editableSummaryProperty(
                "Observed at",
                context.observedAtNanoseconds,
                value => commitDeployment(draft => {
                    draft.safety.context.observedAtNanoseconds = value;
                }),
                { mono: true, type: "number" }),
            editableSummaryProperty(
                "Valid until",
                context.validUntilNanoseconds,
                value => commitDeployment(draft => {
                    draft.safety.context.validUntilNanoseconds = value;
                }),
                { mono: true, type: "number" }),
            renderContextFacts(context)
        );
    }

    function renderLocal() {
        localSummary.replaceChildren();
        const local = deployment.local;
        if (!local) return;

        localSummary.append(
            editableSummaryProperty(
                "Pipe",
                local.controlPipeName,
                value => commitDeployment(draft => {
                    draft.local.controlPipeName = value;
                }),
                { mono: true }),
            editableSummaryProperty(
                "Connection generation",
                local.connectionGeneration,
                value => commitDeployment(draft => {
                    draft.local.connectionGeneration = value;
                }),
                { type: "number" }),
            editableSummaryProperty(
                "Initial logical time",
                local.initialLogicalTimeNanoseconds,
                value => commitDeployment(draft => {
                    draft.local.initialLogicalTimeNanoseconds = value;
                }),
                { mono: true, type: "number" }),
            editableSummaryProperty(
                "Max timestamp steps",
                local.maxTimestampStepsPerRun,
                value => commitDeployment(draft => {
                    draft.local.maxTimestampStepsPerRun = value;
                }),
                { type: "number" })
        );
    }

    function render() {
        renderSummaryValueEditor(
            vendorAdapter,
            deployment.vendorAdapterId,
            "Vendor adapter",
            value => commitDeployment(draft => {
                draft.vendorAdapterId = value;
            }));
        bindingCount.textContent = String(deployment.observations?.length ?? 0);
        safetyPolicy.textContent = deployment.safety?.policyVersion ?? "—";
        localPipe.textContent = deployment.local?.controlPipeName ?? "—";

        renderMatrix();
        renderSafety();
        renderLocal();
    }

    addBindingButton.addEventListener("click", beginCreateBinding);

    try {
        [deployment, equipment] = await Promise.all([
            ganglionRequest("/api/project/deployment"),
            ganglionRequest("/api/project/equipment"),
        ]);

        if (!deployment) {
            throw new Error("This project has no Deployment section.");
        }

        render();
        syncAdvancedEditor();
    } catch (error) {
        showError(error);
    }
});