// İlan formunda fotoğraf seçme: küçültür, önizler, sıralar.
{
    const kutu = document.querySelector('.fotolar');
    const girdi = document.getElementById('Yeni');
    const form = girdi.form;
    const hata = form.querySelector('[data-valmsg-for="Yeni"]');
    const enFazla = Number(kutu.dataset.enFazla);

    // Her öğe ya kayıtlı bir fotoğraftır ({ no, adres }) ya da yeni seçilen bir dosya ({ dosya, adres }).
    let fotolar = [...kutu.querySelectorAll('input')].map(i => ({ no: i.value, adres: i.dataset.adres }));

    // Büyük fotoğraflar tarayıcıda küçültülür. Yeniden kaydedildiği için içindeki konum bilgisi de silinir.
    const kucult = async dosya => {
        const resim = await createImageBitmap(dosya);
        const oran = Math.min(1, 1600 / Math.max(resim.width, resim.height));
        const tuval = document.createElement('canvas');
        tuval.width = Math.round(resim.width * oran);
        tuval.height = Math.round(resim.height * oran);
        const c = tuval.getContext('2d');
        c.fillStyle = '#fff';
        c.fillRect(0, 0, tuval.width, tuval.height);
        c.drawImage(resim, 0, 0, tuval.width, tuval.height);
        const veri = await new Promise(t => tuval.toBlob(t, 'image/jpeg', .88));
        return new File([veri], dosya.name.replace(/\.\w+$/, '') + '.jpg', { type: 'image/jpeg' });
    };

    const dugme = (yazi, islem) => {
        const d = document.createElement('button');
        d.type = 'button'; d.className = 'link'; d.textContent = yazi; d.onclick = islem;
        return d;
    };

    const ciz = () => {
        const aktarim = new DataTransfer();
        kutu.replaceChildren(...fotolar.map((f, i) => {
            const kart = document.createElement('figure');
            const resim = new Image(); resim.src = f.adres; resim.alt = '';
            const sira = document.createElement('input');
            sira.type = 'hidden'; sira.name = 'Sira';
            if (f.dosya) { sira.value = 'y' + aktarim.files.length; aktarim.items.add(f.dosya); }
            else sira.value = f.no;

            const alt = document.createElement('figcaption');
            alt.append(i === 0 ? 'Kapak' : dugme('Kapak yap', () => { fotolar.splice(i, 1); fotolar.unshift(f); ciz(); }),
                dugme('Kaldır', () => { fotolar.splice(i, 1); ciz(); }));
            kart.append(resim, sira, alt);
            return kart;
        }));
        girdi.files = aktarim.files;
    };

    girdi.addEventListener('change', async () => {
        const secilen = [...girdi.files], kaydet = form.querySelector('.form-dugme button');
        hata.textContent = '';
        kaydet.disabled = true;  // küçültme bitmeden form gönderilmesin
        for (const dosya of secilen) {
            if (fotolar.length === enFazla) { hata.textContent = `En çok ${enFazla} fotoğraf ekleyebilirsiniz.`; break; }
            try {
                const kucuk = await kucult(dosya);
                fotolar.push({ dosya: kucuk, adres: URL.createObjectURL(kucuk) });
            } catch {
                hata.textContent = `${dosya.name} açılamadı. JPG, PNG ya da WebP seçin.`;
            }
        }
        ciz();
        kaydet.disabled = false;
    });

    form.addEventListener('submit', e => {
        if (fotolar.length) return;
        e.preventDefault();
        hata.textContent = 'En az bir fotoğraf ekleyin.';
        girdi.scrollIntoView({ block: 'center' });
    });

    ciz();
}
