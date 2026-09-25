window.addEventListener("DOMContentLoaded", async () => {
    const editor = document.querySelector("#section-editor");
    const apply = document.querySelector("#apply-section");
    const endpoint = document.body.dataset.apiEndpoint;

    if (!editor || !apply || !endpoint) return;

    async function load() {
        const section = await ganglionRequest(endpoint);
        editor.value = JSON.stringify(section, null, 2);
    }

    try {
        await refreshProjectStatus();
        await load();
    } catch (error) {
        showError(error);
    }

    apply.addEventListener("click", async () => {
        try {
            const value = JSON.parse(editor.value);
            await ganglionRequest(endpoint, {
                method: "PUT",
                headers: revisionHeaders(),
                body: JSON.stringify(value),
            });
            await refreshProjectStatus();
            await load();
        } catch (error) {
            showError(error);
        }
    });
});
