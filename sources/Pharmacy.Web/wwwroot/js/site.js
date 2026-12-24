document.querySelectorAll("[data-auto-submit]").forEach((select) => {
    select.addEventListener("change", () => select.form?.requestSubmit());
});

const copyCodeButton = document.querySelector("[data-copy-code]");
if (copyCodeButton && navigator.clipboard) {
    copyCodeButton.hidden = false;
    copyCodeButton.addEventListener("click", async () => {
        const feedback = document.querySelector("[data-copy-feedback]");
        try {
            await navigator.clipboard.writeText(document.querySelector("[data-tracking-code]").textContent.trim());
            feedback.textContent = "Код скопирован.";
        } catch {
            feedback.textContent = "Выделите код и скопируйте его вручную.";
        }
    });
}

const favoriteKey = "pharmacy.favorites";
const favoriteButtons = [...document.querySelectorAll("[data-favorite-id]")];
const favoritesPage = document.querySelector('[data-favorites-page="true"]');
const favoriteError = document.querySelector("[data-favorite-error]");
const favoriteStatus = document.querySelector("[data-favorite-status]");

function readFavorites() {
    const value = localStorage.getItem(favoriteKey);
    if (!value) {
        return new Set();
    }

    try {
        const ids = JSON.parse(value);
        return new Set(Array.isArray(ids) ? ids.filter((id) => Number.isSafeInteger(id) && id > 0) : []);
    } catch {
        return new Set();
    }
}

let favorites;
try {
    favorites = readFavorites();
} catch {
    favoriteError.hidden = false;
}

function renderFavorites() {
    favoriteButtons.forEach((button) => {
        const selected = favorites.has(Number(button.dataset.favoriteId));
        button.hidden = false;
        button.setAttribute("aria-pressed", String(selected));
        if (button.dataset.favoriteName) {
            button.setAttribute("aria-label", `Избранное: ${button.dataset.favoriteName}`);
        }
        const label = button.querySelector("[data-favorite-label]");
        if (label) {
            label.textContent = selected ? "Удалить из избранного" : "В избранное";
        }
    });

    document.querySelectorAll("[data-favorite-count]").forEach((count) => {
        count.textContent = String(favorites.size);
        count.hidden = favorites.size === 0;
    });

    if (favoritesPage) {
        let visible = 0;
        favoritesPage.querySelectorAll("[data-product-id]").forEach((card) => {
            card.hidden = !favorites.has(Number(card.dataset.productId));
            if (!card.hidden) {
                visible++;
            }
        });
        favoritesPage.querySelector("[data-result-count]").textContent = `Найдено: ${visible}`;
        favoritesPage.querySelector("[data-favorites-empty]").hidden = visible > 0;
    }
}

if (favorites) {
    renderFavorites();
    favoriteButtons.forEach((button) => {
        button.addEventListener("click", () => {
            const id = Number(button.dataset.favoriteId);
            const updated = new Set(favorites);
            const wasSelected = updated.has(id);
            if (wasSelected) {
                updated.delete(id);
            } else {
                updated.add(id);
            }

            try {
                localStorage.setItem(favoriteKey, JSON.stringify([...updated]));
            } catch {
                favoriteError.hidden = false;
                return;
            }

            favorites = updated;
            favoriteError.hidden = true;
            renderFavorites();
            favoriteStatus.textContent = wasSelected ? "Товар удалён из избранного." : "Товар добавлен в избранное.";
            if (favoritesPage && wasSelected) {
                const next = favoritesPage.querySelector("[data-product-id]:not([hidden]) [data-favorite-id]");
                (next ?? favoritesPage.querySelector("#catalog-title")).focus();
            }
        });
    });

    window.addEventListener("storage", (event) => {
        if (event.key === favoriteKey || event.key === null) {
            try {
                favorites = readFavorites();
                renderFavorites();
            } catch {
                favoriteError.hidden = false;
            }
        }
    });
}
