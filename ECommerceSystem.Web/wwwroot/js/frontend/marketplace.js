(() => {
    const listingPage = document.getElementById("marketplace-listings");
    const categoryPanel = document.getElementById("ecs-header-categories");
    const detailPage = document.getElementById("marketplace-detail");
    const root = listingPage ?? detailPage;
    if (!root) return;

    const token = root.querySelector('input[name="__RequestVerificationToken"]').value;
    const money = new Intl.NumberFormat("zh-TW", { style: "currency", currency: "TWD", minimumFractionDigits: 0 });
    const leafMark = document.querySelector(".ecs-site-header .ecs-leaf-mark");

    function element(tag, className, text = "") {
        const node = document.createElement(tag);
        node.className = className;
        node.textContent = text;
        return node;
    }

    function image(id, alt, lazy = true) {
        const img = element("img", "resale-photo");
        img.src = root.dataset.imagesUrl + id;
        img.alt = alt;
        img.loading = lazy ? "lazy" : "eager";
        return img;
    }

    function emptyPhoto() {
        const placeholder = element("div", "resale-photo-empty");
        placeholder.setAttribute("role", "img");
        placeholder.setAttribute("aria-label", "尚無商品照片");
        placeholder.append(leafMark.cloneNode(true));
        return placeholder;
    }

    async function request(url, options) {
        const response = await fetch(url, options);
        if (response.status === 401 || response.redirected) throw new Error("登入已逾時，請重新登入。");
        if (response.status === 204) return;
        const isJson = response.headers.get("Content-Type")?.includes("json");
        const result = isJson ? await response.json() : null;
        if (!response.ok || !isJson) throw new Error(result?.message || "無法取得商品資料，請重新整理。");
        return result;
    }

    function connectCart(button, feedback, id, onAdded = () => {}) {
        button.addEventListener("click", async () => {
            button.disabled = true;
            feedback.classList.remove("text-danger");
            try {
                await request(root.dataset.cartUrl + id, {
                    method: "PUT", headers: { RequestVerificationToken: token }
                });
                document.dispatchEvent(new CustomEvent("cart:changed"));
                feedback.textContent = "已加入購物車。";
                button.textContent = "已加入";
                onAdded();
            } catch (error) {
                feedback.textContent = error.message;
                feedback.classList.add("text-danger");
                button.disabled = false;
            }
        });
    }

    function card(item) {
        const article = element("article", "resale-card");
        const url = root.dataset.productsUrl + item.listingId;
        const photoLink = element("a", "resale-card-photo");
        photoLink.href = url;
        photoLink.dataset.productPreview = item.listingId;
        photoLink.setAttribute("aria-label", "查看「" + item.title + "」");
        photoLink.append(item.coverImageId ? image(item.coverImageId, "") : emptyPhoto());
        const name = element("a", "resale-card-title", item.title);
        name.href = url;
        name.dataset.productPreview = item.listingId;
        const title = element("h3", "");
        title.append(name);
        const store = element("a", "resale-store-link resale-card-store");
        renderStoreLink(store, item);

        const body = element("div", "resale-card-body");
        const heading = element("div", "resale-card-heading");
        heading.append(title, element("strong", "resale-card-price", money.format(item.price)));
        body.append(heading, store);
        article.append(photoLink, body);

        if (!item.isOwner) {
            const button = element("button", "resale-quick-add", "加入購物車");
            button.type = "button";
            const feedback = element("p", "resale-card-feedback");
            feedback.setAttribute("role", "status");
            connectCart(button, feedback, item.listingId);
            body.append(button, feedback);
        }
        return article;
    }

    async function browse() {
        const feedback = document.getElementById("marketplace-feedback");
        const grid = document.getElementById("marketplace-items");
        const count = document.getElementById("marketplace-count");
        const search = document.getElementById("marketplace-search");
        const sort = document.getElementById("marketplace-sort");
        const { apiUrl, storeId } = root.dataset;

        try {
            if (storeId) {
                const store = await request(apiUrl + "/store/" + storeId);
                const heading = document.getElementById("marketplace-heading");
                heading.textContent = heading.title = store.name;
                const imagesUrl = root.dataset.storeImagesUrl + storeId;
                request(imagesUrl).then(availability => {
                    for (const [kind, available] of [["avatar", availability.hasAvatar], ["cover", availability.hasCover]]) {
                        if (!available) continue;
                        const photo = document.getElementById("storefront-" + kind);
                        photo.addEventListener("load", () => {
                            photo.hidden = false;
                            if (kind === "cover") {
                                const frame = photo.parentElement;
                                frame.hidden = false;
                                frame.parentElement.classList.add("storefront-has-cover");
                            }
                        }, { once: true });
                        photo.src = imagesUrl + "/" + kind;
                    }
                }).catch(() => { /* The storefront remains usable if its optional images are unavailable. */ });
                const intro = document.getElementById("marketplace-intro");
                intro.textContent = intro.title = store.description || "查看此賣場的上架商品。";
            }

            const categoryLinks = categoryPanel?.querySelectorAll(".ecs-category-link") ?? [];
            const searchForm = search.form;
            let categoryField = searchForm.elements.namedItem("categoryId");
            if (!categoryField) {
                categoryField = document.createElement("input");
                categoryField.type = "hidden";
                categoryField.name = "categoryId";
                searchForm.append(categoryField);
            }
            let listings = null;
            let pending;
            let currentPage = 1;
            let totalPages = 1;
            const pagination = document.getElementById("marketplace-pagination");
            const pageNumber = document.getElementById("marketplace-page-number");
            const prevPage = document.getElementById("marketplace-prev-page");
            const nextPage = document.getElementById("marketplace-next-page");

            function updateSearchLinks(selected) {
                categoryField.value = selected ?? "";
                categoryField.disabled = !selected;
                for (const link of categoryLinks) {
                    const target = new URL(link.href);
                    if (search.value.trim()) target.searchParams.set("q", search.value.trim());
                    else target.searchParams.delete("q");
                    if (sort.value !== "recent") target.searchParams.set("sort", sort.value);
                    else target.searchParams.delete("sort");
                    link.href = target;
                    if (target.searchParams.get("categoryId") === selected) link.setAttribute("aria-current", "page");
                    else link.removeAttribute("aria-current");
                }
            }

            async function loadListings() {
                const params = new URLSearchParams(window.location.search);
                const selected = params.get("categoryId");
                const query = (params.get("q") ?? "").trim();
                const requestedSort = params.get("sort");
                sort.value = ["low", "high"].includes(requestedSort) ? requestedSort : "recent";
                const requestedPage = Number(params.get("page"));
                const page = Number.isInteger(requestedPage) && requestedPage > 0 && requestedPage <= 2147483647
                    ? requestedPage : 1;
                search.value = query;
                updateSearchLinks(selected);
                pending?.abort();
                const controller = new AbortController();
                pending = controller;
                feedback.hidden = false;
                feedback.classList.remove("market-error");
                feedback.textContent = "正在載入商品…";
                grid.setAttribute("aria-busy", "true");
                prevPage.disabled = nextPage.disabled = true;

                const filters = new URLSearchParams({ sort: sort.value, page: String(page) });
                if (storeId) filters.set("storeId", storeId);
                if (selected) filters.set("categoryId", selected);
                if (query) filters.set("q", query);
                try {
                    const results = await request(apiUrl + "?" + filters, { signal: controller.signal });
                    if (pending !== controller) return;
                    totalPages = Math.max(1, Math.ceil(results.total / results.pageSize));
                    if (page > totalPages) {
                        const url = new URL(window.location.href);
                        if (totalPages === 1) url.searchParams.delete("page");
                        else url.searchParams.set("page", totalPages);
                        window.history.replaceState(null, "", url);
                        return loadListings();
                    }
                    currentPage = results.page;
                    listings = results.items;
                    count.textContent = results.total.toLocaleString("zh-TW") + " 件商品";
                    feedback.hidden = listings.length > 0;
                    feedback.textContent = query ? "找不到符合搜尋條件的商品。" : "目前沒有上架中的商品。";
                    grid.replaceChildren(...listings.map(card));
                    pageNumber.textContent = "第 " + currentPage + " / " + totalPages + " 頁";
                    pagination.hidden = totalPages <= 1;
                    prevPage.disabled = currentPage <= 1;
                    nextPage.disabled = currentPage >= totalPages;
                } catch (error) {
                    if (pending !== controller) return;
                    listings = null;
                    grid.replaceChildren();
                    count.textContent = "";
                    pagination.hidden = true;
                    feedback.textContent = error.message;
                    feedback.classList.add("market-error");
                } finally {
                    if (pending === controller) {
                        pending = null;
                        grid.removeAttribute("aria-busy");
                    }
                }
            }

            function navigate(url) {
                if (url.href !== window.location.href) window.history.pushState(null, "", url);
                else if (listings || pending) return;
                loadListings();
            }

            function applySearch() {
                const url = new URL(window.location.href);
                if (search.value.trim()) url.searchParams.set("q", search.value.trim());
                else url.searchParams.delete("q");
                if (sort.value !== "recent") url.searchParams.set("sort", sort.value);
                else url.searchParams.delete("sort");
                url.searchParams.delete("page");
                navigate(url);
            }

            for (const link of categoryLinks) {
                link.addEventListener("click", event => {
                    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey ||
                        event.shiftKey || event.altKey) return;
                    event.preventDefault();
                    if (window.matchMedia("(max-width: 800px)").matches && categoryPanel.classList.contains("show")) {
                        const toggle = document.getElementById("ecs-search-toggle");
                        toggle.click();
                        toggle.focus({ preventScroll: true });
                    }
                    navigate(new URL(link.href));
                });
            }
            window.addEventListener("popstate", loadListings);
            search.addEventListener("input", () => updateSearchLinks(new URLSearchParams(location.search).get("categoryId")));
            searchForm.addEventListener("submit", event => {
                event.preventDefault();
                applySearch();
            });
            sort.addEventListener("change", applySearch);
            function changePage(page) {
                const url = new URL(window.location.href);
                if (page === 1) url.searchParams.delete("page");
                else url.searchParams.set("page", page);
                navigate(url);
                count.scrollIntoView({ block: "center" });
            }
            prevPage.addEventListener("click", () => changePage(currentPage - 1));
            nextPage.addEventListener("click", () => changePage(currentPage + 1));
            await loadListings();
        } catch (error) {
            feedback.textContent = error.message;
            feedback.classList.add("market-error");
        }
    }

    function renderStoreLink(store, item) {
        store.href = root.dataset.storesUrl + item.storeId;
        const initial = Array.from(item.storeName.trim())[0] || "賣";
        const avatar = element("span", "resale-card-avatar", initial);
        avatar.setAttribute("aria-hidden", "true");
        if (item.storeHasAvatar) {
            const logo = element("img", "");
            logo.alt = "";
            logo.loading = "lazy";
            logo.addEventListener("error", () => avatar.replaceChildren(initial), { once: true });
            logo.src = root.dataset.storeImagesUrl + item.storeId + "/avatar";
            avatar.replaceChildren(logo);
        }
        store.append(avatar, element("span", "", item.storeName));
    }

    function renderGallery(gallery, item, ids, { signal, photoHost, onViewerChange }) {
        const stage = element("div", "resale-gallery-stage");
        gallery.append(stage);

        if (!ids.length) {
            stage.append(emptyPhoto());
            return;
        }

        const photoLabel = index => item.title + "，照片 " + (index + 1);
        const mainPhoto = image(ids[0], photoLabel(0), false);
        const openButton = element("button", "resale-gallery-open");
        openButton.type = "button";
        openButton.setAttribute("aria-label", "全螢幕查看商品照片");
        openButton.append(mainPhoto);
        stage.append(openButton);

        const feedback = element("span", "visually-hidden");
        feedback.setAttribute("role", "status");
        gallery.append(feedback);
        let selectedIndex = 0;
        let viewing = false;
        openButton.addEventListener("click", async () => {
            if (viewing) return;
            viewing = true;
            const index = selectedIndex;
            feedback.textContent = "";
            openButton.setAttribute("aria-busy", "true");
            try {
                const { decodeProductPhoto, showProductPhotos } = await import("./product-photo-viewer.js");
                const entries = await Promise.all(ids.map((id, i) => decodeProductPhoto(image(id, photoLabel(i), false))));
                if (signal?.aborted) return;
                await showProductPhotos({
                    moduleUrl: root.dataset.photoSwipeUrl, entries, index, title: item.title,
                    trigger: openButton, animateChanges: true, appendToEl: photoHost, signal,
                    onOpen: onViewerChange,
                    onClose: () => {
                        viewing = false;
                        onViewerChange?.(null);
                    }
                });
            } catch {
                viewing = false;
                feedback.textContent = "無法開啟商品相簿，請再試一次。";
            } finally {
                openButton.removeAttribute("aria-busy");
            }
        });
        if (ids.length === 1) return;

        const strip = element("div", "resale-gallery-thumbnails");
        strip.setAttribute("role", "group");
        strip.setAttribute("aria-label", "商品照片縮圖");
        gallery.append(strip);

        let outgoingPhoto;
        let incomingAnimation;
        const thumbnails = ids.map((id, index) => {
            const button = element("button", "resale-gallery-thumb");
            button.type = "button";
            button.setAttribute("aria-label", "顯示照片 " + (index + 1));
            const thumbnail = image(id, "");
            button.append(thumbnail);
            strip.append(button);
            button.addEventListener("click", () => selectPhoto(index));
            return { button, thumbnail };
        });
        thumbnails[0].button.setAttribute("aria-current", "true");

        function selectPhoto(index, direction = Math.sign(index - selectedIndex)) {
            if (index === selectedIndex) return;
            incomingAnimation?.cancel();
            outgoingPhoto?.remove();
            if (!window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
                const previousPhoto = mainPhoto.cloneNode();
                previousPhoto.alt = "";
                previousPhoto.classList.add("resale-gallery-outgoing");
                openButton.append(previousPhoto);
                outgoingPhoto = previousPhoto;
                const options = { duration: 260, easing: "ease-out" };
                    const distance = direction * stage.clientWidth;
                    previousPhoto.animate([{ translate: "0" }, { translate: -distance + "px" }], options)
                    .onfinish = () => previousPhoto.remove();
                    incomingAnimation = mainPhoto.animate([{ translate: distance + "px" }, { translate: "0" }], options);
            }

            const { button, thumbnail } = thumbnails[index];
            thumbnails[selectedIndex].button.removeAttribute("aria-current");
            button.setAttribute("aria-current", "true");
            selectedIndex = index;
            mainPhoto.alt = photoLabel(index);
            mainPhoto.src = thumbnail.src;
            const left = button.offsetLeft;
            if (left < strip.scrollLeft || left + button.offsetWidth > strip.scrollLeft + strip.clientWidth) {
                strip.scrollLeft = left - (strip.clientWidth - button.offsetWidth) / 2;
            }
        }

        for (const direction of [-1, 1]) {
            const previous = direction < 0;
            const side = previous ? "prev" : "next";
            const arrow = element("button", "resale-gallery-arrow resale-gallery-arrow-" + side);
            arrow.type = "button";
            arrow.setAttribute("aria-label", previous ? "上一張照片" : "下一張照片");
            const icon = element("span", "resale-gallery-arrow-icon");
            icon.setAttribute("aria-hidden", "true");
            arrow.append(icon);
            arrow.addEventListener("click", () => {
                selectPhoto((selectedIndex + direction + ids.length) % ids.length, direction);
            });
            stage.append(arrow);
        }
    }

    async function detail(container, id, options = {}) {
        const find = name => container.querySelector("#" + name);
        const feedback = find("product-feedback");
        const { signal } = options;
        try {
            const item = await request(root.dataset.apiUrl + "/" + id, { signal });
            const ids = item.coverImageId ? await request(root.dataset.imagesUrl + "listing/" + id, { signal }) : [];
            if (signal?.aborted) return;
            renderStoreLink(find("product-store"), item);
            find("product-title").textContent = item.title;
            find("product-price").textContent = money.format(item.price);
            const description = find("product-description");
            description.textContent = item.description ?? "";
            find("product-description-section").hidden = !item.description;

            renderGallery(find("product-image"), item, ids, options);
            find("product-stock").textContent = item.availableQuantity > 0
                ? "剩餘 " + item.availableQuantity + " 件" : "已售完";
            if (item.isOwner) {
                find("product-manage").hidden = false;
            } else if (item.availableQuantity > 0) {
                const button = find("product-add");
                const cartLink = find("product-cart");
                button.hidden = false;
                connectCart(button, find("product-action-feedback"), id, () => {
                    cartLink.hidden = false;
                });
            }
            find("product-details").hidden = false;
            feedback.hidden = true;
        } catch (error) {
            if (signal?.aborted) return;
            feedback.textContent = error.message;
            feedback.classList.add("market-error");
        }
    }

    if (listingPage) {
        categoryPanel?.addEventListener("shown.bs.collapse", initializeCategoryCarousel, { once: true });
        initializeProductPreview();
        browse();
    } else detail(detailPage, detailPage.dataset.listingId);

    function initializeProductPreview() {
        const dialog = document.getElementById("product-preview");
        const template = document.getElementById("product-preview-template");
        const modal = dialog && window.bootstrap?.Modal.getOrCreateInstance(dialog);
        if (!modal || !template) return;

        document.body.append(dialog);
        const body = dialog.querySelector(".modal-body");
        let opener;
        let pending;
        let viewer;
        dialog.addEventListener("keydown", event => {
            if (event.key !== "Escape" || !viewer) return;
            event.preventDefault();
            event.stopImmediatePropagation();
            viewer.close();
        }, true);
        dialog.addEventListener("hide.bs.modal", event => {
            if (viewer) {
                event.preventDefault();
                viewer.close();
                return;
            }
            pending?.abort();
        });
        dialog.addEventListener("hidden.bs.modal", () => {
            body.replaceChildren();
            opener?.focus({ preventScroll: true });
            opener = null;
        });

        listingPage.addEventListener("click", event => {
            const link = event.target.closest("[data-product-preview]");
            if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey ||
                event.shiftKey || event.altKey) return;
            event.preventDefault();
            if (opener) return;
            opener = link;
            pending = new AbortController();
            body.replaceChildren(template.content.cloneNode(true));
            body.scrollTop = 0;
            modal.show(link);
            detail(body, link.dataset.productPreview, {
                signal: pending.signal,
                photoHost: dialog,
                onViewerChange: active => { viewer = active; }
            });
        });
    }

    function initializeCategoryCarousel() {
        const track = categoryPanel.querySelector(".ecs-category-track");
        if (track && typeof window.Swiper === "function") {
            const prev = categoryPanel.querySelector(".ecs-category-prev");
            const next = categoryPanel.querySelector(".ecs-category-next");
            const slides = [...track.querySelectorAll(".ecs-category-link")];
            const active = slides.findIndex(link => link.getAttribute("aria-current") === "page");
            new window.Swiper(track, {
                slidesPerView: 6,
                spaceBetween: 3,
                breakpoints: { 581: { slidesPerView: "auto", spaceBetween: 10 } },
                slidesPerGroup: 2,
                initialSlide: Math.max(0, active),
                speed: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? 0 : 300,
                navigation: { prevEl: prev, nextEl: next },
                a11y: { slideRole: null, slideLabelMessage: "" }
            });
            prev.hidden = next.hidden = false;
        }
    }
})();












