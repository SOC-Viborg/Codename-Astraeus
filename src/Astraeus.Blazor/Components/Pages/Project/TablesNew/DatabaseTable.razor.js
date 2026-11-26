export function initialize(container) {
    const handles = container.querySelectorAll(".resize-handle");
    const headers = container.querySelectorAll("th");

    for (const header of headers) {
        const width = header.getBoundingClientRect().width;
        header.style.width = `${width}px`
    }

    for (const handle of handles) {

        handle.addEventListener("pointerdown", startResize);
    }
}

export function dispose(container) {
    const handles = container.querySelectorAll(".resize-handle");

    for (const handle of handles) {
        handle.removeEventListener("pointerdown", startResize);
    }
}

function startResize(e) {
    e.preventDefault();

    const handle = e.currentTarget;

    const th =
        handle.closest("th");

    const startX =
        e.clientX;

    const startWidth =
        th.getBoundingClientRect().width;

    document.body.style.userSelect =
        "none";

    document.body.style.cursor =
        "col-resize";

    function onPointerMove(e) {

        const delta =
            e.clientX - startX;

        const width =
            Math.max(100, startWidth + delta);

        th.style.width =
            `${width}px`;
    }

    function onPointerUp() {

        document.body.style.userSelect = "";
        document.body.style.cursor = "";

        document.removeEventListener(
            "pointermove",
            onPointerMove);

        document.removeEventListener(
            "pointerup",
            onPointerUp);
    }

    document.addEventListener(
        "pointermove",
        onPointerMove);

    document.addEventListener(
        "pointerup",
        onPointerUp);
}