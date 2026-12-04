(() => {
    const form = document.getElementById("my-store-form");
    const feedback = document.getElementById("my-store-feedback");
    const fields = form.querySelector("fieldset");
    const button = form.querySelector("button");
    const nameInput = form.elements.namedItem("Name");
    const descriptionInput = form.elements.namedItem("Description");
    const token = form.elements.namedItem("__RequestVerificationToken").value;
    const managementLink = document.getElementById("store-product-management");
    const previewLink = document.getElementById("store-preview");
    let hasStore = false;

    const mediaEditor = document.getElementById("store-media-editor");
    const mediaForms = [...mediaEditor.querySelectorAll("[data-store-media]")];
    let storeMediaUrl;

    function updatePreview(editor, available) {
        const preview = editor.querySelector("img");
        const placeholder = editor.querySelector(".store-media-preview span");
        preview.hidden = !available;
        if (available) preview.src = storeMediaUrl + "/" + editor.dataset.storeMedia + "?v=" + Date.now();
        else preview.removeAttribute("src");
        placeholder.hidden = available;
        editor.querySelector("[data-remove-image]").hidden = !available;
    }

    async function setupMedia(store) {
        if (!store) return;
        storeMediaUrl = mediaEditor.dataset.apiUrl + store.storeId;
        try {
            const response = await fetch(storeMediaUrl);
            if (!response.ok || response.redirected) throw new Error("無法載入賣場圖片，請重新整理。");
            const images = await response.json();
            updatePreview(mediaForms[0], images.hasAvatar);
            updatePreview(mediaForms[1], images.hasCover);
            mediaEditor.hidden = false;
        } catch (error) {
            showFeedback(error.message, "danger");
        }
    }

    for (const editor of mediaForms) {
        const fileInput = editor.elements.namedItem("file");
        const buttons = [...editor.querySelectorAll("button")];
        const feedback = editor.querySelector('[role="status"]');
        const remove = editor.querySelector("[data-remove-image]");

        async function change(method, body) {
            fileInput.disabled = true;
            buttons.forEach(button => { button.disabled = true; });
            feedback.classList.remove("text-danger");
            feedback.textContent = "";
            try {
                const response = await fetch(storeMediaUrl + "/" + editor.dataset.storeMedia, {
                    method, body, headers: { RequestVerificationToken: token }
                });
                if (!response.ok || response.redirected) {
                    const error = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
                    throw new Error(error?.message || "無法更新圖片，請確認登入與檔案大小。");
                }
                editor.reset();
                updatePreview(editor, method === "PUT");
                feedback.textContent = method === "PUT" ? "圖片已上傳。" : "圖片已移除。";
            } catch (error) {
                feedback.classList.add("text-danger");
                feedback.textContent = error.message;
            } finally {
                fileInput.disabled = false;
                buttons.forEach(button => { button.disabled = false; });
            }
        }

        editor.addEventListener("submit", event => {
            event.preventDefault();
            if (fileInput.files[0]?.size > 4 * 1024 * 1024) {
                feedback.classList.add("text-danger");
                feedback.textContent = "每張圖片限 4 MB。";
                return;
            }
            change("PUT", new FormData(editor));
        });
        remove.addEventListener("click", () => change("DELETE"));
    }

    function showFeedback(message, variant) {
        feedback.textContent = message;
        feedback.className = `alert alert-${variant}`;
        feedback.hidden = !message;
    }

    async function request(method, payload) {
        const headers = { Accept: "application/json" };
        const options = { method, headers, credentials: "same-origin" };
        if (payload) {
            headers["Content-Type"] = "application/json";
            headers.RequestVerificationToken = token;
            options.body = JSON.stringify(payload);
        }

        const response = await fetch(form.dataset.apiUrl, options);
        if (response.status === 401 || response.redirected) {
            throw new Error("登入已逾時，請重新登入。");
        }
        if (method === "GET" && response.status === 404) {
            return null;
        }

        const isJson = response.headers.get("Content-Type")?.includes("json");
        const data = isJson ? await response.json() : null;
        if (!response.ok || !isJson) {
            const errors = data?.errors && Object.values(data.errors).flat().join(" ");
            throw new Error(data?.message || errors || "操作未完成，請重新整理頁面後再試。");
        }
        return data;
    }

    async function loadStore() {
        try {
            const store = await request("GET");
            hasStore = store !== null;
            managementLink.hidden = !hasStore;
            previewLink.hidden = !hasStore;
            if (store) previewLink.href = previewLink.dataset.storesUrl + store.storeId;
            nameInput.value = store?.name ?? "";
            descriptionInput.value = store?.description ?? "";
            button.textContent = hasStore ? "儲存變更" : "建立賣場";
            form.hidden = false;
            fields.disabled = false;
            showFeedback("", "info");
            await setupMedia(store);
        } catch (error) {
            showFeedback(error.message, "danger");
        }
    }

    form.addEventListener("submit", async event => {
        event.preventDefault();
        const name = nameInput.value.trim();
        if (!name) {
            showFeedback("請輸入賣場名稱。", "danger");
            nameInput.focus();
            return;
        }

        const description = descriptionInput.value.trim();
        fields.disabled = true;
        showFeedback("", "info");
        try {
            const result = await request(hasStore ? "PUT" : "POST", { name, description });
            if (!hasStore) {
                const store = await request("GET");
                previewLink.href = previewLink.dataset.storesUrl + store.storeId;
                previewLink.hidden = false;
                await setupMedia(store);
            }
            hasStore = true;
            managementLink.hidden = false;
            nameInput.value = name;
            descriptionInput.value = description;
            button.textContent = "儲存變更";
            showFeedback(result.message, "success");
        } catch (error) {
            showFeedback(error.message, "danger");
        } finally {
            fields.disabled = false;
        }
    });

    loadStore();
})();



