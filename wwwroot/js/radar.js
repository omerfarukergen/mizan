// Radar: haber listesi, tarama, ilgi dalları ve deneme bülteni
(function () {
    'use strict';

    const { gonder, tazele } = window.Mizan;
    const toast = window.mizanToast;
    const pencere = document.getElementById('haberPenceresi');
    let acik = null;

    // Düğmeyi iş bitene kadar kilitler, bağlantı koparsa haber verir
    async function calistir(dugme, islem, bekleme) {
        const yazi = dugme.textContent;
        dugme.disabled = true;
        if (bekleme) dugme.textContent = bekleme;
        try {
            await islem();
        } catch (err) {
            console.error(err);
            toast('Bağlantı kurulamadı, tekrar dene.', 'error');
        } finally {
            dugme.disabled = false;
            if (bekleme) dugme.textContent = yazi;
        }
    }

    const sayiYaz = (secim, sayi) => document.querySelectorAll(secim).forEach(el => { el.textContent = sayi; });

    function okunmamisYaz(sayi) {
        sayiYaz('[data-okunmamis], [data-liste="Okunmamis"]', sayi);
    }

    async function okunduDegistir(satir) {
        const data = await gonder(`/Radar/OkunduToggle?id=${satir.dataset.haber}`);
        if (!data.success) return toast(data.message, 'error');
        satir.classList.toggle('yeni', !data.okunduMu);
        okunmamisYaz(data.okunmamisSayisi);
    }

    const kayit = (satir) => satir.querySelector('[data-kaydedildi]');

    // Haber açılınca okundu sayılır
    function haberAcildi(satir) {
        if (!satir?.classList.contains('yeni')) return;
        satir.classList.remove('yeni');
        okunduDegistir(satir).catch(console.error);
    }

    function pencereAc(satir) {
        acik = satir;
        pencere.querySelector('.haber-yazi').replaceChildren(satir.querySelector('template').content.cloneNode(true));
        pencere.querySelector('[data-haberi-ac]').href = satir.querySelector('a.m').href;
        pencere.querySelector('[data-haber-yap="KaydetToggle"] .m').textContent = kayit(satir).dataset.kaydedildi === '1' ? 'Kaydedilenlerden çıkar' : 'Kaydet';
        pencere.querySelector('[data-haber-yap="OkunduToggle"] .m').textContent = satir.classList.contains('yeni') ? 'Okundu say' : 'Okunmadı say';
        pencere.showModal();
        pencere.scrollTop = 0;
    }

    async function haberYap(is) {
        if (is === 'OkunduToggle') return okunduDegistir(acik);
        const data = await gonder(`/Radar/${is}?id=${acik.dataset.haber}`);
        if (is === 'KaydetToggle' && data.success) {
            kayit(acik).dataset.kaydedildi = data.kaydedildiMi ? '1' : '0';
            sayiYaz('[data-liste="Kaydedilenler"]', data.kaydedilenSayisi);
            return toast(data.kaydedildiMi ? 'Haber kaydedildi.' : 'Kaydedilenlerden çıkarıldı.', 'info');
        }
        toast(data.message, data.success ? 'success' : 'error');
        if (data.success && is === 'GoreveEkle') window.Mizan.degisti();
    }

    ['click', 'auxclick'].forEach(olay => document.addEventListener(olay, (e) => {
        if (e.button > 1) return;
        const bag = e.target.closest('.haber a.m, [data-haberi-ac]');
        if (bag) haberAcildi(bag.closest('.haber') || acik);
    }));

    document.addEventListener('click', async (e) => {
        const dugme = e.target.closest('button');
        if (!dugme) return;
        const veri = dugme.dataset;

        if ('haberAc' in veri) return pencereAc(dugme.closest('.haber'));

        if (veri.haberYap) {
            await calistir(dugme, () => haberYap(veri.haberYap));
            pencere.close();
        }

        if ('tara' in veri) {
            await calistir(dugme, async () => {
                const data = await gonder('/Radar/SimdiTara');
                toast(data.message, data.beklemeAktif ? 'warning' : data.success ? 'success' : 'error');
                if (data.success) await tazele('[data-parca="durum"]', '[data-parca="haberler"]', '[data-parca="listeler"]');
            }, 'Taranıyor…');
        }

        if ('hepsiOkundu' in veri) {
            await calistir(dugme, async () => {
                const data = await gonder('/Radar/TumunuOkunduYap');
                document.querySelectorAll('.haber.yeni').forEach(h => h.classList.remove('yeni'));
                okunmamisYaz(0);
                toast(data.message, 'success');
            });
        }

        if ('denemeBulteni' in veri) {
            await calistir(dugme, async () => {
                const data = await gonder('/Radar/TestBultenGonder');
                toast(data.message, data.success ? 'success' : 'warning');
            });
        }

        if (veri.dalSil) {
            const onay = await window.mizanConfirm('İlgi dalını sil', `“${veri.ad}” silinecek. Topladığı haberler listede kalır.`, 'Sil');
            if (!onay) return;
            await calistir(dugme, async () => {
                const data = await gonder(`/Radar/IlgiAlaniSil?id=${veri.dalSil}`);
                toast(data.message, data.success ? 'success' : 'error');
                await tazele('[data-parca="dallar"]');
            });
        }
    });

    document.addEventListener('change', async (e) => {
        const anahtar = e.target.closest('[data-dal]');
        if (!anahtar) return;
        try {
            const data = await gonder(`/Radar/IlgiAlaniToggle?id=${anahtar.dataset.dal}`);
            if (data.success) anahtar.checked = data.durum === 1;
            else toast(data.message, 'error');
        } catch (err) {
            console.error(err);
            anahtar.checked = !anahtar.checked;
        }
    });

    const dalForm = document.getElementById('dalForm');
    dalForm?.addEventListener('submit', async (e) => {
        e.preventDefault();
        await calistir(dalForm.querySelector('[type="submit"]'), async () => {
            const data = await gonder('/Radar/IlgiAlaniEkle', Object.fromEntries(new FormData(dalForm)));
            toast(data.message, data.success ? 'success' : 'error');
            if (!data.success) return;
            dalForm.reset();
            await tazele('[data-parca="dallar"]');
        });
    });
})();
