// Geri sayımlar: data-bitis taşıyan her öğeyi saniyede bir yeniler.
{
    const iki = n => String(n).padStart(2, '0');
    const yenile = () => {
        for (const e of document.querySelectorAll('[data-bitis]')) {
            const s = Math.floor((Date.parse(e.dataset.bitis) - Date.now()) / 1000);
            const g = Math.floor(s / 86400), sa = Math.floor(s / 3600) % 24, dk = Math.floor(s / 60) % 60;
            e.textContent = s <= 0 ? 'Süre doldu'
                : g > 0 ? `${g} gün ${sa} sa ${dk} dk`
                : `${iki(sa)}:${iki(dk)}:${iki(s % 60)}`;
            e.classList.toggle('acil', s > 0 && s < 3600);
        }
    };
    yenile(); setInterval(yenile, 1000);

    // Canlı ilan sayfası: başka biri teklif verince ya da mezat kapanınca fiyat ve teklifler yenilenir.
    const mezat = document.querySelector('[data-surum-adres]');
    if (mezat) {
        const bak = async () => {
            if (document.hidden) return;
            const yanit = await fetch(mezat.dataset.surumAdres);
            if (yanit.status === 404) return location.reload();  // ilan artık görünmüyor
            if (!yanit.ok || await yanit.text() === mezat.dataset.surum) return;

            const yeni = new DOMParser().parseFromString(await (await fetch(location.href)).text(), 'text/html');
            const surum = yeni.querySelector('[data-surum]')?.dataset.surum;
            if (!surum || document.querySelector('dialog[open]')) return;  // onay penceresi açıkken sayfa değişmesin
            const eski = document.getElementById('tutar');
            const yazilan = eski && eski.value !== eski.defaultValue ? eski.value : null, odakta = document.activeElement === eski;
            for (const alan of document.querySelectorAll('[data-canli]')) {
                const yenisi = yeni.getElementById(alan.id);
                if (yenisi) alan.replaceWith(document.adoptNode(yenisi)); else alan.remove();
            }
            // Üye o sırada tutar yazıyorsa yazdığı kaybolmaz.
            const tutar = document.getElementById('tutar');
            if (tutar && yazilan) tutar.value = yazilan;
            if (tutar && odakta) tutar.focus();
            mezat.dataset.surum = surum;
            yenile();
        };
        setInterval(() => bak().catch(() => { }), 4000);  // bağlantı koparsa bir sonraki turda dener
    }

    // Saydam menü, sayfa kayınca beyaza döner.
    const ust = document.querySelector('.ust-seffaf');
    if (ust) {
        const bak = () => ust.classList.toggle('ust-dolu', scrollY > 40);
        addEventListener('scroll', bak, { passive: true }); bak();
    }

    // Silme gibi geri alınamayan formlar (data-onay) önce onay ister.
    let onayKutusu, bekleyen;
    document.addEventListener('submit', e => {
        if (!e.target.dataset.onay) return;
        e.preventDefault();
        bekleyen = e.target;
        if (!onayKutusu) {
            onayKutusu = document.createElement('dialog');
            onayKutusu.className = 'onay';
            onayKutusu.innerHTML = '<h2>Emin misiniz?</h2><p></p><form method="dialog"><button class="dugme dugme-ince" value="">Vazgeç</button><button class="dugme dugme-koyu" value="evet"></button></form>';
            onayKutusu.addEventListener('close', () => { if (onayKutusu.returnValue) bekleyen.submit(); });
            document.body.append(onayKutusu);
        }
        onayKutusu.returnValue = '';
        onayKutusu.querySelector('p').textContent = bekleyen.dataset.onay;
        onayKutusu.querySelector('[value=evet]').textContent = bekleyen.dataset.onayDugme ?? 'Sil';
        onayKutusu.showModal();
    });

    // Arama: seçim kutusu değişince hemen arar, boş alanları adrese yazmaz.
    const suzgec = document.querySelector('form.suzgec');
    if (suzgec) {
        suzgec.addEventListener('formdata', e => {
            for (const [ad, deger] of [...e.formData]) if (!deger) e.formData.delete(ad);
        });
        if ('otomatik' in suzgec.dataset)
            suzgec.addEventListener('change', e => { if (e.target.matches('select')) suzgec.requestSubmit(); });
    }

    // Dar ekranda yana kayan sekmelerde seçili olan görünür başlasın.
    const secili = document.querySelector('.sekmeler [aria-current]');
    if (secili) document.fonts.ready.then(() => {
        const serit = secili.parentElement;
        serit.scrollLeft = secili.offsetLeft - serit.offsetLeft - (serit.clientWidth - secili.offsetWidth) / 2;
    });

    document.querySelector('[data-yazdir]')?.addEventListener('click', () => print());

    // İlan detayı: küçük fotoğrafa basınca büyüğü değişir.
    const kucukler = document.querySelectorAll('.galeri-kucukler button');
    for (const k of kucukler) k.addEventListener('click', () => {
        document.querySelector('.galeri-buyuk').src = k.firstElementChild.src;
        for (const d of kucukler) d.setAttribute('aria-pressed', d === k);
    });
}
