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
            if (window.mizanRenderDonutChart) window.mizanRenderDonutChart();
            if (window.mizanRender6MonthChart) window.mizanRender6MonthChart();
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
            document.getElementById('quickFinanceModal')?.classList.remove('open');
            document.getElementById('customCatModal')?.classList.remove('open');
            document.getElementById('calcStickyCol')?.classList.remove('drawer-open');
            Mizan.panelAc(null);
            return;
        }

        if (inEditable || e.ctrlKey || e.metaKey || e.altKey) return;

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
            const calcCol = document.getElementById('calcStickyCol');
            if (calcCol) {
                e.preventDefault();
                calcCol.classList.toggle('drawer-open');
                calcCol.focus();
            }
        }
    });

    // Otomatik Türkçe Emoji Eşleştirme & Sembol Seçici
    const emojiRules = [
        [['kira', 'aidat', 'ev', 'daire'], '🏠'],
        [['kahve', 'starbucks', 'espresso', 'latte', 'çay', 'cay'], '☕'],
        [['market', 'migros', 'bim', 'a101', 'şok', 'sok', 'manav'], '🛒'],
        [['yemek', 'döner', 'doner', 'burger', 'pizza', 'restoran', 'lokanta', 'kantin'], '🍔'],
        [['elektrik', 'doğalgaz', 'dogalgaz', 'su', 'fatura'], '⚡'],
        [['internet', 'wifi', 'telefon faturası', 'telefon faturasi', 'turkcell', 'vodafone', 'türk telekom', 'turk telekom'], '📶'],
        [['otobüs', 'otobus', 'metro', 'metrobüs', 'metrobus', 'tren', 'ulaşım', 'ulasim', 'tramvay', 'kart dolum'], '🚌'],
        [['taksi', 'uber', 'martı', 'marti'], '🚕'],
        [['benzin', 'akaryakıt', 'akaryakit', 'motorin', 'lpg', 'otopark'], '⛽'],
        [['spotify', 'müzik', 'muzik'], '🎵'],
        [['netflix', 'sinema', 'film', 'dizi', 'youtube', 'disney', 'blutv'], '🎬'],
        [['burs', 'kyk', 'harçlık', 'harclik'], '🎓'],
        [['maaş', 'maas', 'avans', 'prim'], '💰'],
        [['freelance', 'proje', 'tasarım', 'tasarim', 'yazılım', 'yazilim'], '💼'],
        [['kitap', 'defter', 'kırtasiye', 'kirtasiye', 'kurs', 'okul', 'sınav', 'sinav'], '📚'],
        [['eczane', 'ilaç', 'ilac', 'doktor', 'hastane', 'sağlık', 'saglik'], '💊'],
        [['bilgisayar', 'telefon', 'kulaklık', 'kulaklik', 'teknoloji', 'elektronik', 'şarj', 'sarj'], '💻'],
        [['oyun', 'steam', 'playstation', 'xbox'], '🎮'],
        [['kıyafet', 'kiyafet', 'giyim', 'ayakkabı', 'ayakkabi', 'pantolon', 'mont'], '👕'],
        [['uçak', 'ucak', 'otel', 'tatil', 'bilet', 'seyahat'], '✈️'],
        [['hediye', 'bağış', 'bagis'], '🎁'],
        [['spor', 'salon', 'gym'], '🏋️'],
        [['berber', 'kuaför', 'kuafor', 'bakım', 'bakim'], '✂️']
    ];

    window.mizanMatchEmoji = function (text) {
        if (!text) return null;
        const lower = text.toLocaleLowerCase('tr-TR');
        for (const [keywords, icon] of emojiRules) {
            if (keywords.some(k => lower.includes(k))) return icon;
        }
        return null;
    };

    document.querySelectorAll('[data-auto-emoji-target]').forEach(input => {
        const targetId = input.getAttribute('data-auto-emoji-target');
        const previewId = input.getAttribute('data-auto-emoji-preview');
        const targetInput = targetId ? document.getElementById(targetId) : null;
        const previewEl = previewId ? document.getElementById(previewId) : null;

        input.addEventListener('input', () => {
            if (targetInput && targetInput.dataset.manual === '1') return;
            const matched = window.mizanMatchEmoji(input.value);
            if (matched) {
                if (targetInput) targetInput.value = matched;
                if (previewEl) previewEl.textContent = matched;
            }
        });
    });

    document.querySelectorAll('[data-cat-emoji-target]').forEach(sel => {
        const targetId = sel.getAttribute('data-cat-emoji-target');
        const previewId = sel.getAttribute('data-cat-emoji-preview');
        sel.addEventListener('change', () => {
            const opt = sel.options[sel.selectedIndex];
            const katIcon = opt?.getAttribute('data-kat-ikon');
            const targetInput = targetId ? document.getElementById(targetId) : null;
            const previewEl = previewId ? document.getElementById(previewId) : null;
            if (katIcon && targetInput && targetInput.dataset.manual !== '1') {
                targetInput.value = katIcon;
                if (previewEl) previewEl.textContent = katIcon;
            }
        });
    });

    document.addEventListener('click', (e) => {
        const pick = e.target.closest('[data-pick-icon]');
        if (!pick) return;
        const grid = pick.closest('[data-icon-picker]');
        const targetId = grid?.getAttribute('data-icon-picker');
        const input = targetId ? document.getElementById(targetId) : null;
        const iconVal = pick.getAttribute('data-pick-icon');
        if (input) {
            input.value = iconVal;
            input.dataset.manual = '1';
        }
        grid?.querySelectorAll('.icon-pick-btn').forEach(b => b.classList.remove('selected'));
        pick.classList.add('selected');
        const previewId = grid?.getAttribute('data-icon-preview');
        const previewEl = previewId ? document.getElementById(previewId) : null;
        if (previewEl) previewEl.textContent = iconVal;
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
