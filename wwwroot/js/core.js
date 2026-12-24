// Mizan Core: Namespace, escapeHtml, CSRF-protected mizanFetch, Toast, Confirm, Theme, Privacy, Notifications, Shortcuts, Emoji, Admin & Profile
(function () {
    'use strict';

    const Mizan = window.Mizan = window.Mizan || {};

    Mizan.escapeHtml = function (str) {
        return String(str ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    };

    Mizan.paraBirimi = () => document.body.getAttribute('data-currency') || '₺';

    // Tutarı kullanıcının para birimiyle yazar; bakiyeler gizliyse maskeler
    Mizan.paraHtml = function (tutar, isaret) {
        const sayi = Number(tutar).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        const metin = `${isaret || ''}${sayi} ${Mizan.paraBirimi()}`;
        const gizli = localStorage.getItem('mizan_hide_money') === '1';
        return `<span class="mizan-money" data-real="${Mizan.escapeHtml(metin)}">${Mizan.escapeHtml(gizli ? `•••• ${Mizan.paraBirimi()}` : metin)}</span>`;
    };

    // Geriye dönük uyumluluk alias'ı
    window.escapeHtml = Mizan.escapeHtml;

    // Global CSRF-korumalı AJAX fetch yardımcısı
    window.mizanFetch = async function (url, options = {}) {
        const method = (options.method || 'GET').toUpperCase();
        const headers = new Headers(options.headers || {});
        const isFormData = typeof FormData !== 'undefined' && options.body instanceof FormData;

        if (isFormData) {
            headers.delete('Content-Type');
        }

        if (!headers.has('Accept')) {
            headers.set('Accept', 'application/json');
        }

        if (!['GET', 'HEAD', 'OPTIONS', 'TRACE'].includes(method)) {
            const meta = document.querySelector('meta[name="csrf-token"]');
            const token = meta ? meta.getAttribute('content') : '';
            if (token) {
                headers.set('RequestVerificationToken', token);
            }
        }

        const fetchOptions = Object.assign({}, options, {
            method,
            headers,
            credentials: options.credentials || 'same-origin'
        });

        const response = await globalThis.fetch(url, fetchOptions);

        if (response.status === 401) {
            const msg = 'Oturumunuzun süresi doldu. Lütfen yeniden giriş yapın.';
            if (window.mizanToast) window.mizanToast(msg, 'warning');
            throw new Error(msg);
        }

        if (response.status === 400) {
            let detail = 'İstek doğrulanamadı (HTTP 400). Sayfayı yenileyip tekrar deneyin.';
            try {
                const ct = response.headers.get('content-type') || '';
                if (ct.includes('application/json')) {
                    const payload = await response.clone().json();
                    if (payload && payload.message) detail = payload.message;
                }
            } catch { /* ignore */ }
            if (window.mizanToast) window.mizanToast(detail, 'error');
            throw new Error(detail);
        }

        return response;
    };

    Mizan.gonder = async function (url, govde) {
        const res = await window.mizanFetch(url, {
            method: 'POST',
            ...(govde ? { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(govde) } : {})
        });
        return res.json();
    };

    // Sayfayı sunucudan yeniden okuyup verilen parçaları değiştirir
    Mizan.tazele = async function (...secimler) {
        const res = await window.mizanFetch(window.location.href, { headers: { Accept: 'text/html' } });
        if (!res.ok) return;
        const yeni = new DOMParser().parseFromString(await res.text(), 'text/html');
        secimler.forEach(s => {
            const parca = yeni.querySelector(s);
            if (parca) document.querySelector(s)?.replaceWith(parca);
        });
        Mizan.tutarlariYaz();
    };

    // Görev, para, odak ya da gelen kutusu değişti; Bugün ekranı açıksa kendini yeniler
    Mizan.degisti = () => document.dispatchEvent(new CustomEvent('mizan:degisti'));

    // Menüdeki sayılar: bugün kalan ve toplam açık işler
    Mizan.menuSayilari = async function () {
        const res = await window.mizanFetch('/Ajanda/MenuSayilari').catch(() => null);
        if (!res || !res.ok) return;
        const d = await res.json();
        document.querySelectorAll('[data-menu-sayisi]').forEach(el => {
            const sayi = d[el.dataset.menuSayisi] || 0;
            el.textContent = String(sayi);
            el.hidden = sayi === 0;
        });
    };
    document.addEventListener('mizan:degisti', () => Mizan.menuSayilari());

    window.mizanUpdateInboxBadge = function (count) {
        const badge = document.getElementById('gelenKutusuSayisi');
        if (!badge) return;
        badge.textContent = String(count);
        badge.hidden = !(count > 0);
    };

    // Özel Mizan Toast Bildirimleri
    const toastStack = document.getElementById('mizanToastStack');

    window.mizanToast = function (mesaj, tur) {
        if (!toastStack || !mesaj) return;
        const item = document.createElement('div');
        item.className = `mizan-toast-item ${tur || 'success'}`;
        item.innerHTML = `<span>${Mizan.escapeHtml(mesaj)}</span><button type="button">Kapat</button>`;
        item.querySelector('button')?.addEventListener('click', () => item.remove());
        toastStack.appendChild(item);
        setTimeout(() => {
            if (item.parentElement) item.remove();
        }, 4200);
    };

    document.querySelectorAll('[data-flash-toast]').forEach(el => {
        const msg = el.getAttribute('data-flash-toast');
        const type = el.getAttribute('data-flash-type') || 'success';
        if (msg) window.mizanToast(msg, type);
    });

    // Özel Mizan Onay Modalı (Promise tabanlı)
    const confirmModal = document.getElementById('mizanConfirmModal');
    const confirmTitle = document.getElementById('mizanConfirmTitle');
    const confirmMsg = document.getElementById('mizanConfirmMessage');
    const confirmOk = document.getElementById('mizanConfirmOk');
    const confirmCancel = document.getElementById('mizanConfirmCancel');

    window.mizanConfirm = function (baslik, mesaj, onayButonMetni) {
        return new Promise((resolve) => {
            if (!confirmModal) { resolve(true); return; }
            if (confirmTitle) confirmTitle.textContent = baslik || 'Onay';
            if (confirmMsg) confirmMsg.textContent = mesaj || 'Bu işlemi onaylıyor musunuz?';
            if (confirmOk) confirmOk.textContent = onayButonMetni || 'Onayla';

            confirmModal.classList.add('open');

            function cleanup(result) {
                confirmModal.classList.remove('open');
                confirmOk?.removeEventListener('click', onOk);
                confirmCancel?.removeEventListener('click', onCancel);
                confirmModal.removeEventListener('click', onBackdrop);
                resolve(result);
            }

            function onOk() { cleanup(true); }
            function onCancel() { cleanup(false); }
            function onBackdrop(e) { if (e.target === confirmModal) cleanup(false); }

            confirmOk?.addEventListener('click', onOk);
            confirmCancel?.addEventListener('click', onCancel);
            confirmModal.addEventListener('click', onBackdrop);
        });
    };

    // data-confirm onayı ve çift tıklama koruması & spinner
    document.addEventListener('submit', async (e) => {
        const form = e.target;
        if (!(form instanceof HTMLFormElement)) return;

        const confirmText = form.getAttribute('data-confirm');
        if (confirmText && !form.dataset.confirmed) {
            e.preventDefault();
            const title = form.getAttribute('data-confirm-title') || 'İşlemi Onayla';
            const okText = form.getAttribute('data-confirm-ok') || 'Devam Et';
            const ok = await window.mizanConfirm(title, confirmText, okText);
            if (ok) {
                form.dataset.confirmed = '1';
                form.requestSubmit();
            }
            return;
        }

        if ((form.method || 'get').toLowerCase() === 'post' && !form.dataset.noLock) {
            const submitBtn = form.querySelector('button[type="submit"]:not(:disabled)');
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.dataset.origHtml = submitBtn.innerHTML;
                submitBtn.innerHTML = `<span class="mizan-spinner"></span> <span>İşleniyor...</span>`;
                setTimeout(() => {
                    if (submitBtn.disabled && submitBtn.dataset.origHtml) {
                        submitBtn.disabled = false;
                        submitBtn.innerHTML = submitBtn.dataset.origHtml;
                    }
                }, 6000);
            }
        }
    });

    // Menüdeki açılır paneller: aynı anda tek panel açık kalır
    const panelDugmeleri = [...document.querySelectorAll('[data-panel-ac]')];

    Mizan.panelAc = function (id) {
        panelDugmeleri.forEach(b => {
            const acik = b.getAttribute('data-panel-ac') === id;
            b.setAttribute('aria-expanded', String(acik));
            document.getElementById(b.getAttribute('data-panel-ac'))?.classList.toggle('open', acik);
        });
        if (id === 'notifPanel') fetchNotifications();
    };

    document.addEventListener('click', (e) => {
        const dugme = e.target.closest('[data-panel-ac]');
        if (dugme) {
            const id = dugme.getAttribute('data-panel-ac');
            Mizan.panelAc(dugme.getAttribute('aria-expanded') === 'true' ? null : id);
        } else if (!e.target.closest('.panel, [data-start-focus-task]')) {
            Mizan.panelAc(null);
        }
    });

    // Gündüz / gece
    const themeToggleBtn = document.getElementById('themeToggleBtn');
    const koyuMu = () => document.documentElement.getAttribute('data-theme') === 'dark';

    if (themeToggleBtn) {
        const yaz = () => { themeToggleBtn.textContent = koyuMu() ? 'Gündüz görünümü' : 'Gece görünümü'; };
        yaz();
        Mizan.gorunumSec = function (koyu) {
            document.documentElement.setAttribute('data-theme', koyu ? 'dark' : 'light');
            localStorage.setItem('mizan_gorunum', koyu ? 'dark' : 'light');
            yaz();
        };
        themeToggleBtn.addEventListener('click', () => Mizan.gorunumSec(!koyuMu()));
    }

    // Bakiye Gizle / Göster (Göz İkonu)
    const PRIVACY_KEY = 'mizan_hide_money';
    const privacyToggleBtn = document.getElementById('privacyToggleBtn');

    function applyMoneyPrivacy() {
        const hidden = localStorage.getItem(PRIVACY_KEY) === '1';
        if (privacyToggleBtn) privacyToggleBtn.textContent = hidden ? 'Tutarları göster' : 'Tutarları gizle';
        const defaultCur = Mizan.paraBirimi();

        document.querySelectorAll('.mizan-money').forEach(el => {
            if (!el.hasAttribute('data-real')) {
                el.setAttribute('data-real', el.textContent.trim());
            }
            const real = el.getAttribute('data-real') || '';
            const cur = el.getAttribute('data-currency') || defaultCur;
            el.textContent = hidden ? `•••• ${cur}` : real;
        });
    }

    window.mizanTogglePrivacy = function () {
        const hidden = localStorage.getItem(PRIVACY_KEY) === '1';
        localStorage.setItem(PRIVACY_KEY, hidden ? '0' : '1');
        applyMoneyPrivacy();
    };

    Mizan.tutarlariYaz = applyMoneyPrivacy;

    if (privacyToggleBtn) {
        privacyToggleBtn.addEventListener('click', window.mizanTogglePrivacy);
    }
    applyMoneyPrivacy();

    // Uygulama İçi Bildirim Zili & Masaüstü Bildirimi
    window.mizanShowDesktopNotif = function (title, body) {
        if ('Notification' in window && Notification.permission === 'granted') {
            try { new Notification(title, { body }); } catch { /* ignore */ }
        }
    };

    const notifBadge = document.getElementById('notifBadge');
    const notifList = document.getElementById('notifList');
    const notifMarkAllBtn = document.getElementById('notifMarkAllBtn');
    const notifEnableBrowserBtn = document.getElementById('notifEnableBrowserBtn');
    let lastUnreadCount = null;

    async function fetchNotifications() {
        if (!notifBadge || !notifList) return;
        try {
            const res = await window.mizanFetch('/Bildirim/SonBildirimler');
            if (!res.ok) return;
            const data = await res.json();
            if (!data.success) return;

            const count = data.okunmamisSayisi || 0;
            notifBadge.textContent = String(count);
            notifBadge.hidden = count === 0;

            if (lastUnreadCount !== null && count > lastUnreadCount && data.bildirimler && data.bildirimler.length > 0) {
                const newest = data.bildirimler[0];
                window.mizanShowDesktopNotif(newest.baslik, newest.mesaj);
            }
            lastUnreadCount = count;

            if (!data.bildirimler || data.bildirimler.length === 0) {
                notifList.innerHTML = '<p>Bildirim yok.</p>';
                return;
            }

            notifList.innerHTML = '';
            data.bildirimler.forEach(b => {
                const item = document.createElement('a');
                item.href = b.ilgiliUrl || '/Ajanda/Index';
                item.className = `notif-item ${b.okunduMu ? '' : 'unread'}`;
                item.innerHTML = `
                    <b>${Mizan.escapeHtml(b.baslik)}</b>
                    <span>${Mizan.escapeHtml(b.mesaj)}</span>
                    <small>${Mizan.escapeHtml(b.tarih)}</small>`;
                item.addEventListener('click', () => {
                    if (!b.okunduMu) {
                        window.mizanFetch(`/Bildirim/OkunduYap?id=${b.id}`, { method: 'POST' });
                    }
                });
                notifList.appendChild(item);
            });
        } catch { /* ignore */ }
    }

    if (notifList) {
        if (notifMarkAllBtn) {
            notifMarkAllBtn.addEventListener('click', async () => {
                await window.mizanFetch('/Bildirim/TumunuOkunduYap', { method: 'POST' });
                await fetchNotifications();
            });
        }

        if (notifEnableBrowserBtn) {
            notifEnableBrowserBtn.addEventListener('click', async () => {
                if (!('Notification' in window)) {
                    window.mizanToast('Tarayıcınız masaüstü bildirimlerini desteklemiyor.', 'warning');
                    return;
                }
                const perm = await Notification.requestPermission();
                if (perm === 'granted') {
                    notifEnableBrowserBtn.textContent = 'Masaüstü açık';
                    window.mizanShowDesktopNotif('Mizan Bildirimleri Aktif', 'Hatırlatma ve odak uyarıları masaüstüne düşecek.');
                }
            });
        }

        fetchNotifications();
        setInterval(fetchNotifications, 60000);
    }

    // Klavye Kısayolları Rehberi (?) ve Global Kısayollar
    const shortcutsToggleBtn = document.getElementById('shortcutsToggleBtn');
    const shortcutsModal = document.getElementById('shortcutsModal');

    if (shortcutsToggleBtn && shortcutsModal) {
        shortcutsToggleBtn.addEventListener('click', () => shortcutsModal.classList.add('open'));
        shortcutsModal.addEventListener('click', (e) => {
            if (e.target === shortcutsModal || e.target.closest('[data-close-shortcuts]')) {
                shortcutsModal.classList.remove('open');
            }
        });
    }

    document.addEventListener('keydown', (e) => {
        const tag = (e.target && e.target.tagName || '').toLowerCase();
        const inEditable = tag === 'input' || tag === 'textarea' || tag === 'select' || e.target?.isContentEditable;

        if (e.key === 'Escape') {
            shortcutsModal?.classList.remove('open');
            Mizan.panelAc(null);
            return;
        }

        if (inEditable || e.ctrlKey || e.metaKey || e.altKey || document.querySelector('dialog[open]')) return;

        if (e.key === '?') {
            e.preventDefault();
            shortcutsModal?.classList.toggle('open');
        } else if (e.key.toLowerCase() === 'b') {
            e.preventDefault();
            window.mizanTogglePrivacy();
        } else if (e.key.toLowerCase() === 'z') {
            const zenBtn = document.getElementById('openZenModeBtn');
            if (zenBtn) { e.preventDefault(); zenBtn.click(); }
        } else if (e.key.toLowerCase() === 'c') {
            const hesap = document.getElementById('hesapMakinesi');
            if (hesap) { e.preventDefault(); hesap.showModal(); }
        }
    });

    // Kategori sayfalarındaki sembol seçici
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

    // Fiş / Görsel Önizleme Lightbox Modalı
    const receiptModal = document.getElementById('receiptModal');
    const receiptModalImg = document.getElementById('receiptModalImg');
    const receiptModalTitle = document.getElementById('receiptModalTitle');

    document.addEventListener('click', (e) => {
        const trigger = e.target.closest('[data-preview-receipt]');
        if (trigger && receiptModal && receiptModalImg) {
            receiptModalImg.src = trigger.getAttribute('data-preview-receipt');
            if (receiptModalTitle) {
                receiptModalTitle.textContent = trigger.getAttribute('data-preview-title') || 'Görsel Önizleme';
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

    // Admin AJAX: Kategori & Kullanıcı Aktif/Pasif
    document.addEventListener('click', async (e) => {
        const katBtn = e.target.closest('[data-toggle-kategori]');
        if (katBtn) {
            const id = katBtn.getAttribute('data-toggle-kategori');
            katBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Kategori/DurumGuncelle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    const aktif = data.durum === 1;
                    katBtn.textContent = aktif ? 'Aktif' : 'Pasif';
                    katBtn.className = aktif ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
                }
            } catch (err) {
                console.error('Kategori durumu güncellenemedi:', err);
            } finally {
                katBtn.disabled = false;
            }
            return;
        }

        const userBtn = e.target.closest('[data-toggle-kullanici]');
        if (userBtn) {
            const id = userBtn.getAttribute('data-toggle-kullanici');
            userBtn.disabled = true;
            try {
                const res = await window.mizanFetch(`/Account/DurumGuncelle?id=${encodeURIComponent(id)}`, { method: 'POST' });
                const data = await res.json();
                if (data.success) {
                    const aktif = data.durum === 1;
                    userBtn.textContent = aktif ? 'Aktif' : 'Pasif';
                    userBtn.className = aktif ? 'mizan-badge badge-emerald' : 'mizan-badge badge-muted';
                } else if (data.message) {
                    window.mizanToast(data.message, 'warning');
                }
            } catch (err) {
                console.error('Kullanıcı durumu güncellenemedi:', err);
            } finally {
                userBtn.disabled = false;
            }
        }
    });

    // Profil: Canlı Avatar Önizleme, Şifre Gözü & Güç Göstergesi
    const avatarInput = document.getElementById('profilResmiInput');
    const avatarPreviewWrap = document.getElementById('profilAvatarPreview');
    if (avatarInput && avatarPreviewWrap) {
        avatarInput.addEventListener('change', () => {
            const file = avatarInput.files && avatarInput.files[0];
            if (!file) return;
            const reader = new FileReader();
            reader.onload = (ev) => {
                avatarPreviewWrap.innerHTML = `<img src="${ev.target.result}" alt="Önizleme" />`;
            };
            reader.readAsDataURL(file);
        });
    }

    document.addEventListener('click', (e) => {
        const eye = e.target.closest('[data-toggle-pw]');
        if (!eye) return;
        const target = document.getElementById(eye.getAttribute('data-toggle-pw'));
        if (!target) return;
        const isPw = target.type === 'password';
        target.type = isPw ? 'text' : 'password';
        eye.textContent = isPw ? '🙈' : '👁️';
    });

    const newPwInput = document.getElementById('yeniParolaInput');
    const strengthFill = document.getElementById('pwStrengthFill');
    const strengthText = document.getElementById('pwStrengthText');
    if (newPwInput && strengthFill && strengthText) {
        newPwInput.addEventListener('input', () => {
            const v = newPwInput.value || '';
            let score = 0;
            if (v.length >= 6) score++;
            if (v.length >= 10) score++;
            if (/[a-z]/.test(v) && /[A-Z]/.test(v)) score++;
            if (/\d/.test(v)) score++;
            if (/[^A-Za-z0-9]/.test(v)) score++;

            if (!v) {
                strengthFill.style.width = '0%';
                strengthText.textContent = '';
            } else if (score <= 2) {
                strengthFill.style.width = '33%';
                strengthFill.style.background = 'var(--accent-danger)';
                strengthText.textContent = 'Güç: Zayıf';
                strengthText.style.color = 'var(--accent-danger)';
            } else if (score <= 3) {
                strengthFill.style.width = '66%';
                strengthFill.style.background = 'var(--accent-amber)';
                strengthText.textContent = 'Güç: Orta';
                strengthText.style.color = 'var(--accent-amber)';
            } else {
                strengthFill.style.width = '100%';
                strengthFill.style.background = 'var(--accent-emerald)';
                strengthText.textContent = 'Güç: Güçlü';
                strengthText.style.color = 'var(--accent-emerald)';
            }
        });
    }
})();
