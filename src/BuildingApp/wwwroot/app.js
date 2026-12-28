// The expense form: says as soon as a unit is chosen that it has no owner (docs/design/issue-12).
// Without this script the server says it after a form that was not saved.
document.addEventListener('change', event => {
    if (event.target.matches('select[data-notes]')) {
        for (const note of document.querySelectorAll('[data-note]')) {
            note.hidden = note.dataset.note !== event.target.value;
        }
    }
});

// The payment form (docs/design/issue-15): a change of unit, account or date asks the server for the
// payer list again, and only that part of the page is replaced, so the focus stays. Without this
// script the form has a button for it.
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

    form.querySelector('[data-payer]').innerHTML = payer.innerHTML;
    form.querySelector('[data-payer-warnings]').innerHTML = page.querySelector('[data-payer-warnings]').innerHTML;
    form.querySelector('[name="Input.For"]').value = page.querySelector('[name="Input.For"]').value;
    const blocked = payer.dataset.blocked === 'true';
    for (const button of form.querySelectorAll('button[type="submit"]')) {
        button.disabled = blocked;
    }
});
