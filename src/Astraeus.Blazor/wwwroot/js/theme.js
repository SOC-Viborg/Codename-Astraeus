window.theme = {
    changeTheme: function (theme) {
        localStorage.setItem("colorTheme", theme);
        window.theme.updateTheme();
    },
    updateTheme: function () {
        const themeSelectIcon = document.getElementById("themeSelectIcon");
        const hasIcon = themeSelectIcon != null;
        if (hasIcon) {
            themeSelectIcon.classList.remove("bi-circle-half", "bi-sun-fill", "bi-moon-stars-fill", "bi-lightbulb-off-fill", "bi-synthwave");
        }

        const themeSelectLight = document.getElementById("themeSelectLight");
        const themeSelectDark = document.getElementById("themeSelectDark");
        const themeSelectAuto = document.getElementById("themeSelectAuto");
        const themeSelectOled = document.getElementById("themeSelectOled");

        if (hasIcon) {
            themeSelectLight.classList.remove("active");
            themeSelectDark.classList.remove("active");
            themeSelectAuto.classList.remove("active");
            themeSelectOled.classList.remove("active");
        }

        const theme = localStorage.getItem("colorTheme");

        if (theme == "light") {
            document.querySelector("html").setAttribute("data-bs-theme", "light");
            if (hasIcon) {
                themeSelectIcon.classList.add("bi-sun-fill");
                themeSelectLight.classList.add("active");
            }
        }
        else if (theme == "dark") {
            document.querySelector("html").setAttribute("data-bs-theme", "dark");
            if (hasIcon) {
                themeSelectIcon.classList.add("bi-moon-stars-fill");
                themeSelectDark.classList.add("active");
            }
        }
        else if (theme == "oled") {
            document.querySelector("html").setAttribute("data-bs-theme", "oled");
            if (hasIcon) {
                themeSelectIcon.classList.add("bi-lightbulb-off-fill");
                themeSelectOled.classList.add("active");
            }
        }
        else if (theme == "synthwave") {
            document.querySelector("html").setAttribute("data-bs-theme", "synthwave");
            if (hasIcon) {
                themeSelectIcon.classList.add("bi-synthwave");
            }
        }
        else {
            document.querySelector("html").setAttribute("data-bs-theme",
                window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light");
            if (hasIcon) {
                themeSelectIcon.classList.add("bi-circle-half");
                themeSelectAuto.classList.add("active");
            }
        }
    }
};

(function () {
    const konamiCode = [
        "ArrowUp", "ArrowUp",
        "ArrowDown", "ArrowDown",
        "ArrowLeft", "ArrowRight",
        "ArrowLeft", "ArrowRight",
        "b", "a"
    ];
    let currentPosition = 0;

    document.addEventListener("keydown", function (e) {
        const isHomePage = window.location.pathname === "/" || window.location.pathname === "";
        if (!isHomePage) {
            currentPosition = 0;
            return;
        }

        if (["INPUT", "TEXTAREA", "SELECT"].includes(e.target.tagName) || e.target.isContentEditable) {
            return;
        }

        const key = e.key.length === 1 ? e.key.toLowerCase() : e.key;

        if (key === konamiCode[currentPosition]) {
            currentPosition++;

            if (currentPosition === konamiCode.length) {
                window.theme.changeTheme("synthwave");
                currentPosition = 0;
            }
        } else {
            currentPosition = (key === konamiCode) ? 1 : 0;
        }
    });
})();
