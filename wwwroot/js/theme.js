const savedTheme = localStorage.getItem("campus-theme");
if (savedTheme === "light" || savedTheme === "dark")
    document.documentElement.setAttribute("data-bs-theme", savedTheme);

document.addEventListener("DOMContentLoaded", () => {
    const button = document.getElementById("theme-toggle");
    if (!button) return;
    const sync = () => {
        button.textContent = document.documentElement.getAttribute("data-bs-theme") === "dark"
            ? "☀  Light theme"
            : "☾  Dark theme";
    };
    button.addEventListener("click", () => {
        const next = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
        document.documentElement.setAttribute("data-bs-theme", next);
        localStorage.setItem("campus-theme", next);
        sync();
    });
    sync();
});
