(() => {
    const listingPage = document.getElementById("marketplace-listings");
    const detailPage = document.getElementById("marketplace-detail");
    const root = listingPage ?? detailPage;
    if (!root) return;

    const token = root.querySelector('input[name="__RequestVerificationToken"]').value;
    const money = new Intl.NumberFormat("zh-TW", { style: "currency", currency: "TWD", minimumFractionDigits: 0 });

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
        photoLink.setAttribute("aria-label", "查看「" + item.title + "」");
        photoLink.append(item.coverImageId ? image(item.coverImageId, "") :
            element("div", "resale-photo-empty", "尚無商品照片"));
        const name = element("a", "resale-card-title", item.title);
        name.href = url;
        const title = element("h3", "");
        title.append(name);
        const store = element("a", "resale-store-link resale-card-store");
        renderStoreLink(store, item);

        const body = element("div", "resale-card-body");
        body.append(title, element("strong", "resale-card-price", money.format(item.price)), store);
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
        const { apiUrl, storeId, productsUrl } = root.dataset;

        try {
            if (storeId) {
                const store = await request(apiUrl + "/store/" + storeId);
                document.getElementById("marketplace-heading").textContent = store.name;
                const imagesUrl = root.dataset.storeImagesUrl + storeId;
                request(imagesUrl).then(availability => {
                    for (const [kind, available] of [["avatar", availability.hasAvatar], ["cover", availability.hasCover]]) {
                        if (!available) continue;
                        const photo = document.getElementById("storefront-" + kind);
                        photo.addEventListener("load", () => {
                            photo.hidden = false;
                            if (kind === "cover") {
                                const frame = photo.parentElement;
                                frame.style.setProperty("--storefront-cover-image", "url(" + JSON.stringify(photo.src) + ")");
                                frame.hidden = false;
                                frame.parentElement.classList.add("storefront-has-cover");
                            }
                        }, { once: true });
                        photo.src = imagesUrl + "/" + kind;
                    }
                }).catch(() => { /* The storefront remains usable if its optional images are unavailable. */ });
                document.getElementById("marketplace-intro").textContent = store.description || "查看此賣場的上架商品。";
            }

            const feature = document.getElementById("marketplace-feature");
            const categoryLinks = Array.from(root.querySelectorAll(".ecs-category-link"));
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
            let loadedFeature = false;

            function renderFeature() {
                if (!feature || loadedFeature || !listings) return;
                loadedFeature = true;
                for (const item of listings.filter(item => item.coverImageId).slice(0, 3)) {
                    const link = element("a", "resale-feature-photo");
                    link.href = productsUrl + item.listingId;
                    link.append(image(item.coverImageId, item.title, false));
                    feature.append(link);
                }
                feature.hidden = !feature.childElementCount;
            }

            function render() {
                if (!listings || pending) return;
                const query = search.value.trim().toLocaleLowerCase("zh-TW");
                const visible = listings.filter(item => [item.title, item.storeName, item.description ?? ""]
                    .some(value => value.toLocaleLowerCase("zh-TW").includes(query)));
                if (sort.value !== "recent") {
                    const direction = sort.value === "low" ? 1 : -1;
                    visible.sort((a, b) => direction * (Number(a.price) - Number(b.price)));
                }

                count.textContent = visible.length + " 件商品";
                feedback.hidden = visible.length > 0;
                feedback.textContent = query ? "找不到符合搜尋條件的商品。" : "目前沒有上架中的商品。";
                grid.replaceChildren();
                for (const item of visible) grid.append(card(item));
            }

            function updateSearchLinks(selected) {
                categoryField.value = selected ?? "";
                categoryField.disabled = !selected;
                for (const link of categoryLinks) {
                    const target = new URL(link.href);
                    if (search.value.trim()) target.searchParams.set("q", search.value.trim());
                    else target.searchParams.delete("q");
                    link.href = target;
                    if (target.searchParams.get("categoryId") === selected) link.setAttribute("aria-current", "page");
                    else link.removeAttribute("aria-current");
                }
            }

            async function loadCategory() {
                const selected = new URLSearchParams(window.location.search).get("categoryId");
                updateSearchLinks(selected);
                pending?.abort();
                const controller = new AbortController();
                pending = controller;
                feedback.hidden = false;
                feedback.classList.remove("market-error");
                feedback.textContent = "正在載入商品…";
                grid.setAttribute("aria-busy", "true");

                const filters = new URLSearchParams();
                if (storeId) filters.set("storeId", storeId);
                if (selected) filters.set("categoryId", selected);
                try {
                    const results = await request(filters.size ? apiUrl + "?" + filters : apiUrl, { signal: controller.signal });
                    if (pending !== controller) return;
                    listings = results;
                } catch (error) {
                    if (pending !== controller) return;
                    listings = null;
                    grid.replaceChildren();
                    count.textContent = "";
                    feedback.textContent = error.message;
                    feedback.classList.add("market-error");
                } finally {
                    if (pending === controller) {
                        pending = null;
                        grid.removeAttribute("aria-busy");
                    }
                }
                renderFeature();
                render();
            }

            function updateSearch() {
                const url = new URL(window.location.href);
                if (search.value.trim()) url.searchParams.set("q", search.value.trim());
                else url.searchParams.delete("q");
                window.history.replaceState(null, "", url);
                updateSearchLinks(url.searchParams.get("categoryId"));
                render();
            }

            for (const link of categoryLinks) {
                link.addEventListener("click", event => {
                    if (event.defaultPrevented || event.button !== 0 || event.ctrlKey || event.metaKey ||
                        event.shiftKey || event.altKey) return;
                    event.preventDefault();
                    if (link.href !== window.location.href) window.history.pushState(null, "", link.href);
                    else if (listings || pending) return;
                    loadCategory();
                });
            }
            window.addEventListener("popstate", () => {
                search.value = new URLSearchParams(window.location.search).get("q") ?? "";
                loadCategory();
            });
            search.addEventListener("input", updateSearch);
            searchForm.addEventListener("submit", event => {
                event.preventDefault();
                updateSearch();
            });
            sort.addEventListener("change", render);
            await loadCategory();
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

    function renderGallery(item, ids) {
        const gallery = document.getElementById("product-image");
        const stage = element("div", "resale-gallery-stage");
        gallery.append(stage);

        if (!ids.length) {
            stage.append(element("div", "resale-photo-empty", "尚無商品照片"));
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
                await showProductPhotos({
                    moduleUrl: root.dataset.photoSwipeUrl, entries, index, title: item.title,
                    trigger: openButton, animateChanges: true, onClose: () => { viewing = false; }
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
                previousPhoto.animate([{ translate: "0" }, { translate: -direction * 100 + "%" }], options)
                    .onfinish = () => previousPhoto.remove();
                incomingAnimation = mainPhoto.animate([{ translate: direction * 100 + "%" }, { translate: "0" }], options);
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

    async function detail() {
        const feedback = document.getElementById("product-feedback");
        const id = root.dataset.listingId;
        try {
            const item = await request(root.dataset.apiUrl + "/" + id);
            renderStoreLink(document.getElementById("product-store"), item);
            document.getElementById("product-title").textContent = item.title;
            document.getElementById("product-price").textContent = money.format(item.price);
            const description = document.getElementById("product-description");
            description.textContent = item.description ?? "";
            document.getElementById("product-description-section").hidden = !item.description;

            const ids = item.coverImageId ? await request(root.dataset.imagesUrl + "listing/" + id) : [];
            renderGallery(item, ids);
            document.getElementById("product-stock").textContent = item.availableQuantity > 0
                ? "剩餘 " + item.availableQuantity + " 件" : "已售完";
            if (item.isOwner) {
                document.getElementById("product-manage").hidden = false;
            } else if (item.availableQuantity > 0) {
                const button = document.getElementById("product-add");
                button.hidden = false;
                connectCart(button, document.getElementById("product-action-feedback"), id, () => {
                    document.getElementById("product-cart").hidden = false;
                });
            }
            document.getElementById("product-details").hidden = false;
            feedback.hidden = true;
        } catch (error) {
            feedback.textContent = error.message;
            feedback.classList.add("market-error");
        }
    }

    if (listingPage) {
        const track = root.querySelector(".ecs-category-track");
        if (track && typeof window.Swiper === "function") {
            const prev = root.querySelector(".ecs-category-prev");
            const next = root.querySelector(".ecs-category-next");
            const slides = [...track.querySelectorAll(".ecs-category-link")];
            const active = slides.findIndex(link => link.getAttribute("aria-current") === "page");
            new window.Swiper(track, {
                slidesPerView: "auto",
                spaceBetween: 10,
                slidesPerGroup: 2,
                initialSlide: Math.max(0, active),
                speed: window.matchMedia("(prefers-reduced-motion: reduce)").matches ? 0 : 300,
                navigation: { prevEl: prev, nextEl: next },
                a11y: { slideRole: null, slideLabelMessage: "" }
            });
            prev.hidden = next.hidden = false;
        }
        browse();
    } else detail();
})();












