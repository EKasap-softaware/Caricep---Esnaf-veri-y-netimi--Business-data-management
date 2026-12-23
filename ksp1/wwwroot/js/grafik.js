// Ana sayfa grafikleri. Veri /Home/Grafikler adresinden bir kez istenir.
(() => {
    const root = document.getElementById('grafikler');
    if (!root || !window.Chart) {
        return;
    }

    const RENK = { satis: '#0d9488', alis: '#6d5bd0', gider: '#d97706', tahsilat: '#2563eb', yazi: '#66756f', koyu: '#0f1f1c', cizgi: '#e2e8e5' };
    const gizli = localStorage.getItem('privacyMode') === 'true';
    const para = value => gizli ? '*** TL' : Math.round(value).toLocaleString('tr-TR') + ' TL';
    const kisa = value => {
        if (gizli) return '';
        const abs = Math.abs(value);
        if (abs >= 1e6) return (value / 1e6).toLocaleString('tr-TR', { maximumFractionDigits: 1 }) + ' Mn';
        if (abs >= 1e3) return (value / 1e3).toLocaleString('tr-TR', { maximumFractionDigits: 1 }) + ' B';
        return value.toLocaleString('tr-TR');
    };
    const kes = text => text.length > 16 ? text.slice(0, 15) + '…' : text;

    Chart.defaults.font.family = 'Inter, system-ui, sans-serif';
    Chart.defaults.font.size = 12;
    Chart.defaults.color = RENK.yazi;
    Chart.defaults.maintainAspectRatio = false;
    Chart.defaults.animation = matchMedia('(prefers-reduced-motion: reduce)').matches ? false : { duration: 350 };

    // Çubuğun ucuna tutarını yazar; tek serili grafiklerde eksene bakmaya gerek kalmaz.
    const etiket = {
        id: 'etiket',
        afterDatasetsDraw(chart) {
            const { ctx } = chart;
            const yatay = chart.options.indexAxis === 'y';
            ctx.save();
            ctx.fillStyle = RENK.koyu;
            ctx.font = '600 12px Inter, sans-serif';
            ctx.textBaseline = yatay ? 'middle' : 'bottom';
            ctx.textAlign = yatay ? 'left' : 'center';
            chart.getDatasetMeta(0).data.forEach((bar, i) => {
                const text = para(chart.data.datasets[0].data[i]);
                ctx.fillText(text, yatay ? bar.x + 6 : bar.x, yatay ? bar.y : bar.y - 4);
            });
            ctx.restore();
        }
    };

    const ipucu = { displayColors: true, boxWidth: 8, boxHeight: 8, usePointStyle: true, callbacks: { label: x => ` ${x.dataset.label}: ${para(x.raw)}` } };
    const efsane = { position: 'top', align: 'start', labels: { usePointStyle: true, pointStyle: 'circle', boxWidth: 8, boxHeight: 8, padding: 16 } };
    const eksenY = { beginAtZero: true, border: { display: false }, grid: { color: RENK.cizgi }, ticks: { callback: kisa, maxTicksLimit: 5 } };
    const eksenX = { border: { color: RENK.cizgi }, grid: { display: false }, ticks: { maxRotation: 0, autoSkipPadding: 14 } };

    const bos = (canvas, text) => {
        const box = canvas.parentElement;
        box.innerHTML = '<div class="chart-empty"></div>';
        box.firstChild.textContent = text;
    };
    const ciz = (ad, dolu, bosYazi, config) => {
        const canvas = root.querySelector(`[data-chart="${ad}"]`);
        if (dolu) {
            new Chart(canvas, config);
        } else {
            bos(canvas, bosYazi);
        }
    };
    const seri = (label, data, color) => ({ label, data, backgroundColor: color, borderRadius: { topLeft: 4, topRight: 4 }, maxBarThickness: 22, categoryPercentage: .7, barPercentage: .88 });

    const yatayCubuk = (points, label, color) => ({
        type: 'bar',
        data: { labels: points.map(x => kes(x.Label)), datasets: [{ label, data: points.map(x => x.Value), backgroundColor: color, borderRadius: { topRight: 4, bottomRight: 4 }, borderSkipped: 'start', maxBarThickness: 18 }] },
        options: {
            indexAxis: 'y',
            layout: { padding: { right: 78 } },
            plugins: { legend: { display: false }, tooltip: { ...ipucu, callbacks: { ...ipucu.callbacks, title: x => points[x[0].dataIndex].Label } } },
            scales: { x: { display: false, beginAtZero: true }, y: { border: { display: false }, grid: { display: false }, ticks: { color: RENK.koyu } } }
        },
        plugins: [etiket]
    });

    const birik = list => { let t = 0; return list.map(x => t += x); };

    const kur = d => {
        ciz('aylar', d.Aylar.some(x => x.Satis || x.Alis || x.Gider), 'Satış, alış ya da gider yazınca burada görünür.', {
            type: 'bar',
            data: { labels: d.Aylar.map(x => x.Label), datasets: [seri('Satış', d.Aylar.map(x => x.Satis), RENK.satis), seri('Alış', d.Aylar.map(x => x.Alis), RENK.alis), seri('Gider', d.Aylar.map(x => x.Gider), RENK.gider)] },
            options: { interaction: { mode: 'index', intersect: false }, plugins: { legend: efsane, tooltip: ipucu }, scales: { x: eksenX, y: eksenY } }
        });

        const cizgi = (label, data, color) => ({ label, data, borderColor: color, backgroundColor: color, borderWidth: 2, pointRadius: 0, pointHoverRadius: 5, pointHoverBorderColor: '#fff', pointHoverBorderWidth: 2, tension: 0 });
        ciz('gunler', d.Gunler.some(x => x.Satis || x.Tahsilat), 'Son 30 günde satış ya da tahsilat yok.', {
            type: 'line',
            data: { labels: d.Gunler.map(x => x.Label), datasets: [cizgi('Satış', birik(d.Gunler.map(x => x.Satis)), RENK.satis), cizgi('Tahsilat', birik(d.Gunler.map(x => x.Tahsilat)), RENK.tahsilat)] },
            options: { interaction: { mode: 'index', intersect: false }, plugins: { legend: efsane, tooltip: ipucu }, scales: { x: eksenX, y: eksenY } }
        });

        ciz('giderler', d.Giderler.length, 'Bu ay gider yazılmadı.', yatayCubuk(d.Giderler, 'Gider', RENK.gider));
        ciz('urunler', d.Urunler.length, 'Satış yazarken ürün seçersen burada sıralanır.', yatayCubuk(d.Urunler, 'Satış', RENK.satis));
        ciz('odemeler', d.Odemeler.some(x => x.Value), 'Önündeki 4 haftada ödemen yok.', {
            type: 'bar',
            data: { labels: d.Odemeler.map(x => x.Label), datasets: [{ ...seri('Ödenecek', d.Odemeler.map(x => x.Value), RENK.alis), maxBarThickness: 56 }] },
            options: { layout: { padding: { top: 20 } }, plugins: { legend: { display: false }, tooltip: ipucu }, scales: { x: eksenX, y: { display: false, beginAtZero: true } } },
            plugins: [etiket]
        });
    };

    fetch(root.dataset.url, { headers: { Accept: 'application/json' } })
        .then(r => r.ok ? r.json() : Promise.reject(r.status))
        .then(kur)
        .catch(() => root.querySelectorAll('canvas').forEach(c => bos(c, 'Grafik yüklenemedi. Sayfayı yenile.')));
})();
