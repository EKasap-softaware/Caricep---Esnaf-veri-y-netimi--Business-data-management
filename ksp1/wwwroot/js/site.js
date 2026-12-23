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
            <span>${message}</span>
        </div>
        <button type="button" aria-label="Kapat">&times;</button>
    `;

    toast.querySelector('button')?.addEventListener('click', () => toast.remove());
    stack.appendChild(toast);
    window.setTimeout(() => toast.remove(), 6500);
}

async function requestCaricepNotifications() {
    if (!('Notification' in window)) {
        showCaricepToast('Bu tarayıcı bildirimleri desteklemiyor.', 'warning');
        return false;
    }

    if (Notification.permission === 'granted') {
        showCaricepToast('Bildirimler zaten açık.', 'success');
        return true;
    }

    if (Notification.permission === 'denied') {
        showCaricepToast('Bildirim izni tarayıcı ayarlarından kapalı görünüyor.', 'warning');
        return false;
    }

    const permission = await Notification.requestPermission();
    const allowed = permission === 'granted';
    showCaricepToast(allowed ? 'Bildirimler açıldı.' : 'Bildirim izni verilmedi.', allowed ? 'success' : 'warning');
    return allowed;
}

async function displayBrowserNotification(message) {
    if (!('Notification' in window) || Notification.permission !== 'granted') {
        return;
    }

    const title = 'Caricep bildirimi';
    const options = {
        body: message,
        icon: '/images/icon-192x192.png',
        badge: '/images/icon-152x152.png',
        tag: 'caricep-notification',
        data: { url: '/Home/Index' }
    };

    if (caricepServiceWorkerRegistration?.showNotification) {
        await caricepServiceWorkerRegistration.showNotification(title, options);
        return;
    }

    new Notification(title, options);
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

function bindNotificationControls() {
    document.querySelectorAll('[data-request-notifications]').forEach(button => {
        if (button.dataset.notificationBound === 'true') {
            return;
        }

        button.dataset.notificationBound = 'true';
        button.addEventListener('click', requestCaricepNotifications);
    });
}

function startRealtimeNotifications() {
    if (!window.signalR) {
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/notificationHub')
        .withAutomaticReconnect()
        .build();

    connection.on('ReceiveNotification', message => {
        showCaricepToast(message || 'Yeni bildiriminiz var.', 'info');
        displayBrowserNotification(message || 'Yeni bildiriminiz var.');
    });

    connection.start().catch(() => { });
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

window.CaricepCalc = (() => {
    const whole = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 0 });
    const oneDecimal = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 1 });
    const twoDecimal = new Intl.NumberFormat('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    const num = raw => {
        let text = String(raw ?? '').trim().replace(/\s/g, '');
        if (!text) {
            return 0;
        }

        if (text.includes(',')) {
            text = text.replace(/\./g, '').replace(',', '.');
        } else if (/^\d{1,3}(\.\d{3})+$/.test(text)) {
            text = text.replace(/\./g, '');
        }

        const value = parseFloat(text);
        return Number.isFinite(value) ? value : 0;
    };

    const safe = value => Number.isFinite(value) ? value : 0;
    const div = (a, b) => b ? a / b : 0;
    const money = value => whole.format(Math.round(safe(value))) + ' TL';
    const money2 = value => twoDecimal.format(safe(value)) + ' TL';
    const number = (value, unit) => oneDecimal.format(safe(value)) + (unit ? ' ' + unit : '');
    const pct = value => '%' + oneDecimal.format(safe(value));
    const clamp = (value, min, max) => Math.min(max, Math.max(min, safe(value)));

    const bind = (root, compute) => {
        const element = typeof root === 'string' ? document.getElementById(root) : root;
        if (!element) {
            return;
        }

        const run = () => {
            const values = {};
            element.querySelectorAll('[data-k]').forEach(input => {
                values[input.dataset.k] = num(input.value);
            });

            const output = compute(values, element.dataset) || {};
            Object.entries(output).forEach(([key, value]) => {
                element.querySelectorAll(`[data-o="${key}"]`).forEach(target => {
                    if (target.dataset.css) {
                        target.style.setProperty(target.dataset.css, value);
                    } else if (target.dataset.state !== undefined) {
                        target.classList.toggle('is-bad', value === 'bad');
                        target.classList.toggle('is-good', value === 'good');
                    } else {
                        target.textContent = value;
                    }
                });
            });
        };

        element.addEventListener('input', run);
        run();
    };

    const dots = (container, total, on) => {
        if (!container) {
            return;
        }

        const count = Math.max(0, Math.round(total));
        if (container.children.length !== count) {
            container.innerHTML = '<span></span>'.repeat(count);
        }

        Array.from(container.children).forEach((dot, index) => {
            dot.classList.toggle('is-off', index >= Math.round(on));
        });
    };

    return { bind, num, div, money, money2, number, pct, clamp, dots };
})();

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
    bindNotificationControls();
    startRealtimeNotifications();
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
