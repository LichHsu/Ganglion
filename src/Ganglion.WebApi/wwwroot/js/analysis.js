window.addEventListener("DOMContentLoaded", async () => {
    const profile = document.querySelector("#analysis-profile");
    const sourceVersion = document.querySelector("#analysis-source-version");
    const ruleCount = document.querySelector("#analysis-rule-count");
    const rulesHost = document.querySelector("#analysis-rules");
    const addRuleButton = document.querySelector("#add-analysis-rule");
    const createHost = document.querySelector("#analysis-rule-create");

    if (!profile || !sourceVersion || !ruleCount || !rulesHost ||
        !addRuleButton || !createHost) return;

    let analysis = null;

    const ruleKinds = [
        "Forbid",
        "RequireCount",
        "Before",
        "EventuallyAfter",
        "MaxOpen",
    ];

    function emptyMatch(recordType) {
        return {
            recordType,
            attributes: {},
        };
    }

    function scaffoldRule(id, kind, recordTypes) {
        const base = {
            id,
            kind,
            match: null,
            prerequisite: null,
            target: null,
            trigger: null,
            begin: null,
            end: null,
            correlateBy: null,
            minimum: null,
            maximumCount: null,
            maxLogicalNanoseconds: null,
            maximumOpen: null,
        };

        if (kind === "Forbid") {
            base.match = emptyMatch(recordTypes.match);
        }

        if (kind === "RequireCount") {
            base.match = emptyMatch(recordTypes.match);
            base.minimum = 0;
        }

        if (kind === "Before") {
            base.prerequisite = emptyMatch(recordTypes.prerequisite);
            base.target = emptyMatch(recordTypes.target);
        }

        if (kind === "EventuallyAfter") {
            base.trigger = emptyMatch(recordTypes.trigger);
            base.target = emptyMatch(recordTypes.target);
        }

        if (kind === "MaxOpen") {
            base.begin = emptyMatch(recordTypes.begin);
            base.end = emptyMatch(recordTypes.end);
            base.maximumOpen = 0;
        }

        return base;
    }

    function requiredRelations(kind) {
        if (kind === "Forbid" || kind === "RequireCount") {
            return [["match", "Match"]];
        }
        if (kind === "Before") {
            return [
                ["prerequisite", "Prerequisite"],
                ["target", "Target"],
            ];
        }
        if (kind === "EventuallyAfter") {
            return [
                ["trigger", "Trigger"],
                ["target", "Target"],
            ];
        }
        if (kind === "MaxOpen") {
            return [
                ["begin", "Begin"],
                ["end", "End"],
            ];
        }
        return [];
    }

    function beginCreateRule() {
        createHost.replaceChildren();

        const form = document.createElement("form");
        form.className = "analysis-rule-create-form";

        const idInput = document.createElement("input");
        idInput.placeholder = "Rule ID";
        idInput.setAttribute("aria-label", "Rule ID");

        const kindSelect = document.createElement("select");
        kindSelect.setAttribute("aria-label", "Rule kind");
        ruleKinds.forEach(kind => {
            const option = document.createElement("option");
            option.value = kind;
            option.textContent = kind;
            kindSelect.append(option);
        });

        const relationFields = document.createElement("div");
        relationFields.className = "analysis-rule-required-relations";

        const renderRequiredRelations = () => {
            relationFields.replaceChildren();

            for (const [property, label] of requiredRelations(kindSelect.value)) {
                const field = document.createElement("label");
                field.className = "analysis-rule-required-field";

                const caption = document.createElement("span");
                caption.className = "inspector-label";
                caption.textContent = `${label} record type`;

                const input = document.createElement("input");
                input.dataset.relationProperty = property;
                input.placeholder = "ExecutionLogRecordType";
                input.required = true;

                field.append(caption, input);
                relationFields.append(field);
            }
        };

        kindSelect.addEventListener("change", renderRequiredRelations);
        renderRequiredRelations();

        const actions = document.createElement("div");
        actions.className = "analysis-rule-create-actions";

        const create = document.createElement("button");
        create.type = "submit";
        create.textContent = "Create Rule";
        create.dataset.variant = "primary";

        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.textContent = "Cancel";
        cancel.addEventListener("click", () => createHost.replaceChildren());

        actions.append(create, cancel);
        form.append(idInput, kindSelect, relationFields, actions);

        form.addEventListener("submit", event => {
            event.preventDefault();

            const id = idInput.value.trim();
            if (!id) {
                showError(new Error("Rule ID is required."));
                return;
            }

            if ((analysis.rules ?? []).some(rule => rule.id === id)) {
                showError(new Error(`Rule '${id}' already exists.`));
                return;
            }

            const recordTypes = {};
            for (const input of relationFields.querySelectorAll(
                "[data-relation-property]")) {
                const value = input.value.trim();
                if (!value) {
                    showError(new Error("Required record types must be provided."));
                    return;
                }
                recordTypes[input.dataset.relationProperty] = value;
            }

            commitAnalysis(draft => {
                draft.rules.push(
                    scaffoldRule(
                        id,
                        kindSelect.value,
                        recordTypes));
            }).then(() => {
                createHost.replaceChildren();
            }).catch(showError);
        });

        createHost.append(form);
        requestAnimationFrame(() => idInput.focus());
    }

    async function deleteRule(rule) {
        if (!window.confirm(`Delete rule '${rule.id}'?`)) return;

        await commitAnalysis(draft => {
            draft.rules = draft.rules
                .filter(item => item.id !== rule.id);
        });
    }

    function syncAdvancedEditor() {
        const editor = document.querySelector("#section-editor");
        if (editor && analysis) {
            editor.value = JSON.stringify(analysis, null, 2);
        }
    }

    async function commitAnalysis(change) {
        const draft = structuredClone(analysis);
        change(draft);

        await ganglionRequest("/api/project/analysis", {
            method: "PUT",
            headers: revisionHeaders(),
            body: JSON.stringify(draft),
        });

        analysis = await ganglionRequest("/api/project/analysis");
        await refreshProjectStatus();
        syncAdvancedEditor();
        render();
    }

    function matchLabel(match) {
        if (!match) return "—";

        const attributes = Object.entries(match.attributes ?? {})
            .map(([key, value]) => `${key}=${value}`)
            .join(", ");

        return attributes
            ? `${match.recordType} · ${attributes}`
            : match.recordType;
    }

    function relationEditorNode(rule, property, label) {
        const match = rule[property];
        const node = document.createElement("div");
        node.className = "analysis-relation-node";
        node.dataset.empty = String(!match);

        const roleLabel = document.createElement("span");
        roleLabel.className = "analysis-relation-role";
        roleLabel.textContent = label;

        if (!match) {
            const add = document.createElement("button");
            add.type = "button";
            add.className = "analysis-relation-add";
            add.textContent = "Add relation";

            add.addEventListener("click", () => {
                node.replaceChildren(roleLabel);

                const form = document.createElement("form");
                form.className = "analysis-relation-create";

                const input = document.createElement("input");
                input.placeholder = "Record type";
                input.className = "analysis-inline-input";

                const save = document.createElement("button");
                save.type = "submit";
                save.textContent = "Add";
                save.dataset.variant = "primary";

                const cancel = document.createElement("button");
                cancel.type = "button";
                cancel.textContent = "Cancel";
                cancel.addEventListener("click", render);

                form.append(input, save, cancel);
                form.addEventListener("submit", event => {
                    event.preventDefault();
                    const recordType = input.value.trim();
                    if (!recordType) {
                        showError(new Error("Record type is required."));
                        return;
                    }

                    commitAnalysis(draft => {
                        const target = draft.rules
                            .find(item => item.id === rule.id);
                        target[property] = {
                            recordType,
                            attributes: {},
                        };
                    }).catch(showError);
                });

                node.append(form);
                requestAnimationFrame(() => input.focus());
            });

            node.append(add);
            return node;
        }

        const record = editableValue(
            "Record",
            match.recordType,
            value => commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                target[property].recordType = value;
            }));

        const attributes = document.createElement("div");
        attributes.className = "analysis-relation-attributes";

        for (const [key, value] of Object.entries(match.attributes ?? {})
            .sort(([a], [b]) => a.localeCompare(b))) {
            const chip = document.createElement("button");
            chip.type = "button";
            chip.className = "chip analysis-relation-attribute";
            chip.textContent = `${key}=${value} ×`;
            chip.title = `Remove attribute ${key}`;
            chip.addEventListener("click", () =>
                commitAnalysis(draft => {
                    const target = draft.rules
                        .find(item => item.id === rule.id);
                    delete target[property].attributes[key];
                }).catch(showError));
            attributes.append(chip);
        }

        const addAttribute = document.createElement("form");
        addAttribute.className = "analysis-relation-attribute-add";

        const keyInput = document.createElement("input");
        keyInput.placeholder = "attribute";

        const valueInput = document.createElement("input");
        valueInput.placeholder = "value";

        const add = document.createElement("button");
        add.type = "submit";
        add.textContent = "+";

        addAttribute.append(keyInput, valueInput, add);
        addAttribute.addEventListener("submit", event => {
            event.preventDefault();
            const key = keyInput.value.trim();
            if (!key) {
                showError(new Error("Attribute name is required."));
                return;
            }

            commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                target[property].attributes ??= {};
                target[property].attributes[key] = valueInput.value;
            }).catch(showError);
        });

        const remove = document.createElement("button");
        remove.type = "button";
        remove.className = "analysis-relation-remove";
        remove.textContent = "Remove relation";
        remove.addEventListener("click", () =>
            commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                target[property] = null;
            }).catch(showError));

        node.append(
            roleLabel,
            record,
            attributes,
            addAttribute,
            remove
        );
        return node;
    }

    function arrow(label) {
        const node = document.createElement("div");
        node.className = "analysis-causal-arrow";
        node.setAttribute("aria-hidden", "true");

        const line = document.createElement("span");
        line.textContent = "→";

        const text = document.createElement("small");
        text.textContent = label;

        node.append(line, text);
        return node;
    }

    function inlineEditor(current, apply, cancel, options = {}) {
        const form = document.createElement("form");
        form.className = "analysis-inline-editor";

        const input = document.createElement("input");
        input.type = options.type ?? "text";
        input.value = current ?? "";
        input.placeholder = options.placeholder ?? "";
        input.className = "analysis-inline-input";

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
                let value = input.value;

                if (options.type === "number") {
                    const trimmed = input.value.trim();
                    value = trimmed === ""
                        ? null
                        : Number.parseInt(trimmed, 10);

                    if (value !== null && !Number.isFinite(value)) {
                        throw new Error("Value must be an integer.");
                    }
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

    function editableValue(label, value, apply, options = {}) {
        const host = document.createElement("div");
        host.className = "analysis-editable-value";

        const show = () => {
            host.replaceChildren();

            const button = document.createElement("button");
            button.type = "button";
            button.className = "analysis-edit-trigger";
            button.textContent = value == null || value === ""
                ? `${label}: —`
                : `${label}: ${value}`;

            button.addEventListener("click", () => {
                host.replaceChildren(
                    inlineEditor(
                        value ?? "",
                        apply,
                        show,
                        options));
            });

            host.append(button);
        };

        show();
        return host;
    }

    function kindEditor(rule) {
        const host = document.createElement("div");
        host.className = "segmented analysis-kind-editor";

        for (const option of ruleKinds) {
            const button = document.createElement("button");
            button.type = "button";
            button.textContent = option;
            button.setAttribute("aria-pressed", String(option === rule.kind));
            button.addEventListener("click", () => {
                if (option === rule.kind) return;
                commitAnalysis(draft => {
                    const target = draft.rules
                        .find(item => item.id === rule.id);
                    target.kind = option;
                }).catch(showError);
            });
            host.append(button);
        }

        return host;
    }

    function constraintEditor(rule) {
        const host = document.createElement("div");
        host.className = "analysis-constraints";

        const specs = [
            ["Minimum", "minimum", "number"],
            ["Maximum count", "maximumCount", "number"],
            ["Max logical ns", "maxLogicalNanoseconds", "number"],
            ["Maximum open", "maximumOpen", "number"],
        ];

        for (const [label, property, type] of specs) {
            host.append(editableValue(
                label,
                rule[property],
                value => commitAnalysis(draft => {
                    const target = draft.rules
                        .find(item => item.id === rule.id);
                    target[property] = value;
                }),
                { type }));
        }

        host.append(editableValue(
            "Correlate by",
            rule.correlateBy?.join(", ") ?? "",
            value => commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                const items = String(value)
                    .split(",")
                    .map(item => item.trim())
                    .filter(Boolean);
                target.correlateBy = items.length ? items : null;
            })));

        return host;
    }

    function renderProfileEditor() {
        profile.replaceChildren();

        const button = document.createElement("button");
        button.type = "button";
        button.className = "summary-value-edit";
        button.textContent = analysis.profileId ?? "—";
        button.title = "Edit Analysis profile";

        button.addEventListener("click", () => {
            profile.replaceChildren(
                inlineEditor(
                    analysis.profileId ?? "",
                    value => {
                        const next = String(value).trim();
                        if (!next) throw new Error("Profile ID is required.");
                        return commitAnalysis(draft => {
                            draft.profileId = next;
                        });
                    },
                    renderProfileEditor));
        });

        profile.append(button);
    }

    function renderRule(rule) {
        const card = document.createElement("article");
        card.className = "analysis-rule-block";

        const header = document.createElement("div");
        header.className = "analysis-rule-header";

        const identity = document.createElement("div");
        const title = document.createElement("h3");
        title.textContent = rule.id;
        identity.append(title);

        const headerActions = document.createElement("div");
        headerActions.className = "analysis-rule-actions";

        const remove = document.createElement("button");
        remove.type = "button";
        remove.className = "analysis-rule-delete";
        remove.textContent = "Delete";
        remove.addEventListener("click", () =>
            deleteRule(rule).catch(showError));

        headerActions.append(kindEditor(rule), remove);
        header.append(identity, headerActions);

        const flow = document.createElement("div");
        flow.className = "analysis-causal-flow analysis-causal-editor";

        const relations = [
            ["prerequisite", "Prerequisite", "requires"],
            ["trigger", "Trigger", "triggers"],
            ["begin", "Begin", "opens"],
            ["match", "Match", "matches"],
            ["target", "Target", "targets"],
            ["end", "End", "closes"],
        ];

        relations.forEach(([property, label, link], index) => {
            if (index > 0) flow.append(arrow(link));
            flow.append(relationEditorNode(rule, property, label));
        });

        card.append(
            header,
            flow,
            constraintEditor(rule)
        );

        return card;
    }

    function render() {
        renderProfileEditor();
        sourceVersion.textContent = String(analysis.sourceVersion ?? "—");
        ruleCount.textContent = String(analysis.rules?.length ?? 0);

        rulesHost.replaceChildren();

        for (const rule of analysis.rules ?? []) {
            rulesHost.append(renderRule(rule));
        }

        if (!rulesHost.childElementCount) {
            const empty = document.createElement("p");
            empty.className = "muted";
            empty.textContent = "No Analysis rules.";
            rulesHost.append(empty);
        }
    }

    addRuleButton.addEventListener("click", beginCreateRule);

    try {
        analysis = await ganglionRequest("/api/project/analysis");
        if (!analysis) {
            throw new Error("This project has no Analysis section.");
        }
        render();
        syncAdvancedEditor();
    } catch (error) {
        showError(error);
    }
});