(() => {
    const panel = document.getElementById("ecs-header-search-panel");
    const toggle = document.getElementById("ecs-search-toggle");
    const search = document.getElementById("marketplace-search");
    const categories = document.getElementById("ecs-header-categories");

    panel.addEventListener("shown.bs.collapse", () => {
        if (!categories || window.matchMedia("(min-width: 801px)").matches) search.focus({ preventScroll: true });
    });
    toggle.closest("header").addEventListener("keydown", event => {
        if (event.key !== "Escape" || !panel.classList.contains("show")) return;
        event.preventDefault();
        toggle.click();
        toggle.focus({ preventScroll: true });
    });

    if (typeof window.tippy !== "function") return;
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    window.tippy(".ecs-header-actions .ecs-header-icon[title]", {
        content: icon => icon.title,
        placement: "bottom",
        theme: "ecs-header",
        animation: reducedMotion ? false : "shift-away-subtle",
        duration: [170, 110],
        delay: [110, 0],
        trigger: "mouseenter focus",
        touch: false,
        aria: { content: null },
        onCreate(instance) { instance.reference.removeAttribute("title"); }
    });
})();
