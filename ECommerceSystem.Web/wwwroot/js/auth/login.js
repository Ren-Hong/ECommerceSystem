const toggle = document.getElementById("toggle-password");
const password = document.getElementById("Password");

if (toggle && password) {
    toggle.hidden = false;
    toggle.setAttribute("aria-label", "顯示密碼");
    toggle.addEventListener("click", () => {
        const showPassword = password.type === "password";
        password.type = showPassword ? "text" : "password";
        toggle.textContent = showPassword ? "隱藏" : "顯示";
        toggle.setAttribute("aria-label", showPassword ? "隱藏密碼" : "顯示密碼");
    });
}
