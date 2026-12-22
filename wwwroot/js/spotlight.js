// Mizan Spotlight: Doğal Dil Asistan Çubuğu (Gemini AI + Yerel Fallback) & Ctrl+K Hızlı Komut Penceresi
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    // ==================== 1. SPOTLIGHT ASİSTAN ====================
    const spotlightForm = document.getElementById('spotlightForm');
    const spotlightInput = document.getElementById('spotlightInput');
    const spotlightPopover = document.getElementById('spotlightPopover');
    const spotlightReplyText = document.getElementById('spotlightReplyText');
    const spotlightPills = document.getElementById('spotlightPills');
    const spotlightClose = document.getElementById('spotlightClose');
    const spotlightSourceBadge = document.getElementById('spotlightSourceBadge');
    const spotlightSaveAllBtn = document.getElementById('spotlightSaveAllBtn');
    const spotlightFallbackHint = document.getElementById('spotlightFallbackHint');

    if (spotlightClose && spotlightPopover) {
        spotlightClose.addEventListener('click', () => {
            spotlightPopover.classList.remove('visible');
        });
    }

    if (spotlightForm && spotlightInput) {
        let pendingCardSavers = [];

        const turEtiketleri = {
            Harcama: 'Harcama',
            Gelir: 'Gelir',
            Gorev: 'Görev',
            Not: 'Not',
            Aliskanlik: 'Alışkanlık',
            GelenKutusu: 'Gelen Kutusu'
        };

        async function saveSpotlightItem(islem, cardEl, btnEl) {
            if (cardEl.classList.contains('saved')) return true;
            btnEl.disabled = true;
            btnEl.innerHTML = '<span class="mizan-spinner"></span>';

            try {
                const saveRes = await window.mizanFetch('/Ajanda/AsistanIslemKaydet', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(islem)
                });
                const saveData = await saveRes.json();

                if (saveData.success) {
                    cardEl.classList.add('saved');
                    btnEl.textContent = '✓ Kaydedildi';
                    btnEl.className = 'btn-mizan btn-mizan-ghost btn-sm';
                    btnEl.style.color = 'var(--accent-emerald)';

                    if (typeof saveData.netBakiye === 'number') {
                        window.mizanUpdateSummary(undefined, saveData.netBakiye);
                        appendExpenseToTodayList(saveData);
                    }
                    if (typeof saveData.bekleyenSayisi === 'number') {
                        window.mizanUpdateSummary(saveData.bekleyenSayisi, undefined);
                        appendTaskToTodayList(saveData);
                    }
                    if (typeof saveData.inboxSayisi === 'number' && window.mizanUpdateInboxBadge) {
                        window.mizanUpdateInboxBadge(saveData.inboxSayisi);
                    }
                    if (window.mizanToast) {
                        if (saveData.warning) {
                            window.mizanToast(saveData.warning, 'warning');
                        } else {
                            window.mizanToast(saveData.message || `${saveData.baslik} kaydedildi.`, 'success');
                        }
                    }
                    return true;
                } else {
                    btnEl.disabled = false;
                    btnEl.textContent = 'Kaydet';
                    if (window.mizanToast) window.mizanToast(saveData.message || 'Kaydedilemedi.', 'error');
                    return false;
                }
            } catch (err) {
                btnEl.disabled = false;
                btnEl.textContent = 'Kaydet';
                console.error('İşlem kaydedilemedi:', err);
                return false;
            }
        }

        if (spotlightSaveAllBtn) {
            spotlightSaveAllBtn.addEventListener('click', async () => {
                if (pendingCardSavers.length === 0) return;
                spotlightSaveAllBtn.disabled = true;
                spotlightSaveAllBtn.innerHTML = '<span class="mizan-spinner"></span> Kaydediliyor...';
                for (const fn of pendingCardSavers) {
                    await fn();
                }
                spotlightSaveAllBtn.style.display = 'none';
                spotlightSaveAllBtn.disabled = false;
                spotlightSaveAllBtn.textContent = 'Tümünü Kaydet';
            });
        }

        spotlightForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const mesaj = spotlightInput.value.trim();
            if (!mesaj) return;

            const submitBtn = spotlightForm.querySelector('button[type="submit"]');
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="mizan-spinner"></span>';
            }

            try {
                const res = await window.mizanFetch('/Ajanda/AsistanaSor', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ mesaj })
                });
                const data = await res.json();

                if (data.success && spotlightPopover && spotlightReplyText && spotlightPills) {
                    const kaynak = data.kaynak === 'AI' ? 'AI' : 'Yerel';
                    const kaynakSinif = kaynak === 'AI' ? 'ai' : 'local';

                    if (spotlightSourceBadge) {
                        spotlightSourceBadge.textContent = kaynak;
                        spotlightSourceBadge.className = `spotlight-source-badge ${kaynakSinif}`;
                        spotlightSourceBadge.title = data.fallbackNedeni
                            ? `Yerel yedek mod devrede: ${data.fallbackNedeni}`
                            : (kaynak === 'AI' ? 'Gemini AI ile analiz edildi' : 'Yerel analiz');
                        spotlightSourceBadge.style.display = 'inline-block';
                    }

                    if (spotlightFallbackHint) {
                        if (data.fallbackNedeni) {
                            console.info('[Mizan Asistan Fallback]', data.fallbackNedeni);
                            spotlightFallbackHint.textContent = `ℹ️ Yerel mod: ${data.fallbackNedeni}`;
                            spotlightFallbackHint.style.display = 'block';
                        } else {
                            spotlightFallbackHint.style.display = 'none';
                        }
                    }

                    spotlightReplyText.textContent = data.yanitMetni;
                    spotlightPills.innerHTML = '';
                    pendingCardSavers = [];

                    const cur = document.body.getAttribute('data-currency') || '₺';

                    // OKUMA / SORGULAMA (READ INTENT) YANIT KARTI
                    if (data.niyetTipi === 'Sorgu' && data.sorguYanit) {
                        const sq = data.sorguYanit;
                        const moneyHidden = localStorage.getItem('mizan_hide_money') === '1';
                        const pb = sq.paraBirimi || cur;
                        const maskIfNeeded = (val, isMoney) => (isMoney && moneyHidden) ? `•••• ${pb}` : val;

                        const queryCard = document.createElement('div');
                        queryCard.className = 'spotlight-query-card';

                        let metricsHtml = '';
                        if (sq.metrikler && sq.metrikler.length > 0) {
                            metricsHtml = `<div class="spotlight-query-metrics">${sq.metrikler.map(m => {
                                const cls = m.renkSinif === 'emerald'
                                    ? 'color:var(--accent-emerald);'
                                    : m.renkSinif === 'danger'
                                        ? 'color:var(--accent-danger);'
                                        : '';
                                const moneyAttrs = m.paraMi
                                    ? `class="mizan-money" data-real="${esc(m.deger)}" data-currency="${esc(pb)}"`
                                    : '';
                                return `<div class="spotlight-query-metric">
                                    <span class="sq-metric-label">${esc(m.etiket)}</span>
                                    <strong ${moneyAttrs} style="font-size:14px;${cls}">${esc(maskIfNeeded(m.deger, m.paraMi))}</strong>
                                </div>`;
                            }).join('')}</div>`;
                        }

                        let itemsHtml = '';
                        if (sq.ogeler && sq.ogeler.length > 0) {
                            itemsHtml = `<div class="spotlight-query-items">${sq.ogeler.map(o => {
                                const targetAttr = o.hariciUrl ? ' target="_blank" rel="noopener noreferrer"' : '';
                                const titleHtml = o.url
                                    ? `<a href="${esc(o.url)}"${targetAttr} class="sq-item-title">${esc(o.baslik)}</a>`
                                    : `<span class="sq-item-title">${esc(o.baslik)}</span>`;
                                return `<div class="spotlight-query-item">
                                    <div style="min-width:0;flex:1;">
                                        ${titleHtml}
                                        ${o.altBilgi ? `<div class="sq-item-sub">${esc(o.altBilgi)}</div>` : ''}
                                    </div>
                                    ${o.rozet ? `<span class="mizan-badge badge-muted" style="flex-shrink:0;">${esc(o.rozet)}</span>` : ''}
                                </div>`;
                            }).join('')}</div>`;
                        }

                        const mainValHtml = sq.anaDeger && (!sq.metrikler || sq.metrikler.length === 0)
                            ? `<div class="spotlight-query-mainval ${sq.paraDegeriMi ? 'mizan-money' : ''}" ${sq.paraDegeriMi ? `data-real="${esc(sq.anaDeger)}" data-currency="${esc(pb)}"` : ''}>${esc(maskIfNeeded(sq.anaDeger, sq.paraDegeriMi))}</div>`
                            : '';

                        queryCard.innerHTML = `
                            <div class="spotlight-query-head">
                                <div style="font-weight:600;font-size:13.5px;color:var(--text-primary);">${esc(sq.baslik)}</div>
                                <span class="spotlight-source-badge ${kaynakSinif}" title="${esc(data.fallbackNedeni || (kaynak === 'AI' ? 'Gemini AI' : 'Yerel'))}">${kaynak}</span>
                            </div>
                            ${mainValHtml}
                            ${metricsHtml}
                            ${itemsHtml}
                            <div class="spotlight-query-foot">
                                <a href="${esc(sq.ilgiliSayfaUrl || '/Ajanda/Index')}" class="btn-mizan btn-mizan-secondary btn-sm">${esc(sq.ilgiliSayfaMetni || 'Detayları Gör →')}</a>
                            </div>`;

                        spotlightPills.appendChild(queryCard);

                        if (spotlightSaveAllBtn) {
                            spotlightSaveAllBtn.style.display = 'none';
                        }

                        spotlightPopover.classList.add('visible');
                        spotlightInput.value = '';
                        return;
                    }

                    const islemler = data.islemler || [];

                    islemler.forEach(item => {
                        const card = document.createElement('div');
                        card.className = 'spotlight-action-card';

                        if (item.tur === 'Gorev') {
                            card.classList.add('spotlight-task-card');
                            const tarihVal = item.tarih || new Date().toISOString().slice(0, 10);
                            const hatirlatmaVal = item.hatirlatmaZamani || `${tarihVal}T${item.saat || '09:00'}`;
                            const emailChecked = item.emailHatirlatmaAktif !== false;
                            const oncelikVal = item.oncelik || 'Orta';

                            card.innerHTML = `
                                <div class="spotlight-task-top">
                                    <div style="display:flex;align-items:center;gap:8px;flex:1;min-width:0;">
                                        <span class="spotlight-card-icon">${esc(item.ikon || '✅')}</span>
                                        <input type="text" class="mizan-input spotlight-inline-input" data-field="baslik" value="${esc(item.baslik)}" placeholder="Görev başlığı..." />
                                    </div>
                                    <div class="spotlight-card-right">
                                        <span class="spotlight-source-badge ${kaynakSinif}" title="${esc(data.fallbackNedeni || (kaynak === 'AI' ? 'Gemini AI' : 'Yerel'))}">${kaynak}</span>
                                        <button type="button" class="btn-mizan btn-mizan-primary btn-sm" data-card-save>Kaydet</button>
                                    </div>
                                </div>
                                <div class="spotlight-task-fields">
                                    <label class="spotlight-field">
                                        <span>Son Tarih</span>
                                        <input type="date" class="mizan-input spotlight-inline-input" data-field="tarih" value="${esc(tarihVal)}" />
                                    </label>
                                    <label class="spotlight-field">
                                        <span>Hatırlatma Zamanı</span>
                                        <input type="datetime-local" class="mizan-input spotlight-inline-input" data-field="hatirlatmaZamani" value="${esc(hatirlatmaVal)}" ${emailChecked ? '' : 'disabled'} />
                                    </label>
                                    <label class="spotlight-field">
                                        <span>Öncelik</span>
                                        <select class="mizan-select spotlight-inline-input" data-field="oncelik">
                                            <option value="Dusuk" ${oncelikVal === 'Dusuk' ? 'selected' : ''}>Düşük</option>
                                            <option value="Orta" ${oncelikVal === 'Orta' ? 'selected' : ''}>Orta</option>
                                            <option value="Yuksek" ${oncelikVal === 'Yuksek' ? 'selected' : ''}>Yüksek</option>
                                        </select>
                                    </label>
                                    <label class="spotlight-checkbox-field">
                                        <input type="checkbox" data-field="emailHatirlatmaAktif" ${emailChecked ? 'checked' : ''} />
                                        <span>🔔 E-posta ile hatırlat</span>
                                    </label>
                                </div>`;

                            const tarihInput = card.querySelector('[data-field="tarih"]');
                            const hatInput = card.querySelector('[data-field="hatirlatmaZamani"]');
                            const emailChk = card.querySelector('[data-field="emailHatirlatmaAktif"]');
                            const saveBtn = card.querySelector('[data-card-save]');

                            emailChk?.addEventListener('change', () => {
                                if (hatInput) hatInput.disabled = !emailChk.checked;
                            });

                            tarihInput?.addEventListener('change', () => {
                                if (tarihInput.value && hatInput) {
                                    const mevcutSaat = (hatInput.value && hatInput.value.length >= 16)
                                        ? hatInput.value.slice(11, 16)
                                        : '09:00';
                                    hatInput.value = `${tarihInput.value}T${mevcutSaat}`;
                                }
                            });

                            const saver = () => {
                                const updated = Object.assign({}, item, {
                                    baslik: card.querySelector('[data-field="baslik"]')?.value.trim() || item.baslik,
                                    tarih: tarihInput?.value || null,
                                    hatirlatmaZamani: emailChk?.checked ? (hatInput?.value || null) : null,
                                    emailHatirlatmaAktif: Boolean(emailChk?.checked),
                                    oncelik: card.querySelector('[data-field="oncelik"]')?.value || 'Orta'
                                });
                                return saveSpotlightItem(updated, card, saveBtn);
                            };
                            saveBtn.addEventListener('click', saver);
                            pendingCardSavers.push(saver);
                        } else {
                            const turAd = item.tekrarEdenMi
                                ? `Tekrar Eden ${turEtiketleri[item.tur] || item.tur} (${item.periyot || 'Aylik'})`
                                : (turEtiketleri[item.tur] || item.tur);

                            const metaParts = [turAd];
                            if (item.tutar && Number(item.tutar) > 0) {
                                const tStr = Number(item.tutar).toLocaleString('tr-TR', { minimumFractionDigits: 0, maximumFractionDigits: 2 });
                                metaParts.push(`${item.tur === 'Gelir' ? '+' : '-'}${tStr} ${cur}`);
                            }
                            if (item.kategoriAdi) metaParts.push(item.kategoriAdi);
                            if (item.tarih) metaParts.push(item.tarih);

                            card.innerHTML = `
                                <div class="spotlight-card-main">
                                    <span class="spotlight-card-icon">${esc(item.ikon || '✦')}</span>
                                    <div style="min-width:0;">
                                        <div class="spotlight-card-title">${esc(item.baslik)}</div>
                                        <div class="spotlight-card-meta">${metaParts.map(m => `<span>${esc(m)}</span>`).join('<span>·</span>')}</div>
                                        ${item.kisaAciklama ? `<div style="font-size:11.5px;color:var(--text-secondary);margin-top:2px;">${esc(item.kisaAciklama)}</div>` : ''}
                                    </div>
                                </div>
                                <div class="spotlight-card-right">
                                    <span class="spotlight-source-badge ${kaynakSinif}" title="${esc(data.fallbackNedeni || (kaynak === 'AI' ? 'Gemini AI' : 'Yerel'))}">${kaynak}</span>
                                    <button type="button" class="btn-mizan btn-mizan-secondary btn-sm">Kaydet</button>
                                </div>`;

                            const saveBtn = card.querySelector('button');
                            const saver = () => saveSpotlightItem(item, card, saveBtn);
                            saveBtn.addEventListener('click', saver);
                            pendingCardSavers.push(saver);
                        }

                        spotlightPills.appendChild(card);
                    });

                    if (spotlightSaveAllBtn) {
                        spotlightSaveAllBtn.style.display = islemler.length >= 2 ? 'inline-flex' : 'none';
                        spotlightSaveAllBtn.disabled = false;
                        spotlightSaveAllBtn.textContent = `Tümünü Kaydet (${islemler.length})`;
                    }

                    spotlightPopover.classList.add('visible');
                    spotlightInput.value = '';
                }
            } catch (err) {
                console.error('Asistan yanıtı alınamadı:', err);
                if (window.mizanToast) window.mizanToast('Asistana şu an ulaşılamıyor.', 'error');
            } finally {
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.textContent = 'Gönder';
                }
            }
        });
    }

    function appendTaskToTodayList(item) {
        const list = document.getElementById('todayTasksList');
        if (!list) return;
        const empty = list.querySelector('.empty-state, .empty-state-rich');
        if (empty) empty.remove();

        const row = document.createElement('div');
        row.className = 'mizan-list-item';
        row.setAttribute('data-gorev-row', item.id);
        const hatirlatmaBadge = item.hatirlatmaMetni
            ? `<span class="mizan-badge badge-amber" title="Hatırlatma zamanı">🔔 ${esc(item.hatirlatmaMetni)}</span>`
            : '';
        row.innerHTML = `
            <div style="display:flex;align-items:center;gap:12px;min-width:0;">
                <button type="button" class="task-check-btn" data-toggle-gorev="${item.id}" aria-label="Tamamla">✓</button>
                <a href="/Gorev/Duzenle/${item.id}" class="task-title">${esc(item.baslik)}</a>
            </div>
            <div style="display:flex;align-items:center;gap:8px;flex-shrink:0;flex-wrap:wrap;">
                ${hatirlatmaBadge}
                <span class="mizan-badge">${esc(item.sonTarih || 'Bugün')}</span>
            </div>`;
        list.prepend(row);
    }

    function appendExpenseToTodayList(item) {
        const list = document.getElementById('todayExpensesList');
        if (!list) return;
        const empty = list.querySelector('.empty-state, .empty-state-rich');
        if (empty) empty.remove();

        const tutarText = Number(item.tutar).toLocaleString('tr-TR', {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });

        const row = document.createElement('div');
        row.className = 'mizan-list-item';
        row.innerHTML = `
            <div style="display:flex;align-items:center;gap:10px;min-width:0;">
                <span>${esc(item.baslik)}</span>
                <span class="mizan-badge badge-muted">${esc(item.kategoriAdi)}</span>
            </div>
            <div style="display:flex;align-items:center;gap:12px;flex-shrink:0;">
                <span style="color:var(--text-muted);font-size:12.5px;">${esc(item.tarih)}</span>
                <strong style="font-weight:500;">${tutarText} ₺</strong>
            </div>`;
        list.prepend(row);
    }

    // ==================== 2. CTRL + K HIZLI KOMUT PENCERESİ ====================
    const cmdModal = document.getElementById('cmdPaletteModal');
    const cmdInput = document.getElementById('cmdInput');
    const cmdResults = document.getElementById('cmdResults');
    const sidebarSearchTrigger = document.getElementById('sidebarSearchTrigger');

    if (cmdModal && cmdInput && cmdResults) {
        let flatItems = [];
        let selectedIndex = 0;
        let searchTimer = null;

        const quickActions = [
            {
                label: 'Gelen Kutusuna Hızlı At',
                meta: 'Inbox',
                action: () => {
                    closeCmd();
                    const metin = prompt('Gelen kutusuna hızlıca ne bırakmak istersin?');
                    if (metin && metin.trim()) {
                        window.mizanFetch('/Inbox/HizliEkle', {
                            method: 'POST',
                            headers: { 'Content-Type': 'application/json' },
                            body: JSON.stringify({ icerik: metin.trim() })
                        }).then(r => r.json()).then(d => {
                            if (d.success && window.mizanUpdateInboxBadge) window.mizanUpdateInboxBadge(d.bekleyenSayisi);
                        });
                    }
                }
            },
            { label: 'Yeni Not Oluştur', meta: 'Eylem', action: () => window.location.href = '/Not/Olustur' },
            { label: 'Yeni Görev Ekle', meta: 'Eylem', action: () => window.location.href = '/Gorev/Olustur' },
            { label: 'Yeni Gelir / Gider Ekle', meta: 'Finans', action: () => window.location.href = '/Harcama/Olustur' },
            { label: '25 dk Odak Başlat', meta: 'Zamanlayıcı', action: () => { closeCmd(); if (window.mizanStartFocusForTask) window.mizanStartFocusForTask(null, '25 dk Derin Odak', 25); } },
            { label: 'Mizan Radar\'a Git', meta: 'Sayfa', action: () => window.location.href = '/Radar/Index' },
            { label: 'Takvime Git', meta: 'Sayfa', action: () => window.location.href = '/Takvim/Index' },
            { label: 'Haftalık Özete Git', meta: 'Sayfa', action: () => window.location.href = '/Rapor/Index' }
        ];

        function openCmd() {
            cmdModal.classList.add('open');
            cmdInput.value = '';
            renderCmdList('', null);
            setTimeout(() => cmdInput.focus(), 20);
        }

        function closeCmd() {
            cmdModal.classList.remove('open');
        }

        function renderCmdList(query, serverData) {
            cmdResults.innerHTML = '';
            flatItems = [];
            selectedIndex = 0;

            const q = (query || '').trim().toLowerCase();

            if (serverData) {
                const groups = [
                    { title: 'Notlar', items: serverData.notlar || [] },
                    { title: 'Görevler', items: serverData.gorevler || [] },
                    { title: 'Harcamalar', items: serverData.harcamalar || [] }
                ];

                groups.forEach(g => {
                    if (g.items.length === 0) return;
                    const header = document.createElement('div');
                    header.className = 'cmd-group-title';
                    header.textContent = g.title;
                    cmdResults.appendChild(header);

                    g.items.forEach(item => {
                        addCmdRow(item.baslik, item.altBilgi, () => window.location.href = item.url);
                    });
                });
            }

            const filteredActions = quickActions.filter(a => !q || a.label.toLowerCase().includes(q));
            if (filteredActions.length > 0) {
                const header = document.createElement('div');
                header.className = 'cmd-group-title';
                header.textContent = 'Hızlı Eylemler';
                cmdResults.appendChild(header);

                filteredActions.forEach(a => addCmdRow(a.label, a.meta, a.action));
            }

            if (flatItems.length === 0) {
                const empty = document.createElement('div');
                empty.className = 'empty-state';
                empty.style.padding = '22px';
                empty.textContent = 'Sonuç bulunamadı.';
                cmdResults.appendChild(empty);
            } else {
                highlightSelected();
            }
        }

        function addCmdRow(label, meta, onSelect) {
            const idx = flatItems.length;
            const row = document.createElement('div');
            row.className = 'cmd-item';
            row.innerHTML = `<span>${esc(label)}</span><span class="cmd-item-meta">${esc(meta)}</span>`;
            row.addEventListener('mouseenter', () => {
                selectedIndex = idx;
                highlightSelected();
            });
            row.addEventListener('click', onSelect);
            cmdResults.appendChild(row);
            flatItems.push({ el: row, onSelect });
        }

        function highlightSelected() {
            flatItems.forEach((item, i) => {
                item.el.classList.toggle('selected', i === selectedIndex);
            });
            if (flatItems[selectedIndex]) {
                flatItems[selectedIndex].el.scrollIntoView({ block: 'nearest' });
            }
        }

        document.addEventListener('keydown', (e) => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                if (cmdModal.classList.contains('open')) closeCmd();
                else openCmd();
            } else if (e.key === 'Escape' && cmdModal.classList.contains('open')) {
                closeCmd();
            }
        });

        if (sidebarSearchTrigger) {
            sidebarSearchTrigger.addEventListener('click', openCmd);
        }

        cmdModal.addEventListener('click', (e) => {
            if (e.target === cmdModal) closeCmd();
        });

        cmdInput.addEventListener('keydown', (e) => {
            if (e.key === 'ArrowDown') {
                e.preventDefault();
                if (flatItems.length > 0) {
                    selectedIndex = (selectedIndex + 1) % flatItems.length;
                    highlightSelected();
                }
            } else if (e.key === 'ArrowUp') {
                e.preventDefault();
                if (flatItems.length > 0) {
                    selectedIndex = (selectedIndex - 1 + flatItems.length) % flatItems.length;
                    highlightSelected();
                }
            } else if (e.key === 'Enter') {
                e.preventDefault();
                if (flatItems[selectedIndex]) flatItems[selectedIndex].onSelect();
            }
        });

        cmdInput.addEventListener('input', () => {
            const q = cmdInput.value.trim();
            clearTimeout(searchTimer);
            if (!q) {
                renderCmdList('', null);
                return;
            }
            searchTimer = setTimeout(async () => {
                try {
                    const res = await window.mizanFetch(`/Ajanda/HizliAra?q=${encodeURIComponent(q)}`);
                    const data = await res.json();
                    renderCmdList(q, data);
                } catch {
                    renderCmdList(q, null);
                }
            }, 180);
        });
    }
})();
