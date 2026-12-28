// The expense form: says as soon as a unit is chosen that it has no owner (docs/design/issue-12).
// Without this script the server says it after a form that was not saved.
document.addEventListener('change', event => {
    if (event.target.matches('select[data-notes]')) {
        for (const note of document.querySelectorAll('[data-note]')) {
            note.hidden = note.dataset.note !== event.target.value;
        }
    }
});

// Back and forward within a page (the skip link, the link in an error summary): Blazor's enhanced
// navigation fetches the page again when the address loses its fragment, which empties a form that was
// not saved (#46). The page on screen is the right one, so the event stops here. This script is loaded
// before Blazor's, so that this listener runs first.
let shown = location.href;
const page = address => address.split('#')[0];
addEventListener('popstate', event => {
    if (page(location.href) === page(shown) && (location.hash || shown.includes('#'))) {
        event.stopImmediatePropagation();
    }
    shown = location.href;
});
// Enhanced navigation changes the page without a popstate. Blazor is there once the scripts have run.
addEventListener('DOMContentLoaded', () =>
    Blazor.addEventListener('enhancedload', () => shown = location.href));
