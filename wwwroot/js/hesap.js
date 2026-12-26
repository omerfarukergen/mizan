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
