(() => {
    const management = document.getElementById("listing-management");
    if (!management) return;

    const api = management.dataset.apiUrl;
    const money = new Intl.NumberFormat("zh-TW", {
        style: "currency", currency: "TWD", minimumFractionDigits: 0
    });

    function element(tag, className, text) {
        const node = document.createElement(tag);
        node.className = className;
        node.textContent = text;
        return node;
    }

    async function request(path = "", method = "GET", body, token) {
        const headers = { Accept: "application/json" };
        const options = { method, headers, credentials: "same-origin" };
        if (body) {
            headers["Content-Type"] = "application/json";
            headers.RequestVerificationToken = token;
            options.body = JSON.stringify(body);
        }

        const response = await fetch(api + path, options);
        if (response.status === 401 || response.redirected) throw new Error("登入已逾時，請重新登入。");
        const data = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
        if (!response.ok || !data) {
            const validation = data?.errors && Object.values(data.errors).flat().join(" ");
            throw new Error(data?.message || validation || "操作未完成，請重新整理後再試。");
        }
        return data;
    }

    function manageListings() {
        const form = document.getElementById("listing-form");
        const formTitle = document.getElementById("listing-form-title");
        const title = document.getElementById("listing-title");
        const category = document.getElementById("listing-category");
        let activeCategories = [];
        const price = document.getElementById("listing-price");
        const stock = document.getElementById("listing-stock");
        const description = document.getElementById("listing-description");
        const save = document.getElementById("save-listing");
        const formDialog = document.getElementById("listing-form-modal");
        const formModal = new bootstrap.Modal(formDialog);
        const formError = document.getElementById("listing-form-error");
        const add = document.getElementById("new-listing");
        const reload = document.getElementById("reload-listings");
        const actions = document.getElementById("listing-actions");
        const items = document.getElementById("listing-items");
        const feedback = document.getElementById("listing-feedback");
        const token = form.elements.namedItem("__RequestVerificationToken").value;
        const labels = { 1: "上架中", 2: "已保留", 3: "已售出", 4: "已下架" };
        let editing = null;
        let busy = false;

        const imageDialog = document.getElementById("listing-image-editor");
        const imageModal = new bootstrap.Modal(imageDialog);
        const imageForm = document.getElementById("listing-image-form");
        const imageFiles = document.getElementById("listing-image-files");
        const imageFeedback = document.getElementById("listing-image-feedback");
        const imageGrid = document.getElementById("listing-image-grid");
        let photoOrder = [];
        let photoListing = null;
        let pond;
        let imageLayoutObserver;

        function clearImageGrid() {
            imageLayoutObserver?.disconnect();
            imageGrid.replaceChildren();
            imageGrid.classList.remove("market-gallery-justified");
            imageGrid.style.removeProperty("height");
        }

        async function movePhoto(from, to) {
            if (imageBusy || from === to || to < 0 || to >= photoOrder.length) return;
            const originalOrder = [...photoOrder];
            const [id] = photoOrder.splice(from, 1);
            photoOrder.splice(to, 0, id);
            renderManagedPhotos();
            await changeImages(async () => {
                try {
                    await imageRequest("listing/" + photoListing.listingId + "/order", "PUT", {
                        originalOrder, imageIds: photoOrder
                    });
                } catch (error) {
                    photoOrder = originalOrder;
                    renderManagedPhotos();
                    await loadImages().catch(() => {});
                    throw error;
                }
            });
            imageGrid.children[photoOrder.indexOf(id)]?.querySelector(".market-gallery-order")
                ?.focus({ preventScroll: true });
        }

        function photoOrderHandle(index) {
            const handle = element("button", "market-gallery-order", String(index + 1));
            handle.type = "button";
            handle.disabled = photoOrder.length < 2;
            handle.setAttribute("aria-label", "第 " + (index + 1) + " 張照片，使用方向鍵調整順序");
            handle.addEventListener("keydown", event => {
                const offsets = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1 };
                if (!Object.hasOwn(offsets, event.key)) return;
                event.preventDefault();
                movePhoto(index, index + offsets[event.key]);
            });
            return handle;
        }

        const photoSortable = window.Sortable?.create(imageGrid, {
            draggable: ".market-gallery-tile",
            handle: ".market-photo, .market-gallery-order",
            direction: "horizontal",
            forceFallback: true,
            fallbackOnBody: true,
            fallbackTolerance: 5,
            fallbackClass: "market-gallery-drag-preview",
            ghostClass: "market-gallery-drag-source",
            onEnd({ oldDraggableIndex, newDraggableIndex }) {
                if (oldDraggableIndex == null || newDraggableIndex == null) return;
                movePhoto(oldDraggableIndex, newDraggableIndex);
            }
        });

        async function arrangeManagedPhotos(tiles) {
            if (!tiles.length || typeof window.require !== "function") return;
            const { decodeProductPhoto } = await import("./product-photo-viewer.js");
            const sizes = await Promise.all(tiles.map(tile => decodeProductPhoto(tile.firstElementChild)));
            if (imageGrid.firstElementChild !== tiles[0]) return;

            const layout = window.require("justified-layout");
            let previousWidth = 0;
            function arrange() {
                const width = imageGrid.clientWidth;
                if (!width || width === previousWidth) return;
                previousWidth = width;
                const { boxes, containerHeight } = layout(sizes.map(size => size ? size.width / size.height : 1), {
                    containerWidth: width,
                    containerPadding: 0,
                    boxSpacing: 8,
                    targetRowHeight: width < 500 ? 108 : 160,
                    widowLayoutStyle: "left"
                });
                boxes.forEach((box, index) => {
                    Object.assign(tiles[index].style, {
                        width: box.width + "px", height: box.height + "px",
                        left: box.left + "px", top: box.top + "px"
                    });
                });
                imageGrid.style.height = containerHeight + "px";
                imageGrid.classList.add("market-gallery-justified");
            }
            imageLayoutObserver = new ResizeObserver(arrange);
            imageLayoutObserver.observe(imageGrid);
            arrange();
        }

        function prepareImagePicker() {
            if (pond || !window.FilePond?.supported() || !window.FilePondPluginImagePreview) return;
            window.FilePond.registerPlugin(window.FilePondPluginImagePreview);
            pond = window.FilePond.create(imageFiles, {
                allowMultiple: true,
                allowReorder: true,
                allowPaste: false,
                allowProcess: false,
                instantUpload: false,
                itemInsertLocation: "after",
                required: false,
                credits: false,
                imagePreviewHeight: 100,
                labelIdle: '<span class="filepond--label-action">選擇圖片</span>',
                labelFileLoading: "",
                labelFileLoadError: "無法載入照片",
                labelButtonRemoveItem: "從待上傳清單移除",
                beforeAddFile(item) {
                    if (item.fileSize > 0 && item.fileSize <= 4 * 1024 * 1024) return true;
                    imageMessage("每張圖片必須有內容且不超過 4 MB。");
                    return false;
                }
            });
        }

        function clearImagePicker() {
            if (pond) pond.removeFiles();
            else imageForm.reset();
        }

        function photo(id, alt) {
            const img = element("img", "market-photo", "");
            img.src = management.dataset.imagesUrl + id;
            img.alt = alt;
            img.loading = "lazy";
            return img;
        }

        function imageMessage(text = "") {
            imageFeedback.textContent = text;
            imageFeedback.hidden = !text;
        }

        async function imageRequest(path, method = "GET", body) {
            const headers = method === "GET" ? {} : { RequestVerificationToken: token };
            if (method === "PUT") {
                headers["Content-Type"] = "application/json";
                body = JSON.stringify(body);
            }
            const response = await fetch(management.dataset.imagesUrl + path, {
                method, body, headers
            });
            if (response.status === 204) return;
            const data = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
            if (!response.ok || response.redirected || !data) {
                throw new Error(data?.message || "無法操作圖片，請重新確認登入和商品狀態。");
            }
            return data;
        }

        async function loadImages() {
            const listingId = photoListing.listingId;
            const ids = await imageRequest("listing/" + listingId);
            if (photoListing?.listingId !== listingId) return;
            photoOrder = ids;
            renderManagedPhotos();
        }

        function renderManagedPhotos() {
            const listingId = photoListing.listingId;
            clearImageGrid();
            const tiles = photoOrder.map((id, index) => {
                const figure = element("figure", "market-gallery-tile", "");
                figure.append(photo(id, index === 0 ? "商品封面" : "商品照片 " + (index + 1)));
                if (index === 0) figure.append(element("figcaption", "market-gallery-cover", "封面"));
                const remove = element("button", "market-gallery-remove", "×");
                remove.type = "button";
                remove.setAttribute("aria-label", index === 0 ? "移除商品封面" : "移除第 " + (index + 1) + " 張照片");
                remove.addEventListener("click", () => {
                    changeImages(async () => {
                        await imageRequest("listing/" + listingId + "/" + id, "DELETE");
                    });
                });
                figure.append(remove, photoOrderHandle(index));
                return figure;
            });
            imageGrid.append(...tiles);
            arrangeManagedPhotos(tiles).catch(error => console.warn("無法自動排列商品照片。", error));
        }

        let imageBusy = false;
        async function changeImages(action) {
            if (imageBusy) return;
            imageMessage();
            imageBusy = true;
            photoSortable?.option("disabled", true);
            const controls = [...imageDialog.querySelectorAll("button:enabled, input:enabled")];
            controls.forEach(control => { control.disabled = true; });
            if (pond) pond.disabled = true;
            try {
                await action();
                await loadImages();
                await load();
            } catch (error) {
                imageMessage(error.message);
            } finally {
                imageBusy = false;
                photoSortable?.option("disabled", false);
                controls.forEach(control => { control.disabled = false; });
                if (pond) pond.disabled = false;
            }
        }

        imageDialog.addEventListener("hide.bs.modal", event => {
            if (imageBusy) event.preventDefault();
        });
        imageDialog.addEventListener("shown.bs.modal", prepareImagePicker);
        imageDialog.addEventListener("hidden.bs.modal", () => {
            photoListing = null;
            clearImageGrid();
        });
        imageForm.addEventListener("submit", event => {
            event.preventDefault();
            if (imageBusy) return;
            const queued = pond?.getFiles();
            if (queued?.some(item => item.status !== window.FilePond.FileStatus.IDLE)) {
                imageMessage("請等照片載入完成，或移除無法讀取的照片。");
                return;
            }
            const files = queued ? queued.map(item => item.file) : [...imageFiles.files];
            if (!files.length) {
                imageMessage("請先選擇要上傳的照片。");
                return;
            }
            if (files.some(file => file.size === 0 || file.size > 4 * 1024 * 1024)) {
                imageMessage("每張圖片必須有內容且不超過 4 MB。");
                return;
            }

            changeImages(async () => {
                const batchSize = 5;
                let uploaded = 0;
                for (let offset = 0; offset < files.length; offset += batchSize) {
                    const batch = files.slice(offset, offset + batchSize);
                    const data = new FormData();
                    for (const file of batch) data.append("files", file);

                    try {
                        await imageRequest("listing/" + photoListing.listingId, "POST", data);
                        uploaded += batch.length;
                    } catch (error) {
                        if (uploaded === 0) throw error;
                        clearImagePicker();
                        await loadImages();
                        await load();
                        throw new Error("已上傳 " + uploaded + " 張。剩餘圖片請重新選取。" + error.message);
                    }
                }

                clearImagePicker();
            });
        });

        function openImages(item, trigger) {
            photoListing = item;
            clearImagePicker();
            clearImageGrid();
            document.getElementById("listing-image-title").textContent = item.title;
            imageMessage();
            imageModal.show(trigger);
            loadImages().catch(error => imageMessage(error.message));
        }

        function show(message, variant = "info") {
            feedback.className = `alert alert-${variant}`;
            feedback.textContent = message;
            feedback.hidden = !message;
        }

        function showFormError(message) {
            formError.textContent = message;
            formError.hidden = !message;
        }

        formDialog.addEventListener("shown.bs.modal", () => {
            save.disabled = false;
            title.focus();
        });

        function openForm(item, trigger) {
            editing = item;
            formTitle.textContent = item ? "編輯商品" : "新增商品";
            save.textContent = item ? "儲存變更" : "上架";
            title.value = item?.title ?? "";
            category.value = item?.categoryId ?? "";
            if (!category.value) category.selectedIndex = 0;
            price.value = item?.price ?? "";
            stock.min = item ? 0 : 1;
            stock.value = item?.availableQuantity ?? 1;
            description.value = item?.description ?? "";
            showFormError("");
            save.disabled = true;
            formModal.show(trigger);
        }

        function closeForm() {
            formModal.hide();
            editing = null;
        }

        async function run(action, onError = error => show(error.message, "danger")) {
            if (busy) return;
            busy = true;
            for (const button of management.querySelectorAll("button")) button.disabled = true;
            try {
                await action();
            } catch (error) {
                onError(error);
            } finally {
                busy = false;
                for (const button of management.querySelectorAll("button")) button.disabled = false;
            }
        }

        let viewingPhotos = false;

        function photoLink(id, caption, item) {
            const pic = photo(id, caption);
            const link = element("a", "managed-photo-link", "");
            link.href = pic.src;
            link.target = "_blank";
            link.rel = "noopener";
            link.setAttribute("aria-label", caption + "（放大）");
            link.addEventListener("click", async event => {
                if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                if (viewingPhotos) return;
                viewingPhotos = true;

                try {
                    const [{ decodeProductPhoto, showProductPhotos }, ids] = await Promise.all([
                        import("./product-photo-viewer.js"),
                        imageRequest("listing/" + item.listingId)
                    ]);
                    const selected = ids.findIndex(photoId => photoId.toLowerCase() === id.toLowerCase());
                    const entries = await Promise.all(ids.map((photoId, index) =>
                        decodeProductPhoto(index === selected ? pic : photo(photoId, "商品照片 " + (index + 1)))));
                    await showProductPhotos({
                        moduleUrl: management.dataset.photoSwipeUrl, entries, index: selected, title: item.title,
                        trigger: link, onClose: () => { viewingPhotos = false; }
                    });
                } catch (error) {
                    viewingPhotos = false;
                    show(error.message, "danger");
                }
            });
            link.append(pic);
            return link;
        }

        function renderPhotoSummary(item, body) {
            const section = element("section", "managed-listing-photos", "");
            section.append(element("p", "managed-photo-count", item.imageCount + " 張照片"));
            const previews = item.previewImageIds.slice(1);
            if (previews.length) {
                const strip = element("div", "managed-photo-strip", "");
                previews.forEach((id, index) => strip.append(photoLink(id, "商品照片 " + (index + 2), item)));
                section.append(strip);
            }

            body.append(section);
        }


        function renderItem(item) {
            const card = element("article", "managed-listing", "");
            const body = element("div", "managed-listing-body", "");
            const cover = element("div", "managed-listing-cover", "");
            if (item.coverImageId) {
                cover.append(photoLink(item.coverImageId, "商品封面", item));
            } else {
                cover.append(element("span", "market-muted", "尚無照片"));
            }

            const categoryName = activeCategories.find(category => category.categoryId === item.categoryId)?.name;
            const meta = element("div", "managed-listing-meta", "");
            meta.append(
                element("span", "managed-status managed-status-" + item.status, item.status === 1 && item.availableQuantity === 0 ? "售完" : labels[item.status]),
                element("span", "market-muted", categoryName ?? (item.categoryId ? "分類已停用" : "尚未分類"))
            );
            const heading = element("div", "managed-listing-heading", "");
            heading.append(element("h2", "text-break", item.title),
                element("strong", "market-amount", money.format(item.price)),
                element("span", "market-muted", "可販售 " + item.availableQuantity + " 件"));
            body.append(meta, heading);
            if (item.description) {
                body.append(element("p", "managed-listing-description", item.description));
            }
            renderPhotoSummary(item, body);
            card.append(cover, body);
            const controls = element("div", "d-flex flex-wrap gap-2", "");
            if (item.status === 1 || item.status === 3 || item.status === 4) {
                const edit = element("button", "btn btn-sm btn-outline-success", "編輯");
                edit.type = "button";
                edit.addEventListener("click", () => openForm(item, edit));
                controls.append(edit);
            }
            if (item.status === 1 || item.status === 4) {
                const images = element("button", "btn btn-sm btn-outline-success", "管理照片");
                images.type = "button";
                images.addEventListener("click", () => openImages(item, images));
                controls.append(images);
            }
            function addAction(label, variant, method, suffix, confirmation) {
                const control = element("button", "btn btn-sm btn-outline-" + variant, label);
                control.type = "button";
                control.addEventListener("click", () => {
                    if (confirmation && !window.confirm(confirmation)) return;

                    run(async () => {
                        const result = await request("/" + item.listingId + suffix, method, { version: item.version }, token);
                        closeForm();
                        await load(result.message);
                    });
                });
                controls.append(control);
            }
            if (item.status === 1) {
                addAction("下架", "secondary", "POST", "/delist", "確定要下架「" + item.title + "」嗎？");
            } else if (item.status === 4) {
                addAction("重新上架", "success", "POST", "/relist");
                addAction("刪除", "danger", "DELETE", "", "確定要刪除「" + item.title + "」嗎？刪除後將從商品管理移除。");
            }
            body.append(controls);
            return card;
        }

        async function load(message) {
            const [result, categoryResponse] = await Promise.all([request("/mine"), fetch(management.dataset.categoriesUrl)]);
            if (!categoryResponse.ok || categoryResponse.redirected) throw new Error("無法載入商品分類。");
            activeCategories = await categoryResponse.json();
            category.replaceChildren(new Option("請選擇分類", ""),
                ...activeCategories.map(item => new Option(item.name, item.categoryId)));
            items.replaceChildren(...result.items.map(renderItem));
            document.getElementById("listing-count").textContent = result.hasStore
                ? result.items.length + " 件商品"
                : "";
            actions.hidden = !result.hasStore;
            if (!result.hasStore) {
                show("請先返回「我的賣場」建立賣場，再新增商品。");
            } else if (message) {
                show(message, "success");
            } else {
                show(result.items.length ? "" : "還沒有商品。點選「新增商品」即可刊登。");
            }
        }

        add.addEventListener("click", () => openForm(null, add));
        reload.addEventListener("click", () => run(async () => {
            await load();
            closeForm();
        }));
        form.addEventListener("submit", event => {
            event.preventDefault();
            const name = title.value.trim();
            if (!name) {
                showFormError("請輸入商品名稱。");
                title.focus();
                return;
            }
            showFormError("");
            const payload = { title: name, price: price.value, availableQuantity: stock.valueAsNumber, description: description.value.trim(), categoryId: category.value };
            run(async () => {
                if (editing) payload.version = editing.version;
                const result = await request(editing ? `/${editing.listingId}` : "",
                    editing ? "PUT" : "POST", payload, token);
                closeForm();
                await load(result.message);
            }, error => showFormError(error.message));
        });
        run(load);
    }

    manageListings();

})();











