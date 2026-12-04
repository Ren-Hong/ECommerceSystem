(() => {
    const root = document.getElementById("commerce-page");
    if (!root) return;

    const feedback = document.getElementById("commerce-feedback");
    const content = document.getElementById("commerce-content");
    const token = root.querySelector('input[name="__RequestVerificationToken"]')?.value;
    const status = { 1: "待付款", 2: "待出貨", 3: "已出貨", 4: "已完成", 5: "已取消" };
    const money = new Intl.NumberFormat("zh-TW", { style: "currency", currency: "TWD", minimumFractionDigits: 0 });
    const date = new Intl.DateTimeFormat("zh-TW", { dateStyle: "medium", timeStyle: "short" });
    const milestones = [["訂單成立", "createdAt"], ["付款確認", "paidAt"], ["賣家出貨", "shippedAt"],
        ["訂單完成", "completedAt"], ["訂單取消", "cancelledAt"]];

    function element(tag, className, text = "") {
        const node = document.createElement(tag);
        node.className = className;
        node.textContent = text;
        return node;
    }

    function message(text = "", error = false) {
        feedback.hidden = !text;
        feedback.textContent = text;
        feedback.classList.toggle("market-error", error);
    }

    async function request(path, method = "GET", payload) {
        const headers = { Accept: "application/json" };
        if (method !== "GET") {
            if (!token) throw new Error("缺少安全驗證資訊，請重新整理頁面後再試。");
            headers.RequestVerificationToken = token;
        }
        if (payload) headers["Content-Type"] = "application/json";
        const response = await fetch(root.dataset.api + path, {
            method, headers, body: payload ? JSON.stringify(payload) : undefined, credentials: "same-origin"
        });
        if (response.status === 401 || response.redirected) throw new Error("登入已逾時，請重新登入。");
        if (response.status === 204) return;
        const data = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
        if (!response.ok) throw new Error(data?.message || "無法完成操作，請重新整理後再試。");
        return data;
    }

    function button(label, run, secondary = false, scope = content, onError = message) {
        const control = element("button", "market-button" + (secondary ? " market-button-secondary" : ""), label);
        control.type = "button";
        control.addEventListener("click", async () => {
            const buttons = [...scope.querySelectorAll("button:not(:disabled)")];
            buttons.forEach(item => { item.disabled = true; });
            try { await run(); }
            catch (error) { onError(error.message, true); }
            finally { buttons.forEach(item => { item.disabled = false; }); }
        });
        return control;
    }

    function link(label, href) {
        const node = element("a", "market-button market-button-secondary", label);
        node.href = href;
        return node;
    }

    async function renderCart() {
        const items = await request("/cart");
        content.replaceChildren();
        message(items.length ? "" : "購物車目前是空的。");
        const groups = new Map();
        for (const item of items) {
            if (!groups.has(item.sellerId)) groups.set(item.sellerId, []);
            groups.get(item.sellerId).push(item);
        }

        for (const group of groups.values()) {
            const panel = element("section", "market-panel");
            panel.append(element("h2", "h5 mb-3", group[0].storeName));
            const selections = [];
            for (const item of group) {
                const row = element("div", "market-line");
                const label = element("label", "market-line-label");
                const check = element("input", "form-check-input");
                check.type = "checkbox";
                check.checked = item.status === 1 && item.quantity <= item.availableQuantity;
                check.disabled = !check.checked;
                label.append(check, element("span", "text-break", item.title));
                if (check.disabled) label.append(element("small", "market-muted", " 暫不可結帳"));
                const quantity = element("input", "form-control form-control-sm");
                quantity.type = "number";
                quantity.min = 1;
                quantity.max = Math.min(item.availableQuantity, 999999);
                quantity.step = 1;
                quantity.value = item.quantity;
                quantity.disabled = item.status !== 1 || item.availableQuantity === 0;
                quantity.setAttribute("aria-label", item.title + "的購買件數");
                selections.push({ check, item, quantity });
                const controls = element("div", "d-flex align-items-center gap-2 flex-wrap");
                const save = button("更新件數", async () => {
                    if (!quantity.reportValidity()) return;
                    await request("/cart/" + item.listingId + "?quantity=" + quantity.valueAsNumber, "PUT");
                    await renderCart();
                }, true);
                save.disabled = quantity.disabled;
                controls.append(quantity, save);
                row.append(label, controls, element("span", "market-amount", money.format(item.price * item.quantity)),
                    button("移除", async () => {
                        await request("/cart/" + item.listingId, "DELETE");
                        await renderCart();
                    }, true));
                panel.append(row);
            }

            const footer = element("div", "market-panel-footer");
            const total = element("strong", "");
            let checkoutId = null;
            const checkout = button("建立訂單", async () => {
                const choices = selections.filter(choice => choice.check.checked);
                if (choices.some(({ item, quantity }) => quantity.valueAsNumber !== item.quantity)) {
                    message("請先按「更新件數」，再建立訂單。", true);
                    return;
                }
                const selected = Object.fromEntries(choices
                    .map(({ item }) => [item.listingId, item.version]));
                const quantities = Object.fromEntries(choices
                    .map(({ item }) => [item.listingId, item.quantity]));
                checkoutId ??= crypto.randomUUID();
                const order = await request("/orders", "POST", { orderId: checkoutId, selections: selected, quantities });
                window.location.assign(root.dataset.orders + order.orderId);
            });
            function updateTotal() {
                checkoutId = null;
                const selected = selections.filter(choice => choice.check.checked);
                const sum = selected.reduce((amount, choice) => amount + choice.item.price * choice.item.quantity, 0);
                total.textContent = "小計 " + money.format(sum);
                checkout.disabled = selected.length === 0 || selected.length > 50;
            }
            selections.forEach(choice => choice.check.addEventListener("change", updateTotal));
            updateTotal();
            footer.append(total, checkout);
            panel.append(footer);
            content.append(panel);
        }
    }

    function badge(value) {
        return element("span", "market-status market-status-" + value, status[value]);
    }

    function orderTime(value) {
        const utc = /Z$|[+-]\d\d:\d\d$/.test(value) ? value : value + "Z";
        const time = element("time", "", date.format(new Date(utc)));
        time.dateTime = utc;
        return time;
    }

    function renderMilestones(cells, order) {
        milestones.forEach(([, field], index) => {
            const cell = cells[index];
            if (order[field]) {
                const check = element("span", "market-order-check", "✓");
                check.setAttribute("aria-hidden", "true");
                cell.replaceChildren(check, orderTime(order[field]));
            } else {
                const empty = element("span", "market-muted", "—");
                empty.setAttribute("aria-hidden", "true");
                cell.replaceChildren(empty, element("span", "visually-hidden", "無時間紀錄"));
            }
        });
    }

    async function renderOrders() {
        const orders = await request("/orders?buying=" + root.dataset.buying);
        message(orders.length ? "" : "目前沒有訂單。");
        if (!orders.length) return;

        const dialog = document.getElementById("order-details-modal");
        const modalBody = document.getElementById("order-details-modal-body");
        const modal = window.bootstrap?.Modal.getOrCreateInstance(dialog);
        let opener;
        dialog.addEventListener("hidden.bs.modal", () => opener?.focus({ preventScroll: true }));

        const panel = element("div", "market-panel market-order-table-wrap");
        panel.tabIndex = 0;
        panel.setAttribute("role", "region");
        panel.setAttribute("aria-label", "訂單進度");
        const table = element("table", "market-order-table");
        const header = table.createTHead().insertRow();
        const counterpartyLabel = root.dataset.buying === "true" ? "賣家" : "買家";
        for (const label of [counterpartyLabel, "狀態", ...milestones.map(([name]) => name), "總額", "操作"]) {
            const heading = element("th", "", label);
            heading.scope = "col";
            header.append(heading);
        }

        const rows = table.createTBody();
        for (const order of orders) {
            const row = rows.insertRow();
            row.insertCell().append(element("strong", "market-order-name", order.counterparty));
            const statusCell = row.insertCell();
            const milestoneCells = milestones.map(() => row.insertCell());
            function updateProgress(summary) {
                statusCell.replaceChildren(badge(summary.status));
                renderMilestones(milestoneCells, summary);
            }
            updateProgress(order);
            row.insertCell().append(element("strong", "market-amount", money.format(order.total)));
            const detailsLink = link("查看明細", root.dataset.orders + order.orderId);
            row.insertCell().append(detailsLink);
            if (modal) detailsLink.addEventListener("click", event => {
                if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
                event.preventDefault();
                opener = detailsLink;
                const statusMessage = element("p", "market-feedback mb-2", "正在載入訂單明細…");
                statusMessage.setAttribute("role", "status");
                const target = element("div", "market-stack");
                function report(text = "", error = false) {
                    statusMessage.textContent = text;
                    statusMessage.hidden = !text;
                    statusMessage.classList.toggle("market-error", error);
                }
                modalBody.replaceChildren(statusMessage, target);
                modal.show(detailsLink);
                loadDetails(order.orderId, target, report, details => updateProgress(details.summary))
                    .catch(error => report(error.message, true));
            });
        }
        panel.append(table);
        content.append(panel);
    }

    async function loadDetails(id, target, report, onLoaded) {
        const path = "/orders/" + id;
        const details = await request(path);
        onLoaded(details);
        report();
        renderDetails(details, target, async action => {
            await request(path + "/" + action, "POST");
            await loadDetails(id, target, report, onLoaded);
        }, report);
    }

    function renderOrderPage() {
        return loadDetails(root.dataset.id, content, message, details => {
            const back = document.getElementById("order-return");
            back.href = details.isBuyer ? root.dataset.buyingUrl : root.dataset.sellingUrl;
            back.hidden = false;
        });
    }

    function renderDetails(details, target, advance, report) {
        const order = details.summary;

        const overview = element("section", "market-panel");
        const heading = element("div", "market-panel-heading");
        heading.append(element("h2", "h5 mb-0", details.isBuyer ? "賣家 " + order.counterparty : "買家 " + order.counterparty),
            badge(order.status));
        overview.append(heading, element("p", "market-muted text-break", "訂單編號 " + order.orderNo));
        for (const item of details.items) {
            const line = element("div", "market-line");
            line.append(element("span", "text-break", item.title + " · " + money.format(item.price) + " × " + item.quantity),
                element("strong", "market-amount", money.format(item.price * item.quantity)));
            overview.append(line);
        }
        const total = element("div", "market-panel-footer");
        total.append(element("strong", "", "訂單總額"), element("strong", "market-amount", money.format(order.total)));
        overview.append(total);

        const timeline = element("section", "market-panel");
        timeline.append(element("h2", "h5 mb-3", "訂單進度"));
        for (const [label, field] of milestones) {
            if (!order[field]) continue;
            const event = element("div", "market-event");
            const time = orderTime(order[field]);
            time.className = "market-muted";
            event.append(element("strong", "", label), time);
            timeline.append(event);
        }

        const actions = element("div", "market-actions");
        function addAction(label, action, secondary = false) {
            actions.append(button(label, async () => {
                if (action === "cancel" && !window.confirm("確定取消這張待付款的訂單嗎？")) return;
                await advance(action);
            }, secondary, target, report));
        }
        if (order.status === 1) {
            if (details.isBuyer) addAction("模擬付款", "pay");
            addAction("取消訂單", "cancel", true);
        }
        if (order.status === 2 && !details.isBuyer) addAction("標記已出貨", "ship");
        if (order.status === 3 && details.isBuyer) addAction("確認收貨", "complete");

        if (actions.childElementCount) overview.append(actions);
        target.replaceChildren(overview, timeline);
    }

    const render = { cart: renderCart, orders: renderOrders, details: renderOrderPage }[root.dataset.page];
    render().catch(error => message(error.message, true));
})();


