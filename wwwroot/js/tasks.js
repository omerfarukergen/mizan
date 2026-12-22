// Mizan Tasks & Daily Flow: Görev Tamamlama, Alt Görevler, Alışkanlıklar, Gelen Kutusu, Takvim Çekmecesi, Günü Kapat, Geri Sayım & Hızlı Linkler
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    // 1. Görev Tamamlandı AJAX
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-gorev]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-gorev');
        btn.disabled = true;

        try {
            const res = await window.mizanFetch(`/Gorev/TamamlandiGuncelle?id=${encodeURIComponent(id)}`, {
                method: 'POST'
            });
            const data = await res.json();

            if (data.success) {
                btn.classList.toggle('checked', data.tamamlandiMi);
                const row = btn.closest('[data-gorev-row]');
                if (row) {
                    const titleEl = row.querySelector('.task-title');
                    if (titleEl) titleEl.classList.toggle('completed', data.tamamlandiMi);
                }
                if (typeof data.bekleyenSayisi === 'number' && window.mizanUpdateSummary) {
                    window.mizanUpdateSummary(data.bekleyenSayisi, undefined);
                }
            }
        } catch (err) {
            console.error('Görev güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // 2. Bugünün Alışkanlık Hapları & 14 Günlük Matris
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

    // 3. Alt Görevler (Subtasks)
    const subtaskAddForm = document.getElementById('subtaskAddForm');
    const subtaskAddInput = document.getElementById('subtaskAddInput');
    const subtaskList = document.getElementById('subtaskList');

    if (subtaskAddForm && subtaskAddInput && subtaskList) {
        subtaskAddForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const baslik = subtaskAddInput.value.trim();
            const gorevId = Number(subtaskAddForm.getAttribute('data-gorev-id'));
            if (!baslik) return;

            const res = await window.mizanFetch('/Gorev/AltGorevEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ gorevId, baslik })
            });
            const data = await res.json();
            if (data.success) {
                const empty = subtaskList.querySelector('.empty-state');
                if (empty) empty.remove();

                const row = document.createElement('div');
                row.setAttribute('data-subtask-item', data.id);
                row.style.cssText = 'display:flex;align-items:center;justify-content:space-between;gap:10px;padding:8px 10px;border-radius:8px;background:var(--bg-input);border:1px solid var(--border-hairline);';
                row.innerHTML = `
                    <div style="display:flex;align-items:center;gap:10px;">
                        <button type="button" class="task-check-btn" data-toggle-subtask="${data.id}">✓</button>
                        <span class="subtask-title" style="font-size:13.5px;">${esc(data.baslik)}</span>
                    </div>
                    <button type="button" class="btn-mizan btn-mizan-ghost btn-sm" style="color:var(--accent-danger);" data-delete-subtask="${data.id}">Sil</button>`;
                subtaskList.appendChild(row);
                subtaskAddInput.value = '';
            }
        });
    }

    document.addEventListener('click', async (e) => {
        const toggleSub = e.target.closest('[data-toggle-subtask]');
        if (toggleSub) {
            const id = toggleSub.getAttribute('data-toggle-subtask');
            const res = await window.mizanFetch(`/Gorev/AltGorevToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                toggleSub.classList.toggle('checked', data.tamamlandiMi);
                const item = toggleSub.closest('[data-subtask-item]');
                const title = item?.querySelector('.subtask-title');
                if (title) {
                    title.classList.toggle('task-title', data.tamamlandiMi);
                    title.classList.toggle('completed', data.tamamlandiMi);
                }
                const prog = document.querySelector(`[data-subtask-progress="${data.gorevId}"]`);
                if (prog && data.toplam > 0) {
                    const pct = Math.round(data.tamamlanan * 100 / data.toplam);
                    prog.innerHTML = `<span>${data.tamamlanan}/${data.toplam}</span><span class="subtask-mini-bar"><span class="subtask-mini-fill" style="width:${pct}%;"></span></span>`;
                }
            }
            return;
        }

        const delSub = e.target.closest('[data-delete-subtask]');
        if (delSub) {
            const id = delSub.getAttribute('data-delete-subtask');
            const res = await window.mizanFetch(`/Gorev/AltGorevSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                delSub.closest('[data-subtask-item]')?.remove();
            }
        }
    });

    // 4. Gelen Kutusu (Inbox)
    const inboxForm = document.getElementById('inboxQuickForm');
    const inboxInput = document.getElementById('inboxQuickInput');
    const inboxList = document.getElementById('inboxList');

    if (inboxForm && inboxInput && inboxList) {
        inboxForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const icerik = inboxInput.value.trim();
            if (!icerik) return;

            const res = await window.mizanFetch('/Inbox/HizliEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ icerik })
            });
            const data = await res.json();
            if (data.success) {
                const empty = inboxList.querySelector('.empty-state, .empty-state-rich');
                if (empty) empty.remove();

                const row = document.createElement('div');
                row.className = 'mizan-list-item';
                row.setAttribute('data-inbox-row', data.id);
                row.innerHTML = `
                    <div style="min-width:0;flex:1;">
                        <div style="font-size:14.5px;color:var(--text-primary);">${esc(data.icerik)}</div>
                        <div style="font-size:12px;color:var(--text-muted);margin-top:2px;">${esc(data.tarih)}</div>
                    </div>
                    <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;flex-wrap:wrap;">
                        <button type="button" class="btn-mizan btn-mizan-secondary btn-sm" data-inbox-to-task="${data.id}">Göreve Çevir</button>
                        <button type="button" class="btn-mizan btn-mizan-secondary btn-sm" data-inbox-to-note="${data.id}">Nota Çevir</button>
                        <button type="button" class="btn-mizan btn-mizan-ghost btn-sm" style="color:var(--accent-danger);" data-inbox-delete="${data.id}">Sil</button>
                    </div>`;
                inboxList.prepend(row);
                inboxInput.value = '';
                if (window.mizanUpdateInboxBadge) window.mizanUpdateInboxBadge(data.bekleyenSayisi);
            }
        });

        inboxList.addEventListener('click', async (e) => {
            const toTask = e.target.closest('[data-inbox-to-task]');
            const toNote = e.target.closest('[data-inbox-to-note]');
            const delBtn = e.target.closest('[data-inbox-delete]');
            const trigger = toTask || toNote || delBtn;
            if (!trigger) return;

            const id = trigger.getAttribute('data-inbox-to-task') ||
                       trigger.getAttribute('data-inbox-to-note') ||
                       trigger.getAttribute('data-inbox-delete');

            const endpoint = toTask
                ? `/Inbox/GoreveCevir?id=${id}`
                : toNote
                    ? `/Inbox/NotaCevir?id=${id}`
                    : `/Inbox/Sil?id=${id}`;

            trigger.disabled = true;
            const res = await window.mizanFetch(endpoint, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                const row = trigger.closest('[data-inbox-row]');
                if (row) row.remove();
                if (window.mizanUpdateInboxBadge) window.mizanUpdateInboxBadge(data.bekleyenSayisi);
                if (typeof data.bekleyenGorev === 'number' && window.mizanUpdateSummary) {
                    window.mizanUpdateSummary(data.bekleyenGorev, undefined);
                }
                if (inboxList.children.length === 0) {
                    inboxList.innerHTML = '<div class="empty-state">Gelen kutun tertemiz. Zihnindeki her şeyi buraya bırakabilirsin.</div>';
                }
            } else {
                trigger.disabled = false;
            }
        });
    }

    // 5. Takvim Gün Detay Çekmecesi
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
                    const tt = Number(t.tutar).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                    const isaret = t.islemTuru === 'Gelir' ? '+' : '-';
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <span style="font-size:13.5px;">↻ ${esc(t.baslik)}</span>
                        <strong style="font-size:13px;">${isaret}${tt} ₺</strong>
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
                    const t = Number(h.tutar).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
                    html += `<div class="mizan-list-item" style="padding:10px 14px;">
                        <a href="/Harcama/Duzenle/${h.id}" style="font-size:13.5px;">${esc(h.ikon || '🏷️')} ${esc(h.baslik)}</a>
                        <strong style="font-size:13px;">${t} ₺</strong>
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
                if (typeof data.bekleyenSayisi === 'number' && window.mizanUpdateSummary) {
                    window.mizanUpdateSummary(data.bekleyenSayisi, undefined);
                }
                await loadCalendarDay(tarih);
            }
        });
    }

    // 6. Günü Kapat Modalı (Panel)
    const openGunuKapatBtn = document.getElementById('openGunuKapatBtn');
    const gunuKapatModal = document.getElementById('gunuKapatModal');
    const gunuKapatForm = document.getElementById('gunuKapatForm');
    const gunuKapatFeedback = document.getElementById('gunuKapatFeedback');
    let selectedMood = 'Sakin';

    if (openGunuKapatBtn && gunuKapatModal) {
        openGunuKapatBtn.addEventListener('click', () => {
            if (gunuKapatFeedback) gunuKapatFeedback.textContent = '';
            gunuKapatModal.classList.add('open');
        });

        gunuKapatModal.addEventListener('click', (e) => {
            if (e.target === gunuKapatModal || e.target.closest('[data-close-gunu-kapat]')) {
                gunuKapatModal.classList.remove('open');
            }
        });

        document.querySelectorAll('.mood-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                document.querySelectorAll('.mood-btn').forEach(b => b.classList.remove('active'));
                btn.classList.add('active');
                selectedMood = btn.getAttribute('data-mood') || 'Sakin';
            });
        });

        if (gunuKapatForm) {
            gunuKapatForm.addEventListener('submit', async (e) => {
                e.preventDefault();
                const yarinaAktar = document.getElementById('gunuKapatYarinaAktar')?.checked ?? false;
                const gunSonuNotu = document.getElementById('gunSonuNotu')?.value || '';

                const res = await window.mizanFetch('/Ajanda/GunuKapat', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ yarinaAktar, mod: selectedMood, gunSonuNotu })
                });
                const data = await res.json();
                if (data.success && gunuKapatFeedback) {
                    gunuKapatFeedback.textContent = data.mesaj;
                    setTimeout(() => {
                        gunuKapatModal.classList.remove('open');
                        if (data.ertelenenSayi > 0) window.location.reload();
                    }, 1600);
                }
            });
        }
    }

    // 7. Önemli Gün / Geri Sayım Modalı (Panel)
    const openCountdownBtn = document.getElementById('openCountdownModalBtn');
    const countdownModal = document.getElementById('countdownModal');
    const countdownForm = document.getElementById('countdownForm');
    const countdownStrip = document.getElementById('countdownStrip');

    if (openCountdownBtn && countdownModal) {
        openCountdownBtn.addEventListener('click', () => countdownModal.classList.add('open'));
        countdownModal.addEventListener('click', (e) => {
            if (e.target === countdownModal || e.target.closest('[data-close-countdown]')) {
                countdownModal.classList.remove('open');
            }
        });

        if (countdownForm && countdownStrip) {
            countdownForm.addEventListener('submit', async (e) => {
                e.preventDefault();
                const baslik = document.getElementById('countdownBaslik')?.value.trim();
                const hedefTarih = document.getElementById('countdownTarih')?.value;
                const aciklama = document.getElementById('countdownAciklama')?.value.trim();
                if (!baslik || !hedefTarih) return;

                const res = await window.mizanFetch('/Ajanda/OnemliGunEkle', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ baslik, hedefTarih, aciklama })
                });
                const data = await res.json();
                if (data.success) {
                    const kalanMetin = data.kalanGun === 0 ? 'Bugün' : data.kalanGun === 1 ? 'Yarın' : `${data.kalanGun} gün kaldı`;
                    const pill = document.createElement('span');
                    pill.className = 'countdown-pill';
                    pill.setAttribute('data-countdown-id', data.id);
                    pill.innerHTML = `
                        <span>${esc(data.baslik)}</span>
                        <span style="color:var(--text-muted);">·</span>
                        <strong style="color:var(--accent-amber);font-weight:500;">${kalanMetin}</strong>
                        <button type="button" class="countdown-del" data-delete-countdown="${data.id}" title="Kaldır">✕</button>`;
                    countdownStrip.appendChild(pill);
                    countdownForm.reset();
                    countdownModal.classList.remove('open');
                }
            });
        }
    }

    document.addEventListener('click', async (e) => {
        const del = e.target.closest('[data-delete-countdown]');
        if (!del) return;
        const id = del.getAttribute('data-delete-countdown');
        const res = await window.mizanFetch(`/Ajanda/OnemliGunSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
        const data = await res.json();
        if (data.success) {
            del.closest('[data-countdown-id]')?.remove();
        }
    });

    // 8. Hızlı Linkler / Yer İmleri Modalı (Panel)
    const openYerImiBtn = document.getElementById('openYerImiModalBtn');
    const yerImiModal = document.getElementById('yerImiModal');
    const yerImiForm = document.getElementById('yerImiForm');
    const quickLinksBar = document.getElementById('quickLinksBar');

    if (openYerImiBtn && yerImiModal) {
        openYerImiBtn.addEventListener('click', () => yerImiModal.classList.add('open'));
        yerImiModal.addEventListener('click', (e) => {
            if (e.target === yerImiModal || e.target.closest('[data-close-yerimi]')) {
                yerImiModal.classList.remove('open');
            }
        });

        if (yerImiForm && quickLinksBar) {
            yerImiForm.addEventListener('submit', async (e) => {
                e.preventDefault();
                const baslik = document.getElementById('yerImiBaslik')?.value.trim();
                const url = document.getElementById('yerImiUrl')?.value.trim();
                const ikon = document.getElementById('yerImiIkon')?.value.trim() || '🔗';
                if (!baslik || !url) return;

                const res = await window.mizanFetch('/YerImi/Ekle', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ baslik, url, ikon })
                });
                const data = await res.json();
                if (data.success) {
                    const harici = data.url.startsWith('http');
                    const chip = document.createElement('span');
                    chip.className = 'quick-link-chip';
                    chip.setAttribute('data-yerimi-id', data.id);
                    chip.innerHTML = `
                        <a href="${esc(data.url)}" target="${harici ? '_blank' : '_self'}" style="display:inline-flex;align-items:center;gap:5px;">
                            <span>${esc(data.ikon)}</span>
                            <span>${esc(data.baslik)}</span>
                        </a>
                        <button type="button" class="quick-link-del" data-delete-yerimi="${data.id}" title="Kaldır">✕</button>`;
                    quickLinksBar.appendChild(chip);
                    yerImiForm.reset();
                    yerImiModal.classList.remove('open');
                }
            });
        }
    }

    document.addEventListener('click', async (e) => {
        const del = e.target.closest('[data-delete-yerimi]');
        if (!del) return;
        const id = del.getAttribute('data-delete-yerimi');
        const res = await window.mizanFetch(`/YerImi/Sil?id=${encodeURIComponent(id)}`, { method: 'POST' });
        const data = await res.json();
        if (data.success) del.closest('[data-yerimi-id]')?.remove();
    });
})();
