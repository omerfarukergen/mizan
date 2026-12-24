// Para sayfaları: pencereler, kategori seçimi, hesap makinesi, sabit ödemeler ve hedefler
(function () {
    'use strict';

    const { gonder, tazele, escapeHtml: esc } = window.Mizan;
    const kategoriPenceresi = document.getElementById('kategoriPenceresi');
    const kategoriForm = document.getElementById('kategoriForm');
    const hesap = document.getElementById('hesapMakinesi');
    const YENI = 'yeni';

    // Mesaj sayfa yenilense de görünür
    const yenile = (mesaj, adres) => {
        sessionStorage.setItem('mizan_haber', mesaj);
        if (adres) window.location.href = adres; else window.location.reload();
    };
    const haber = sessionStorage.getItem('mizan_haber');
    if (haber) {
        sessionStorage.removeItem('mizan_haber');
        window.mizanToast(haber, 'success');
    }

    // Pencereler
    document.addEventListener('click', (e) => {
        const ac = e.target.closest('[data-pencere]');
        if (ac) return document.getElementById(ac.dataset.pencere).showModal();
        if (e.target.closest('[data-pencere-kapat]') || e.target.matches('dialog.pencere')) e.target.closest('dialog').close();
    });

    // Kategori listesi yalnız seçilen türünkileri gösterir, sonunda "Yeni kategori" vardır
    document.querySelectorAll('[data-para-form]').forEach(form => {
        const sec = form.querySelector('[data-kategori-sec]');
        const suz = () => {
            const tur = form.elements.IslemTuru.value;
            for (const o of sec.options) {
                if (!o.dataset.tur) continue;
                o.hidden = o.disabled = o.dataset.tur !== tur;
                if (o.hidden && o.selected) sec.value = '';
            }
        };
        sec.add(new Option('Yeni kategori…', YENI));
        form.addEventListener('change', (e) => {
            if (e.target.name === 'IslemTuru') suz();
            if (e.target !== sec || sec.value !== YENI) return;
            sec.value = '';
            kategoriForm.elements.islemTuru.value = form.elements.IslemTuru.value;
            kategoriPenceresi.hedef = sec;
            limitGoster();
            kategoriPenceresi.showModal();
        });
        suz();
    });

    const limitGoster = () => {
        kategoriForm.querySelector('[data-limit]').hidden = kategoriForm.elements.islemTuru.value === 'Gelir';
    };
    kategoriForm?.addEventListener('change', limitGoster);
    kategoriPenceresi?.addEventListener('close', () => { kategoriForm.reset(); limitGoster(); });

    kategoriForm?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const f = kategoriForm.elements;
        const d = await gonder('/Harcama/OzelKategoriEkle', {
            kategoriAdi: f.kategoriAdi.value.trim(),
            islemTuru: f.islemTuru.value,
            renk: f.renk.value,
            aylikButceLimiti: Number(f.aylikButceLimiti.value) || null
        });
        if (!d.success) return window.mizanToast(d.message, 'error');

        const sec = kategoriPenceresi.hedef;
        kategoriPenceresi.close();
        window.mizanToast(`“${d.kategoriAdi}” eklendi.`, 'success');
        if (!sec) return tazele('[data-parca="kategoriler"]');

        const secenek = new Option(d.kategoriAdi, d.id);
        secenek.dataset.tur = d.islemTuru;
        sec.add(secenek, sec.options[sec.options.length - 1]);
        const form = sec.form;
        form.elements.IslemTuru.value = d.islemTuru;
        form.elements.IslemTuru[0].dispatchEvent(new Event('change', { bubbles: true }));
        sec.value = d.id;
    });

    document.addEventListener('click', async (e) => {
        const kopyala = e.target.closest('[data-kopyala]');
        if (kopyala) {
            kopyala.disabled = true;
            const d = await gonder(`/Harcama/IslemKopyala?id=${kopyala.dataset.kopyala}`).catch(() => ({}));
            if (d.success) return yenile(`“${d.baslik}” bugüne eklendi.`, kopyala.closest('[data-parca]') ? null : '/Harcama/Index?tab=hareketler');
            kopyala.disabled = false;
            if (d.message) window.mizanToast(d.message, 'error');
            return;
        }

        const sil = e.target.closest('[data-kategori-sil]');
        if (sil && await window.mizanConfirm('Kategoriyi sil', `“${sil.dataset.ad}” listeden kalkacak. Eski kayıtların durur.`, 'Sil')) {
            const d = await gonder(`/Harcama/OzelKategoriSil?id=${sil.dataset.kategoriSil}`);
            if (!d.success) return window.mizanToast(d.message, 'error');
            await tazele('[data-parca="kategoriler"]');
        }
    });

    // Sabit ödemeyi durdur ya da sürdür
    document.addEventListener('change', async (e) => {
        const kutu = e.target.closest('[data-sabit]');
        if (!kutu) return;
        const d = await gonder(`/Harcama/TekrarAktifToggle?id=${kutu.dataset.sabit}`).catch(() => ({}));
        if (d.success) yenile(d.aktifMi ? 'Yeniden kayda geçecek.' : 'Durduruldu.');
        else kutu.checked = !kutu.checked;
    });

    // Limit değişince yanında Kaydet çıkar
    document.addEventListener('input', (e) => {
        if (!e.target.matches('.limit-tutar')) return;
        e.target.form.querySelector('[type="submit"]').hidden = e.target.value === e.target.defaultValue;
    });

    document.addEventListener('submit', async (e) => {
        const form = e.target.closest('[data-hedef-para]');
        if (!form) return;
        e.preventDefault();
        const id = Number(form.dataset.hedefPara);
        const d = await gonder('/Harcama/HedefParaEkle', { id, tutar: Number(form.elements.tutar.value) });
        if (!d.success) return window.mizanToast(d.message, 'error');
        await tazele(`[data-hedef="${id}"]`);
    });

    // Hesap makinesi
    if (hesap) {
        const [islemEl, sonucEl, gecmisEl, ekran] = ['[data-islem]', '[data-sonuc]', '[data-gecmis]', '.ekran'].map(s => hesap.querySelector(s));
        const ANAHTAR = 'mizan_calc_history_v5';
        const yaz = (n) => n.toLocaleString('tr-TR', { maximumFractionDigits: 2 });
        let islem = '';

        const hesapla = (metin) => {
            const temiz = metin.replace(/×/g, '*').replace(/÷/g, '/').replace(/−/g, '-').replace(/,/g, '.')
                .replace(/[^\d+\-*/.%]/g, '').replace(/[+\-*/.]+$/, '').replace(/(\d+(?:\.\d+)?)%/g, '($1/100)');
            if (!temiz) return 0;
            try {
                const n = Function(`"use strict"; return (${temiz});`)();
                return Number.isFinite(n) ? Math.round(n * 100) / 100 : null;
            } catch { return null; }
        };

        const gecmis = () => { try { return JSON.parse(localStorage.getItem(ANAHTAR)) || []; } catch { return []; } };

        const ciz = () => {
            const n = hesapla(islem);
            islemEl.textContent = islem;
            if (n !== null) sonucEl.textContent = yaz(n);
            gecmisEl.innerHTML = gecmis().map((g, i) => `<li><button type="button" class="sat duz" data-gecmis-no="${i}"><span class="m">${esc(g.expr)}</span><span class="son">${esc(g.result)}</span></button></li>`).join('');
            gecmisEl.hidden = !gecmisEl.innerHTML;
        };

        const bitir = () => {
            const n = hesapla(islem);
            if (n === null) return;
            const sonuc = String(n).replace('.', ',').replace('-', '−');
            if (islem && islem !== sonuc) localStorage.setItem(ANAHTAR, JSON.stringify([{ expr: islem, result: yaz(n), raw: n }, ...gecmis()].slice(0, 3)));
            islem = sonuc;
        };

        const bas = (tus) => {
            if (tus === 'C') islem = '';
            else if (tus === '⌫') islem = islem.slice(0, -1);
            else if (tus === '=') bitir();
            else islem += tus;
            ciz();
        };

        hesap.addEventListener('click', (e) => {
            const { tus, kisi, gecmisNo, aktar } = e.target.closest('button')?.dataset ?? {};
            if (tus) bas(tus);
            if (gecmisNo) { islem = gecmis()[gecmisNo].expr; ciz(); }
            if (kisi && hesapla(islem)) { bitir(); islem += `÷${kisi}`; bitir(); ciz(); }
            if (aktar) {
                const tutar = hesapla(islem);
                if (!(tutar > 0)) return window.mizanToast('Önce bir tutar hesapla.', 'warning');
                const pencere = document.getElementById('kayitPenceresi');
                const form = pencere.querySelector('form');
                form.elements.IslemTuru.value = aktar;
                form.elements.IslemTuru[0].dispatchEvent(new Event('change', { bubbles: true }));
                form.elements.Tutar.value = tutar;
                form.elements.HesaplamaNotu.value = /[^\d,]/.test(islem) ? islem : '';
                hesap.close();
                pencere.showModal();
                form.elements.Baslik.focus();
                return;
            }
            // Fareyle basınca klavye yine ekranda kalsın, Enter sonucu versin
            if (e.detail > 0) ekran.focus();
        });

        hesap.addEventListener('keydown', (e) => {
            const tus = { '*': '×', '/': '÷', '-': '−', '.': ',', Backspace: '⌫', Delete: 'C', Enter: '=' }[e.key] ?? e.key;
            if (e.ctrlKey || e.metaKey || !hesap.querySelector(`[data-tus="${CSS.escape(tus)}"]`)) return;
            if (e.key === 'Enter' && e.target !== ekran) return;
            e.preventDefault();
            bas(tus);
        });

        ciz();
    }
})();
