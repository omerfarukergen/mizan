// Mizan Finance: Hesap Makinesi, Chart.js Grafikleri, Özel Kategori Modalı, Tekrar Eden İşlem & Kumbara
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    // 1. Gelir / Gider Kategori Dinamik Filtreleme (Olustur / Duzenle)
    const turSelect = document.getElementById('finansIslemTuruSelect');
    const katSelect = document.getElementById('finansKategoriSelect');
    if (turSelect && katSelect) {
        function filterFinansCategories() {
            const seciliTur = turSelect.value;
            Array.from(katSelect.options).forEach(opt => {
                const katTur = opt.getAttribute('data-kat-tur');
                if (!katTur) return;
                const uyumlu = katTur === seciliTur;
                opt.hidden = !uyumlu;
                opt.disabled = !uyumlu;
                if (!uyumlu && opt.selected) {
                    katSelect.value = '';
                }
            });
        }
        turSelect.addEventListener('change', filterFinansCategories);
        filterFinansCategories();
    }

    // 2. Tekrar Eden İşlem Onay Kutusu Aç/Kapa
    document.querySelectorAll('[data-repeat-toggle]').forEach(chk => {
        const boxId = chk.getAttribute('data-repeat-toggle');
        const box = boxId ? document.getElementById(boxId) : null;
        if (!box) return;
        const sync = () => box.classList.toggle('open', chk.checked);
        chk.addEventListener('change', sync);
        sync();
    });

    // 3. Tekrar Eden İşlem Aktif/Pasif AJAX Toggle
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-tekrar]');
        if (!btn) return;
        const id = btn.getAttribute('data-toggle-tekrar');
        btn.disabled = true;
        try {
            const res = await window.mizanFetch(`/Harcama/TekrarAktifToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                btn.textContent = data.aktifMi ? 'Aktif' : 'Pasif';
                btn.className = data.aktifMi ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
            }
        } finally {
            btn.disabled = false;
        }
    });

    // 4. Kumbara / Finans Hedefi "+ Para Ekle" AJAX
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-hedef-para-ekle]');
        if (!btn) return;
        const id = Number(btn.getAttribute('data-hedef-para-ekle'));
        const input = document.querySelector(`[data-hedef-input="${id}"]`);
        const tutar = Number(input?.value);
        if (!tutar || tutar <= 0) return;

        btn.disabled = true;
        try {
            const res = await window.mizanFetch('/Harcama/HedefParaEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ id, tutar })
            });
            const data = await res.json();
            if (data.success) {
                const card = btn.closest('[data-hedef-card]');
                if (card) {
                    const bText = Number(data.birikenTutar).toLocaleString('tr-TR', { maximumFractionDigits: 0 });
                    const hText = Number(data.hedefTutar).toLocaleString('tr-TR', { maximumFractionDigits: 0 });
                    const tEl = card.querySelector('[data-hedef-tutar-text]');
                    const yEl = card.querySelector('[data-hedef-yuzde-text]');
                    const bar = card.querySelector('[data-hedef-bar]');
                    if (tEl) tEl.textContent = `${bText} / ${hText} ${window.Mizan.paraBirimi()}`;
                    if (yEl) yEl.textContent = `%${data.yuzde}`;
                    if (bar) bar.style.width = `${data.yuzde}%`;
                }
                if (input) input.value = '';
            }
        } finally {
            btn.disabled = false;
        }
    });

    // 5. Tek Tıkla "Sık Harcamalar" AJAX
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-freq-add]');
        if (!btn) return;
        btn.disabled = true;
        const baslik = btn.getAttribute('data-baslik');
        const tutar = Number(btn.getAttribute('data-tutar'));
        const katRaw = btn.getAttribute('data-kategori-id');
        const kategoriId = katRaw ? Number(katRaw) : null;
        const ikon = btn.getAttribute('data-ikon');

        try {
            const res = await window.mizanFetch('/Harcama/HizliTekrarEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ baslik, tutar, kategoriId, ikon })
            });
            const data = await res.json();
            if (data.success) {
                window.location.reload();
            } else {
                btn.disabled = false;
            }
        } catch {
            btn.disabled = false;
        }
    });

    // 6. Tek Tıkla İşlem Kopyala ("Bugüne Kopyala")
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-copy-finans]');
        if (!btn) return;
        const id = btn.getAttribute('data-copy-finans');
        btn.disabled = true;
        try {
            const res = await window.mizanFetch(`/Harcama/IslemKopyala?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                if (window.mizanToast) window.mizanToast(`"${data.baslik}" bugüne kopyalandı.`, 'success');
                setTimeout(() => window.location.reload(), 450);
            } else {
                if (window.mizanToast) window.mizanToast(data.message || 'Kopyalanamadı.', 'error');
                btn.disabled = false;
            }
        } catch {
            btn.disabled = false;
        }
    });

    // 7. Sağda Yapışkan Hesap Makinesi + Klavye Desteği + Hızlı Aktarım
    const calcCard = document.getElementById('mizanCalculator');
    const calcStickyCol = document.getElementById('calcStickyCol');
    const calcMobileFab = document.getElementById('calcMobileFab');
    const calcMobileClose = document.getElementById('calcMobileClose');

    if (calcMobileFab && calcStickyCol) {
        calcMobileFab.addEventListener('click', () => calcStickyCol.classList.toggle('drawer-open'));
        calcMobileClose?.addEventListener('click', () => calcStickyCol.classList.remove('drawer-open'));
    }

    if (calcCard) {
        const exprEl = document.getElementById('calcExpr');
        const valEl = document.getElementById('calcVal');
        const histEl = document.getElementById('calcHistory');
        const CALC_HIST_KEY = 'mizan_calc_history_v5';
        let expr = '';
        let currentVal = '0';

        function loadCalcHistory() {
            try { return JSON.parse(localStorage.getItem(CALC_HIST_KEY) || '[]'); } catch { return []; }
        }

        function saveCalcHistory(entry) {
            const list = loadCalcHistory();
            list.unshift(entry);
            localStorage.setItem(CALC_HIST_KEY, JSON.stringify(list.slice(0, 5)));
            renderCalcHistory();
        }

        function renderCalcHistory() {
            if (!histEl) return;
            const list = loadCalcHistory();
            if (!list.length) {
                histEl.innerHTML = '<div style="font-size:11px;color:var(--text-muted);text-align:center;">Henüz hesaplama geçmişi yok</div>';
                return;
            }
            histEl.innerHTML = '';
            list.forEach(item => {
                const btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'calc-history-item';
                btn.innerHTML = `<span>${esc(item.expr)}</span><strong>${esc(item.result)}</strong>`;
                btn.addEventListener('click', () => {
                    expr = item.expr;
                    currentVal = String(item.raw);
                    updateCalcDisplay();
                });
                histEl.appendChild(btn);
            });
        }

        function updateCalcDisplay() {
            if (exprEl) exprEl.textContent = expr || '0';
            if (valEl) valEl.textContent = currentVal;
        }

        function safeEvaluate(rawExpr) {
            const cleaned = rawExpr
                .replace(/×/g, '*')
                .replace(/÷/g, '/')
                .replace(/,/g, '.')
                .replace(/[^0-9+\-*/.%() ]/g, '');
            if (!cleaned.trim()) return 0;
            const pctHandled = cleaned.replace(/(\d+(?:\.\d+)?)%/g, '($1/100)');
            try {
                const res = Function(`"use strict"; return (${pctHandled});`)();
                if (typeof res === 'number' && Number.isFinite(res)) {
                    return Math.round(res * 100) / 100;
                }
            } catch { /* ignore */ }
            return null;
        }

        function handleCalcKey(key) {
            if (key === 'C') {
                expr = '';
                currentVal = '0';
                updateCalcDisplay();
                return;
            }
            if (key === 'BACK') {
                expr = expr.slice(0, -1);
                const r = safeEvaluate(expr);
                currentVal = r !== null ? String(r) : (expr || '0');
                updateCalcDisplay();
                return;
            }
            if (key === '=') {
                const r = safeEvaluate(expr);
                if (r !== null) {
                    const prettyExpr = expr;
                    const formatted = r.toLocaleString('tr-TR', { maximumFractionDigits: 2 });
                    currentVal = String(r);
                    if (prettyExpr && prettyExpr !== currentVal) {
                        saveCalcHistory({ expr: prettyExpr, result: formatted, raw: r });
                    }
                    expr = String(r);
                    updateCalcDisplay();
                }
                return;
            }
            if (key.startsWith('SPLIT:')) {
                const divisor = Number(key.split(':')[1]) || 2;
                const base = safeEvaluate(expr) ?? Number(currentVal.replace(',', '.')) ?? 0;
                if (base > 0) {
                    const divided = Math.round((base / divisor) * 100) / 100;
                    const prettyExpr = `${base} ÷ ${divisor}`;
                    saveCalcHistory({ expr: prettyExpr, result: divided.toLocaleString('tr-TR', { maximumFractionDigits: 2 }), raw: divided });
                    expr = prettyExpr;
                    currentVal = String(divided);
                    updateCalcDisplay();
                }
                return;
            }

            const token = key === ',' ? '.' : key;
            expr += token;
            const live = safeEvaluate(expr);
            if (live !== null) currentVal = String(live);
            updateCalcDisplay();
        }

        calcCard.addEventListener('click', (e) => {
            const btn = e.target.closest('[data-calc]');
            if (btn) handleCalcKey(btn.getAttribute('data-calc'));
        });

        calcCard.addEventListener('keydown', (e) => {
            if (e.key >= '0' && e.key <= '9') { e.preventDefault(); handleCalcKey(e.key); }
            else if (['+', '-', '*', '/', '%', '.', ','].includes(e.key)) {
                e.preventDefault();
                const map = { '*': '×', '/': '÷' };
                handleCalcKey(map[e.key] || e.key);
            } else if (e.key === 'Enter' || e.key === '=') { e.preventDefault(); handleCalcKey('='); }
            else if (e.key === 'Backspace') { e.preventDefault(); handleCalcKey('BACK'); }
            else if (e.key === 'Delete') { e.preventDefault(); handleCalcKey('C'); }
        });

        document.querySelectorAll('[data-calc-transfer]').forEach(btn => {
            btn.addEventListener('click', () => {
                const tur = btn.getAttribute('data-calc-transfer');
                const tutar = safeEvaluate(expr) ?? Number(String(currentVal).replace(',', '.'));
                if (!tutar || tutar <= 0) {
                    if (window.mizanToast) window.mizanToast('Aktarmak için önce geçerli bir tutar hesaplayın.', 'warning');
                    return;
                }
                const modal = document.getElementById('quickFinanceModal');
                if (modal) {
                    document.getElementById('qfIslemTuru').value = tur;
                    document.getElementById('qfTutar').value = tutar;
                    document.getElementById('qfHesaplamaNotu').value = expr && expr !== String(tutar) ? expr : '';
                    document.getElementById('qfModalTitle').textContent = tur === 'Gelir' ? 'Hesaplanan Geliri Kaydet' : 'Hesaplanan Gideri Kaydet';
                    document.getElementById('qfIslemTuru').dispatchEvent(new Event('change'));
                    modal.classList.add('open');
                    calcStickyCol?.classList.remove('drawer-open');
                    setTimeout(() => document.getElementById('qfBaslik')?.focus(), 40);
                } else {
                    window.location.href = `/Harcama/Olustur?islemTuru=${encodeURIComponent(tur)}&tutar=${encodeURIComponent(tutar)}&hesaplamaNotu=${encodeURIComponent(expr)}`;
                }
            });
        });

        renderCalcHistory();
        updateCalcDisplay();
    }

    // 8. Hızlı Finans İşlem Modalı
    const qfModal = document.getElementById('quickFinanceModal');
    const qfForm = document.getElementById('quickFinanceForm');
    if (qfModal && qfForm) {
        qfModal.addEventListener('click', (e) => {
            if (e.target === qfModal || e.target.closest('[data-close-qf]')) qfModal.classList.remove('open');
        });

        const qfTur = document.getElementById('qfIslemTuru');
        const qfKat = document.getElementById('qfKategoriId');
        if (qfTur && qfKat) {
            const filterQfKat = () => {
                const t = qfTur.value;
                Array.from(qfKat.options).forEach(opt => {
                    const kt = opt.getAttribute('data-kat-tur');
                    if (!kt) return;
                    const ok = kt === t;
                    opt.hidden = !ok;
                    opt.disabled = !ok;
                    if (!ok && opt.selected) qfKat.value = '';
                });
            };
            qfTur.addEventListener('change', filterQfKat);
            filterQfKat();
        }

        qfForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const payload = {
                baslik: document.getElementById('qfBaslik')?.value.trim(),
                tutar: Number(document.getElementById('qfTutar')?.value),
                islemTuru: document.getElementById('qfIslemTuru')?.value || 'Gider',
                kategoriId: document.getElementById('qfKategoriId')?.value ? Number(document.getElementById('qfKategoriId').value) : null,
                ikon: document.getElementById('qfIkon')?.value || null,
                hesaplamaNotu: document.getElementById('qfHesaplamaNotu')?.value || null,
                tarih: document.getElementById('qfTarih')?.value || null,
                tekrarEdenOlsun: document.getElementById('qfTekrar')?.checked || false,
                periyot: document.getElementById('qfPeriyot')?.value || 'Aylik',
                islemGunu: Number(document.getElementById('qfIslemGunu')?.value) || 1,
                buDonemIsle: document.getElementById('qfBuDonemIsle')?.checked ?? true
            };

            const res = await window.mizanFetch('/Harcama/HizliIslemEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
            const data = await res.json();
            if (data.success) {
                if (window.mizanToast) window.mizanToast(data.message || 'Kayıt eklendi.', 'success');
                setTimeout(() => window.location.reload(), 450);
            } else if (window.mizanToast) {
                window.mizanToast(data.message || 'Kayıt eklenemedi.', 'error');
            }
        });
    }

    // 9. Özel Kullanıcı Kategorisi Ekleme Modalı
    const customCatModal = document.getElementById('customCatModal');
    const customCatForm = document.getElementById('customCatForm');
    let activeTargetCatSelect = null;

    document.addEventListener('click', (e) => {
        const trigger = e.target.closest('[data-open-custom-cat]');
        if (!trigger || !customCatModal) return;
        const selId = trigger.getAttribute('data-open-custom-cat');
        const turSelId = trigger.getAttribute('data-tur-source');
        activeTargetCatSelect = selId ? document.getElementById(selId) : null;
        const currentTur = turSelId ? document.getElementById(turSelId)?.value : 'Gider';
        const modalTur = document.getElementById('ccIslemTuru');
        if (modalTur) modalTur.value = currentTur === 'Gelir' ? 'Gelir' : 'Gider';
        customCatModal.classList.add('open');
        setTimeout(() => document.getElementById('ccKategoriAdi')?.focus(), 40);
    });

    if (customCatModal && customCatForm) {
        customCatModal.addEventListener('click', (e) => {
            if (e.target === customCatModal || e.target.closest('[data-close-cc]')) customCatModal.classList.remove('open');
        });

        customCatForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const payload = {
                kategoriAdi: document.getElementById('ccKategoriAdi')?.value.trim(),
                islemTuru: document.getElementById('ccIslemTuru')?.value || 'Gider',
                ikon: document.getElementById('ccIkon')?.value || null,
                renk: document.getElementById('ccRenk')?.value || '#60a5fa',
                aylikButceLimiti: document.getElementById('ccLimit')?.value ? Number(document.getElementById('ccLimit').value) : null
            };

            const res = await window.mizanFetch('/Harcama/OzelKategoriEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            });
            const data = await res.json();
            if (data.success) {
                if (activeTargetCatSelect) {
                    const opt = document.createElement('option');
                    opt.value = String(data.id);
                    opt.textContent = `${data.ikon} ${data.kategoriAdi}`;
                    opt.setAttribute('data-kat-tur', data.islemTuru);
                    opt.setAttribute('data-kat-ikon', data.ikon);
                    activeTargetCatSelect.appendChild(opt);
                    activeTargetCatSelect.value = String(data.id);
                    activeTargetCatSelect.dispatchEvent(new Event('change'));
                }
                customCatForm.reset();
                customCatModal.classList.remove('open');
                if (window.mizanToast) window.mizanToast(`"${data.kategoriAdi}" özel kategorisi eklendi.`, 'success');
            } else if (window.mizanToast) {
                window.mizanToast(data.message || 'Kategori eklenemedi.', 'error');
            }
        });
    }

    // 10. Chart.js Grafikleri (Halka Grafik + Son 6 Ay Gelir vs Gider)
    let donutInstance = null;
    let barChartInstance = null;

    window.mizanRenderDonutChart = function () {
        const canvas = document.getElementById('mizanDonutChart');
        if (!canvas || typeof Chart === 'undefined') return;

        const raw = canvas.getAttribute('data-chart');
        if (!raw) return;
        let items = [];
        try { items = JSON.parse(raw); } catch { return; }
        if (!items.length) return;

        if (donutInstance) donutInstance.destroy();
        const isLight = document.documentElement.getAttribute('data-theme') === 'light';

        donutInstance = new Chart(canvas, {
            type: 'doughnut',
            data: {
                labels: items.map(x => x.label),
                datasets: [{
                    data: items.map(x => x.value),
                    backgroundColor: items.map(x => x.color || '#94a3b8'),
                    borderColor: isLight ? '#ffffff' : '#1c1c20',
                    borderWidth: 3,
                    hoverOffset: 4
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: true,
                cutout: '72%',
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: isLight ? '#1f2937' : '#27272a',
                        titleColor: '#f4f4f5',
                        bodyColor: '#f4f4f5',
                        callbacks: {
                            label: (ctx) => {
                                const item = items[ctx.dataIndex];
                                const t = Number(item.value).toLocaleString('tr-TR', { minimumFractionDigits: 2 });
                                return ` ${t} ${window.Mizan.paraBirimi()} (%${item.pay})`;
                            }
                        }
                    }
                }
            }
        });
    };

    window.mizanRender6MonthChart = function () {
        const canvas = document.getElementById('mizanSixMonthChart');
        if (!canvas || typeof Chart === 'undefined') return;

        let items = [];
        try { items = JSON.parse(canvas.getAttribute('data-chart') || '[]'); } catch { return; }
        if (!items.length) return;

        if (barChartInstance) barChartInstance.destroy();
        const isLight = document.documentElement.getAttribute('data-theme') === 'light';
        const gridColor = isLight ? 'rgba(31,41,55,0.08)' : 'rgba(255,255,255,0.06)';
        const tickColor = isLight ? '#6b7280' : '#a1a1aa';

        barChartInstance = new Chart(canvas, {
            type: 'bar',
            data: {
                labels: items.map(x => x.ay),
                datasets: [
                    {
                        label: 'Gelir',
                        data: items.map(x => x.gelir),
                        backgroundColor: isLight ? '#14532d' : '#34d399',
                        borderRadius: 6,
                        barPercentage: 0.65
                    },
                    {
                        label: 'Gider',
                        data: items.map(x => x.gider),
                        backgroundColor: isLight ? '#b45309' : '#fca5a5',
                        borderRadius: 6,
                        barPercentage: 0.65
                    }
                ]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        position: 'top',
                        labels: { color: tickColor, boxWidth: 10, font: { size: 11.5 } }
                    }
                },
                scales: {
                    x: { grid: { display: false }, ticks: { color: tickColor } },
                    y: { grid: { color: gridColor }, ticks: { color: tickColor } }
                }
            }
        });
    };

    function renderAllFinanceCharts() {
        window.mizanRenderDonutChart();
        window.mizanRender6MonthChart();
    }

    if (document.readyState === 'complete') {
        renderAllFinanceCharts();
    } else {
        window.addEventListener('load', renderAllFinanceCharts);
    }
})();
