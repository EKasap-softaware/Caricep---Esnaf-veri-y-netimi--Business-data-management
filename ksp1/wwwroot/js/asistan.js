(() => {
    const akis = document.getElementById('asistanAkis');
    const form = document.getElementById('asistanForm');
    const input = document.getElementById('asistanMesaj');
    const mik = document.getElementById('asistanMik');
    const token = document.querySelector('meta[name="request-verification-token"]').content;
    let mesgul = false;

    // Bütün metinler textContent ile yazılır: cari adındaki HTML çalışmaz.
    const ekle = (tag, className, text, parent = akis) => {
        const el = document.createElement(tag);
        el.className = className;
        if (text) el.textContent = text;
        parent.appendChild(el);
        akis.scrollTop = akis.scrollHeight;
        return el;
    };
    const gonder = (url, alanlar) => fetch(url, {
        method: 'POST',
        headers: { RequestVerificationToken: token, 'X-Requested-With': 'XMLHttpRequest' },
        body: new URLSearchParams(alanlar)
    });

    const kaydet = async (onay, kart) => {
        const butonlar = akis.querySelectorAll('.onay button');
        butonlar.forEach(b => b.disabled = true);
        try {
            const r = await gonder(onay.Url, onay.Alanlar);
            const sonuc = (r.headers.get('content-type') || '').includes('json') ? await r.json() : { success: r.ok };
            if (r.ok && sonuc.success) {
                kart.closest('.onaylar').remove();
                ekle('div', 'balon is-ok', 'Kaydettim: ' + onay.Baslik);
                return;
            }
            ekle('div', 'balon is-hata', sonuc.message || 'Kaydedemedim. Tekrar dene.');
        } catch {
            ekle('div', 'balon is-hata', 'Bağlantı koptu. Kaydedilip kaydedilmediğini hesaptan kontrol et.');
        }
        butonlar.forEach(b => b.disabled = false);
    };

    const sor = async mesaj => {
        mesaj = mesaj.trim();
        if (!mesaj || mesgul) return;
        mesgul = true;
        akis.querySelectorAll('.onaylar').forEach(x => x.remove());
        ekle('div', 'balon is-ben', mesaj);
        input.value = '';
        const bekle = ekle('div', 'balon', 'Düşünüyorum…');
        try {
            const r = await gonder('/asistan/sor', { mesaj });
            if (r.status === 429) throw new Error('Çok hızlı gidiyorsun, birkaç dakika sonra tekrar dene.');
            if (!r.ok) throw new Error('Asistana ulaşamadım. Sayfayı yenileyip tekrar dene.');
            const cevap = await r.json();
            bekle.textContent = cevap.Mesaj;
            if (cevap.Link) {
                const a = ekle('a', 'balon-link', 'Aç');
                a.href = cevap.Link;
            }
            if (cevap.Onaylar) {
                const grup = ekle('div', 'onaylar');
                cevap.Onaylar.forEach(onay => {
                    const kart = ekle('div', 'onay', '', grup);
                    ekle('strong', '', onay.Baslik, kart);
                    ekle('span', '', onay.Ozet, kart);
                    const satir = ekle('div', 'd-flex gap-2', '', kart);
                    ekle('button', 'btn btn-accent btn-sm', 'Onayla', satir).onclick = () => kaydet(onay, kart);
                    ekle('button', 'btn btn-outline-secondary btn-sm', 'Vazgeç', satir).onclick = () => { kart.remove(); if (!grup.children.length) grup.remove(); };
                });
            }
        } catch (e) {
            bekle.textContent = e.message || 'Bağlantı yok.';
            bekle.classList.add('is-hata');
        }
        mesgul = false;
        akis.scrollTop = akis.scrollHeight;
    };

    form.addEventListener('submit', e => { e.preventDefault(); sor(input.value); });
    akis.querySelectorAll('.asistan-ornek button').forEach(b => b.onclick = () => sor(b.textContent));

    const Ses = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (Ses) {
        const ses = new Ses();
        ses.lang = 'tr-TR';
        ses.interimResults = true;
        let dinliyor = false;
        mik.hidden = false;
        mik.onclick = () => dinliyor ? ses.stop() : ses.start();
        ses.onstart = () => { dinliyor = true; mik.classList.add('is-dinliyor'); input.placeholder = 'Dinliyorum…'; };
        ses.onend = () => { dinliyor = false; mik.classList.remove('is-dinliyor'); input.placeholder = 'Yaz ya da mikrofona bas'; };
        ses.onerror = e => {
            if (e.error === 'not-allowed') ekle('div', 'balon is-hata', 'Mikrofon izni kapalı. Tarayıcı ayarlarından izin ver.');
        };
        ses.onresult = e => {
            input.value = Array.from(e.results).map(x => x[0].transcript).join(' ');
            if (e.results[e.results.length - 1].isFinal) sor(input.value);
        };
    }
})();
