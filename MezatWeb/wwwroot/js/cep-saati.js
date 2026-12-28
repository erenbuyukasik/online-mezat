// 3B cep saati modeli. Ana sayfadaki canlı saat bunu kullanır.
// THREE dışarıdan verilir; saat +Z yönüne bakar, yarıçapı 1'dir.

function kadran(THREE, yazi) {
    const b = 1024, c = document.createElement('canvas');
    c.width = c.height = b;
    const x = c.getContext('2d');
    const g = x.createRadialGradient(b / 2, b / 2, 50, b / 2, b / 2, b / 2);
    g.addColorStop(0, '#fffefa'); g.addColorStop(1, '#f8f2e4');
    x.fillStyle = g; x.fillRect(0, 0, b, b);
    x.translate(b / 2, b / 2);
    x.strokeStyle = x.fillStyle = '#17130f';
    for (let i = 0; i < 60; i++) {
        const a = i * Math.PI / 30, kalin = i % 5 === 0;
        x.lineWidth = kalin ? 9 : 3;
        x.beginPath();
        x.moveTo(Math.sin(a) * 478, -Math.cos(a) * 478);
        x.lineTo(Math.sin(a) * (kalin ? 446 : 458), -Math.cos(a) * (kalin ? 446 : 458));
        x.stroke();
    }
    x.lineWidth = 2.5;
    for (const r of [482, 442]) { x.beginPath(); x.arc(0, 0, r, 0, 7); x.stroke(); }
    x.textAlign = 'center'; x.textBaseline = 'middle';
    x.font = '600 104px "Bodoni Moda Variable", "Bodoni MT", Georgia, serif';
    ['XII', 'I', 'II', 'III', 'IIII', 'V', '', 'VII', 'VIII', 'IX', 'X', 'XI'].forEach((s, i) => {
        x.save(); x.rotate(i * Math.PI / 6); x.translate(0, -375);
        if (i > 3 && i < 9) x.rotate(Math.PI);
        x.lineWidth = 4; x.strokeText(s, 0, 4); x.fillText(s, 0, 4); x.restore();
    });
    x.font = '500 50px "Bodoni Moda Variable", Georgia, serif';
    x.lineWidth = 1.5; x.strokeText(yazi, 0, -170); x.fillText(yazi, 0, -170);
    // küçük saniye kadranı
    x.translate(0, 235);
    x.fillStyle = '#efe7d3'; x.beginPath(); x.arc(0, 0, 128, 0, 7); x.fill();
    x.lineWidth = 2.5; x.stroke();
    for (let i = 0; i < 60; i++) {
        const a = i * Math.PI / 30, u = i % 5 === 0 ? 20 : 10;
        x.beginPath(); x.moveTo(Math.sin(a) * 124, -Math.cos(a) * 124);
        x.lineTo(Math.sin(a) * (124 - u), -Math.cos(a) * (124 - u)); x.stroke();
    }
    const t = new THREE.CanvasTexture(c);
    t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
    return t;
}

function donel(THREE, noktalar, mat, dilim = 128) {
    const m = new THREE.Mesh(new THREE.LatheGeometry(noktalar.map(p => new THREE.Vector2(...p)), dilim), mat);
    m.rotation.x = Math.PI / 2;
    return m;
}

function akrep(THREE, boy, en, mat, z) {
    const s = new THREE.Shape();
    s.moveTo(-en * .35, -.12);
    s.lineTo(-en * .3, boy * .58);
    s.bezierCurveTo(-en * 2.1, boy * .66, -en * 1.5, boy * .8, -en * .25, boy * .84);
    s.lineTo(0, boy);
    s.lineTo(en * .25, boy * .84);
    s.bezierCurveTo(en * 1.5, boy * .8, en * 2.1, boy * .66, en * .3, boy * .58);
    s.lineTo(en * .35, -.12);
    const m = new THREE.Mesh(new THREE.ExtrudeGeometry(s,
        { depth: .008, bevelEnabled: true, bevelSize: .003, bevelThickness: .003, bevelSegments: 2, curveSegments: 16 }), mat);
    m.position.z = z;
    return m;
}

