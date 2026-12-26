// Hesap sayfası: seçilen fotoğrafı gösterir, yeni parolanın gücünü söyler
(function () {
    'use strict';

    document.querySelector('[name="profilResmi"]')?.addEventListener('change', (e) => {
        const dosya = e.target.files[0];
        if (!dosya) return;
        const resim = new Image();
        resim.alt = 'Seçtiğin fotoğraf';
        resim.src = URL.createObjectURL(dosya);
        document.getElementById('profilFoto').replaceChildren(resim);
        document.getElementById('fotoBilgi').textContent = 'Kaydet’e basınca değişir.';
    });

    // Eksik ya da farklı yazılan parolada düğme sessiz kalmaz, nedeni altında yazar
    const form = document.querySelector('[data-parola-formu]');
    const hata = document.getElementById('parolaHatasi');
    form.noValidate = true;
    form.addEventListener('input', () => { hata.textContent = ''; });
    form.addEventListener('submit', (e) => {
        const { MevcutParola: eski, YeniParola: yeni, YeniParolaTekrar: tekrar } = form.elements;
        const [kutu, neden] = eski && !eski.value ? [eski, 'Şimdiki parolanı yaz.']
            : yeni.value.length < 8 ? [yeni, yeni.value ? 'Yeni parolan en az 8 karakter olmalı.' : 'Yeni parolanı yaz.']
            : tekrar.value !== yeni.value ? [tekrar, tekrar.value ? 'İki kutuya yazdıkların aynı değil.' : 'Yeni parolanı ikinci kutuya da yaz.']
            : [];
        if (!kutu) return;
        e.preventDefault();
        e.stopPropagation();
        hata.textContent = neden;
        kutu.focus();
    });

    const guc = document.getElementById('parolaGucu');
    const ilkYazi = guc.textContent;
    document.querySelector('[name="YeniParola"]').addEventListener('input', (e) => {
        const p = e.target.value;
        const cesit = [/[a-zçğıöşü]/, /[A-ZÇĞİÖŞÜ]/, /\d/, /[^\p{L}\d]/u].filter(d => d.test(p)).length;
        guc.textContent = !p ? ilkYazi
            : p.length < 8 ? `${8 - p.length} karakter daha yaz.`
            : p.length >= 14 || (p.length >= 10 && cesit >= 3) ? 'Güçlü parola.'
            : 'Kabul edilir, ama daha uzunu daha güvenli.';
    });
})();
