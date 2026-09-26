window.addEventListener("DOMContentLoaded", async () => {
    const profile = document.querySelector("#analysis-profile");
    const sourceVersion = document.querySelector("#analysis-source-version");
    const ruleCount = document.querySelector("#analysis-rule-count");
    const rulesHost = document.querySelector("#analysis-rules");

    if (!profile || !sourceVersion || !ruleCount || !rulesHost) return;

    let analysis = null;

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

    function constraintChip(label, value) {
        if (value == null) return null;

        const chip = document.createElement("span");
        chip.className = "chip analysis-constraint";
        chip.textContent = `${label}: ${value}`;
        return chip;
    }

    function renderRule(rule) {
        const card = document.createElement("article");
        card.className = "analysis-rule-block";

        const header = document.createElement("div");
        header.className = "analysis-rule-header";

        const identity = document.createElement("div");
        const kind = document.createElement("span");
        kind.className = "badge";
        kind.textContent = rule.kind;

        const title = document.createElement("h3");
        title.textContent = rule.id;

        identity.append(kind, title);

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

        const constraints = document.createElement("div");
        constraints.className = "analysis-constraints";

        [
            constraintChip("Minimum", rule.minimum),
            constraintChip("Maximum count", rule.maximumCount),
            constraintChip("Max logical ns", rule.maxLogicalNanoseconds),
            constraintChip("Maximum open", rule.maximumOpen),
            constraintChip(
                "Correlate by",
                rule.correlateBy?.length ? rule.correlateBy.join(", ") : null),
        ].filter(Boolean).forEach(item => constraints.append(item));

        header.append(identity);
        card.append(header, flow);

        if (constraints.childElementCount) {
            card.append(constraints);
        }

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
    } catch (error) {
        showError(error);
    }
});