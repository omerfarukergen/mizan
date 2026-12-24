// Notlar: sabitleme, resimler, bağlı işler, biçimli okuma ve kendiliğinden kayıt
(function () {
    'use strict';

    const esc = window.Mizan.escapeHtml;
    const { gonder, tazele } = window.Mizan;

    document.addEventListener('click', async (e) => {
        const dugme = e.target.closest('[data-sabitle]');
        if (!dugme) return;
        const d = await gonder(`/Not/SabitleDegistir?id=${dugme.dataset.sabitle}`);
        if (d.success) await tazele('#notListesi', '[data-parca="listeler"]');
    });

    const form = document.getElementById('notForm');
    if (!form) return;

    const notId = Number(form.dataset.notId);
    const { Baslik: baslik, Icerik: icerik, KategoriId: kategori } = form.elements;
    const sabit = document.querySelector('.anahtar[name="SabitlendiMi"]');

    // Başlık uzayınca alt satıra iner ama tek satır kalır; Enter yazıya geçirir
    baslik.addEventListener('keydown', (e) => {
        if (e.key !== 'Enter') return;
        e.preventDefault();
        icerik.focus();
    });

    // Yazıya ekleme; tarayıcının geri alma düğmesi çalışmaya devam eder
    const yaz = (metin) => {
        if (document.execCommand('insertText', false, metin)) return;
        icerik.setRangeText(metin, icerik.selectionStart, icerik.selectionEnd, 'end');
        icerik.dispatchEvent(new Event('input', { bubbles: true }));
    };

    document.querySelectorAll('[data-bicim]').forEach(b => b.addEventListener('click', () => {
        const isaret = b.dataset.bicim;
        icerik.focus();
        const { value: v, selectionStart: bas, selectionEnd: son } = icerik;
        if (isaret === '**') {
            yaz(`**${v.slice(bas, son)}**`);
            if (bas === son) icerik.setSelectionRange(bas + 2, bas + 2);
            return;
        }
        const satirBasi = v.lastIndexOf('\n', bas - 1) + 1;
        icerik.setSelectionRange(satirBasi, son);
        yaz(v.slice(satirBasi, son).split('\n').map(s => isaret + s).join('\n'));
    }));

    const sablonlar = {
        ders: ['Ders notu', '## Kavramlar\n- \n\n## Örnekler\n- \n\n## Tekrar soruları\n- [ ] '],
        proje: ['Proje planı', '## Amaç\n\n\n## Kararlar\n- \n\n## Yapılacaklar\n- [ ] '],
        haftalik: ['Haftaya bakış', '## İyi gidenler\n- \n\n## Zorlandıklarım\n- \n\n## Gelecek hafta\n1. ']
    };

    // Yazılmış metin silinmez, şablon onun altına eklenir
    document.querySelectorAll('[data-sablon]').forEach(b => b.addEventListener('click', () => {
        const [ad, metin] = sablonlar[b.dataset.sablon];
        if (!baslik.value.trim()) baslik.value = ad;
        icerik.value = icerik.value.trim() ? `${icerik.value.trimEnd()}\n\n${metin}` : metin;
        icerik.focus();
    }));

    // Seçilen resim, kayıtlı notta hemen yüklenir; yeni notta kaydedilince gider
    form.elements.ekGorseller.closest('aside').addEventListener('change', (e) => {
        if (e.target.type !== 'file' || !e.target.files.length) return;
        const yazi = e.target.closest('.dosya').querySelector('small');
        yazi.textContent = notId ? 'Yükleniyor' : e.target.files.length === 1 ? e.target.files[0].name : `${e.target.files.length} resim seçildi`;
        if (notId) form.requestSubmit();
    });

    const resimPenceresi = document.getElementById('resimPenceresi');
    document.addEventListener('click', (e) => {
        const resim = e.target.closest('[data-resim]');
        if (!resim) return;
        resimPenceresi.querySelector('img').src = resim.dataset.resim;
        resimPenceresi.dataset.sil = resim.dataset.resimSil;
        resimPenceresi.showModal();
    });

    resimPenceresi.querySelector('[data-resmi-sil]').addEventListener('click', async () => {
        resimPenceresi.close();
        if (!(await window.mizanConfirm('Resmi sil', 'Bu resim nottan ve diskten silinecek. Geri alınamaz.', 'Sil'))) return;
        const yol = resimPenceresi.dataset.sil;
        const d = await gonder(yol);
        if (d.success) document.querySelector(`[data-resim-sil="${yol}"]`).remove();
        else window.mizanToast(d.message, 'error');
    });

    if (!notId) return;

    const isForm = document.getElementById('notIsForm');
    isForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        const ad = isForm.elements.baslik;
        const d = await gonder('/Not/NotaGorevEkle', { notKaydiId: notId, baslik: ad.value.trim() });
        if (!d.success) return window.mizanToast(d.message, 'error');
        ad.value = '';
        window.Mizan.menuSayilari();
        await tazele('#notIsleri');
    });

    // ---------- Biçimli okuma: metin önce kaçırılır, yalnız bilinen etiketler üretilir ----------
    function sanitizeUrl(rawUrl) {
        const trimmed = String(rawUrl || '').trim();
        if (!trimmed) return null;
        // Kontrol karakterleri ve boşluk hilelerini temizle
        const normalized = trimmed.replace(/[\u0000-\u001F\u007F\s]+/g, '').toLowerCase();
        if (
            normalized.startsWith('http://') ||
            normalized.startsWith('https://') ||
            normalized.startsWith('mailto:') ||
            normalized.startsWith('/') ||
            normalized.startsWith('#')
        ) {
            return trimmed;
        }
        return null;
    }

    function renderInlineMarkdown(rawLine) {
        const codeTokens = [];
        // Önce satır içi kod parçalarını güvenli şekilde ayır
        let safe = esc(rawLine).replace(/`([^`]+)`/g, (_, code) => {
            const idx = codeTokens.length;
            codeTokens.push(`<code>${code}</code>`);
            return `\u0000CODE${idx}\u0000`;
        });

        // Linkler: [metin](url) — yalnızca güvenli protokollere izin verilir
        safe = safe.replace(/\[([^\]]+)\]\(([^)]+)\)/g, (_, label, rawHref) => {
            // esc() &amp; dönüştürmüş olabilir; URL kontrolünde yalnızca güvenli href kullan
            const decodedHref = rawHref.replace(/&amp;/g, '&');
            const cleanHref = sanitizeUrl(decodedHref);
            if (!cleanHref) {
                return label;
            }
            const external = /^https?:\/\//i.test(cleanHref);
            const attrs = external ? ' target="_blank" rel="noopener noreferrer"' : '';
            return `<a href="${esc(cleanHref)}"${attrs}>${label}</a>`;
        });

        // Kalın, italik, üstü çizili
        safe = safe
            .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
            .replace(/__([^_]+)__/g, '<strong>$1</strong>')
            .replace(/~~([^~]+)~~/g, '<del>$1</del>')
            .replace(/(^|[^\*])\*([^*]+)\*(?!\*)/g, '$1<em>$2</em>')
            .replace(/(^|[^_])_([^_]+)_(?!_)/g, '$1<em>$2</em>');

        // Satır içi kodları geri koy
        safe = safe.replace(/\u0000CODE(\d+)\u0000/g, (_, idx) => codeTokens[Number(idx)] || '');
        return safe;
    }

    function renderSafeMarkdown(markdown) {
        if (!markdown || !markdown.trim()) {
            return '<p class="soluk">Bu notta yazı yok.</p>';
        }

        const lines = String(markdown).replace(/\r\n?/g, '\n').split('\n');
        const out = [];
        let i = 0;

        while (i < lines.length) {
            const line = lines[i];

            // 1. Kod bloğu (``` ... ```)
            const fenceMatch = line.match(/^```([\w+-]*)\s*$/);
            if (fenceMatch) {
                const lang = fenceMatch[1] ? ` data-lang="${esc(fenceMatch[1])}"` : '';
                const codeLines = [];
                i++;
                while (i < lines.length && !/^```\s*$/.test(lines[i])) {
                    codeLines.push(esc(lines[i]));
                    i++;
                }
                i++; // kapanış ```
                out.push(`<pre${lang}><code>${codeLines.join('\n')}</code></pre>`);
                continue;
            }

            // 2. Boş satır
            if (!line.trim()) {
                i++;
                continue;
            }

            // 3. Başlıklar (# .. ####)
            const hMatch = line.match(/^(#{1,4})\s+(.+)$/);
            if (hMatch) {
                const lvl = hMatch[1].length;
                out.push(`<h${lvl}>${renderInlineMarkdown(hMatch[2].trim())}</h${lvl}>`);
                i++;
                continue;
            }

            // 4. Yatay çizgi
            if (/^(\-{3,}|\*{3,}|_{3,})\s*$/.test(line.trim())) {
                out.push('<hr />');
                i++;
                continue;
            }

            // 5. Alıntı (> ...)
            if (/^\s*>\s?/.test(line)) {
                const quoteLines = [];
                while (i < lines.length && /^\s*>\s?/.test(lines[i])) {
                    quoteLines.push(renderInlineMarkdown(lines[i].replace(/^\s*>\s?/, '')));
                    i++;
                }
                out.push(`<blockquote>${quoteLines.join('<br />')}</blockquote>`);
                continue;
            }

            // 6. Tablo (| a | b | + |---|---|)
            if (
                line.includes('|') &&
                i + 1 < lines.length &&
                /^\s*\|?[\s:-]+\|[\s|:-]*$/.test(lines[i + 1])
            ) {
                const parseRow = (r) => r.trim().replace(/^\||\|$/g, '').split('|').map(c => c.trim());
                const headers = parseRow(line);
                i += 2;
                const bodyRows = [];
                while (i < lines.length && lines[i].includes('|') && lines[i].trim()) {
                    bodyRows.push(parseRow(lines[i]));
                    i++;
                }
                const thead = `<thead><tr>${headers.map(h => `<th>${renderInlineMarkdown(h)}</th>`).join('')}</tr></thead>`;
                const tbody = bodyRows.length
                    ? `<tbody>${bodyRows.map(r => `<tr>${headers.map((_, ci) => `<td>${renderInlineMarkdown(r[ci] || '')}</td>`).join('')}</tr>`).join('')}</tbody>`
                    : '';
                out.push(`<div class="tablo"><table>${thead}${tbody}</table></div>`);
                continue;
            }

            // 7. Yapılacak listesi & Madde işaretli liste
            if (/^\s*[-*+]\s+/.test(line)) {
                const items = [];
                while (i < lines.length && /^\s*[-*+]\s+/.test(lines[i])) {
                    const body = lines[i].replace(/^\s*[-*+]\s+/, '');
                    const taskMatch = body.match(/^\[( |x|X)\]\s*(.*)$/);
                    if (taskMatch) {
                        const checked = taskMatch[1].toLowerCase() === 'x';
                        items.push(`<li class="yapilacak"><label><input type="checkbox" data-satir="${i}"${checked ? ' checked' : ''} /><span>${renderInlineMarkdown(taskMatch[2])}</span></label></li>`);
                    } else {
                        items.push(`<li>${renderInlineMarkdown(body)}</li>`);
                    }
                    i++;
                }
                out.push(`<ul>${items.join('')}</ul>`);
                continue;
            }

            // 8. Numaralı liste
            if (/^\s*\d+\.\s+/.test(line)) {
                const items = [];
                while (i < lines.length && /^\s*\d+\.\s+/.test(lines[i])) {
                    const body = lines[i].replace(/^\s*\d+\.\s+/, '');
                    items.push(`<li>${renderInlineMarkdown(body)}</li>`);
                    i++;
                }
                out.push(`<ol>${items.join('')}</ol>`);
                continue;
            }

            // 9. Paragraf
            const pLines = [];
            while (
                i < lines.length &&
                lines[i].trim() &&
                !/^(#{1,4}\s+|```|\s*>\s?|\s*[-*+]\s+|\s*\d+\.\s+|(\-{3,}|\*{3,}|_{3,})\s*$)/.test(lines[i])
            ) {
                pLines.push(renderInlineMarkdown(lines[i]));
                i++;
            }
            out.push(`<p>${pLines.join('<br />')}</p>`);
        }

        return out.join('\n');
    }

    // ---------- Yaz / Oku ----------
    const oku = document.getElementById('notOku');
    const ANAHTAR = 'mizan_note_md_mode';

    const gorunum = (okunuyor) => {
        if (okunuyor) oku.innerHTML = renderSafeMarkdown(icerik.value);
        oku.hidden = !okunuyor;
        icerik.hidden = okunuyor;
        form.classList.toggle('okunuyor', okunuyor);
        document.querySelector(`[name="gorunum"][value="${okunuyor ? 'oku' : 'yaz'}"]`).checked = true;
        localStorage.setItem(ANAHTAR, okunuyor ? 'oku' : 'yaz');
    };

    document.querySelectorAll('[name="gorunum"]').forEach(r => r.addEventListener('change', () => gorunum(r.value === 'oku')));
    if (localStorage.getItem(ANAHTAR) === 'oku' && icerik.value.trim()) gorunum(true);

    // Okurken yapılacak satırına basınca işaretlenir
    oku.addEventListener('change', (e) => {
        const satirlar = icerik.value.split('\n');
        const n = Number(e.target.dataset.satir);
        satirlar[n] = satirlar[n].replace(/\[[ xX]\]/, e.target.checked ? '[x]' : '[ ]');
        icerik.value = satirlar.join('\n');
        degisti();
    });

    // ---------- Kendiliğinden kayıt ----------
    const durum = document.getElementById('notDurum');
    let sayac = null;
    let surum = 0;
    let kayitli = 0;
    let suruyor = false;

    const govde = () => ({
        id: notId,
        baslik: baslik.value.trim(),
        icerik: icerik.value,
        kategoriId: Number(kategori.value) || null,
        sabitlendiMi: sabit.checked
    });

    async function kaydet() {
        clearTimeout(sayac);
        if (suruyor || surum === kayitli) return;
        if (!baslik.value.trim()) {
            durum.textContent = 'Kaydetmek için başlık yaz';
            return;
        }
        const giden = surum;
        suruyor = true;
        durum.textContent = 'Kaydediliyor';
        try {
            const d = await gonder('/Not/OtomatikKaydet', govde());
            if (!d.success) throw new Error(d.message);
            kayitli = giden;
            durum.textContent = `${d.saat}, kaydedildi`;
        } catch {
            durum.textContent = 'Kaydedilemedi';
        } finally {
            suruyor = false;
        }
        // Kaydederken yazılanlar bir sonraki kayda kalır
        if (kayitli === giden && surum !== giden) kaydet();
    }

    function degisti() {
        surum++;
        durum.textContent = 'Kaydedilmedi';
        clearTimeout(sayac);
        sayac = setTimeout(kaydet, 1500);
    }

    [baslik, icerik].forEach(a => a.addEventListener('input', degisti));
    [kategori, sabit].forEach(a => a.addEventListener('change', degisti));

    document.addEventListener('keydown', (e) => {
        if (!(e.ctrlKey || e.metaKey) || e.key.toLowerCase() !== 's') return;
        e.preventDefault();
        surum++;
        kaydet();
    });

    let gonderildi = false;
    form.addEventListener('submit', () => {
        gonderildi = true;
        clearTimeout(sayac);
    });

    // Sayfadan çıkarken son yazılanlar kaybolmasın
    window.addEventListener('pagehide', () => {
        if (gonderildi || surum === kayitli || !baslik.value.trim()) return;
        window.mizanFetch('/Not/OtomatikKaydet', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(govde()),
            keepalive: true
        }).catch(() => { });
    });
})();
