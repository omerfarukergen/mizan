// Mizan Notes: Not Sabitleme, Kapak/Görsel Silme, Şablonlar, Nota Görev Ekleme, XSS-Güvenli Markdown Önizleme & Ctrl+S Otomatik Kayıt
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    // 1. Not Sabitleme AJAX
    document.addEventListener('click', async (e) => {
        const btn = e.target.closest('[data-toggle-pin]');
        if (!btn) return;

        const id = btn.getAttribute('data-toggle-pin');
        btn.disabled = true;

        try {
            const res = await window.mizanFetch(`/Not/SabitleDegistir?id=${encodeURIComponent(id)}`, {
                method: 'POST'
            });
            const data = await res.json();

            if (data.success) {
                btn.textContent = data.sabitlendiMi ? 'Sabitlendi' : 'Sabitle';
                btn.classList.toggle('badge-amber', data.sabitlendiMi);
            }
        } catch (err) {
            console.error('Sabitleme güncellenemedi:', err);
        } finally {
            btn.disabled = false;
        }
    });

    // 2. Kapak Kaldırma & Ek Görsel Silme
    document.addEventListener('click', async (e) => {
        const removeCover = e.target.closest('[data-remove-note-cover]');
        if (removeCover) {
            const id = removeCover.getAttribute('data-remove-note-cover');
            if (!(await window.mizanConfirm('Kapağı Kaldır', 'Notun kapak görselini kaldırmak istiyor musunuz?', 'Kaldır'))) return;
            const res = await window.mizanFetch(`/Not/KapakKaldir?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                removeCover.closest('.note-cover-wrap')?.remove();
            }
            return;
        }

        const delImg = e.target.closest('[data-delete-note-img]');
        if (delImg) {
            const id = delImg.getAttribute('data-delete-note-img');
            if (!(await window.mizanConfirm('Görseli Sil', 'Bu ek görseli silmek istiyor musunuz?', 'Sil'))) return;
            const res = await window.mizanFetch(`/Not/GorselSil?id=${encodeURIComponent(id)}`, { method: 'POST' });
            const data = await res.json();
            if (data.success) {
                delImg.closest('.note-gallery-item')?.remove();
            }
        }
    });

    // 3. Not Şablonları
    const templates = {
        ders: {
            baslik: 'Ders Notu — [Konu Adı]',
            icerik: '## Temel Kavramlar\n- \n\n## Önemli Noktalar & Örnekler\n- \n\n## Tekrar Edilecek Sorular\n- [ ] '
        },
        proje: {
            baslik: 'Proje / Toplantı Planı — [Başlık]',
            icerik: '## Amaç ve Kapsam\n\n## Alınan Kararlar\n- \n\n## Aksiyon Adımları\n- [ ] \n- [ ] '
        },
        haftalik: {
            baslik: 'Haftalık Değerlendirme',
            icerik: '## Bu Hafta Neler İyi Gitti?\n- \n\n## Zorlandığım Noktalar\n- \n\n## Gelecek Haftanın 3 Ana Odağı\n1. \n2. \n3. '
        }
    };

    document.addEventListener('click', (e) => {
        const btn = e.target.closest('[data-note-template]');
        if (!btn) return;
        const key = btn.getAttribute('data-note-template');
        const tpl = templates[key];
        if (!tpl) return;
        const bInput = document.getElementById('notBaslikInput');
        const iInput = document.getElementById('notIcerikInput');
        if (bInput && !bInput.value.trim()) bInput.value = tpl.baslik;
        if (iInput) iInput.value = tpl.icerik;
    });

    // 4. Nota Görev Ekleme
    const noteLinkTaskForm = document.getElementById('noteLinkTaskForm');
    const noteLinkTaskInput = document.getElementById('noteLinkTaskInput');
    const noteLinkedTasksList = document.getElementById('noteLinkedTasksList');

    if (noteLinkTaskForm && noteLinkTaskInput && noteLinkedTasksList) {
        noteLinkTaskForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const baslik = noteLinkTaskInput.value.trim();
            const notKaydiId = Number(noteLinkTaskForm.getAttribute('data-not-id'));
            if (!baslik) return;

            const res = await window.mizanFetch('/Not/NotaGorevEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ notKaydiId, baslik })
            });
            const data = await res.json();
            if (data.success) {
                const empty = noteLinkedTasksList.querySelector('.empty-state');
                if (empty) empty.remove();

                const row = document.createElement('div');
                row.className = 'mizan-list-item';
                row.setAttribute('data-gorev-row', data.id);
                row.style.padding = '10px 14px';
                row.innerHTML = `
                    <div style="display:flex;align-items:center;gap:10px;">
                        <button type="button" class="task-check-btn" data-toggle-gorev="${data.id}">✓</button>
                        <a href="/Gorev/Duzenle/${data.id}" class="task-title" style="font-size:13.5px;">${esc(data.baslik)}</a>
                    </div>
                    <span class="mizan-badge badge-muted">Orta</span>`;
                noteLinkedTasksList.prepend(row);
                noteLinkTaskInput.value = '';
            }
        });
    }

    // ==================== 5. XSS-GÜVENLİ MARKDOWN ÖNİZLEME ====================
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
                return `<span class="md-blocked-link">${label}</span>`;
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
            return '<div class="md-empty-hint">Önizleme burada canlı olarak görünecek. Başlık, liste, görev kutusu (`- [ ]`), tablo veya kod bloğu ekleyebilirsin.</div>';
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
                out.push(`<pre class="md-code-block"${lang}><code>${codeLines.join('\n')}</code></pre>`);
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
                out.push(`<div class="md-table-wrap"><table>${thead}${tbody}</table></div>`);
                continue;
            }

            // 7. Yapılacak listesi & Madde işaretli liste
            if (/^\s*[-*+]\s+/.test(line)) {
                const items = [];
                let hasTask = false;
                while (i < lines.length && /^\s*[-*+]\s+/.test(lines[i])) {
                    const body = lines[i].replace(/^\s*[-*+]\s+/, '');
                    const taskMatch = body.match(/^\[( |x|X)\]\s*(.*)$/);
                    if (taskMatch) {
                        hasTask = true;
                        const checked = taskMatch[1].toLowerCase() === 'x';
                        items.push(`<li class="md-task-item ${checked ? 'done' : ''}"><span class="md-task-box">${checked ? '✓' : ''}</span><span>${renderInlineMarkdown(taskMatch[2])}</span></li>`);
                    } else {
                        items.push(`<li>${renderInlineMarkdown(body)}</li>`);
                    }
                    i++;
                }
                out.push(`<ul class="${hasTask ? 'md-task-list' : ''}">${items.join('')}</ul>`);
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

    // ==================== 6. GÖRÜNÜM MODU + OTOMATİK KAYIT + CTRL+S ====================
    const editorSurface = document.getElementById('notEditorSurface');
    const editorWrap = document.getElementById('notEditorWrap');
    const baslikInput = document.getElementById('notBaslikInput');
    const icerikInput = document.getElementById('notIcerikInput');
    const katSelect = document.getElementById('notKategoriSelect');
    const sabitCheck = document.getElementById('notSabitCheck');
    const previewEl = document.getElementById('notMarkdownPreview');
    const statusEl = document.getElementById('notAutosaveStatus');
    const duzenleForm = document.getElementById('notDuzenleForm');

    if (editorSurface && icerikInput && previewEl) {
        const MODE_KEY = 'mizan_note_md_mode';
        const notId = Number(editorSurface.getAttribute('data-not-id'));
        let autosaveTimer = null;
        let isDirty = false;
        let isSaving = false;
        let queuedSave = false;

        function updatePreview() {
            previewEl.innerHTML = renderSafeMarkdown(icerikInput.value);
        }

        function setMode(mode) {
            const isNarrow = window.innerWidth < 860;
            const effective = (mode === 'split' && isNarrow) ? 'edit' : mode;
            editorSurface.classList.remove('mode-edit', 'mode-split', 'mode-preview');
            editorSurface.classList.add(`mode-${effective}`);
            if (editorWrap) editorWrap.classList.toggle('md-split-active', effective === 'split');

            document.querySelectorAll('[data-md-mode]').forEach(btn => {
                btn.classList.toggle('active', btn.getAttribute('data-md-mode') === effective);
            });

            if (effective !== 'edit') updatePreview();
            try { localStorage.setItem(MODE_KEY, mode); } catch { /* ignore */ }
        }

        document.querySelectorAll('[data-md-mode]').forEach(btn => {
            btn.addEventListener('click', () => setMode(btn.getAttribute('data-md-mode') || 'edit'));
        });

        window.addEventListener('resize', () => {
            if (window.innerWidth < 860 && editorSurface.classList.contains('mode-split')) {
                setMode('edit');
            }
        });

        // Kayıtlı görünüm modunu yükle
        const savedMode = localStorage.getItem(MODE_KEY) || 'edit';
        setMode(savedMode);
        updatePreview();

        function setSaveStatus(text, stateClass) {
            if (!statusEl) return;
            statusEl.textContent = text;
            statusEl.className = `not-save-status ${stateClass || ''}`;
        }

        async function saveNoteAjax(manualTrigger) {
            if (!notId || !baslikInput) return;
            const baslik = baslikInput.value.trim();
            if (!baslik) {
                if (manualTrigger && window.mizanToast) {
                    window.mizanToast('Otomatik kayıt için not başlığı boş olamaz.', 'warning');
                }
                return;
            }

            if (isSaving) {
                queuedSave = true;
                return;
            }

            isSaving = true;
            queuedSave = false;
            clearTimeout(autosaveTimer);
            setSaveStatus('Kaydediliyor...', 'saving');

            try {
                const payload = {
                    id: notId,
                    baslik,
                    icerik: icerikInput.value,
                    kategoriId: katSelect && katSelect.value ? Number(katSelect.value) : null,
                    sabitlendiMi: !!(sabitCheck && sabitCheck.checked)
                };

                const res = await window.mizanFetch('/Not/OtomatikKaydet', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
                });
                const data = await res.json();

                if (data.success) {
                    isDirty = false;
                    setSaveStatus(`Kaydedildi · ${data.saat}`, 'saved');
                    if (manualTrigger && window.mizanToast) {
                        window.mizanToast(`Not kaydedildi (${data.saat}).`, 'success');
                    }
                } else {
                    setSaveStatus('Kaydedilemedi', 'unsaved');
                    if (manualTrigger && window.mizanToast) {
                        window.mizanToast(data.message || 'Not kaydedilemedi.', 'error');
                    }
                }
            } catch (err) {
                console.error('Otomatik kayıt hatası:', err);
                setSaveStatus('Kaydedilmemiş değişiklik', 'unsaved');
            } finally {
                isSaving = false;
                if (queuedSave) {
                    saveNoteAjax(false);
                }
            }
        }

        function scheduleAutosave() {
            isDirty = true;
            setSaveStatus('Kaydedilmemiş değişiklik', 'unsaved');
            if (!editorSurface.classList.contains('mode-edit')) {
                updatePreview();
            }
            clearTimeout(autosaveTimer);
            autosaveTimer = setTimeout(() => {
                if (isDirty) saveNoteAjax(false);
            }, 2500);
        }

        baslikInput?.addEventListener('input', scheduleAutosave);
        icerikInput.addEventListener('input', scheduleAutosave);
        katSelect?.addEventListener('change', scheduleAutosave);
        sabitCheck?.addEventListener('change', scheduleAutosave);

        // Ctrl+S / Cmd+S yakala ve anında kaydet
        document.addEventListener('keydown', (e) => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
                e.preventDefault();
                saveNoteAjax(true);
            }
        });

        // Manuel form gönderiminde (görsel yükleme vb.) bekleyen zamanlayıcıyı iptal et
        duzenleForm?.addEventListener('submit', () => {
            clearTimeout(autosaveTimer);
        });
    }
})();
