// Görevler, adımlar, gelen kutusu, alışkanlıklar ve takvimin gün penceresi
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    // Sayfayı sunucudan yeniden okuyup verilen parçaları değiştirir
    async function tazele(...secimler) {
        const res = await window.mizanFetch(window.location.href, { headers: { Accept: 'text/html' } });
        if (!res.ok) return;
        const yeni = new DOMParser().parseFromString(await res.text(), 'text/html');
        secimler.forEach(s => {
            const parca = yeni.querySelector(s);
            if (parca) document.querySelector(s)?.replaceWith(parca);
        });
    }

    // Biten iş hemen kaybolmaz, üstü çizilir; yanlış basıldıysa geri alınabilir
    document.addEventListener('change', async (e) => {
        const kutu = e.target.closest('[data-is], [data-adim]');
        if (!kutu) return;
        const { is, adim } = kutu.dataset;
        try {
            const d = await window.Mizan.gonder(is ? `/Gorev/TamamlandiGuncelle?id=${is}` : `/Gorev/AltGorevToggle?id=${adim}`);
            if (!d.success) throw new Error(d.message);
            kutu.checked = d.tamamlandiMi;
            kutu.closest('.is').classList.toggle('bitti', d.tamamlandiMi);
            if (is) {
                window.Mizan.menuSayilari();
                await tazele('[data-parca="listeler"]');
            } else {
                let is = kutu.closest('.adim');
                while (is?.matches('.adim')) is = is.previousElementSibling;
                const ayrinti = is?.querySelector('small');
                if (ayrinti) ayrinti.textContent = ayrinti.textContent.replace(/\d+\/\d+ adım/, `${d.tamamlanan}/${d.toplam} adım`);
            }
        } catch {
            kutu.checked = !kutu.checked;
        }
    });

    // Notun altındaki bağlı görevler
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-gorev]');
        if (!btn) return;
        btn.disabled = true;
        try {
            const d = await window.Mizan.gonder(`/Gorev/TamamlandiGuncelle?id=${btn.dataset.toggleGorev}`);
            if (!d.success) return;
            btn.classList.toggle('checked', d.tamamlandiMi);
            btn.closest('[data-gorev-row]')?.querySelector('.task-title')?.classList.toggle('completed', d.tamamlandiMi);
            window.Mizan.menuSayilari();
        } finally {
            btn.disabled = false;
        }
    });

    // Bugünün Alışkanlık Hapları & 14 Günlük Matris
    document.addEventListener('click', async (e) => {
        const pill = e.target.closest('[data-toggle-habit-today]');
        if (pill) {
            const id = pill.getAttribute('data-toggle-habit-today');
            pill.disabled = true;
            try {
                const res = await window.mizanFetch(`/Aliskanlik/BugunToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    pill.classList.toggle('done', data.tamamlandiMi);
                    const streakEl = pill.querySelector('.habit-streak');
                    if (streakEl) streakEl.textContent = data.guncelSeri > 0 ? `${data.guncelSeri}g` : '';
                }
            } catch (err) {
                console.error('Alışkanlık güncellenemedi:', err);
            } finally {
                pill.disabled = false;
            }
            return;
        }

        const dot = e.target.closest('[data-toggle-habit-day]');
        if (dot) {
            const id = dot.getAttribute('data-habit-id');
            const tarih = dot.getAttribute('data-toggle-habit-day');
            dot.disabled = true;
            try {
                const res = await window.mizanFetch(`/Aliskanlik/GunToggle?id=${encodeURIComponent(id)}&tarih=${encodeURIComponent(tarih)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    dot.classList.toggle('filled', data.tamamlandiMi);
                    const card = dot.closest('[data-habit-card]');
                    if (card) {
                        const streakBadge = card.querySelector('[data-habit-streak-text]');
                        if (streakBadge) streakBadge.textContent = `${data.guncelSeri} gün seri`;
                    }
                }
            } catch (err) {
                console.error('Günlük alışkanlık güncellenemedi:', err);
            } finally {
                dot.disabled = false;
            }
        }
    });

    // Görevin adımları
    const adimForm = document.getElementById('adimForm');
    adimForm?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const baslik = adimForm.elements.baslik;
        const d = await window.Mizan.gonder('/Gorev/AltGorevEkle', { gorevId: Number(adimForm.dataset.gorevId), baslik: baslik.value.trim() });
        if (!d.success) return window.mizanToast(d.message, 'error');
        baslik.value = '';
        await tazele('#adimlar');
    });

    document.addEventListener('click', async (e) => {
        const sil = e.target.closest('[data-adim-sil]');
        if (!sil) return;
        const d = await window.Mizan.gonder(`/Gorev/AltGorevSil?id=${sil.dataset.adimSil}`);
        if (d.success) sil.closest('.adim').remove();
    });

    // Gelen kutusu
    const inboxForm = document.getElementById('inboxForm');

    const inboxYenile = (sayi) => {
        window.mizanUpdateInboxBadge(sayi);
        window.Mizan.menuSayilari();
        document.getElementById('inboxBos').hidden = sayi > 0;
    };

    inboxForm?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const icerik = inboxForm.elements.icerik;
        const d = await window.Mizan.gonder('/Inbox/HizliEkle', { icerik: icerik.value.trim() });
        if (!d.success) return window.mizanToast(d.message, 'error');
        icerik.value = '';
        await tazele('#inboxListe');
        inboxYenile(d.bekleyenSayisi);
    });

    document.addEventListener('click', async (e) => {
        const dugme = e.target.closest('[data-inbox-islem]');
        if (!dugme) return;
        const satir = dugme.closest('[data-inbox-row]');
        dugme.disabled = true;
        const d = await window.Mizan.gonder(`/Inbox/${dugme.dataset.inboxIslem}?id=${satir.dataset.inboxRow}`).catch(() => ({}));
        if (!d.success) {
            dugme.disabled = false;
            return;
        }
        satir.remove();
        inboxYenile(d.bekleyenSayisi);
        const mesaj = { GoreveCevir: 'Bugünün işlerine eklendi.', NotaCevir: 'Nota çevrildi.' }[dugme.dataset.inboxIslem];
        if (mesaj) window.mizanToast(mesaj);
    });

    // Takvim Gün Detay Çekmecesi
    const calDrawerBackdrop = document.getElementById('calDrawerBackdrop');
    const calDrawerDateTitle = document.getElementById('calDrawerDateTitle');
    const calDrawerBody = document.getElementById('calDrawerBody');
    const calQuickTaskForm = document.getElementById('calQuickTaskForm');
    const calQuickTaskDate = document.getElementById('calQuickTaskDate');
    const calQuickTaskTitle = document.getElementById('calQuickTaskTitle');
    const calQuickTaskPriority = document.getElementById('calQuickTaskPriority');
    const calQuickTaskCategory = document.getElementById('calQuickTaskCategory');

    async function loadCalendarDay(tarihIso) {
        if (!calDrawerBackdrop || !calDrawerBody) return;
        try {
            const res = await window.mizanFetch(`/Takvim/GunDetay?tarih=${encodeURIComponent(tarihIso)}`);
            const data = await res.json();
            if (!data.success) return;

            if (calDrawerDateTitle) calDrawerDateTitle.textContent = data.tarihBaslik;
            if (calQuickTaskDate) calQuickTaskDate.value = data.tarihIso;

            let html = `<div class="mizan-card-compact" style="display:flex;justify-content:space-between;align-items:center;">
                <span style="font-size:12.5px;color:var(--text-muted);">Günün Odak Süresi</span>
                <strong>${data.odakDakika} dk</strong>
            </div>`;

            if (data.onemliGunler && data.onemliGunler.length > 0) {
                html += `<div class="section-heading" style="margin:14px 0 8px;"><h2>Önemli Günler</h2></div><div class="mizan-list">`;
                data.onemliGunler.forEach(o => {
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <span style="color:var(--accent-amber);font-weight:500;">★ ${esc(o.baslik)}</span>
                    </div>`;
                });
                html += '</div>';
            }

            if (data.tekrarEdenler && data.tekrarEdenler.length > 0) {
                html += `<div class="section-heading" style="margin:14px 0 8px;"><h2>Planlı Sabit İşlemler</h2></div><div class="mizan-list">`;
                data.tekrarEdenler.forEach(t => {
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <span style="font-size:13.5px;">↻ ${esc(t.baslik)}</span>
                        <strong style="font-size:13px;">${window.Mizan.paraHtml(t.tutar, t.islemTuru === 'Gelir' ? '+' : '-')}</strong>
                    </div>`;
                });
                html += '</div>';
            }

            html += `<div class="section-heading" style="margin:14px 0 8px;"><h2>Görevler (${data.gorevler.length})</h2></div>`;
            if (data.gorevler.length > 0) {
                html += '<div class="mizan-list">';
                data.gorevler.forEach(g => {
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <a href="/Gorev/Duzenle/${g.id}" class="${g.tamamlandiMi ? 'task-title completed' : ''}" style="font-size:13.5px;">${esc(g.baslik)}</a>
                        <span class="mizan-badge badge-muted">${esc(g.oncelik)}</span>
                    </div>`;
                });
                html += '</div>';
            } else {
                html += '<div style="font-size:12.5px;color:var(--text-muted);">Bu güne ait görev yok.</div>';
            }

            html += `<div class="section-heading" style="margin:14px 0 8px;"><h2>Harcamalar (${data.harcamalar.length})</h2></div>`;
            if (data.harcamalar.length > 0) {
                html += '<div class="mizan-list">';
                data.harcamalar.forEach(h => {
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <a href="/Harcama/Duzenle/${h.id}" style="font-size:13.5px;">${esc(h.ikon || '🏷️')} ${esc(h.baslik)}</a>
                        <strong style="font-size:13px;">${window.Mizan.paraHtml(h.tutar, h.islemTuru === 'Gelir' ? '+' : '-')}</strong>
                    </div>`;
                });
                html += '</div>';
            } else {
                html += '<div style="font-size:12.5px;color:var(--text-muted);">Bu güne ait harcama yok.</div>';
            }

            html += `<div class="section-heading" style="margin:14px 0 8px;"><h2>Notlar (${data.notlar.length})</h2></div>`;
            if (data.notlar.length > 0) {
                html += '<div class="mizan-list">';
                data.notlar.forEach(n => {
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <a href="/Not/Duzenle/${n.id}" style="font-size:13.5px;">${esc(n.baslik)}</a>
                    </div>`;
                });
                html += '</div>';
            } else {
                html += '<div style="font-size:12.5px;color:var(--text-muted);">Bu gün güncellenen not yok.</div>';
            }

            calDrawerBody.innerHTML = html;
            calDrawerBackdrop.classList.add('open');
        } catch (err) {
            console.error('Gün detayı alınamadı:', err);
        }
    }

    document.addEventListener('click', (e) => {
        const cell = e.target.closest('[data-cal-date]');
        if (cell) loadCalendarDay(cell.getAttribute('data-cal-date'));
    });

    if (calDrawerBackdrop) {
        calDrawerBackdrop.addEventListener('click', (e) => {
            if (e.target === calDrawerBackdrop || e.target.closest('[data-close-cal-drawer]')) {
                calDrawerBackdrop.classList.remove('open');
            }
        });
    }

    if (calQuickTaskForm) {
        calQuickTaskForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const baslik = calQuickTaskTitle?.value.trim();
            const tarih = calQuickTaskDate?.value;
            if (!baslik || !tarih) return;

            const res = await window.mizanFetch('/Takvim/HizliGorevEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    baslik,
                    tarih,
                    oncelik: calQuickTaskPriority?.value || 'Orta',
                    kategoriId: calQuickTaskCategory?.value ? Number(calQuickTaskCategory.value) : null
                })
            });
            const data = await res.json();
            if (data.success) {
                if (calQuickTaskTitle) calQuickTaskTitle.value = '';
                await loadCalendarDay(tarih);
            }
        });
    }

})();
