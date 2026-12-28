// Ana sayfadaki 3B cep saati: gerçek saati gösterir, zincirinde sallanır, fareyi izler.
import * as THREE from '../lib/three/three.mezat.min.js';
import { cepSaati, studyoIsigi } from './cep-saati.js';

const kap = document.getElementById('saat3b');
const sakin = matchMedia('(prefers-reduced-motion: reduce)').matches;

async function basla() {
    // Saat hazırlanırken sayfa kısa süre donabilir; önce yazıların giriş hareketi bitsin.
    await Promise.all(document.querySelector('.sahne-ic').getAnimations({ subtree: true }).map(a => a.finished));
    await document.fonts.load('600 40px "Bodoni Moda Variable"', 'XIğ');
    const cizici = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    cizici.toneMapping = THREE.ACESFilmicToneMapping;
    cizici.toneMappingExposure = 1.35;
    cizici.setPixelRatio(Math.min(devicePixelRatio, 2));
    kap.append(cizici.domElement);

    const sahne = new THREE.Scene();
    sahne.environment = new THREE.PMREMGenerator(cizici).fromEquirectangular(studyoIsigi(THREE, { ortam: .22 })).texture;

    // Saat, 5 birim yukarıdaki bir noktaya zincirle asılıdır.
    const ip = 5;
    const saat = cepSaati(THREE, { zincir: new THREE.CatmullRomCurve3([
        new THREE.Vector3(0, 1.53, 0), new THREE.Vector3(0, 3, 0), new THREE.Vector3(0, ip, 0)]) });
    const govde = new THREE.Group(), aski = new THREE.Group();
    govde.add(saat); govde.position.y = -ip; aski.add(govde); aski.position.y = ip; sahne.add(aski);

    const kamera = new THREE.PerspectiveCamera(26, 1, .1, 50);
    const boyutla = () => {
        const { width: w, height: h } = kap.getBoundingClientRect();
        cizici.setSize(w, h);
        kamera.aspect = w / h;
        kamera.position.set(0, .3, Math.max(6.7, 5.6 / kamera.aspect));
        kamera.lookAt(0, .3, 0);
        kamera.updateProjectionMatrix();
    };
    new ResizeObserver(boyutla).observe(kap); boyutla();

    let hx = 0, hy = 0, x = 0, y = 0, gorunur = true;
    addEventListener('pointermove', e => { hx = e.clientX / innerWidth - .5; hy = e.clientY / innerHeight - .5; });
    new IntersectionObserver(([g]) => { gorunur = g.isIntersecting; }).observe(kap);

    let ilk = 0;
    const ciz = t => {
        if (!gorunur) return;
        const s = (t - ilk) / 1000;
        saat.userData.ayarla(new Date());
        if (!sakin) {
            x += (hx - x) * .05; y += (hy - y) * .05;
            aski.rotation.z = Math.sin(s * 1.25) * (.022 + .09 * Math.exp(-s * .45));
            saat.rotation.y = -.32 + x * .9 + Math.sin(s * .6) * .07;
            saat.rotation.x = -.04 + y * .3;
        }
        cizici.render(sahne, kamera);
    };
    saat.rotation.set(-.04, -.32, 0);
    await cizici.compileAsync(sahne, kamera);
    ilk = performance.now();
    if (sakin) { ciz(ilk); setInterval(() => ciz(ilk), 1000); }
    else cizici.setAnimationLoop(ciz);
    kap.classList.add('hazir');
}

// WebGL yoksa CSS'teki hazır görsel kalır.
basla().catch(() => kap.classList.add('yedek'));
