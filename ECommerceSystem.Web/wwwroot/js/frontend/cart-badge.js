(() => {
    const link = document.querySelector("[data-cart-summary-url]");
    if (!link) return;

    const badge = link.querySelector(".ecs-cart-badge");
    const status = link.querySelector("[data-cart-status]");
    let pending;
    let previousTotal;

    function render(items) {
        const total = items.reduce((sum, item) => sum + item.quantity, 0);
        if (total === previousTotal) return;

        const label = total ? "購物車，共 " + total + " 件商品" : "購物車";
        badge.hidden = total === 0;
        badge.textContent = total > 99 ? "99+" : String(total);
        link.setAttribute("aria-label", label);
        if (previousTotal !== undefined) status.textContent = total ? label : "購物車目前是空的";
        previousTotal = total;
    }

    async function refresh() {
        pending?.abort();
        const controller = new AbortController();
        pending = controller;
        try {
            const response = await fetch(link.dataset.cartSummaryUrl, {
                signal: controller.signal, headers: { Accept: "application/json" }
            });
            if (!response.ok || response.redirected) return;
            const items = await response.json();
            if (pending === controller && Array.isArray(items)) render(items);
        } catch {
            // Keep the last known count if the refresh fails.
        } finally {
            if (pending === controller) pending = null;
        }
    }

    document.addEventListener("cart:changed", event => {
        if (Array.isArray(event.detail)) {
            pending?.abort();
            pending = null;
            render(event.detail);
        } else {
            refresh();
        }
    });
    window.addEventListener("pageshow", event => {
        if (event.persisted) refresh();
    });
    if (document.getElementById("commerce-page")?.dataset.page !== "cart") refresh();
})();
