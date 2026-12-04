(() => {
    const form = document.getElementById("my-store-form");
    const feedback = document.getElementById("my-store-feedback");
    const fields = form.querySelector("fieldset");
    const button = form.querySelector("button");
    const nameInput = form.elements.namedItem("Name");
    const descriptionInput = form.elements.namedItem("Description");
    const token = form.elements.namedItem("__RequestVerificationToken").value;
    const previewLink = document.getElementById("store-preview");
    let hasStore = false;

    const mediaEditor = document.getElementById("store-media-editor");
    const mediaForms = [...mediaEditor.querySelectorAll("[data-store-media]")];
    const maxImageBytes = 4 * 1024 * 1024;
    const cropDialog = document.getElementById("store-image-crop");
    const cropModal = bootstrap.Modal.getOrCreateInstance(cropDialog);
    const cropStage = cropDialog.querySelector(".store-image-crop-stage");
    const cropImage = cropStage.querySelector("img");
    const cropTitle = cropDialog.querySelector(".modal-title");
    const cropStatus = cropDialog.querySelector("[data-crop-status]");
    const cropUpload = cropDialog.querySelector("[data-crop-upload]");
    document.body.append(cropDialog);
    let cropSession;
    let cropper;
    let uploading = false;
    let storeMediaUrl;

    function cropMessage(text = "", error = false) {
        cropStatus.textContent = text;
        cropStatus.hidden = !text;
        cropStatus.classList.toggle("text-danger", error);
    }

    cropDialog.addEventListener("shown.bs.modal", async () => {
        const session = cropSession;
        try {
            await cropImage.decode();
            if (cropSession !== session || !cropDialog.classList.contains("show")) return;
            cropper = new Cropper(cropImage, {
                aspectRatio: session.avatar ? 1 : 4,
                autoCropArea: .9,
                viewMode: 1,
                dragMode: "move",
                guides: false,
                center: false,
                highlight: false,
                cropBoxMovable: false,
                cropBoxResizable: false,
                toggleDragModeOnDblclick: false,
                ready() {
                    cropMessage();
                    cropUpload.disabled = false;
                }
            });
        } catch {
            if (cropSession === session) cropMessage("無法讀取這張圖片，請重新選擇檔案。", true);
        }
    });

    cropDialog.addEventListener("hide.bs.modal", event => {
        if (uploading) event.preventDefault();
    });
    cropDialog.addEventListener("hidden.bs.modal", () => {
        cropper?.destroy();
        cropper = null;
        cropImage.removeAttribute("src");
        URL.revokeObjectURL(cropSession.url);
        cropSession.opener.focus({ preventScroll: true });
        cropSession = null;
    });

    cropStage.addEventListener("keydown", event => {
        if (!cropper || cropUpload.disabled) return;
        const offsets = { ArrowLeft: [-8, 0], ArrowRight: [8, 0], ArrowUp: [0, -8], ArrowDown: [0, 8] };
        const offset = offsets[event.key];
        if (!offset) return;
        event.preventDefault();
        cropper.move(...offset);
    });

    cropUpload.addEventListener("click", async () => {
        const { avatar, type, upload } = cropSession;
        cropUpload.disabled = true;
        uploading = true;
        cropMessage("正在上傳圖片…");
        try {
            const canvas = cropper.getCroppedCanvas({
                width: avatar ? 512 : 1600,
                height: avatar ? 512 : 400,
                fillColor: type === "image/jpeg" ? "#fff" : "transparent",
                imageSmoothingQuality: "high"
            });
            const blob = canvas && await new Promise(resolve => canvas.toBlob(resolve, type, .92));
            if (!blob?.size) throw new Error("無法產生裁切後的圖片，請再試一次。");
            if (blob.size > maxImageBytes) throw new Error("裁切後的圖片超過 4 MB，請選擇較小的圖片。");
            const extension = { "image/png": "png", "image/webp": "webp", "image/jpeg": "jpg" }[blob.type];
            const body = new FormData();
            body.append("file", blob, (avatar ? "avatar." : "cover.") + extension);
            await upload(body);
            uploading = false;
            cropModal.hide();
        } catch (error) {
            cropMessage(error.message, true);
            cropUpload.disabled = false;
        } finally {
            uploading = false;
        }
    });

    function openCrop(file, avatar, opener, upload) {
        cropSession = { avatar, type: file.type || "image/jpeg", opener, upload, url: URL.createObjectURL(file) };
        cropStage.classList.toggle("store-image-crop-avatar", avatar);
        cropTitle.textContent = avatar ? "裁切賣場頭像（1:1）" : "裁切賣場封面（4:1）";
        cropUpload.disabled = true;
        cropMessage("正在載入圖片…");
        cropImage.src = cropSession.url;
        cropModal.show(opener);
    }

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
                return true;
            } catch (error) {
                feedback.classList.add("text-danger");
                feedback.textContent = error.message;
                return false;
            } finally {
                fileInput.disabled = false;
                buttons.forEach(button => { button.disabled = false; });
            }
        }

        editor.addEventListener("submit", event => {
            event.preventDefault();
            const file = fileInput.files[0];
            if (!file || cropSession) return;
            if (file.size > maxImageBytes) {
                feedback.classList.add("text-danger");
                feedback.textContent = "每張圖片限 4 MB。";
                return;
            }
            if (typeof window.Cropper !== "function") {
                feedback.classList.add("text-danger");
                feedback.textContent = "無法載入裁切工具，請重新整理頁面後再試。";
                return;
            }
            openCrop(file, editor.dataset.storeMedia === "avatar", event.submitter ?? buttons[0], async body => {
                if (!await change("PUT", body)) throw new Error(feedback.textContent);
            });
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



