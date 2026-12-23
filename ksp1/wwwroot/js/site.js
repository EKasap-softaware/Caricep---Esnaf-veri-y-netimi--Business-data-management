let caricepDeferredInstallPrompt;
let caricepServiceWorkerRegistration;

const isIosDevice = () => /iphone|ipad|ipod/i.test(window.navigator.userAgent);
const isStandalone = () => window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;

function getInstallButtons() {
    return Array.from(document.querySelectorAll('[data-install-app], #installButton'));
}

function setInstallButtonsVisible(visible) {
    getInstallButtons().forEach(button => {
        button.style.display = visible ? '' : 'none';
    });
}

function showInstallButton() {
    if (!isStandalone()) {
        setInstallButtonsVisible(true);
    }
}

function showIosInstallHelp() {
    const help = document.getElementById('iosInstallHelp');
    if (help) {
        help.classList.add('show');
        help.setAttribute('aria-hidden', 'false');
    }
}

function closeIosInstallHelp() {
    const help = document.getElementById('iosInstallHelp');
    if (help) {
        help.classList.remove('show');
        help.setAttribute('aria-hidden', 'true');
    }
}

function showCaricepToast(message, type = 'info') {
    const stack = document.getElementById('caricepToastStack');
    if (!stack || !message) {
        return;
    }

    const toast = document.createElement('div');
    toast.className = `caricep-toast caricep-toast-${type}`;
    toast.setAttribute('role', 'status');
    toast.innerHTML = `
        <div class="caricep-toast-icon"><i class="fas fa-bell"></i></div>
        <div class="caricep-toast-body">
            <strong>Caricep</strong>
            <span></span>
        </div>
        <button type="button" aria-label="Kapat">&times;</button>
    `;

    toast.querySelector('.caricep-toast-body span').textContent = message;
    toast.querySelector('button')?.addEventListener('click', () => toast.remove());
    stack.appendChild(toast);
    window.setTimeout(() => toast.remove(), 6500);
}

function bindInstallButtons() {
    getInstallButtons().forEach(button => {
        if (button.dataset.installBound === 'true') {
            return;
        }

        button.dataset.installBound = 'true';
        button.addEventListener('click', async () => {
            if (isIosDevice()) {
                showIosInstallHelp();
                return;
            }

            if (!caricepDeferredInstallPrompt) {
                const previousText = button.innerText;
                button.innerText = 'Tarayıcı menüsünden ekleyin';
                window.setTimeout(() => {
                    button.innerText = previousText || 'Uygulamayı Yükle';
                }, 2600);
                return;
            }

            caricepDeferredInstallPrompt.prompt();
            await caricepDeferredInstallPrompt.userChoice;
            caricepDeferredInstallPrompt = null;
            setInstallButtonsVisible(false);
        });
    });
}

if ('serviceWorker' in navigator) {
    navigator.serviceWorker.register('/Service-worker.js').then(registration => {
        caricepServiceWorkerRegistration = registration;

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
    setInstallButtonsVisible(false);
    showCaricepToast('Caricep ana ekrana eklendi.', 'success');
});

function openRequestedForm() {
    const params = new URLSearchParams(window.location.search);
    if (params.get('yeni') !== '1') {
        return;
    }

    const trigger = document.querySelector('[data-yeni-trigger]');
    if (trigger) {
        trigger.click();
    }
}

document.addEventListener('DOMContentLoaded', () => {
    bindInstallButtons();
    window.setTimeout(openRequestedForm, 60);

    const closeIosHelp = document.getElementById('closeIosInstallHelp');
    const iosHelp = document.getElementById('iosInstallHelp');

    if (isIosDevice() && !isStandalone()) {
        showInstallButton();
    }

    closeIosHelp?.addEventListener('click', closeIosInstallHelp);
    iosHelp?.addEventListener('click', event => {
        if (event.target === iosHelp) {
            closeIosInstallHelp();
        }
    });
});

// Çift kayıt önlemi (ekran tarafı): sayfayı gönderen formlarda butonu kısa süre kilitler.
// Asıl koruma sunucudaki TekKayit filtresidir; bu yalnızca kullanıcıya "alındı" hissi verir.
document.addEventListener('submit', event => {
    window.setTimeout(() => {
        if (event.defaultPrevented) {
            return;
        }

        const buttons = event.target.querySelectorAll('button[type="submit"], button:not([type]), input[type="submit"]');
        buttons.forEach(button => { button.disabled = true; });
        window.setTimeout(() => buttons.forEach(button => { button.disabled = false; }), 5000);
    }, 0);
});

// PDF paylaşma: telefonda WhatsApp, e-posta gibi uygulamaları açar; desteklenmiyorsa dosyayı indirir.
document.addEventListener('click', async event => {
    const link = event.target.closest('a[data-pdf-paylas]');
    if (!link) {
        return;
    }

    event.preventDefault();
    if (link.dataset.hazirlaniyor) {
        return;
    }

    link.dataset.hazirlaniyor = '1';
    try {
        const response = await fetch(link.href);
        if (!response.ok || !(response.headers.get('content-type') || '').includes('pdf')) {
            window.location.href = link.href;
            return;
        }

        const name = /filename="?([^";]+)/.exec(response.headers.get('content-disposition') || '')?.[1] || 'caricep.pdf';
        const file = new File([await response.blob()], name, { type: 'application/pdf' });
        const mobile = window.matchMedia('(pointer: coarse)').matches;
        if (mobile && navigator.canShare?.({ files: [file] })) {
            try {
                await navigator.share({ files: [file], title: name });
                return;
            } catch (error) {
                if (error.name === 'AbortError') {
                    return;
                }
            }
        }

        const url = URL.createObjectURL(file);
        const download = document.createElement('a');
        download.href = url;
        download.download = name;
        download.click();
        window.setTimeout(() => URL.revokeObjectURL(url), 10000);
        showCaricepToast('PDF indirildi. WhatsApp veya e-postaya ekleyebilirsin.', 'success');
    } catch {
        showCaricepToast('PDF hazırlanamadı. Tekrar dene.', 'warning');
    } finally {
        delete link.dataset.hazirlaniyor;
    }
});
