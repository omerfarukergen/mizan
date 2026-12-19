// Mizan UI & AJAX Etkileşimleri
(function () {
    'use strict';

    // Mobil menü aç/kapat
    const mobileToggle = document.getElementById('mizanMobileToggle');
    const sidebar = document.getElementById('mizanSidebar');
    if (mobileToggle && sidebar) {
        mobileToggle.addEventListener('click', () => {
            sidebar.classList.toggle('open');
        });
    }

    // Sidebar açılır alt menü (Notlarım)
    document.querySelectorAll('[data-nav-toggle]').forEach(btn => {
        btn.addEventListener('click', () => {
            const group = btn.closest('.mizan-nav-group');
            if (group) group.classList.toggle('open');
        });
    });

    // Sol menü özetini canlı güncelleme yardımcısı
    window.mizanUpdateSummary = function (bekleyenGorev, aylikHarcama) {
        if (typeof bekleyenGorev === 'number') {
            const el = document.getElementById('summaryTaskCount');
            if (el) el.textContent = `${bekleyenGorev} Görev`;
        }
        if (typeof aylikHarcama === 'number') {
            const el = document.getElementById('summaryMonthlyExpense');
            if (el) {
                el.textContent = aylikHarcama.toLocaleString('tr-TR', {
                    minimumFractionDigits: 0,
                    maximumFractionDigits: 2
                }) + ' ₺';
            }
        }
    };

    // AJAX: Görev Tamamlandı Durumu Güncelleme
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-gorev]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-gorev');
        btn.disabled = true;

        try {
            const res = await fetch(`/Gorev/TamamlandiGuncelle?id=${encodeURIComponent(id)}`, {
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
                if (typeof data.bekleyenSayisi === 'number') {
                    window.mizanUpdateSummary(data.bekleyenSayisi, undefined);
                }
            }
        } catch (err) {
            console.error('Görev güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // AJAX: Kategori Aktif/Pasif Durumu Güncelleme (Admin)
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-kategori]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-kategori');
        btn.disabled = true;

        try {
            const res = await fetch(`/Kategori/DurumGuncelle?id=${encodeURIComponent(id)}`, {
                method: 'POST'
            });
            const data = await res.json();

            if (data.success) {
                const aktif = data.durum === 1;
                btn.textContent = aktif ? 'Aktif' : 'Pasif';
                btn.className = aktif ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
            }
        } catch (err) {
            console.error('Kategori durumu güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // AJAX: Kullanıcı Aktif/Pasif Durumu Güncelleme (Admin)
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-kullanici]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-kullanici');
        btn.disabled = true;

        try {
            const res = await fetch(`/Account/DurumGuncelle?id=${encodeURIComponent(id)}`, {
                method: 'POST'
            });
            const data = await res.json();

            if (data.success) {
                const aktif = data.durum === 1;
                btn.textContent = aktif ? 'Aktif' : 'Pasif';
                btn.className = aktif ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
            } else if (data.message) {
                alert(data.message);
            }
        } catch (err) {
            console.error('Kullanıcı durumu güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // AJAX: Not Sabitleme
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-pin]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-pin');
        btn.disabled = true;

        try {
            const res = await fetch(`/Not/SabitleDegistir?id=${encodeURIComponent(id)}`, {
                method: 'POST'
            });
            const data = await res.json();

            if (data.success) {
                btn.textContent = data.sabitlendiMi ? 'Sabitlendi' : 'Sabitle';
                btn.classList.toggle('badge-amber', data.sabitlendiMi);
            }
        } catch (err) {
            console.error('Sabitleme güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // Fiş Önizleme Modalı
    const receiptModal = document.getElementById('receiptModal');
    const receiptModalImg = document.getElementById('receiptModalImg');
    const receiptModalTitle = document.getElementById('receiptModalTitle');

    document.addEventListener('click', (e) => {
        const trigger = e.target.closest('[data-preview-receipt]');
        if (trigger && receiptModal && receiptModalImg) {
            receiptModalImg.src = trigger.getAttribute('data-preview-receipt');
            if (receiptModalTitle) {
                receiptModalTitle.textContent = trigger.getAttribute('data-preview-title') || 'Fiş Görseli';
            }
            receiptModal.classList.add('open');
        }
    });

    if (receiptModal) {
        receiptModal.addEventListener('click', (e) => {
            if (e.target === receiptModal || e.target.closest('[data-close-modal]')) {
                receiptModal.classList.remove('open');
            }
        });
    }

    // ==================== SPOTLIGHT ASİSTAN ====================
    const spotlightForm = document.getElementById('spotlightForm');
    const spotlightInput = document.getElementById('spotlightInput');
    const spotlightPopover = document.getElementById('spotlightPopover');
    const spotlightReplyText = document.getElementById('spotlightReplyText');
    const spotlightPills = document.getElementById('spotlightPills');
    const spotlightClose = document.getElementById('spotlightClose');

    if (spotlightClose && spotlightPopover) {
        spotlightClose.addEventListener('click', () => {
            spotlightPopover.classList.remove('visible');
        });
    }

    if (spotlightForm && spotlightInput) {
        spotlightForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const mesaj = spotlightInput.value.trim();
            if (!mesaj) return;

            const submitBtn = spotlightForm.querySelector('button[type="submit"]');
            if (submitBtn) submitBtn.disabled = true;

            try {
                const res = await fetch('/Ajanda/AsistanaSor', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ mesaj })
                });
                const data = await res.json();

                if (data.success && spotlightPopover && spotlightReplyText && spotlightPills) {
                    spotlightReplyText.textContent = data.yanitMetni;
                    spotlightPills.innerHTML = '';

                    (data.onerilenHarcamalar || []).forEach(h => {
                        const pill = document.createElement('button');
                        pill.type = 'button';
                        pill.className = 'spotlight-pill-btn';
                        const tutarText = Number(h.tutar).toLocaleString('tr-TR', {
                            minimumFractionDigits: 0,
                            maximumFractionDigits: 2
                        });
                        const gelirMi = h.islemTuru === 'Gelir';
                        pill.textContent = gelirMi
                            ? `+ ${h.baslik} (+${tutarText} ₺) Gelir Kaydet`
                            : `+ ${h.baslik} (${tutarText} ₺) Kaydet`;
                        if (gelirMi) pill.style.borderColor = 'rgba(52, 211, 153, 0.4)';
                        pill.addEventListener('click', async () => {
                            if (pill.classList.contains('saved')) return;
                            pill.disabled = true;
                            const saveRes = await fetch('/Ajanda/HizliHarcamaKaydet', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json' },
                                body: JSON.stringify(h)
                            });
                            const saveData = await saveRes.json();
                            if (saveData.success) {
                                pill.classList.add('saved');
                                pill.textContent = `✓ ${saveData.baslik} (${tutarText} ₺) Eklendi`;
                                if (typeof saveData.netBakiye === 'number') {
                                    window.mizanUpdateSummary(undefined, saveData.netBakiye);
                                }
                                appendExpenseToTodayList(saveData);
                            } else {
                                pill.disabled = false;
                            }
                        });
                        spotlightPills.appendChild(pill);
                    });

                    (data.onerilenGorevler || []).forEach(g => {
                        const pill = document.createElement('button');
                        pill.type = 'button';
                        pill.className = 'spotlight-pill-btn';
                        pill.textContent = `+ ${g.baslik} Kaydet`;
                        pill.addEventListener('click', async () => {
                            if (pill.classList.contains('saved')) return;
                            pill.disabled = true;
                            const saveRes = await fetch('/Ajanda/HizliGorevKaydet', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json' },
                                body: JSON.stringify(g)
                            });
                            const saveData = await saveRes.json();
                            if (saveData.success) {
                                pill.classList.add('saved');
                                pill.textContent = `✓ ${saveData.baslik} Eklendi`;
                                window.mizanUpdateSummary(saveData.bekleyenSayisi, undefined);
                                appendTaskToTodayList(saveData);
                            } else {
                                pill.disabled = false;
                            }
                        });
                        spotlightPills.appendChild(pill);
                    });

                    spotlightPopover.classList.add('visible');
                    spotlightInput.value = '';
                }
            } catch (err) {
                console.error('Asistan yanıtı alınamadı:', err);
            } finally {
                if (submitBtn) submitBtn.disabled = false;
            }
        });
    }

    function appendTaskToTodayList(item) {
        const list = document.getElementById('todayTasksList');
        if (!list) return;
        const empty = list.querySelector('.empty-state');
        if (empty) empty.remove();

        const row = document.createElement('div');
        row.className = 'mizan-list-item';
        row.setAttribute('data-gorev-row', item.id);
        row.innerHTML = `
            <div style="display:flex;align-items:center;gap:12px;min-width:0;">
                <button type="button" class="task-check-btn" data-toggle-gorev="${item.id}" aria-label="Tamamla">✓</button>
                <span class="task-title">${escapeHtml(item.baslik)}</span>
            </div>
            <div style="display:flex;align-items:center;gap:8px;flex-shrink:0;">
                <span class="mizan-badge">${escapeHtml(item.sonTarih || 'Bugün')}</span>
            </div>`;
        list.prepend(row);
    }

    function appendExpenseToTodayList(item) {
        const list = document.getElementById('todayExpensesList');
        if (!list) return;
        const empty = list.querySelector('.empty-state');
        if (empty) empty.remove();

        const tutarText = Number(item.tutar).toLocaleString('tr-TR', {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });

        const row = document.createElement('div');
        row.className = 'mizan-list-item';
        row.innerHTML = `
            <div style="display:flex;align-items:center;gap:10px;min-width:0;">
                <span>${escapeHtml(item.baslik)}</span>
                <span class="mizan-badge badge-muted">${escapeHtml(item.kategoriAdi)}</span>
            </div>
            <div style="display:flex;align-items:center;gap:12px;flex-shrink:0;">
                <span style="color:var(--text-muted);font-size:12.5px;">${escapeHtml(item.tarih)}</span>
                <strong style="font-weight:500;">${tutarText} ₺</strong>
            </div>`;
        list.prepend(row);
    }

    function escapeHtml(str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }
})();