export function cepSaati(THREE, { yazi = 'Mezat', cam = true, zincir = true } = {}) {
    const g = new THREE.Group();
    const altin = new THREE.MeshPhysicalMaterial({ color: 0xe0ab57, metalness: 1, roughness: .16 });
    const matAltin = new THREE.MeshPhysicalMaterial({ color: 0xc9923f, metalness: 1, roughness: .36 });
    const celik = new THREE.MeshPhysicalMaterial({ color: 0x15224a, metalness: .85, roughness: .22 });

    g.add(donel(THREE, [[0, -.2], [.55, -.19], [.86, -.13], [1, -.03], [1.03, .03], [1, .09], [.95, .12]], altin));
    g.add(donel(THREE, [[1.0, .07], [1.035, .1], [1.03, .14], [.99, .185], [.94, .2], [.905, .185], [.895, .14], [.895, .09]], altin));
    // tırtıklı kenar
    const dis = new THREE.InstancedMesh(new THREE.CylinderGeometry(.011, .011, .1, 8), matAltin, 180);
    const o = new THREE.Object3D();
    for (let i = 0; i < 180; i++) {
        const a = i * Math.PI / 90;
        o.position.set(Math.cos(a) * 1.03, Math.sin(a) * 1.03, .025); o.rotation.set(Math.PI / 2, 0, 0);
        o.updateMatrix(); dis.setMatrixAt(i, o.matrix);
    }
    g.add(dis);

    const yuz = new THREE.Mesh(new THREE.CircleGeometry(.9, 128),
        new THREE.MeshPhysicalMaterial({ map: kadran(THREE, yazi), roughness: .35, clearcoat: .6, clearcoatRoughness: .1 }));
    yuz.position.z = .1; g.add(yuz);

    const saat = akrep(THREE, .5, .035, celik, .122), dakika = akrep(THREE, .75, .026, celik, .136);
    const saniye = new THREE.Group();
    const igne = new THREE.Mesh(new THREE.BoxGeometry(.007, .25, .005), celik);
    igne.position.y = .06; saniye.add(igne); saniye.position.set(0, -.413, .112);
    const gobek = new THREE.Mesh(new THREE.CylinderGeometry(.035, .035, .06, 32), altin);
    gobek.rotation.x = Math.PI / 2; gobek.position.z = .125;
    g.add(saat, dakika, saniye, gobek);

    if (cam) {
        const kubbe = donel(THREE, Array.from({ length: 24 }, (_, i) => [.9 * i / 23, .235 - .065 * (i / 23) ** 2]),
            new THREE.MeshPhysicalMaterial({ color: 0xffffff, roughness: 0, transparent: true, opacity: .1, envMapIntensity: 2.4, specularIntensity: 1, depthWrite: false }));
        kubbe.name = 'cam'; g.add(kubbe);
    }

    // kurma kolu ve halka
    const boyun = new THREE.Mesh(new THREE.CylinderGeometry(.09, .13, .14, 48), altin); boyun.position.y = 1.07;
    const tac = new THREE.Mesh(new THREE.CylinderGeometry(.125, .125, .13, 48), matAltin); tac.position.y = 1.2;
    const tepe = new THREE.Mesh(new THREE.SphereGeometry(.125, 48, 16, 0, 7, 0, Math.PI / 2), altin); tepe.scale.y = .4; tepe.position.y = 1.265;
    g.add(boyun, tac, tepe);
    for (let i = 0; i < 28; i++) {
        const a = i * Math.PI / 14, d = new THREE.Mesh(new THREE.CylinderGeometry(.011, .011, .13, 6), altin);
        d.position.set(Math.cos(a) * .125, 1.2, Math.sin(a) * .125); g.add(d);
    }
    const halka = new THREE.Mesh(new THREE.TorusGeometry(.225, .03, 24, 96), altin);
    halka.position.y = 1.31; g.add(halka);

    if (zincir) {
        const egri = zincir === true ? new THREE.CatmullRomCurve3([[0, 1.53, 0], [.16, 1.95, -.12], [.5, 2.5, -.3], [.75, 3.4, -.5]].map(p => new THREE.Vector3(...p))) : zincir;
        const n = Math.round(egri.getLength() / .098), bakla = new THREE.TorusGeometry(.05, .014, 12, 32);
        for (let i = 0; i < n; i++) {
            const m = new THREE.Mesh(bakla, altin), t = i / n;
            m.position.copy(egri.getPointAt(t));
            m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), egri.getTangentAt(t));
            m.rotateY(i % 2 ? Math.PI / 2 : 0); m.scale.y = 1.3; g.add(m);
        }
    }

    /** Verilen zamanı gösterir. */
    g.userData.ayarla = (z) => {
        const s = z.getSeconds() + z.getMilliseconds() / 1000, d = z.getMinutes() + s / 60, h = z.getHours() % 12 + d / 60;
        saat.rotation.z = -h * Math.PI / 6; dakika.rotation.z = -d * Math.PI / 30;
        saniye.rotation.z = -Math.floor(s) * Math.PI / 30;
    };
    return g;
}

/** Stüdyo ışığı: karanlık odada birkaç büyük yumuşak ışık (HDR, eş-dikdörtgensel). */
export function studyoIsigi(THREE, { ortam = .12, isiklar } = {}) {
    const w = 512, h = 256, v = new Float32Array(w * h * 4);
    // [boylam merkezi 0-1, enlem merkezi 0-1 (1 = tepe), genişlik, yükseklik, güç, sıcaklık]
    isiklar ??= [[.12, .72, .13, .3, 9, 1.03], [.42, .66, .07, .42, 6, .95], [.27, .93, .5, .1, 5, 1], [.8, .7, .1, .3, 4, .97]];
    for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) {
        const u = i / w, e = j / h, k = (j * w + i) * 4;
        let r = ortam * (.5 + e), b = r;
        for (const [cu, ce, en, boy, guc, sic] of isiklar) {
            let du = Math.abs(u - cu); du = Math.min(du, 1 - du);
            const m = Math.min(1, Math.max(0, (en / 2 - du) * 60)) * Math.min(1, Math.max(0, (boy / 2 - Math.abs(e - ce)) * 40));
            r += guc * m * sic; b += guc * m / sic;
        }
        v[k] = r; v[k + 1] = (r + b) / 2; v[k + 2] = b; v[k + 3] = 1;
    }
    const t = new THREE.DataTexture(v, w, h, THREE.RGBAFormat, THREE.FloatType);
    t.mapping = THREE.EquirectangularReflectionMapping;
    t.minFilter = t.magFilter = THREE.LinearFilter; t.wrapS = THREE.RepeatWrapping;
    t.needsUpdate = true;
    return t;
}
