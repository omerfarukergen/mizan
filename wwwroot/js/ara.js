// Ara (Ctrl K): kayıtlarda, linklerde ve sayfalarda arama
(function () {
    'use strict';

    const esc = (s) => window.Mizan ? window.Mizan.escapeHtml(s) : String(s ?? '');

    const cmdModal = document.getElementById('cmdPaletteModal');
    const cmdInput = document.getElementById('cmdInput');
    const cmdResults = document.getElementById('cmdResults');
    const araBtn = document.getElementById('araBtn');

    if (cmdModal && cmdInput && cmdResults) {
        let flatItems = [];
        let selectedIndex = 0;
        let searchTimer = null;

        const git = (yol) => () => { window.location.href = yol; };
        const quickActions = [
            { label: 'Gelen kutusuna not düş', meta: 'Ekle', action: gelenKutusunaEkle },
            { label: 'Yeni görev', meta: 'Ekle', action: git('/Gorev/Olustur') },
            { label: 'Yeni gelir ya da gider', meta: 'Ekle', action: git('/Harcama/Olustur') },
            { label: 'Yeni not', meta: 'Ekle', action: git('/Not/Olustur') },
            { label: '25 dakika odaklan', meta: 'Odak', action: () => { closeCmd(); window.mizanStartFocusForTask?.(null, null, 25); } },
            { label: 'Ay görünümü', meta: 'Sayfa', action: git('/Takvim/Index') },
            { label: 'Alışkanlıklar', meta: 'Sayfa', action: git('/Aliskanlik/Index') },
            { label: 'Haftalık özet', meta: 'Sayfa', action: git('/Rapor/Index') },
            { label: 'Gelen kutusu', meta: 'Sayfa', action: git('/Inbox/Index') }
        ];

        // Aranan metin doğrudan gelen kutusuna düşer; boşsa önce yazılması istenir
        async function gelenKutusunaEkle() {
            const metin = cmdInput.value.trim();
            if (!metin) {
                cmdInput.placeholder = 'Ne not düşeyim? Yaz, sonra yine bunu seç';
                cmdInput.focus();
                return;
            }
            const res = await window.mizanFetch('/Inbox/HizliEkle', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ icerik: metin })
            });
            const d = await res.json();
            if (!d.success) return;
            closeCmd();
            window.mizanUpdateInboxBadge?.(d.bekleyenSayisi);
            window.mizanToast?.('Gelen kutusuna eklendi.');
            window.Mizan.degisti();
        }

        function openCmd() {
            cmdModal.classList.add('open');
            cmdInput.value = '';
            ara();
            setTimeout(() => cmdInput.focus(), 20);
        }

        function closeCmd() {
            cmdModal.classList.remove('open');
        }

        function renderCmdList(query, serverData) {
            cmdResults.innerHTML = '';
            flatItems = [];
            selectedIndex = 0;

            const q = (query || '').trim().toLocaleLowerCase('tr');

            if (serverData) {
                const groups = [
                    { title: 'Notlar', items: serverData.notlar || [] },
                    { title: 'Görevler', items: serverData.gorevler || [] },
                    { title: 'Para', items: serverData.harcamalar || [] },
                    { title: 'Linkler', items: serverData.linkler || [], sil: '/YerImi/Sil' }
                ];

                groups.forEach(g => {
                    if (g.items.length === 0) return;
                    const header = document.createElement('div');
                    header.className = 'cmd-group-title';
                    header.textContent = g.title;
                    cmdResults.appendChild(header);

                    g.items.forEach(item => {
                        const harici = /^https?:/i.test(item.url);
                        const satir = addCmdRow(item.baslik, item.altBilgi, () => harici ? window.open(item.url, '_blank', 'noopener') : window.location.href = item.url);
                        if (g.sil) kaldirEkle(satir, `${g.sil}?id=${encodeURIComponent(item.id)}`);
                    });
                });
            }

            const filteredActions = quickActions.filter(a => !q || a.action === gelenKutusunaEkle || a.label.toLocaleLowerCase('tr').includes(q));
            if (filteredActions.length > 0) {
                const header = document.createElement('div');
                header.className = 'cmd-group-title';
                header.textContent = 'Yap ya da git';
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
            return row;
        }

        function kaldirEkle(row, url) {
            const dugme = document.createElement('button');
            dugme.type = 'button';
            dugme.className = 'kaldir';
            dugme.textContent = 'Kaldır';
            dugme.addEventListener('click', async (e) => {
                e.stopPropagation();
                const d = await (await window.mizanFetch(url, { method: 'POST' })).json();
                if (d.success) row.remove();
            });
            row.appendChild(dugme);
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

        araBtn?.addEventListener('click', openCmd);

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

        async function ara() {
            const q = cmdInput.value.trim();
            renderCmdList(q, null);
            try {
                const res = await window.mizanFetch(`/Ajanda/HizliAra?q=${encodeURIComponent(q)}`);
                const data = await res.json();
                if (cmdInput.value.trim() === q) renderCmdList(q, data);
            } catch { /* sayfalar listesi zaten ekranda */ }
        }

        cmdInput.addEventListener('input', () => {
            clearTimeout(searchTimer);
            searchTimer = setTimeout(ara, 180);
        });
    }
})();
