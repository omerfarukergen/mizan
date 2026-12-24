// Bugün ekranı: gün seçme, işleri işaretleme, asistanla ekleme, günü kapatma
(function () {
    'use strict';

    const M = window.Mizan;
    const esc = M.escapeHtml;
    const hafta = document.getElementById('hafta');
    if (!hafta) return;

    async function gonder(url, govde) {
        const res = await window.mizanFetch(url, {
            method: 'POST',
            ...(govde ? { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(govde) } : {})
        });
        return res.json();
    }

    const yazForm = document.getElementById('yazForm');
    const yaz = document.getElementById('yaz');
    const yanit = document.getElementById('yanit');
    const bugun = hafta.dataset.bugun;
    const ornek = yaz.placeholder;
    let acik = hafta.querySelector('.gun:not([hidden])').dataset.gun;

    // Seçilen günü gösterir; ileri bir gündeyken yazılan doğrudan o güne iş olarak eklenir
    function gunAc(gun) {
        acik = gun;
        hafta.querySelectorAll('.gun').forEach(g => { g.hidden = g.dataset.gun !== gun; });
        hafta.querySelectorAll('[data-gun-ac]').forEach(b => b.setAttribute('aria-pressed', String(b.dataset.gunAc === gun)));
        const dugme = document.getElementById(`gun-${gun}`);
        document.getElementById('gunAdi').textContent = dugme.dataset.ad;
        document.getElementById('gunTarih').textContent = dugme.dataset.tarih;
        yaz.placeholder = gun > bugun ? 'Bu güne iş ekle' : gun < bugun ? 'Dün kahve 165 TL' : ornek;
        if (gun > bugun) kapatYanit();
    }

    // Sunucunun çizdiği parçaları yerine koyar. acikKalsin: işaretlenen iş gözünün önünden kaybolmasın diye açık gün yerinde bırakılır
    async function yenile({ acikKalsin = false } = {}) {
        M.menuSayilari();
        const res = await window.mizanFetch(`/Ajanda/Hafta?acik=${acik}`, { headers: { Accept: 'text/html' } });
        if (!res.ok) return;
        const yeni = new DOMParser().parseFromString(await res.text(), 'text/html');
        const odak = document.activeElement?.id;
        const kaydir = document.getElementById('gunler').scrollLeft;

        yeni.querySelectorAll('[data-parca]').forEach(p => {
            const ad = p.dataset.parca;
            if (acikKalsin && ad === `gun-${acik}`) return;
            const eski = hafta.querySelector(`[data-parca="${ad}"]`);
            if (eski !== p) eski?.replaceWith(p);
        });

        document.getElementById('gunler').scrollLeft = kaydir;
        if (odak && document.activeElement?.id !== odak) document.getElementById(odak)?.focus({ preventScroll: true });
        M.tutarlariYaz();
    }

    document.addEventListener('mizan:degisti', () => yenile());

    // Ekran gece açık kaldıysa yeni güne geçer
    document.addEventListener('visibilitychange', () => {
        const d = new Date();
        const simdi = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
        if (!document.hidden && simdi !== bugun) window.location.reload();
    });

    // ---------- Günler, alışkanlıklar, önemli günler ----------
    hafta.addEventListener('click', async (e) => {
        const gunBtn = e.target.closest('[data-gun-ac]');
        if (gunBtn) return gunAc(gunBtn.dataset.gunAc);

        const tasi = e.target.closest('[data-geciken-tasi]');
        if (tasi) {
            const sayi = Number(tasi.dataset.gecikenTasi);
            if (!await window.mizanConfirm('Yarına taşı', `Geciken ${sayi > 1 ? `${sayi} işin` : 'işin'} son tarihi yarın olacak.`, 'Taşı')) return;
            const d = await gonder('/Ajanda/GecikenleriTasi');
            if (d.success) {
                await yenile();
                window.mizanToast(`${d.sayi} iş yarına taşındı.`);
            }
            return;
        }

        const al = e.target.closest('[data-aliskanlik]');
        if (al) {
            const d = await gonder(`/Aliskanlik/BugunToggle?id=${al.dataset.aliskanlik}`);
            if (d.success) await yenile();
            return;
        }

        const sil = e.target.closest('[data-onemli-sil]');
        if (sil) {
            const d = await gonder(`/Ajanda/OnemliGunSil?id=${sil.dataset.onemliSil}`);
            if (d.success) await yenile();
        }
    });

    // Biten iş hemen kaybolmaz, üstü çizilir; yanlış basıldıysa geri alınabilir
    hafta.addEventListener('change', async (e) => {
        const kutu = e.target.closest('[data-is]');
        if (!kutu) return;
        const satir = kutu.closest('.is');
        const geciktiMi = satir.dataset.gecikti ?? String(satir.classList.contains('gecikti'));
        satir.dataset.gecikti = geciktiMi;
        try {
            const d = await gonder(`/Gorev/TamamlandiGuncelle?id=${kutu.dataset.is}`);
            if (!d.success) throw new Error(d.message);
            kutu.checked = d.tamamlandiMi;
            satir.classList.toggle('bitti', d.tamamlandiMi);
            satir.classList.toggle('gecikti', !d.tamamlandiMi && geciktiMi === 'true');
            await yenile({ acikKalsin: true });
        } catch {
            kutu.checked = !kutu.checked;
        }
    });

    hafta.addEventListener('submit', async (e) => {
        if (e.target.id !== 'onemliForm') return;
        e.preventDefault();
        const f = e.target;
        const d = await gonder('/Ajanda/OnemliGunEkle', { baslik: f.elements.baslik.value.trim(), hedefTarih: f.elements.hedefTarih.value });
        if (!d.success) return window.mizanToast(d.message, 'error');
        f.reset();
        f.closest('details').open = false;
        await yenile();
        window.mizanToast(`${d.baslik}, ${d.tarih} gününe eklendi.`);
    });

    // ---------- Asistan: yaz, ne anladığını gör, onayla ----------
    const turAdi = { Harcama: 'Gider', Gelir: 'Gelir', Gorev: 'İş', Not: 'Not', Aliskanlik: 'Alışkanlık', GelenKutusu: 'Gelen kutusu' };
    const periyotAdi = { Aylik: 'her ay', Haftalik: 'her hafta', Yillik: 'her yıl' };
    let bekleyenler = [];

    function kapatYanit() {
        yanit.hidden = true;
        yanit.innerHTML = '';
        bekleyenler = [];
    }

    const gunYaz = (iso) => iso ? new Date(`${iso.slice(0, 10)}T12:00`).toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', weekday: 'long' }) : '';

    function isKarti(o) {
        const tarih = o.tarih || bugun;
        const hatirlat = o.emailHatirlatmaAktif !== false;
        return `
            <label class="genis">İş<input name="baslik" value="${esc(o.baslik)}" maxlength="200" required></label>
            <label>Gün<input type="date" name="tarih" value="${esc(tarih)}"></label>
            <label>Önem<select name="oncelik">${[['Dusuk', 'Düşük'], ['Orta', 'Orta'], ['Yuksek', 'Yüksek']]
                .map(([d, ad]) => `<option value="${d}" ${d === (o.oncelik || 'Orta') ? 'selected' : ''}>${ad}</option>`).join('')}</select></label>
            <label class="tek"><input type="checkbox" name="hatirlat" ${hatirlat ? 'checked' : ''}>Hatırlat</label>
            <label>Saat<input type="time" name="saat" value="${esc((o.hatirlatmaZamani || '').slice(11, 16) || o.saat || '09:00')}" ${hatirlat ? '' : 'disabled'}></label>`;
    }

    function kayitKarti(o) {
        const ayrinti = [turAdi[o.tur] || o.tur, o.kategoriAdi, gunYaz(o.tarih), o.tekrarEdenMi ? periyotAdi[o.periyot] || 'her ay' : ''].filter(Boolean).join(', ');
        const tutar = Number(o.tutar) > 0 ? `<b class="son">${M.paraHtml(o.tutar, o.tur === 'Gelir' ? '+' : '−')}</b>` : '';
        return `<p><span>${esc(o.baslik)}<small>${esc(ayrinti)}</small></span>${tutar}</p>`;
    }

    function oneriEkle(o) {
        const kart = document.createElement('form');
        kart.className = 'oneri';
        kart.dataset.noLock = '1';
        kart.innerHTML = `${o.tur === 'Gorev' ? isKarti(o) : kayitKarti(o)}<button type="submit" class="dugme dolu">Kaydet</button>`;
        yanit.querySelector('.oneriler').append(kart);
        kart.elements.hatirlat?.addEventListener('change', () => { kart.elements.saat.disabled = !kart.elements.hatirlat.checked; });

        const kaydet = async () => {
            if (!kart.reportValidity()) return false;
            const istek = { ...o };
            if (o.tur === 'Gorev') {
                const f = kart.elements;
                istek.baslik = f.baslik.value.trim();
                istek.tarih = f.tarih.value || null;
                istek.oncelik = f.oncelik.value;
                istek.saat = f.saat.value;
                istek.emailHatirlatmaAktif = f.hatirlat.checked && Boolean(istek.tarih);
                istek.hatirlatmaZamani = istek.emailHatirlatmaAktif ? `${istek.tarih}T${f.saat.value || '09:00'}` : null;
            }
            const dugme = kart.querySelector('button');
            dugme.disabled = true;
            const d = await gonder('/Ajanda/AsistanIslemKaydet', istek).catch(() => ({ success: false }));
            if (!d.success) {
                dugme.disabled = false;
                window.mizanToast(d.message || 'Kaydedilemedi, tekrar dene.', 'error');
                return false;
            }
            if (d.warning) window.mizanToast(d.warning, 'warning');
            kart.remove();
            bekleyenler = bekleyenler.filter(k => k !== kaydet);
            return true;
        };
        bekleyenler.push(kaydet);
        kart.addEventListener('submit', async (e) => {
            e.preventDefault();
            e.stopPropagation();
            if (await kaydet()) await bitir(1);
        });
    }

    async function bitir(sayi) {
        if (bekleyenler.length === 0) {
            kapatYanit();
            yaz.focus();
        }
        window.mizanToast(sayi > 1 ? `${sayi} kayıt eklendi.` : 'Kaydedildi.');
        await yenile();
    }

    function sorguYaz(s) {
        const deger = (metin, paraMi) => paraMi ? `<b class="mizan-money">${esc(metin)}</b>` : `<b>${esc(metin)}</b>`;
        const satirlar = (s.metrikler || []).map(m => `<li><span>${esc(m.etiket)}</span>${deger(m.deger, m.paraMi)}</li>`);
        if (!satirlar.length && s.anaDeger) satirlar.push(`<li><span>${esc(s.baslik)}</span>${deger(s.anaDeger, s.paraDegeriMi)}</li>`);
        (s.ogeler || []).forEach(o => {
            const ad = o.url ? `<a href="${esc(o.url)}" ${o.hariciUrl ? 'target="_blank" rel="noopener noreferrer"' : ''}>${esc(o.baslik)}</a>` : esc(o.baslik);
            satirlar.push(`<li><span>${ad}${o.altBilgi ? `<small>${esc(o.altBilgi)}</small>` : ''}</span>${o.rozet ? `<b>${esc(o.rozet)}</b>` : ''}</li>`);
        });
        return `<ul class="liste">${satirlar.join('')}</ul>
            ${s.ilgiliSayfaUrl ? `<a class="bag" href="${esc(s.ilgiliSayfaUrl)}">${esc((s.ilgiliSayfaMetni || 'Ayrıntıya git').replace(/\s*→\s*$/, ''))}</a>` : ''}`;
    }

    yazForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        e.stopPropagation();
        const mesaj = yaz.value.trim();
        if (!mesaj) return yaz.focus();

        const dugme = yazForm.querySelector('button');
        dugme.disabled = true;
        try {
            if (acik > bugun) {
                const d = await gonder('/Takvim/HizliGorevEkle', { baslik: mesaj, tarih: acik, oncelik: 'Orta' });
                if (!d.success) return window.mizanToast(d.message, 'error');
                yaz.value = '';
                return await yenile();
            }

            const d = await gonder('/Ajanda/AsistanaSor', { mesaj });
            if (!d.success) return window.mizanToast(d.message || 'Anlaşılamadı.', 'error');

            const islemler = d.islemler || [];
            const sorgu = d.niyetTipi === 'Sorgu' && d.sorguYanit;
            bekleyenler = [];
            yanit.innerHTML = `
                <div class="yanit-bas"><p>${esc(d.yanitMetni)}</p><button type="button" class="kaldir" data-yanit-kapat>Kapat</button></div>
                ${d.fallbackNedeni ? `<small>Yerel asistan yanıtladı: ${esc(d.fallbackNedeni)}</small>` : ''}
                ${sorgu ? sorguYaz(d.sorguYanit) : '<div class="oneriler"></div>'}
                ${islemler.length > 1 ? `<button type="button" class="dugme dolu" data-hepsini-kaydet>${islemler.length} kaydı da ekle</button>` : ''}`;
            if (!sorgu) islemler.forEach(oneriEkle);
            yanit.hidden = false;
            yaz.value = '';
            M.tutarlariYaz();
            yanit.querySelector('.oneri button, [data-hepsini-kaydet]')?.focus();
        } catch {
            window.mizanToast('Bağlantı kurulamadı. Yazdığın duruyor, tekrar dene.', 'error');
        } finally {
            dugme.disabled = false;
        }
    });

    yanit.addEventListener('click', async (e) => {
        if (e.target.closest('[data-yanit-kapat]')) {
            kapatYanit();
            yaz.focus();
        } else if (e.target.closest('[data-hepsini-kaydet]')) {
            e.target.disabled = true;
            let sayi = 0;
            for (const kaydet of [...bekleyenler]) if (await kaydet()) sayi++;
            if (sayi) await bitir(sayi);
            e.target.disabled = false;
        }
    });

    // ---------- Günü kapat ----------
    const pencere = document.getElementById('gunuKapat');
    const kapatForm = document.getElementById('gunuKapatForm');

    hafta.addEventListener('click', (e) => {
        if (!e.target.closest('[data-kapat-ac]')) return;
        const kalan = [...hafta.querySelectorAll(`[data-gun="${bugun}"] .is:not(.bitti) .m b`)].map(b => b.textContent);
        kapatForm.querySelector('[data-kalanlar]').innerHTML = kalan.length
            ? `<ul class="liste">${kalan.map(k => `<li>${esc(k)}</li>`).join('')}</ul>
               <label class="tek"><input type="checkbox" name="yarinaAktar" checked>${kalan.length > 1 ? `Kalan ${kalan.length} işi` : 'Bu işi'} yarına taşı</label>`
            : '<p>Bugünden kalan iş yok.</p>';
        pencere.showModal();
    });

    pencere.addEventListener('click', (e) => {
        if (e.target === pencere || e.target.closest('[data-kapat-vazgec]')) pencere.close();
    });

    kapatForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        e.stopPropagation();
        const f = kapatForm.elements;
        const d = await gonder('/Ajanda/GunuKapat', {
            yarinaAktar: f.yarinaAktar?.checked ?? false,
            mod: f.mod.value,
            gunSonuNotu: f.gunSonuNotu.value
        });
        if (!d.success) return window.mizanToast(d.message || 'Gün kapatılamadı.', 'error');
        pencere.close();
        await yenile();
        window.mizanToast(d.mesaj);
    });
})();
