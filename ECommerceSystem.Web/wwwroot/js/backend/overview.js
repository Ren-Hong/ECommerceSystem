(() => {
    const root = document.getElementById("admin-overview");
    const status = document.getElementById("admin-overview-status");
    fetch(root.dataset.api, { headers: { Accept: "application/json" } })
        .then(response => {
            if (!response.ok || response.redirected) throw new Error("無法載入營運資料，請確認登入與管理員權限。");
            return response.json();
        })
        .then(data => {
            for (const field of root.querySelectorAll("[data-metric]")) {
                field.textContent = data[field.dataset.metric].toLocaleString("zh-TW");
            }
            document.getElementById("admin-overview-metrics").hidden = false;
            status.hidden = true;
        })
        .catch(error => { status.textContent = error.message; });
})();

