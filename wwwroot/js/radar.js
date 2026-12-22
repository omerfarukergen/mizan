// Mizan Radar: Anlık Tarama, İlgi Dalları Çekmecesi, Bülten/Slot Ayarları & Görev/Not/Yer İmi Aktarımı
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');
    const toast = (msg, type) => window.mizanToast ? window.mizanToast(msg, type || 'info') : null;
    const confirmBox = (title, msg, okText) => window.mizanConfirm
        ? window.mizanConfirm(title, msg, okText)
        : Promise.resolve(true);

    // 1. Şimdi Tara (spinner + çift tık koruması)
    const scanBtn = document.getElementById('radarScanNowBtn');
    const emptyScanBtns = document.querySelectorAll('[data-radar-trigger-scan]');
    let radarScanBusy = false;

    async function runRadarScan(triggerBtn) {
        if (radarScanBusy) return;
        radarScanBusy = true;

        const targetBtn = triggerBtn || scanBtn;
        const originalHtml = targetBtn ? targetBtn.innerHTML : '';
        if (scanBtn) scanBtn.disabled = true;
        emptyScanBtns.forEach(b => { b.disabled = true; });
        if (targetBtn) targetBtn.innerHTML = '⏳ Taranıyor...';

        try {
            const res = await window.mizanFetch('/Radar/SimdiTara', { method: 'POST' });
            const data = await res.json();

            if (data.beklemeAktif) {
                toast(data.message || 'Lütfen kısa süre sonra tekrar deneyin.', 'warning');
                return;
            }

            if (!data.success) {
                toast(data.message || 'Tarama tamamlanamadı.', 'error');
                return;
            }

            const lastScanEl = document.getElementById('radarLastScanText');
            if (lastScanEl && data.taramaZamani) lastScanEl.textContent = data.taramaZamani;

            if (data.fallbackNedeni) {
                console.info('[Mizan Radar] Yerel analiz fallback nedeni:', data.fallbackNedeni);
            }
            toast(data.message || 'Tarama tamamlandı.', data.yeniSayisi > 0 ? 'success' : 'info');

            if (data.yeniSayisi > 0) {
                setTimeout(() => window.location.reload(), 900);
            }
        } catch (err) {
            console.error('Radar tarama hatası:', err);
            toast('Tarama sırasında bağlantı hatası oluştu.', 'error');
        } finally {
            radarScanBusy = false;
            if (scanBtn) scanBtn.disabled = false;
            emptyScanBtns.forEach(b => { b.disabled = false; });
            if (targetBtn) targetBtn.innerHTML = originalHtml;
        }
    }

    if (scanBtn) {
        scanBtn.addEventListener('click', () => runRadarScan(scanBtn));
    }
    emptyScanBtns.forEach(b => {
        b.addEventListener('click', () => runRadarScan(b));
    });

    // 2. İlgi Dallarım Çekmecesi & Yönetimi
    const drawerBackdrop = document.getElementById('radarInterestsBackdrop');
    const openDrawerBtn = document.getElementById('openRadarInterestsBtn');
    const interestForm = document.getElementById('radarInterestAddForm');
    const interestList = document.getElementById('radarInterestList');

    if (openDrawerBtn && drawerBackdrop) {
        openDrawerBtn.addEventListener('click', () => drawerBackdrop.classList.add('open'));
        drawerBackdrop.addEventListener('click', (e) => {
            if (e.target === drawerBackdrop || e.target.closest('[data-close-radar-drawer]')) {
                drawerBackdrop.classList.remove('open');
            }
        });
    }

    document.addEventListener('click', (e) => {
        const iconChip = e.target.closest('[data-radar-pick-icon]');
        if (iconChip) {
            const inp = document.getElementById('ilgiIkonInput');
            if (inp) inp.value = iconChip.getAttribute('data-radar-pick-icon');
        }
    });

    function syncActiveInterestCount() {
        const countEl = document.getElementById('radarActiveInterestCount');
        if (!countEl || !interestList) return;
        const activeRows = interestList.querySelectorAll('.radar-interest-row:not(.is-passive)').length;
        countEl.textContent = String(activeRows);
    }

    if (interestForm && interestList) {
        interestForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const submitBtn = document.getElementById('radarInterestSubmitBtn');
            const ad = document.getElementById('ilgiAdInput')?.value.trim();
            const anahtarKelimeler = document.getElementById('ilgiAnahtarInput')?.value.trim();
            const dilTercihi = document.getElementById('ilgiDilInput')?.value || 'TR+EN';
            const ikon = document.getElementById('ilgiIkonInput')?.value.trim() || '📡';

            if (!ad) {
                toast('Lütfen bir ilgi dalı adı girin.', 'warning');
                return;
            }

            if (submitBtn) submitBtn.disabled = true;
            try {
                const res = await window.mizanFetch('/Radar/IlgiAlaniEkle', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ ad, anahtarKelimeler, dilTercihi, ikon })
                });
                const data = await res.json();
                if (!data.success) {
                    toast(data.message || 'İlgi dalı eklenemedi.', 'error');
                    return;
                }

                const il = data.ilgi;
                const row = document.createElement('div');
                row.className = 'radar-interest-row';
                row.setAttribute('data-ilgi-row', il.id);
                row.innerHTML = `
                    <div style="min-width:0;flex:1;">
                        <div style="display:flex;align-items:center;gap:6px;font-weight:500;font-size:13.5px;">
                            <span>${esc(il.ikon)}</span>
                            <span>${esc(il.ad)}</span>
                            <span class="mizan-badge badge-muted" style="font-size:10px;padding:1px 6px;">${esc(il.dilTercihi)}</span>
                        </div>
                        ${il.anahtarKelimeler ? `<div style="font-size:11.5px;color:var(--text-muted);margin-top:2px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${esc(il.anahtarKelimeler)}</div>` : ''}
                    </div>
                    <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">
                        <button type="button" class="mizan-badge badge-emerald" style="cursor:pointer;border:none;" data-toggle-ilgi="${il.id}">Aktif</button>
                        <button type="button" class="btn-mizan btn-mizan-ghost btn-sm" style="padding:3px 7px;color:var(--accent-danger);" data-delete-ilgi="${il.id}" data-ilgi-ad="${esc(il.ad)}" title="İlgi dalını sil">✕</button>
                    </div>`;
                interestList.prepend(row);
                interestForm.reset();
                const ikonInp = document.getElementById('ilgiIkonInput');
                if (ikonInp) ikonInp.value = '📡';
                syncActiveInterestCount();
                toast(data.message || 'İlgi dalı eklendi.', 'success');
            } catch (err) {
                console.error(err);
                toast('İlgi dalı eklenirken hata oluştu.', 'error');
            } finally {
                if (submitBtn) submitBtn.disabled = false;
            }
        });
    }

    // 3. Bülten & Mail Ayarları Modalı + Test Bülteni
    const settingsModal = document.getElementById('radarSettingsModal');
    const openSettingsBtn = document.getElementById('openRadarSettingsBtn');
    const settingsForm = document.getElementById('radarSettingsForm');
    const testBulletinBtn = document.getElementById('radarTestBulletinBtn');

    if (openSettingsBtn && settingsModal) {
        openSettingsBtn.addEventListener('click', () => settingsModal.classList.add('open'));
        settingsModal.addEventListener('click', (e) => {
            if (e.target === settingsModal || e.target.closest('[data-close-radar-settings]')) {
                settingsModal.classList.remove('open');
            }
        });
    }

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') {
            if (drawerBackdrop?.classList.contains('open')) drawerBackdrop.classList.remove('open');
            if (settingsModal?.classList.contains('open')) settingsModal.classList.remove('open');
        }
    });

    if (settingsForm) {
        settingsForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const btn = document.getElementById('radarSaveSettingsBtn');
            if (btn) btn.disabled = true;

            try {
                const payload = {
                    radarMailAktif: !!document.getElementById('setRadarMailAktif')?.checked,
                    radarSabahAktif: !!document.getElementById('setRadarSabahAktif')?.checked,
                    radarSabahSaat: document.getElementById('setRadarSabahSaat')?.value || '08:30',
                    radarOgleAktif: !!document.getElementById('setRadarOgleAktif')?.checked,
                    radarOgleSaat: document.getElementById('setRadarOgleSaat')?.value || '13:00',
                    radarAksamAktif: !!document.getElementById('setRadarAksamAktif')?.checked,
                    radarAksamSaat: document.getElementById('setRadarAksamSaat')?.value || '19:30',
                    radarKritikEsik: Number(document.getElementById('setRadarKritikEsik')?.value || 8),
                    kritikMailBeklemeDakika: Number(document.getElementById('setKritikBeklemeDk')?.value || 60),
                    radarKritikMailAktif: !!document.getElementById('setRadarKritikMailAktif')?.checked,
                    radarGlobalKaynakAktif: !!document.getElementById('setRadarGlobalKaynakAktif')?.checked
                };

                const res = await window.mizanFetch('/Radar/AyarlariKaydet', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
                });
                const data = await res.json();
                if (data.success) {
                    toast(data.message || 'Ayarlar kaydedildi.', 'success');
                    settingsModal?.classList.remove('open');
                } else {
                    toast(data.message || 'Ayarlar kaydedilemedi.', 'error');
                }
            } catch (err) {
                console.error(err);
                toast('Ayarlar kaydedilirken hata oluştu.', 'error');
            } finally {
                if (btn) btn.disabled = false;
            }
        });
    }

    if (testBulletinBtn) {
        testBulletinBtn.addEventListener('click', async () => {
            if (testBulletinBtn.disabled) return;
            const orig = testBulletinBtn.innerHTML;
            testBulletinBtn.disabled = true;
            testBulletinBtn.innerHTML = '⏳ Gönderiliyor...';

            try {
                const res = await window.mizanFetch('/Radar/TestBultenGonder', { method: 'POST' });
                const data = await res.json();
                toast(data.message || (data.success ? 'Test bülteni gönderildi.' : 'Gönderilemedi.'), data.success ? 'success' : 'warning');
            } catch (err) {
                console.error(err);
                toast('Test bülteni gönderilirken hata oluştu.', 'error');
            } finally {
                testBulletinBtn.disabled = false;
                testBulletinBtn.innerHTML = orig;
            }
        });
    }

    // 4. Tümünü Okundu Yap
    const markAllReadBtn = document.getElementById('radarMarkAllReadBtn');
    if (markAllReadBtn) {
        markAllReadBtn.addEventListener('click', async () => {
            markAllReadBtn.disabled = true;
            try {
                const res = await window.mizanFetch('/Radar/TumunuOkunduYap', { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    document.querySelectorAll('[data-radar-card]').forEach(c => c.classList.add('is-read'));
                    document.querySelectorAll('[data-radar-read]').forEach(b => {
                        b.classList.add('active-read');
                        b.textContent = '✓ Okundu';
                    });
                    const kpi = document.getElementById('radarKpiOkunmamis');
                    if (kpi) kpi.textContent = '0';
                    toast(data.message || 'Tümü okundu işaretlendi.', 'success');
                }
            } catch (err) {
                console.error(err);
                toast('İşlem sırasında hata oluştu.', 'error');
            } finally {
                markAllReadBtn.disabled = false;
            }
        });
    }

    // 5. Kart ve İlgi Dalı Aksiyonları
    document.addEventListener('click', async (e) => {
        const readBtn = e.target.closest('[data-radar-read]');
        if (readBtn) {
            const id = readBtn.getAttribute('data-radar-read');
            readBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/OkunduToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    readBtn.classList.toggle('active-read', data.okunduMu);
                    readBtn.textContent = data.okunduMu ? '✓ Okundu' : '○ Okundu İşaretle';
                    readBtn.closest('[data-radar-card]')?.classList.toggle('is-read', data.okunduMu);
                    const kpi = document.getElementById('radarKpiOkunmamis');
                    if (kpi && typeof data.okunmamisSayisi === 'number') kpi.textContent = String(data.okunmamisSayisi);
                }
            } catch (err) { console.error(err); }
            finally { readBtn.disabled = false; }
            return;
        }

        const saveBtn = e.target.closest('[data-radar-save]');
        if (saveBtn) {
            const id = saveBtn.getAttribute('data-radar-save');
            saveBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/KaydetToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    saveBtn.classList.toggle('active-star', data.kaydedildiMi);
                    saveBtn.textContent = data.kaydedildiMi ? '★ Kaydedildi' : '☆ Kaydet';
                    const kpi = document.getElementById('radarKpiKaydedilen');
                    if (kpi && typeof data.kaydedilenSayisi === 'number') kpi.textContent = String(data.kaydedilenSayisi);
                    toast(data.kaydedildiMi ? 'Kaydedilenlere eklendi.' : 'Kaydedilenlerden çıkarıldı.', 'info');
                }
            } catch (err) { console.error(err); }
            finally { saveBtn.disabled = false; }
            return;
        }

        const taskBtn = e.target.closest('[data-radar-to-task]');
        if (taskBtn) {
            const id = taskBtn.getAttribute('data-radar-to-task');
            taskBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/GoreveEkle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                toast(data.message || 'Görev eklendi.', data.success ? 'success' : 'error');
                if (data.success) taskBtn.textContent = '✓ Göreve Eklendi';
            } catch (err) {
                console.error(err);
                toast('Görev eklenirken hata oluştu.', 'error');
            } finally { taskBtn.disabled = false; }
            return;
        }

        const noteBtn = e.target.closest('[data-radar-to-note]');
        if (noteBtn) {
            const id = noteBtn.getAttribute('data-radar-to-note');
            noteBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/NotaAt?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                toast(data.message || 'Not kaydedildi.', data.success ? 'success' : 'error');
                if (data.success) noteBtn.textContent = '✓ Nota Atıldı';
            } catch (err) {
                console.error(err);
                toast('Not eklenirken hata oluştu.', 'error');
            } finally { noteBtn.disabled = false; }
            return;
        }

        const bmBtn = e.target.closest('[data-radar-to-bookmark]');
        if (bmBtn) {
            const id = bmBtn.getAttribute('data-radar-to-bookmark');
            bmBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/YerImineAt?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                toast(data.message || 'Hızlı linklere eklendi.', data.success ? 'success' : 'error');
                if (data.success) bmBtn.textContent = '✓ Yer İminde';
            } catch (err) {
                console.error(err);
                toast('Yer imine eklenirken hata oluştu.', 'error');
            } finally { bmBtn.disabled = false; }
            return;
        }

        const toggleIlgi = e.target.closest('[data-toggle-ilgi]');
        if (toggleIlgi) {
            const id = toggleIlgi.getAttribute('data-toggle-ilgi');
            toggleIlgi.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/IlgiAlaniToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    const aktif = data.durum === 1;
                    toggleIlgi.textContent = aktif ? 'Aktif' : 'Pasif';
                    toggleIlgi.className = aktif ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
                    toggleIlgi.closest('[data-ilgi-row]')?.classList.toggle('is-passive', !aktif);
                    syncActiveInterestCount();
                    toast(data.message, 'info');
                }
            } catch (err) { console.error(err); }
            finally { toggleIlgi.disabled = false; }
            return;
        }

        const delIlgi = e.target.closest('[data-delete-ilgi]');
        if (delIlgi) {
            const id = delIlgi.getAttribute('data-delete-ilgi');
            const ad = delIlgi.getAttribute('data-ilgi-ad') || 'bu ilgi dalını';
            const onay = await confirmBox(
                'İlgi Dalını Sil',
                `"${ad}" ilgi dalı silinecek. Daha önce toplanmış Radar öğeleri korunur. Devam edilsin mi?`,
                'Evet, Sil'
            );
            if (!onay) return;

            delIlgi.disabled = true;
            try {
                const res = await window.mizanFetch(`/Radar/IlgiAlaniSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    delIlgi.closest('[data-ilgi-row]')?.remove();
                    syncActiveInterestCount();
                    toast(data.message || 'İlgi dalı silindi.', 'success');
                } else {
                    toast(data.message || 'Silinemedi.', 'error');
                }
            } catch (err) {
                console.error(err);
                toast('Silme sırasında hata oluştu.', 'error');
            } finally { delIlgi.disabled = false; }
        }
    });
})();
