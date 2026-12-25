// Takvim: gün seçme ve seçilen güne ekleme. Alışkanlıklar: günleri işaretleme
(function () {
    'use strict';

    const { gonder, tazele, menuSayilari } = window.Mizan;
    const yenile = () => tazele('[data-parca="ay"]', '[data-parca="gun"]', '[data-parca="yaklasan"]');

    document.addEventListener('click', async (e) => {
        // Komşu ayın günü düz bağlantı kalır: başlık ve ay da değişsin
        const gun = e.target.closest('.ay a:not(.komsu)');
        if (gun && !e.ctrlKey && !e.metaKey && !e.shiftKey) {
            e.preventDefault();
            document.querySelector('.ay [aria-current]')?.removeAttribute('aria-current');
            gun.setAttribute('aria-current', 'true');
            window.history.replaceState(null, '', gun.href);
            await yenile();
            return document.getElementById(gun.id)?.focus({ preventScroll: true });
        }

        const al = e.target.closest('[data-aliskanlik]');
        if (al) {
            const d = await gonder(`/Aliskanlik/GunToggle?id=${al.dataset.aliskanlik}&tarih=${al.dataset.gun}`);
            if (!d.success) return window.mizanToast(d.message, 'error');
            await tazele('#aliskanliklar');
            return document.getElementById(al.id)?.focus({ preventScroll: true });
        }

        const sil = e.target.closest('[data-onemli-sil]');
        if (sil && (await gonder(`/Ajanda/OnemliGunSil?id=${sil.dataset.onemliSil}`)).success) await yenile();
    });

    document.addEventListener('submit', async (e) => {
        const tarih = e.target.dataset.guneEkle;
        if (!tarih) return;
        e.preventDefault();
        const d = await gonder('/Takvim/HizliGorevEkle', { baslik: e.target.elements.baslik.value.trim(), tarih });
        if (!d.success) return window.mizanToast(d.message, 'error');
        menuSayilari();
        await yenile();
        document.querySelector('[data-gune-ekle] input').focus({ preventScroll: true });
    });

    document.addEventListener('mizan:degisti', yenile);
})();
