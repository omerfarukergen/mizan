// Mizan Focus: Kalıcı Odak Zamanlayıcı (localStorage), Zen Tam Ekran Modu & Web Audio API (Ortam Sesi + Zil)
(function () {
    'use strict';

    // ==================== 1. KALICI ODAK ZAMANLAYICI ====================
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

        function defaultTimerState() {
            return {
                mode: 'Pomodoro',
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
                const res = await window.mizanFetch('/Odak/OturumKaydet', {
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
                    if (typeof data.bugunkuOdakDakika === 'number' && window.mizanUpdateFocusSummary) {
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

        document.addEventListener('click', (e) => {
            const playBtn = e.target.closest('[data-start-focus-task]');
            if (!playBtn) return;
            const gorevId = playBtn.getAttribute('data-start-focus-task');
            const gorevBaslik = playBtn.getAttribute('data-task-title');
            window.mizanStartFocusForTask(gorevId, gorevBaslik, 25);
        });

        renderTimer();
        setInterval(renderTimer, 1000);
    }

    // ==================== 2. ZEN TAM EKRAN ODAK MODU & WEB AUDIO API ====================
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
    let ambientPlaying = false;

    function toggleAmbientNoise() {
        if (ambientPlaying) {
            try { ambientNode?.stop(); } catch { /* ignore */ }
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
                if (window.mizanShowDesktopNotif) {
                    window.mizanShowDesktopNotif('Odak Oturumu Tamamlandı', 'Harika iş! Kısa bir mola verebilirsin.');
                }
            } else if (clockSrc && clockSrc.textContent !== '00:00') {
                delete zenOverlay.dataset.chimed;
            }
        }

        if (openZenModeBtn) {
            openZenModeBtn.addEventListener('click', () => {
                syncZenDisplay();
                zenOverlay.classList.add('open');
                focusPanel?.classList.remove('open');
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
})();
