let caricepDeferredInstallPrompt;

const isIosDevice = () => /iphone|ipad|ipod/i.test(window.navigator.userAgent);
const isStandalone = () => window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;

function showInstallButton() {
    const installButton = document.getElementById('installButton');
    if (installButton && !isStandalone()) {
        installButton.style.display = '';
    }
}

function showIosInstallHelp() {
    const help = document.getElementById('iosInstallHelp');
    if (help) {
        help.classList.add('show');
        help.setAttribute('aria-hidden', 'false');
    }
}

if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/Service-worker.js').then(registration => {
        if (registration.waiting) {
            registration.waiting.postMessage({ type: 'SKIP_WAITING' });
        }

        registration.addEventListener('updatefound', () => {
            const worker = registration.installing;
            if (!worker) {
                return;
            }

            worker.addEventListener('statechange', () => {
                if (worker.state === 'installed' && navigator.serviceWorker.controller) {
                    worker.postMessage({ type: 'SKIP_WAITING' });
                }
            });
        });
    }).catch(() => {
            // PWA destegi olmayan veya engellenen tarayicilarda sessiz kal.
    });

    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (!sessionStorage.getItem('caricep-sw-refreshed')) {
            sessionStorage.setItem('caricep-sw-refreshed', '1');
            window.location.reload();
        }
    });
}

window.addEventListener('beforeinstallprompt', event => {
    event.preventDefault();
    caricepDeferredInstallPrompt = event;
    showInstallButton();
});

window.addEventListener('appinstalled', () => {
    caricepDeferredInstallPrompt = null;

    const installButton = document.getElementById('installButton');
    if (installButton) {
        installButton.style.display = 'none';
    }
});

document.addEventListener('DOMContentLoaded', () => {
    const installButton = document.getElementById('installButton');
    const closeIosHelp = document.getElementById('closeIosInstallHelp');
    const iosHelp = document.getElementById('iosInstallHelp');

    if (isIosDevice() && !isStandalone()) {
        showInstallButton();
    }

    if (closeIosHelp && iosHelp) {
        closeIosHelp.addEventListener('click', () => {
            iosHelp.classList.remove('show');
            iosHelp.setAttribute('aria-hidden', 'true');
        });

        iosHelp.addEventListener('click', event => {
            if (event.target === iosHelp) {
                iosHelp.classList.remove('show');
                iosHelp.setAttribute('aria-hidden', 'true');
            }
        });
    }

    if (!installButton) {
        return;
    }

    installButton.addEventListener('click', async () => {
        if (isIosDevice()) {
            showIosInstallHelp();
            return;
        }

        if (!caricepDeferredInstallPrompt) {
            installButton.innerText = 'Tarayıcı menüsünden ekleyin';
            window.setTimeout(() => {
                installButton.innerText = 'Ana Ekrana Ekle';
            }, 2600);
            return;
        }

        caricepDeferredInstallPrompt.prompt();
        await caricepDeferredInstallPrompt.userChoice;
        caricepDeferredInstallPrompt = null;
        installButton.style.display = 'none';
    });
});
