export function adjustPosition(selector, trId) {
    const menu = document.querySelector(selector);
    const tr = document.querySelector(trId);
    if (!menu || !tr) return { x: 0, y: 0 };

    tr.classList.add("active");

    const trX = tr.getBoundingClientRect().left;
    const trY = tr.getBoundingClientRect().bottom;

    const rect = menu.getBoundingClientRect();
    const winWidth = window.innerWidth;
    const winHeight = window.innerHeight;

    let newX = trX;
    let newY = trY;

    if (trX + rect.width > winWidth) {
        newX = winWidth - rect.width - 10;
    }
    if (trY + rect.height > winHeight) {
        newY = winHeight - rect.height - 10;
    }

    return { x: newX, y: newY };
}

export function focusInput(selector) {
    const menu = document.querySelector(selector);
    if (menu) {
        const input = menu.querySelector('.value-input');
        if (input) {
            input.focus();
        }
    }
}

export function onClosed(trId) {
    const tr = document.querySelector(trId);
    if (!tr) return;

    tr.classList.remove("active");
}

export function lockScroll() {
    document.body.style.overflow = 'hidden';
}

export function unlockScroll() {
    document.body.style.overflow = '';
}