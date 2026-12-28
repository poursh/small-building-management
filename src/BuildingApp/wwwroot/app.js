// The expense form: says as soon as a unit is chosen that it has no owner (docs/design/issue-12).
// Without this script the server says it after a form that was not saved.
document.addEventListener('change', event => {
    if (event.target.matches('select[data-notes]')) {
        for (const note of document.querySelectorAll('[data-note]')) {
            note.hidden = note.dataset.note !== event.target.value;
        }
    }
});
