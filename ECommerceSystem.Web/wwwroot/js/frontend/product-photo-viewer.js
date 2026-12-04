export async function decodeProductPhoto(image) {
    image.loading = "eager";
    try {
        await image.decode();
        return { src: image.src, width: image.naturalWidth, height: image.naturalHeight, alt: image.alt };
    } catch {
        return null;
    }
}

export async function showProductPhotos({ moduleUrl, entries, index, title, trigger, onClose, animateChanges = false,
    appendToEl, signal, onOpen }) {
    if (!entries[index]) throw new Error("無法載入這張照片。");

    const { default: PhotoSwipe } = await import(moduleUrl);
    if (signal?.aborted) return;
    const photos = entries.filter(Boolean);
    const viewer = new PhotoSwipe({
        dataSource: photos,
        mainClass: "ecs-photo-viewer",
        appendToEl,
        paddingFn: viewport => ({
            top: 64, bottom: photos.length > 1 ? (viewport.x < 600 ? 84 : 100) : 20,
            left: viewport.x < 600 ? 12 : 48, right: viewport.x < 600 ? 12 : 48
        }),
        index: entries.slice(0, index).filter(Boolean).length,
        closeTitle: "關閉相簿",
        zoomTitle: "放大或縮小",
        arrowPrevTitle: "上一張照片",
        arrowNextTitle: "下一張照片",
        errorMsg: "無法載入這張照片。"
    });
    viewer.on("destroy", () => {
        onClose();
        trigger.focus({ preventScroll: true });
    });
    if (animateChanges && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        const goTo = viewer.goTo.bind(viewer);
        let transition;
        viewer.goTo = target => {
            const offset = target - viewer.potentialIndex;
            if (!offset) return;
            transition?.cancel();
            if (Math.abs(offset) === 1) {
                // PhotoSwipe 5.4.4 uses this spring for native swipe gestures.
                viewer.mainScroll.moveIndexBy(offset, true);
                return;
            }
            goTo(target);
            const start = Math.sign(offset) * viewer.viewportSize.x;
            transition = viewer.currSlide?.container.animate([{ translate: start + "px" }, { translate: "0" }], {
                duration: 260,
                easing: "ease-out"
            });
        };
    }
    registerPhotoViewerUi(viewer, title, photos);
    viewer.init();
    onOpen?.(viewer);
}

function registerPhotoViewerUi(viewer, title, photos) {
    viewer.on("uiRegister", () => {
        viewer.ui.registerElement({
            name: "ecs-title", order: 4, appendTo: "bar",
            onInit(node) { node.textContent = title; }
        });

        if (photos.length < 2) return;
        viewer.ui.registerElement({
            name: "ecs-thumbnails", appendTo: "root",
            onInit(strip) {
                strip.setAttribute("role", "group");
                strip.setAttribute("aria-label", "商品照片縮圖");
                const buttons = photos.map((photo, index) => {
                    const button = document.createElement("button");
                    button.className = "ecs-viewer-thumb";
                    button.type = "button";
                    button.setAttribute("aria-label", "跳到照片 " + (index + 1));
                    const preview = document.createElement("img");
                    preview.src = photo.src;
                    preview.alt = "";
                    preview.loading = "lazy";
                    button.append(preview);
                    button.addEventListener("click", () => viewer.goTo(index));
                    strip.append(button);
                    return button;
                });

                viewer.on("change", () => {
                    buttons.forEach((button, index) => {
                        button.setAttribute("aria-current", index === viewer.currIndex ? "true" : "false");
                    });
                    buttons[viewer.currIndex].scrollIntoView({ block: "nearest", inline: "nearest" });
                });
            }
        });
    });
}