// ==================== V2 ÖZELLİKLERİ ====================
(function () {
    'use strict';

    // 1. Sol menü özet odak dakikası güncelleme
    window.mizanUpdateFocusSummary = function (dakika) {
        if (typeof dakika === 'number') {
            const el = document.getElementById('summaryFocusMinutes');
            if (el) el.textContent = `${dakika} dk`;
        }
    };

    // 2. AJAX: Bugünün Alışkanlık Hapları & 14 Günlük Matris
    document.addEventListener('click', async (e) => {
        const pill = e.target.closest('[data-toggle-habit-today]');
        if (pill) {
            const id = pill.getAttribute('data-toggle-habit-today');
            pill.disabled = true;
            try {
                const res = await fetch(`/Aliskanlik/BugunToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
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
                const res = await fetch(`/Aliskanlik/GunToggle?id=${encodeURIComponent(id)}&tarih=${encodeURIComponent(tarih)}`, { method: 'POST' });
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

    // 3. AJAX: Not Kapak Kaldırma ve Ek Görsel Silme
    document.addEventListener('click', async (e) => {
        const removeCover = e.target.closest('[data-remove-note-cover]');
        if (removeCover) {
            const id = removeCover.getAttribute('data-remove-note-cover');
            if (!confirm('Kapak görselini kaldırmak istiyor musunuz?')) return;
            const res = await fetch(`/Not/KapakKaldir?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                const wrap = removeCover.closest('.note-cover-wrap');
                if (wrap) wrap.remove();
            }
            return;
        }

        const delImg = e.target.closest('[data-delete-note-img]');
        if (delImg) {
            const id = delImg.getAttribute('data-delete-note-img');
            if (!confirm('Bu görseli silmek istiyor musunuz?')) return;
            const res = await fetch(`/Not/GorselSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                const item = delImg.closest('.note-gallery-item');
                if (item) item.remove();
            }
        }
    });

    // 4. KALICI ODAK ZAMANLAYICI (localStorage destekli)
    const STORAGE_KEY = 'mizan_focus_timer_v2';
    const focusToggleBtn = document.getElementById('focusToggleBtn');
    const focusPanel = document.getElementById('focusPanel');
    const focusPanelClose = document.getElementById('focusPanelClose');
    const focusClockText = document.getElementById('focusClockText');
    const focusBigDisplay = document.getElementById('focusBigDisplay');
    const focusStatusDot = document.getElementById('focusStatusDot');
    const focusStartPauseBtn = document.getElementById('focusStartPauseBtn');
    const focusResetBtn = document.getElementById('focusResetBtn');
    const focusFinishSaveBtn = document.getElementById('focusFinishSaveBtn');
    const focusFeedback = document.getElementById('focusFeedback');
    const focusLinkedTask = document.getElementById('focusLinkedTask');
    const focusLinkedTaskTitle = document.getElementById('focusLinkedTaskTitle');
    const focusClearTask = document.getElementById('focusClearTask');
    const focusPomodoroSub = document.getElementById('focusPomodoroSub');
    const focusCustomSub = document.getElementById('focusCustomSub');
    const focusCustomMinutes = document.getElementById('focusCustomMinutes');
    const focusApplyCustom = document.getElementById('focusApplyCustom');

    if (focusToggleBtn && focusPanel) {
        let state = loadTimerState();
        let intervalId = null;

        function defaultTimerState() {
            return {
                mode: 'Pomodoro', // Pomodoro | GeriSayim | Kronometre
                targetSeconds: 25 * 60,
                elapsedSeconds: 0,
                running: false,
                startedAt: null,
                sessionStartIso: null,
                gorevId: null,
                gorevBaslik: null
            };
        }

        function loadTimerState() {
            try {
                const raw = localStorage.getItem(STORAGE_KEY);
                if (!raw) return defaultTimerState();
                return Object.assign(defaultTimerState(), JSON.parse(raw));
            } catch {
                return defaultTimerState();
            }
        }

        function saveTimerState() {
            try {
                localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
            } catch { /* ignore */ }
        }

        function currentElapsedSeconds() {
            if (!state.running || !state.startedAt) return state.elapsedSeconds;
            const delta = Math.floor((Date.now() - state.startedAt) / 1000);
            return state.elapsedSeconds + Math.max(0, delta);
        }

        function formatMMSS(totalSec) {
            const safe = Math.max(0, Math.floor(totalSec));
            const m = Math.floor(safe / 60);
            const s = safe % 60;
            return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
        }

        function renderTimer() {
            const elapsed = currentElapsedSeconds();
            let displaySec = elapsed;

            if (state.mode !== 'Kronometre') {
                displaySec = Math.max(0, state.targetSeconds - elapsed);
                if (state.running && displaySec === 0) {
                    handleTimerAutoComplete();
                    return;
                }
            }

            const formatted = formatMMSS(displaySec);
            if (focusClockText) focusClockText.textContent = formatted;
            if (focusBigDisplay) focusBigDisplay.textContent = formatted;
            if (focusStatusDot) focusStatusDot.classList.toggle('running', state.running);
            if (focusStartPauseBtn) focusStartPauseBtn.textContent = state.running ? 'Duraklat' : 'Başlat';

            document.querySelectorAll('[data-focus-mode]').forEach(tab => {
                tab.classList.toggle('active', tab.getAttribute('data-focus-mode') === state.mode);
            });

            if (focusPomodoroSub) focusPomodoroSub.style.display = state.mode === 'Pomodoro' ? 'flex' : 'none';
            if (focusCustomSub) focusCustomSub.style.display = state.mode === 'GeriSayim' ? 'flex' : 'none';

            if (focusLinkedTask && focusLinkedTaskTitle) {
                if (state.gorevBaslik) {
                    focusLinkedTaskTitle.textContent = `🎯 ${state.gorevBaslik}`;
                    focusLinkedTask.style.display = 'flex';
                } else {
                    focusLinkedTask.style.display = 'none';
                }
            }
        }

        async function persistFocusSession(minutes) {
            const sureDakika = Math.max(1, Math.round(minutes));
            const bitis = new Date().toISOString();
            const baslangic = state.sessionStartIso || new Date(Date.now() - sureDakika * 60000).toISOString();

            try {
                const res = await fetch('/Odak/OturumKaydet', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({
                        mod: state.mode,
                        sureDakika: sureDakika,
                        baslangicZamani: baslangic,
                        bitisZamani: bitis,
                        gorevId: state.gorevId
                    })
                });
                const data = await res.json();
                if (data.success) {
                    if (focusFeedback) focusFeedback.textContent = `✓ ${data.sureDakika} dk odak oturumu kaydedildi.`;
                    if (typeof data.bugunkuOdakDakika === 'number') {
                        window.mizanUpdateFocusSummary(data.bugunkuOdakDakika);
                    }
                }
            } catch (err) {
                console.error('Odak oturumu kaydedilemedi:', err);
            }
        }

        async function handleTimerAutoComplete() {
            const totalMinutes = Math.max(1, Math.round(state.targetSeconds / 60));
            state.running = false;
            state.startedAt = null;
            state.elapsedSeconds = 0;
            saveTimerState();
            renderTimer();
            await persistFocusSession(totalMinutes);
            state.sessionStartIso = null;
            saveTimerState();
        }

        function startTimer() {
            if (state.running) return;
            state.running = true;
            state.startedAt = Date.now();
            if (!state.sessionStartIso) state.sessionStartIso = new Date().toISOString();
            if (focusFeedback) focusFeedback.textContent = '';
            saveTimerState();
            renderTimer();
        }

        function pauseTimer() {
            if (!state.running) return;
            state.elapsedSeconds = currentElapsedSeconds();
            state.running = false;
            state.startedAt = null;
            saveTimerState();
            renderTimer();
        }

        function resetTimer() {
            state.running = false;
            state.startedAt = null;
            state.elapsedSeconds = 0;
            state.sessionStartIso = null;
            if (focusFeedback) focusFeedback.textContent = '';
            saveTimerState();
            renderTimer();
        }

        window.mizanStartFocusForTask = function (gorevId, gorevBaslik, minutes) {
            state.mode = 'Pomodoro';
            state.targetSeconds = (minutes || 25) * 60;
            state.elapsedSeconds = 0;
            state.gorevId = gorevId ? Number(gorevId) : null;
            state.gorevBaslik = gorevBaslik || null;
            state.running = true;
            state.startedAt = Date.now();
            state.sessionStartIso = new Date().toISOString();
            saveTimerState();
            renderTimer();
            focusPanel.classList.add('open');
        };

        focusToggleBtn.addEventListener('click', () => {
            focusPanel.classList.toggle('open');
        });

        if (focusPanelClose) {
            focusPanelClose.addEventListener('click', () => focusPanel.classList.remove('open'));
        }

        if (focusStartPauseBtn) {
            focusStartPauseBtn.addEventListener('click', () => {
                if (state.running) pauseTimer();
                else startTimer();
            });
        }

        if (focusResetBtn) {
            focusResetBtn.addEventListener('click', resetTimer);
        }

        if (focusFinishSaveBtn) {
            focusFinishSaveBtn.addEventListener('click', async () => {
                const elapsed = currentElapsedSeconds();
                const mins = Math.max(1, Math.round(elapsed / 60));
                pauseTimer();
                await persistFocusSession(mins);
                resetTimer();
            });
        }

        if (focusClearTask) {
            focusClearTask.addEventListener('click', () => {
                state.gorevId = null;
                state.gorevBaslik = null;
                saveTimerState();
                renderTimer();
            });
        }

        document.querySelectorAll('[data-focus-mode]').forEach(tab => {
            tab.addEventListener('click', () => {
                state.mode = tab.getAttribute('data-focus-mode');
                state.running = false;
                state.startedAt = null;
                state.elapsedSeconds = 0;
                state.sessionStartIso = null;
                if (state.mode === 'Pomodoro') state.targetSeconds = 25 * 60;
                if (state.mode === 'GeriSayim') state.targetSeconds = (Number(focusCustomMinutes?.value) || 15) * 60;
                saveTimerState();
                renderTimer();
            });
        });

        document.querySelectorAll('[data-pomo-preset]').forEach(btn => {
            btn.addEventListener('click', () => {
                const mins = Number(btn.getAttribute('data-pomo-preset')) || 25;
                state.mode = 'Pomodoro';
                state.targetSeconds = mins * 60;
                resetTimer();
            });
        });

        if (focusApplyCustom && focusCustomMinutes) {
            focusApplyCustom.addEventListener('click', () => {
                const mins = Math.max(1, Math.min(180, Number(focusCustomMinutes.value) || 15));
                state.mode = 'GeriSayim';
                state.targetSeconds = mins * 60;
                resetTimer();
            });
        }

        // Görev satırındaki ▶ butonundan odak başlat
        document.addEventListener('click', (e) => {
            const playBtn = e.target.closest('[data-start-focus-task]');
            if (!playBtn) return;
            const gorevId = playBtn.getAttribute('data-start-focus-task');
            const gorevBaslik = playBtn.getAttribute('data-task-title');
            window.mizanStartFocusForTask(gorevId, gorevBaslik, 25);
        });

        renderTimer();
        intervalId = setInterval(renderTimer, 1000);
    }

    // 5. CTRL + K HIZLI KOMUT PENCERESİ
    const cmdModal = document.getElementById('cmdPaletteModal');
    const cmdInput = document.getElementById('cmdInput');
    const cmdResults = document.getElementById('cmdResults');
    const sidebarSearchTrigger = document.getElementById('sidebarSearchTrigger');

    if (cmdModal && cmdInput && cmdResults) {
        let flatItems = [];
        let selectedIndex = 0;
        let searchTimer = null;

        const quickActions = [
            { label: 'Gelen Kutusuna Hızlı At', meta: 'Inbox', action: () => {
                closeCmd();
                const metin = prompt('Gelen kutusuna hızlıca ne bırakmak istersin?');
                if (metin && metin.trim()) {
                    fetch('/Inbox/HizliEkle', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json' },
                        body: JSON.stringify({ icerik: metin.trim() })
                    }).then(r => r.json()).then(d => {
                        if (d.success && window.mizanUpdateInboxBadge) window.mizanUpdateInboxBadge(d.bekleyenSayisi);
                    });
                }
            }},
            { label: 'Yeni Not Oluştur', meta: 'Eylem', action: () => window.location.href = '/Not/Olustur' },
            { label: 'Yeni Görev Ekle', meta: 'Eylem', action: () => window.location.href = '/Gorev/Olustur' },
            { label: 'Yeni Gelir / Gider Ekle', meta: 'Finans', action: () => window.location.href = '/Harcama/Olustur' },
            { label: '25 dk Odak Başlat', meta: 'Zamanlayıcı', action: () => { closeCmd(); window.mizanStartFocusForTask(null, '25 dk Derin Odak', 25); } },
            { label: 'Takvime Git', meta: 'Sayfa', action: () => window.location.href = '/Takvim/Index' },
            { label: 'Haftalık Özete Git', meta: 'Sayfa', action: () => window.location.href = '/Rapor/Index' }
        ];

        function openCmd() {
            cmdModal.classList.add('open');
            cmdInput.value = '';
            renderCmdList('', null);
            setTimeout(() => cmdInput.focus(), 20);
        }

        function closeCmd() {
            cmdModal.classList.remove('open');
        }

        function renderCmdList(query, serverData) {
            cmdResults.innerHTML = '';
            flatItems = [];
            selectedIndex = 0;

            const q = (query || '').trim().toLowerCase();

            if (serverData) {
                const groups = [
                    { title: 'Notlar', items: serverData.notlar || [] },
                    { title: 'Görevler', items: serverData.gorevler || [] },
                    { title: 'Harcamalar', items: serverData.harcamalar || [] }
                ];

                groups.forEach(g => {
                    if (g.items.length === 0) return;
                    const header = document.createElement('div');
                    header.className = 'cmd-group-title';
                    header.textContent = g.title;
                    cmdResults.appendChild(header);

                    g.items.forEach(item => {
                        addCmdRow(item.baslik, item.altBilgi, () => window.location.href = item.url);
                    });
                });
            }

            const filteredActions = quickActions.filter(a => !q || a.label.toLowerCase().includes(q));
            if (filteredActions.length > 0) {
                const header = document.createElement('div');
                header.className = 'cmd-group-title';
                header.textContent = 'Hızlı Eylemler';
                cmdResults.appendChild(header);

                filteredActions.forEach(a => addCmdRow(a.label, a.meta, a.action));
            }

            if (flatItems.length === 0) {
                const empty = document.createElement('div');
                empty.className = 'empty-state';
                empty.style.padding = '22px';
                empty.textContent = 'Sonuç bulunamadı.';
                cmdResults.appendChild(empty);
            } else {
                highlightSelected();
            }
        }

        function addCmdRow(label, meta, onSelect) {
            const idx = flatItems.length;
            const row = document.createElement('div');
            row.className = 'cmd-item';
            row.innerHTML = `<span>${escapeHtmlV2(label)}</span><span class="cmd-item-meta">${escapeHtmlV2(meta)}</span>`;
            row.addEventListener('mouseenter', () => {
                selectedIndex = idx;
                highlightSelected();
            });
            row.addEventListener('click', onSelect);
            cmdResults.appendChild(row);
            flatItems.push({ el: row, onSelect });
        }

        function highlightSelected() {
            flatItems.forEach((item, i) => {
                item.el.classList.toggle('selected', i === selectedIndex);
            });
            if (flatItems[selectedIndex]) {
                flatItems[selectedIndex].el.scrollIntoView({ block: 'nearest' });
            }
        }

        document.addEventListener('keydown', (e) => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                if (cmdModal.classList.contains('open')) closeCmd();
                else openCmd();
            } else if (e.key === 'Escape' && cmdModal.classList.contains('open')) {
                closeCmd();
            }
        });

        if (sidebarSearchTrigger) {
            sidebarSearchTrigger.addEventListener('click', openCmd);
        }

        cmdModal.addEventListener('click', (e) => {
            if (e.target === cmdModal) closeCmd();
        });

        cmdInput.addEventListener('keydown', (e) => {
            if (e.key === 'ArrowDown') {
                e.preventDefault();
                if (flatItems.length > 0) {
                    selectedIndex = (selectedIndex + 1) % flatItems.length;
                    highlightSelected();
                }
            } else if (e.key === 'ArrowUp') {
                e.preventDefault();
                if (flatItems.length > 0) {
                    selectedIndex = (selectedIndex - 1 + flatItems.length) % flatItems.length;
                    highlightSelected();
                }
            } else if (e.key === 'Enter') {
                e.preventDefault();
                if (flatItems[selectedIndex]) flatItems[selectedIndex].onSelect();
            }
        });

        cmdInput.addEventListener('input', () => {
            const q = cmdInput.value.trim();
            clearTimeout(searchTimer);
            if (!q) {
                renderCmdList('', null);
                return;
            }
            searchTimer = setTimeout(async () => {
                try {
                    const res = await fetch(`/Ajanda/HizliAra?q=${encodeURIComponent(q)}`);
                    const data = await res.json();
                    renderCmdList(q, data);
                } catch {
                    renderCmdList(q, null);
                }
            }, 180);
        });
    }

    // 6. TAKVİM GÜN DETAY ÇEKMECESİ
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
            const res = await fetch(`/Takvim/GunDetay?tarih=${encodeURIComponent(tarihIso)}`);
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
                        <span style="color:var(--accent-amber);font-weight:500;">★ ${escapeHtmlV2(o.baslik)}</span>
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
                        <span style="font-size:13.5px;">↻ ${escapeHtmlV2(t.baslik)}</span>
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
                        <a href="/Gorev/Duzenle/${g.id}" class="${g.tamamlandiMi ? 'task-title completed' : ''}" style="font-size:13.5px;">${escapeHtmlV2(g.baslik)}</a>
                        <span class="mizan-badge badge-muted">${escapeHtmlV2(g.oncelik)}</span>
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
                        <a href="/Harcama/Duzenle/${h.id}" style="font-size:13.5px;">${escapeHtmlV2(h.ikon || '🏷️')} ${escapeHtmlV2(h.baslik)}</a>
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
                        <a href="/Not/Duzenle/${n.id}" style="font-size:13.5px;">${escapeHtmlV2(n.baslik)}</a>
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
        if (cell) {
            loadCalendarDay(cell.getAttribute('data-cal-date'));
        }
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

            const res = await fetch('/Takvim/HizliGorevEkle', {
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
                if (typeof data.bekleyenSayisi === 'number') {
                    window.mizanUpdateSummary(data.bekleyenSayisi, undefined);
                }
                await loadCalendarDay(tarih);
            }
        });
    }

    function escapeHtmlV2(str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }
})();


// ==================== V3 ÖZELLİKLERİ ====================
(function () {
    'use strict';

    window.mizanUpdateInboxBadge = function (count) {
        const badge = document.getElementById('sidebarInboxBadge');
        if (!badge) return;
        badge.textContent = String(count);
        badge.style.display = count > 0 ? 'inline-flex' : 'none';
    };

    // 1. Gelir / Gider Kategori Dinamik Filtreleme (Olustur / Duzenle)
    const turSelect = document.getElementById('finansIslemTuruSelect');
    const katSelect = document.getElementById('finansKategoriSelect');
    if (turSelect && katSelect) {
        function filterFinansCategories() {
            const seciliTur = turSelect.value; // "Gelir" | "Gider"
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

    // 2. Tekrar Eden İşlem Aktif/Pasif AJAX Toggle
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-tekrar]');
        if (!btn) return;
        const id = btn.getAttribute('data-toggle-tekrar');
        btn.disabled = true;
        try {
            const res = await fetch(`/Harcama/TekrarAktifToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                btn.textContent = data.aktifMi ? 'Aktif' : 'Pasif';
                btn.className = data.aktifMi ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
            }
        } finally {
            btn.disabled = false;
        }
    });

    // 3. Kumbara / Finans Hedefi "+ Para Ekle" AJAX
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-hedef-para-ekle]');
        if (!btn) return;
        const id = Number(btn.getAttribute('data-hedef-para-ekle'));
        const input = document.querySelector(`[data-hedef-input="${id}"]`);
        const tutar = Number(input?.value);
        if (!tutar || tutar <= 0) return;

        btn.disabled = true;
        try {
            const res = await fetch('/Harcama/HedefParaEkle', {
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
                    if (tEl) tEl.textContent = `${bText} / ${hText} ₺`;
                    if (yEl) yEl.textContent = `%${data.yuzde}`;
                    if (bar) bar.style.width = `${data.yuzde}%`;
                }
                if (input) input.value = '';
            }
        } finally {
            btn.disabled = false;
        }
    });

    // 4. GELEN KUTUSU (INBOX) AJAX
    const inboxForm = document.getElementById('inboxQuickForm');
    const inboxInput = document.getElementById('inboxQuickInput');
    const inboxList = document.getElementById('inboxList');

    if (inboxForm && inboxInput && inboxList) {
        inboxForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const icerik = inboxInput.value.trim();
            if (!icerik) return;

            const res = await fetch('/Inbox/HizliEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ icerik })
            });
            const data = await res.json();
            if (data.success) {
                const empty = inboxList.querySelector('.empty-state');
                if (empty) empty.remove();

                const row = document.createElement('div');
                row.className = 'mizan-list-item';
                row.setAttribute('data-inbox-row', data.id);
                row.innerHTML = `
                    <div style="min-width:0;flex:1;">
                        <div style="font-size:14.5px;color:var(--text-primary);">${escapeHtmlV3(data.icerik)}</div>
                        <div style="font-size:12px;color:var(--text-muted);margin-top:2px;">${escapeHtmlV3(data.tarih)}</div>
                    </div>
                    <div style="display:flex;align-items:center;gap:6px;flex-shrink:0;flex-wrap:wrap;">
                        <button type="button" class="btn-mizan btn-mizan-secondary btn-sm" data-inbox-to-task="${data.id}">Göreve Çevir</button>
                        <button type="button" class="btn-mizan btn-mizan-secondary btn-sm" data-inbox-to-note="${data.id}">Nota Çevir</button>
                        <button type="button" class="btn-mizan btn-mizan-ghost btn-sm" style="color:var(--accent-danger);" data-inbox-delete="${data.id}">Sil</button>
                    </div>`;
                inboxList.prepend(row);
                inboxInput.value = '';
                window.mizanUpdateInboxBadge(data.bekleyenSayisi);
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
            const res = await fetch(endpoint, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                const row = trigger.closest('[data-inbox-row]');
                if (row) row.remove();
                window.mizanUpdateInboxBadge(data.bekleyenSayisi);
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

    // 5. GÜNÜ KAPAT MODALI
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

                const res = await fetch('/Ajanda/GunuKapat', {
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

    // 6. ÖNEMLİ GÜN / GERİ SAYIM MODALI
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

                const res = await fetch('/Ajanda/OnemliGunEkle', {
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
                        <span>${escapeHtmlV3(data.baslik)}</span>
                        <span style="color:var(--text-muted);">·</span>
                        <strong style="color:var(--accent-amber);font-weight:500;">${kalanMetin}</strong>
                        <button type="button" class="countdown-del" data-delete-countdown="${data.id}" title="Kaldır">✕</button>`;
                    countdownStrip.insertBefore(pill, openCountdownBtn);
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
        const res = await fetch(`/Ajanda/OnemliGunSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
        const data = await res.json();
        if (data.success) {
            const pill = del.closest('[data-countdown-id]');
            if (pill) pill.remove();
        }
    });

    function escapeHtmlV3(str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }
})();


// ==================== V4 ÖZELLİKLERİ ====================
(function () {
    'use strict';

    // 1. GÜNDÜZ / GECE TEMA GEÇİŞİ (Koyu Titanyum <-> Sıcak Kağıt)
    const themeToggleBtn = document.getElementById('themeToggleBtn');
    const themeToggleIcon = document.getElementById('themeToggleIcon');

    function syncThemeIcon() {
        const isLight = document.documentElement.getAttribute('data-theme') === 'light';
        if (themeToggleIcon) themeToggleIcon.textContent = isLight ? '🌙' : '☀️';
    }

    if (themeToggleBtn) {
        syncThemeIcon();
        themeToggleBtn.addEventListener('click', () => {
            const isLight = document.documentElement.getAttribute('data-theme') === 'light';
            if (isLight) {
                document.documentElement.removeAttribute('data-theme');
                localStorage.setItem('mizan_theme', 'dark');
            } else {
                document.documentElement.setAttribute('data-theme', 'light');
                localStorage.setItem('mizan_theme', 'light');
            }
            syncThemeIcon();
            if (window.mizanRenderDonutChart) window.mizanRenderDonutChart();
        });
    }

    // 2. UYGULAMA İÇİ BİLDİRİM ZİLİ + TARAYICI BİLDİRİMİ
    const notifToggleBtn = document.getElementById('notifToggleBtn');
    const notifPanel = document.getElementById('notifPanel');
    const notifBadge = document.getElementById('notifBadge');
    const notifList = document.getElementById('notifList');
    const notifMarkAllBtn = document.getElementById('notifMarkAllBtn');
    const notifEnableBrowserBtn = document.getElementById('notifEnableBrowserBtn');
    let lastUnreadCount = null;

    function showDesktopNotif(title, body) {
        if ('Notification' in window && Notification.permission === 'granted') {
            try { new Notification(title, { body }); } catch { /* ignore */ }
        }
    }

    async function fetchNotifications() {
        if (!notifBadge || !notifList) return;
        try {
            const res = await fetch('/Bildirim/SonBildirimler');
            if (!res.ok) return;
            const data = await res.json();
            if (!data.success) return;

            const count = data.okunmamisSayisi || 0;
            notifBadge.textContent = String(count);
            notifBadge.style.display = count > 0 ? 'inline-flex' : 'none';

            if (lastUnreadCount !== null && count > lastUnreadCount && data.bildirimler && data.bildirimler.length > 0) {
                const newest = data.bildirimler[0];
                showDesktopNotif(newest.baslik, newest.mesaj);
            }
            lastUnreadCount = count;

            if (!data.bildirimler || data.bildirimler.length === 0) {
                notifList.innerHTML = '<div class="empty-state" style="padding:18px;">Henüz bildirim yok.</div>';
                return;
            }

            notifList.innerHTML = '';
            data.bildirimler.forEach(b => {
                const item = document.createElement('a');
                item.href = b.ilgiliUrl || '/Ajanda/Index';
                item.className = `notif-item ${b.okunduMu ? '' : 'unread'}`;
                item.innerHTML = `
                    <div style="display:flex;justify-content:space-between;gap:8px;font-size:12.5px;font-weight:500;color:var(--text-primary);">
                        <span>${escapeHtmlV4(b.baslik)}</span>
                        <span style="font-size:11px;color:var(--text-muted);white-space:nowrap;">${escapeHtmlV4(b.tarih)}</span>
                    </div>
                    <div style="font-size:12px;color:var(--text-secondary);margin-top:3px;">${escapeHtmlV4(b.mesaj)}</div>`;
                item.addEventListener('click', () => {
                    if (!b.okunduMu) {
                        fetch(`/Bildirim/OkunduYap?id=${b.id}`, { method: 'POST' });
                    }
                });
                notifList.appendChild(item);
            });
        } catch { /* ignore */ }
    }

    if (notifToggleBtn && notifPanel) {
        notifToggleBtn.addEventListener('click', () => {
            notifPanel.classList.toggle('open');
            if (notifPanel.classList.contains('open')) fetchNotifications();
        });

        if (notifMarkAllBtn) {
            notifMarkAllBtn.addEventListener('click', async () => {
                await fetch('/Bildirim/TumunuOkunduYap', { method: 'POST' });
                await fetchNotifications();
            });
        }

        if (notifEnableBrowserBtn) {
            notifEnableBrowserBtn.addEventListener('click', async () => {
                if (!('Notification' in window)) {
                    alert('Tarayıcınız masaüstü bildirimlerini desteklemiyor.');
                    return;
                }
                const perm = await Notification.requestPermission();
                if (perm === 'granted') {
                    notifEnableBrowserBtn.textContent = '✓ İzin Açık';
                    showDesktopNotif('Mizan Bildirimleri Aktif', 'Hatırlatma ve odak uyarıları masaüstüne düşecek.');
                }
            });
        }

        fetchNotifications();
        setInterval(fetchNotifications, 60000);
    }

    // 3. ZEN TAM EKRAN ODAK MODU & WEB AUDIO API (ORTAM SESİ + ZİL)
    const openZenModeBtn = document.getElementById('openZenModeBtn');
    const closeZenModeBtn = document.getElementById('closeZenModeBtn');
    const zenOverlay = document.getElementById('zenFocusOverlay');
    const zenBigClock = document.getElementById('zenBigClock');
    const zenTaskTitle = document.getElementById('zenTaskTitle');
    const zenStartPauseBtn = document.getElementById('zenStartPauseBtn');
    const zenFinishBtn = document.getElementById('zenFinishBtn');
    const zenAmbientBtn = document.getElementById('zenAmbientBtn');

    let audioCtx = null;
    let ambientNode = null;
    let ambientGain = null;
    let ambientPlaying = false;

    function toggleAmbientNoise() {
        if (ambientPlaying) {
            try { ambientNode?.stop(); } catch { }
            ambientNode = null;
            ambientPlaying = false;
            if (zenAmbientBtn) zenAmbientBtn.textContent = '🌧️ Ortam Sesi: Kapalı';
            return;
        }

        try {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            if (!audioCtx) audioCtx = new Ctx();
            if (audioCtx.state === 'suspended') audioCtx.resume();

            const bufferSize = 2 * audioCtx.sampleRate;
            const noiseBuffer = audioCtx.createBuffer(1, bufferSize, audioCtx.sampleRate);
            const output = noiseBuffer.getChannelData(0);
            let lastOut = 0.0;
            for (let i = 0; i < bufferSize; i++) {
                const white = Math.random() * 2 - 1;
                // Yumuşak yağmur / kahverengi gürültü filtresi
                output[i] = (lastOut + (0.02 * white)) / 1.02;
                lastOut = output[i];
                output[i] *= 1.8;
            }

            const src = audioCtx.createBufferSource();
            src.buffer = noiseBuffer;
            src.loop = true;

            const filter = audioCtx.createBiquadFilter();
            filter.type = 'lowpass';
            filter.frequency.value = 650;

            const gain = audioCtx.createGain();
            gain.gain.value = 0.14;

            src.connect(filter);
            filter.connect(gain);
            gain.connect(audioCtx.destination);
            src.start(0);

            ambientNode = src;
            ambientGain = gain;
            ambientPlaying = true;
            if (zenAmbientBtn) zenAmbientBtn.textContent = '🌧️ Ortam Sesi: Açık';
        } catch (err) {
            console.error('Ortam sesi başlatılamadı:', err);
        }
    }

    window.mizanPlayGentleChime = function () {
        try {
            const Ctx = window.AudioContext || window.webkitAudioContext;
            const ctx = audioCtx || new Ctx();
            if (ctx.state === 'suspended') ctx.resume();

            const now = ctx.currentTime;
            [523.25, 659.25, 783.99].forEach((freq, idx) => {
                const osc = ctx.createOscillator();
                const gain = ctx.createGain();
                osc.type = 'sine';
                osc.frequency.setValueAtTime(freq, now + idx * 0.18);
                gain.gain.setValueAtTime(0.001, now + idx * 0.18);
                gain.gain.exponentialRampToValueAtTime(0.14, now + idx * 0.18 + 0.05);
                gain.gain.exponentialRampToValueAtTime(0.001, now + idx * 0.18 + 1.1);
                osc.connect(gain);
                gain.connect(ctx.destination);
                osc.start(now + idx * 0.18);
                osc.stop(now + idx * 0.18 + 1.15);
            });
        } catch { /* ignore */ }
    };

    if (zenOverlay) {
        function syncZenDisplay() {
            const clockSrc = document.getElementById('focusClockText');
            const taskSrc = document.getElementById('focusLinkedTaskTitle');
            const startSrc = document.getElementById('focusStartPauseBtn');
            const fbSrc = document.getElementById('focusFeedback');

            if (zenBigClock && clockSrc) zenBigClock.textContent = clockSrc.textContent;
            if (zenTaskTitle) {
                const txt = taskSrc && taskSrc.textContent.trim() ? taskSrc.textContent.trim() : 'Derin Çalışma Oturumu';
                zenTaskTitle.textContent = txt;
            }
            if (zenStartPauseBtn && startSrc) zenStartPauseBtn.textContent = startSrc.textContent;
            const zenFb = document.getElementById('zenFeedback');
            if (zenFb && fbSrc) zenFb.textContent = fbSrc.textContent;

            if (clockSrc && clockSrc.textContent === '00:00' && fbSrc && fbSrc.textContent.includes('kaydedildi') && !zenOverlay.dataset.chimed) {
                zenOverlay.dataset.chimed = '1';
                window.mizanPlayGentleChime();
                showDesktopNotif('Odak Oturumu Tamamlandı', 'Harika iş! Kısa bir mola verebilirsin.');
            } else if (clockSrc && clockSrc.textContent !== '00:00') {
                delete zenOverlay.dataset.chimed;
            }
        }

        if (openZenModeBtn) {
            openZenModeBtn.addEventListener('click', () => {
                syncZenDisplay();
                zenOverlay.classList.add('open');
                const fp = document.getElementById('focusPanel');
                if (fp) fp.classList.remove('open');
            });
        }

        if (closeZenModeBtn) {
            closeZenModeBtn.addEventListener('click', () => {
                zenOverlay.classList.remove('open');
                if (ambientPlaying) toggleAmbientNoise();
            });
        }

        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && zenOverlay.classList.contains('open')) {
                zenOverlay.classList.remove('open');
                if (ambientPlaying) toggleAmbientNoise();
            }
        });

        if (zenStartPauseBtn) {
            zenStartPauseBtn.addEventListener('click', () => {
                document.getElementById('focusStartPauseBtn')?.click();
                setTimeout(syncZenDisplay, 50);
            });
        }

        if (zenFinishBtn) {
            zenFinishBtn.addEventListener('click', () => {
                document.getElementById('focusFinishSaveBtn')?.click();
                window.mizanPlayGentleChime();
                setTimeout(syncZenDisplay, 200);
            });
        }

        if (zenAmbientBtn) {
            zenAmbientBtn.addEventListener('click', toggleAmbientNoise);
        }

        setInterval(syncZenDisplay, 500);
    }

    // 4. ALT GÖREVLER (SUBTASKS) AJAX
    const subtaskAddForm = document.getElementById('subtaskAddForm');
    const subtaskAddInput = document.getElementById('subtaskAddInput');
    const subtaskList = document.getElementById('subtaskList');

    if (subtaskAddForm && subtaskAddInput && subtaskList) {
        subtaskAddForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const baslik = subtaskAddInput.value.trim();
            const gorevId = Number(subtaskAddForm.getAttribute('data-gorev-id'));
            if (!baslik) return;

            const res = await fetch('/Gorev/AltGorevEkle', {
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
                        <span class="subtask-title" style="font-size:13.5px;">${escapeHtmlV4(data.baslik)}</span>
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
            const res = await fetch(`/Gorev/AltGorevToggle?id=${encodeURIComponent(id)}`, { method: 'POST' });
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
            const res = await fetch(`/Gorev/AltGorevSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                delSub.closest('[data-subtask-item]')?.remove();
            }
        }
    });

    // 5. NOT ŞABLONLARI & NOTA GÖREV EKLEME
    const templates = {
        ders: {
            baslik: 'Ders Notu — [Konu Adı]',
            icerik: '## Temel Kavramlar\n- \n\n## Önemli Noktalar & Örnekler\n- \n\n## Tekrar Edilecek Sorular\n- [ ] '
        },
        proje: {
            baslik: 'Proje / Toplantı Planı — [Başlık]',
            icerik: '## Amaç ve Kapsam\n\n## Alınan Kararlar\n- \n\n## Aksiyon Adımları\n- [ ] \n- [ ] '
        },
        haftalik: {
            baslik: 'Haftalık Değerlendirme',
            icerik: '## Bu Hafta Neler İyi Gitti?\n- \n\n## Zorlandığım Noktalar\n- \n\n## Gelecek Haftanın 3 Ana Odağı\n1. \n2. \n3. '
        }
    };

    document.addEventListener('click', (e) => {
        const btn = e.target.closest('[data-note-template]');
        if (!btn) return;
        const key = btn.getAttribute('data-note-template');
        const tpl = templates[key];
        if (!tpl) return;
        const bInput = document.getElementById('notBaslikInput');
        const iInput = document.getElementById('notIcerikInput');
        if (bInput && !bInput.value.trim()) bInput.value = tpl.baslik;
        if (iInput) iInput.value = tpl.icerik;
    });

    const noteLinkTaskForm = document.getElementById('noteLinkTaskForm');
    const noteLinkTaskInput = document.getElementById('noteLinkTaskInput');
    const noteLinkedTasksList = document.getElementById('noteLinkedTasksList');

    if (noteLinkTaskForm && noteLinkTaskInput && noteLinkedTasksList) {
        noteLinkTaskForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const baslik = noteLinkTaskInput.value.trim();
            const notKaydiId = Number(noteLinkTaskForm.getAttribute('data-not-id'));
            if (!baslik) return;

            const res = await fetch('/Not/NotaGorevEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ notKaydiId, baslik })
            });
            const data = await res.json();
            if (data.success) {
                const empty = noteLinkedTasksList.querySelector('.empty-state');
                if (empty) empty.remove();

                const row = document.createElement('div');
                row.className = 'mizan-list-item';
                row.setAttribute('data-gorev-row', data.id);
                row.style.padding = '10px 14px';
                row.innerHTML = `
                    <div style="display:flex;align-items:center;gap:10px;">
                        <button type="button" class="task-check-btn" data-toggle-gorev="${data.id}">✓</button>
                        <a href="/Gorev/Duzenle/${data.id}" class="task-title" style="font-size:13.5px;">${escapeHtmlV4(data.baslik)}</a>
                    </div>
                    <span class="mizan-badge badge-muted">Orta</span>`;
                noteLinkedTasksList.prepend(row);
                noteLinkTaskInput.value = '';
            }
        });
    }

    // 6. HIZLI LİNKLER (YER İMLERİ) AJAX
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

                const res = await fetch('/YerImi/Ekle', {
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
                        <a href="${escapeHtmlV4(data.url)}" target="${harici ? '_blank' : '_self'}" style="display:inline-flex;align-items:center;gap:5px;">
                            <span>${escapeHtmlV4(data.ikon)}</span>
                            <span>${escapeHtmlV4(data.baslik)}</span>
                        </a>
                        <button type="button" class="quick-link-del" data-delete-yerimi="${data.id}" title="Kaldır">✕</button>`;
                    quickLinksBar.insertBefore(chip, openYerImiBtn);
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
        const res = await fetch(`/YerImi/Sil?id=${encodeURIComponent(id)}`, { method: 'POST' });
        const data = await res.json();
        if (data.success) del.closest('[data-yerimi-id]')?.remove();
    });

    // 7. SEMBOL SEÇİCİ (ICON PICKER)
    document.addEventListener('click', (e) => {
        const pick = e.target.closest('[data-pick-icon]');
        if (!pick) return;
        const grid = pick.closest('[data-icon-picker]');
        const targetId = grid?.getAttribute('data-icon-picker');
        const input = targetId ? document.getElementById(targetId) : null;
        if (input) input.value = pick.getAttribute('data-pick-icon');
        grid?.querySelectorAll('.icon-pick-btn').forEach(b => b.classList.remove('selected'));
        pick.classList.add('selected');
    });

    // 8. TEK TIKLA "SIK HARCAMALAR" AJAX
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
            const res = await fetch('/Harcama/HizliTekrarEkle', {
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

    // 9. CHART.JS HALKA GRAFİK (DONUT CHART)
    let donutInstance = null;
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
                                return ` ${t} ₺ (%${item.pay})`;
                            }
                        }
                    }
                }
            }
        });
    };

    window.addEventListener('load', () => {
        if (window.mizanRenderDonutChart) window.mizanRenderDonutChart();
    });

    function escapeHtmlV4(str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }
})();
