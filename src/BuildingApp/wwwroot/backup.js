// The backup page (docs/design/issue-20): says that the file is being made, and starts the download of
// a new one. Without this script the browser shows its own progress and the page has a download button.
function showBackupPreparing(preparing) {
    const box = document.querySelector('[data-backup-preparing]');
    if (!box) {
        return;
    }

    for (const state of document.querySelectorAll('[data-backup-state]')) {
        state.hidden = preparing;
    }
    box.hidden = !preparing;
    const announce = document.querySelector('[data-backup-announce]');
    announce.textContent = preparing ? announce.dataset.backupAnnounce : '';
}

document.addEventListener('submit', event => {
    if (event.target.matches('form[data-backup]')) {
        showBackupPreparing(true);
    }
});

// Coming back with the browser's Back button must not show a file that is still being made.
window.addEventListener('pageshow', event => {
    if (event.persisted) {
        showBackupPreparing(false);
    }
});

// Once for each file, so that reloading the page does not download it again.
const backupFile = document.querySelector('[data-backup-file]');
if (backupFile && !sessionStorage.getItem(`backup-${backupFile.dataset.backupFile}`)) {
    sessionStorage.setItem(`backup-${backupFile.dataset.backupFile}`, 'started');
    backupFile.click();
}
