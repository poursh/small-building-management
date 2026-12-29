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
// Back while a file is sent cancels the upload in most browsers, and with the event stopped nothing would
// replace the page. So the send is stopped here, also where the browser would go on (WebKit), and the form
// is free again. A followed fragment link fires popstate too and leaves the send alone.
let followed;
addEventListener('click', event => followed = event.target.closest('a')?.href, true);
let shown = location.href;
const page = address => address.split('#')[0];
addEventListener('popstate', event => {
    if (page(location.href) === page(shown) && (location.hash || shown.includes('#'))) {
        event.stopImmediatePropagation();
        if (location.href !== followed && document.querySelector('[data-uploading]:not([hidden])')) {
            window.stop();
            showAsNotSent();
        }
    }
    followed = null;
    shown = location.href;
});
// Enhanced navigation changes the page without a popstate. Blazor is there once the scripts have run.
addEventListener('DOMContentLoaded', () =>
    Blazor.addEventListener('enhancedload', () => shown = location.href));

// The payment form (docs/design/issue-15): a change of unit, account or date asks the server for the
// payer list again, and only that part of the page is replaced; a focused control in it gets the focus
// back (#51). Without this script the form has a button for it.
let payerRequest = 0;
document.addEventListener('change', async event => {
    const field = event.target;
    const form = field.form;
    if (!form?.querySelector('[data-payer]')) {
        return;
    }

    if (field.name === 'Input.Payer') {
        for (const note of form.querySelectorAll('[data-payer-note]')) {
            note.hidden = note.dataset.payerNote !== field.value;
        }
        return;
    }

    if (!['Input.Unit', 'Input.Kind', 'Input.Date'].includes(field.name)) {
        return;
    }

    const request = ++payerRequest;
    const data = new URLSearchParams(new FormData(form));
    data.set('Input.Show', 'true');
    const response = await fetch(location.href, { method: 'POST', body: data });
    const page = new DOMParser().parseFromString(await response.text(), 'text/html');
    const payer = page.querySelector('[data-payer]');
    if (request !== payerRequest || !response.ok || !payer) {
        return;
    }

    // The payer list, or the link about a missing owner: found again by its id or its address.
    const held = document.activeElement;
    form.querySelector('[data-payer]').innerHTML = payer.innerHTML;
    form.querySelector('[data-payer-warnings]').innerHTML = page.querySelector('[data-payer-warnings]').innerHTML;
    if (!held.isConnected) {
        form.querySelector(held.id ? `#${held.id}` : `a[href="${held.getAttribute('href')}"]`)?.focus();
    }
    form.querySelector('[name="Input.For"]').value = page.querySelector('[name="Input.For"]').value;
    const blocked = payer.dataset.blocked === 'true';
    for (const button of form.querySelectorAll('button[type="submit"]')) {
        button.disabled = blocked;
    }
});

// A chosen bill file shows its name, with "change" (docs/design/issue-14).
document.addEventListener('change', event => {
    if (event.target.matches('.file-field input[type="file"]')) {
        const label = event.target.parentElement.querySelector('.file-choose');
        label.dataset.choose ??= label.textContent;
        const file = event.target.files[0];
        if (file) {
            const name = document.createElement('bdi');
            name.dir = 'ltr';
            name.textContent = file.name;
            label.replaceChildren(name, ` · ${label.dataset.change}`);
        } else {
            label.textContent = label.dataset.choose;
        }
    }
});

// While a form with a file is sent: progress, what is sent, and no second press.
document.addEventListener('submit', event => {
    const form = event.target;
    const file = form.querySelector('input[type="file"]')?.files[0];
    if (!file) {
        return;
    }

    const box = form.querySelector('[data-uploading]');
    const row = name => box.querySelector(`[data-row="${name}"]`);
    const category = form.querySelector('select[name="Input.Category"]');
    if (category) {
        row('category').textContent = category.value ? category.selectedOptions[0].textContent : '';
        row('amount').textContent = form.querySelector('[name="Input.Amount"]').value;
    }
    const name = document.createElement('bdi');
    name.dir = 'ltr';
    name.textContent = file.name;
    row('file').replaceChildren(name);
    box.hidden = false;
    const announce = form.querySelector('[data-announce]');
    announce.textContent = announce.dataset.announce;

    // After the form has been read, which leaves out a button that is already disabled.
    setTimeout(() => {
        for (const button of form.querySelectorAll('button[type="submit"]')) {
            button.dataset.text = button.textContent;
            button.disabled = true;
        }
        form.querySelector('button[type="submit"]').textContent = form.dataset.busy;
    });
});

// The form as it was before it was sent, with its values: the progress goes, the buttons work again.
function showAsNotSent() {
    for (const box of document.querySelectorAll('[data-uploading]:not([hidden])')) {
        box.hidden = true;
        const form = box.closest('form');
        form.querySelector('[data-announce]').textContent = '';
        for (const button of form.querySelectorAll('button[data-text]')) {
            button.disabled = false;
            button.textContent = button.dataset.text;
        }
    }
}

// Coming back with the browser's Back button must not show a form that is still being sent.
window.addEventListener('pageshow', event => {
    if (event.persisted) {
        showAsNotSent();
    }
});
