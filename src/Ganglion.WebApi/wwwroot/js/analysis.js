window.addEventListener("DOMContentLoaded", async () => {
    const profile = document.querySelector("#analysis-profile");
    const sourceVersion = document.querySelector("#analysis-source-version");
    const ruleCount = document.querySelector("#analysis-rule-count");
    const rulesHost = document.querySelector("#analysis-rules");

    if (!profile || !sourceVersion || !ruleCount || !rulesHost) return;

    let analysis = null;

    const ruleKinds = [
        "Forbid",
        "RequireCount",
        "Before",
        "EventuallyAfter",
        "MaxOpen",
    ];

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

    function relationNode(role, match) {
        const node = document.createElement("div");
        node.className = "analysis-relation-node";

        const roleLabel = document.createElement("span");
        roleLabel.className = "analysis-relation-role";
        roleLabel.textContent = role;

        const value = document.createElement("strong");
        value.textContent = matchLabel(match);

        node.append(roleLabel, value);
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

    function appendRelation(flow, role, match, linkLabel = "then") {
        if (!match) return;

        if (flow.childElementCount) {
            flow.append(arrow(linkLabel));
        }

        flow.append(relationNode(role, match));
    }

    function inlineEditor(current, apply, options = {}) {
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

        const cancel = document.createElement("button");
        cancel.type = "button";
        cancel.textContent = "Cancel";

        form.append(input, save, cancel);

        return new Promise(resolve => {
            const finish = () => resolve(null);
            cancel.addEventListener("click", finish);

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
                    resolve(true);
                } catch (error) {
                    showError(error);
                }
            });

            input.addEventListener("keydown", event => {
                if (event.key === "Escape") finish();
            });

            requestAnimationFrame(() => {
                input.focus();
                input.select();
            });

            form._cancel = finish;
        }).then(() => form);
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

            button.addEventListener("click", async () => {
                const formPromise = inlineEditor(value ?? "", apply, options);
                const form = await formPromise;
                if (form) {
                    host.replaceChildren(form);
                    form._cancel = show;
                }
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

    function matchEditor(rule) {
        const match = rule.match ?? { recordType: "", attributes: {} };
        const section = document.createElement("section");
        section.className = "analysis-match-editor";

        const heading = document.createElement("div");
        heading.className = "analysis-editor-heading";
        heading.textContent = "Match";

        const record = editableValue(
            "Record type",
            match.recordType,
            value => commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                target.match ??= { recordType: "", attributes: {} };
                target.match.recordType = value;
            }));

        const attributes = document.createElement("div");
        attributes.className = "analysis-attribute-list";

        for (const [key, value] of Object.entries(match.attributes ?? {})
            .sort(([a], [b]) => a.localeCompare(b))) {
            const row = document.createElement("div");
            row.className = "analysis-attribute-row";

            const keyNode = document.createElement("span");
            keyNode.className = "mono";
            keyNode.textContent = key;

            const valueNode = document.createElement("strong");
            valueNode.textContent = value;

            const remove = document.createElement("button");
            remove.type = "button";
            remove.className = "icon-button";
            remove.textContent = "×";
            remove.title = `Remove ${key}`;
            remove.addEventListener("click", () =>
                commitAnalysis(draft => {
                    const target = draft.rules
                        .find(item => item.id === rule.id);
                    if (target.match?.attributes) {
                        delete target.match.attributes[key];
                    }
                }).catch(showError));

            row.append(keyNode, valueNode, remove);
            attributes.append(row);
        }

        const add = document.createElement("form");
        add.className = "analysis-attribute-add";

        const keyInput = document.createElement("input");
        keyInput.placeholder = "attribute";

        const valueInput = document.createElement("input");
        valueInput.placeholder = "value";

        const addButton = document.createElement("button");
        addButton.type = "submit";
        addButton.textContent = "Add";

        add.append(keyInput, valueInput, addButton);
        add.addEventListener("submit", event => {
            event.preventDefault();
            const key = keyInput.value.trim();
            if (!key) {
                showError(new Error("Attribute name is required."));
                return;
            }

            commitAnalysis(draft => {
                const target = draft.rules
                    .find(item => item.id === rule.id);
                target.match ??= { recordType: "", attributes: {} };
                target.match.attributes ??= {};
                target.match.attributes[key] = valueInput.value;
            }).catch(showError);
        });

        section.append(heading, record, attributes, add);
        return section;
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

    function renderRule(rule) {
        const card = document.createElement("article");
        card.className = "analysis-rule-block";

        const header = document.createElement("div");
        header.className = "analysis-rule-header";

        const identity = document.createElement("div");
        const title = document.createElement("h3");
        title.textContent = rule.id;
        identity.append(title);

        header.append(identity, kindEditor(rule));

        const flow = document.createElement("div");
        flow.className = "analysis-causal-flow";

        appendRelation(flow, "Prerequisite", rule.prerequisite, "requires");
        appendRelation(flow, "Trigger", rule.trigger, "triggers");
        appendRelation(flow, "Begin", rule.begin, "opens");
        appendRelation(flow, "Match", rule.match, "matches");
        appendRelation(flow, "Target", rule.target, "targets");
        appendRelation(flow, "End", rule.end, "closes");

        if (!flow.childElementCount) {
            const empty = document.createElement("span");
            empty.className = "muted";
            empty.textContent = "No causal relation fields.";
            flow.append(empty);
        }

        card.append(
            header,
            flow,
            matchEditor(rule),
            constraintEditor(rule)
        );

        return card;
    }

    function render() {
        profile.textContent = analysis.profileId ?? "—";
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