(() => {
    const root = document.getElementById("category-admin");
    const rows = document.getElementById("category-rows");
    const template = document.getElementById("category-row");
    const feedback = document.getElementById("category-feedback");
    const token = root.querySelector('input[name="__RequestVerificationToken"]').value;

    async function send(path = "", method = "GET", body) {
        const headers = { Accept: "application/json" };
        if (body) {
            headers["Content-Type"] = "application/json";
            headers.RequestVerificationToken = token;
        }
        const response = await fetch(root.dataset.api + path, { method, headers, body: body && JSON.stringify(body) });
        const data = response.headers.get("Content-Type")?.includes("json") ? await response.json() : null;
        if (!response.ok || !data) throw new Error(data?.message || "無法儲存或載入分類。");
        return data;
    }

    function row(category) {
        const form = template.content.firstElementChild.cloneNode(true);
        const name = form.elements.namedItem("name");
        const order = form.elements.namedItem("sortOrder");
        const active = form.elements.namedItem("isActive");
        const icon = form.elements.namedItem("icon");
        icon.value = category?.icon ?? 0;
        const submit = form.querySelector("button");
        name.value = category?.name ?? "";
        order.value = category?.sortOrder ?? 0;
        active.checked = category?.isActive ?? true;
        submit.textContent = category ? "儲存" : "新增分類";
        form.addEventListener("submit", async event => {
            event.preventDefault();
            submit.disabled = true;
            try {
                const payload = { name: name.value.trim(), sortOrder: Number(order.value), isActive: active.checked, icon: Number(icon.value) };
                await send(category ? "/" + category.categoryId : "", category ? "PUT" : "POST", payload);
                if (category) feedback.textContent = "分類已儲存。";
                else await load("分類已新增。");
            } catch (error) {
                feedback.textContent = error.message;
            } finally {
                submit.disabled = false;
            }
        });
        return form;
    }

    async function load(message = "") {
        const categories = await send();
        rows.replaceChildren(row(null), ...categories.map(row));
        feedback.textContent = message;
    }
    load().catch(error => { feedback.textContent = error.message; });
})();

