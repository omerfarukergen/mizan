// Görevler, adımlar, gelen kutusu ve alışkanlıklar
(function () {
    'use strict';

    const tazele = window.Mizan.tazele;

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
                await tazele('[data-parca="listeler"], [data-parca="ay"]');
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

    // Alışkanlıkların son 14 günü
    document.addEventListener('click', async (e) => {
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
})();
