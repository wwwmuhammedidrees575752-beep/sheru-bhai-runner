// Sheru Bhai: Rooftop Rampage — an original 3D rooftop survival game (Three.js).
import * as THREE from 'three';
import { Sky } from 'three/addons/objects/Sky.js';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

const $ = (id) => document.getElementById(id);
const TAU = Math.PI * 2;
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;
const rnd = (a = 0, b = 1) => a + Math.random() * (b - a);
function mulberry32(a) { return function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const R = mulberry32(20261217);
const rr = (a, b) => a + R() * (b - a);
const angLerp = (a, b, t) => { let d = (b - a) % TAU; if (d > Math.PI) d -= TAU; if (d < -Math.PI) d += TAU; return a + d * t; };

// ---------------------------------------------------------------- renderer
const canvas = $('c');
const isTouch = matchMedia('(pointer:coarse)').matches;
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
let pixelRatio = Math.min(devicePixelRatio || 1, isTouch ? 1.75 : 2);
renderer.setPixelRatio(pixelRatio);
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 0.62;

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(58, 1, 0.3, 1200);
const composer = new EffectComposer(renderer);
composer.addPass(new RenderPass(scene, camera));
const bloom = new UnrealBloomPass(new THREE.Vector2(256, 256), 0.5, 0.55, 0.92);
composer.addPass(bloom);
composer.addPass(new OutputPass());

function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h, false);
  composer.setPixelRatio(pixelRatio);
  composer.setSize(w, h);
  camera.aspect = w / h;
  camera.fov = w / h < 0.8 ? 66 : 58;
  camera.updateProjectionMatrix();
}
addEventListener('resize', resize);

// ---------------------------------------------------------------- sky, light, fog
const sunDir = new THREE.Vector3().setFromSphericalCoords(1, THREE.MathUtils.degToRad(90 - 2.2), Math.PI + 0.38);
function makeSky() {
  const s = new Sky(); s.scale.setScalar(5000);
  const u = s.material.uniforms;
  u.turbidity.value = 9; u.rayleigh.value = 3.2; u.mieCoefficient.value = 0.006; u.mieDirectionalG.value = 0.88;
  u.sunPosition.value.copy(sunDir);
  return s;
}
scene.add(makeSky());
{
  const pmrem = new THREE.PMREMGenerator(renderer);
  const envScene = new THREE.Scene(); envScene.add(makeSky());
  scene.environment = pmrem.fromScene(envScene, 0, 1, 6000).texture;
  scene.environmentIntensity = 0.55;
}
scene.fog = new THREE.Fog(0xc98a78, 90, 520);

const hemi = new THREE.HemisphereLight(0xffc7a8, 0x3b2a4a, 1.25);
scene.add(hemi);
const lightDir = new THREE.Vector3().setFromSphericalCoords(1, THREE.MathUtils.degToRad(90 - 24), Math.PI + 0.38);
const sun = new THREE.DirectionalLight(0xffb27a, 4.2);
sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048);
Object.assign(sun.shadow.camera, { left: -32, right: 32, top: 32, bottom: -32, near: 1, far: 240 });
sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.04;
scene.add(sun, sun.target);
const flashLight = new THREE.PointLight(0xffa040, 0, 18, 1.6);
scene.add(flashLight);

// ---------------------------------------------------------------- textures
function canvasTex(w, h, draw, srgb = true) {
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c);
  t.wrapS = t.wrapT = THREE.RepeatWrapping;
  if (srgb) t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 8;
  return t;
}
function grain(g, W, H, n, a) {
  for (let i = 0; i < n; i++) { const l = R() > 0.5 ? 255 : 0; g.fillStyle = `rgba(${l},${l},${l},${R() * a})`; g.fillRect(R() * W, R() * H, 1 + R() * 3, 1 + R() * 3); }
}
const TILE = 24; // one facade texture covers 24 m x 24 m
function facade(kind) {
  const cols = 8, rows = 8, W = 512, H = 512, cw = W / cols, rh = H / rows;
  const lit = Array.from({ length: cols * rows }, () => R() < (kind === 1 ? 0.22 : 0.3));
  const ac = Array.from({ length: cols * rows }, () => R() < 0.25);
  const walls = ['#dcb892', '#2f6f86', '#c79a6c'];
  const drawWin = (g, emi) => {
    for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) {
      const x = c * cw, y = r * rh, on = lit[r * cols + c];
      if (kind === 1) {
        if (emi) { if (on) { g.fillStyle = '#ffc47a'; g.fillRect(x + 2, y + 4, cw - 4, rh - 10); } continue; }
        g.fillStyle = on ? '#ffd29a' : (r + c) % 3 ? '#23566e' : '#2c6782'; g.fillRect(x + 2, y + 4, cw - 4, rh - 10);
        g.fillStyle = 'rgba(255,255,255,.16)'; g.fillRect(x + 2, y + 4, cw - 4, 5);
      } else {
        const wx = x + cw * 0.22, wy = y + rh * 0.24, ww = cw * 0.56, wh = rh * 0.5;
        if (emi) { if (on) { g.fillStyle = '#ffb860'; g.fillRect(wx, wy, ww, wh); } continue; }
        g.fillStyle = 'rgba(0,0,0,.2)'; g.fillRect(wx - 4, wy - 4, ww + 8, wh + 8);
        g.fillStyle = on ? '#ffcf8a' : '#273240'; g.fillRect(wx, wy, ww, wh);
        g.fillStyle = 'rgba(255,255,255,.12)'; g.fillRect(wx, wy, ww, 4);
        g.fillStyle = 'rgba(255,255,255,.3)'; g.fillRect(wx - 6, wy + wh + 3, ww + 12, 4);
        if (kind === 2 && ac[r * cols + c]) { g.fillStyle = '#d8d8d0'; g.fillRect(wx + ww * 0.55, wy + wh - 10, 20, 13); g.fillStyle = '#888'; g.fillRect(wx + ww * 0.55 + 3, wy + wh - 7, 14, 2); }
      }
    }
  };
  const map = canvasTex(W, H, (g) => {
    g.fillStyle = walls[kind]; g.fillRect(0, 0, W, H); grain(g, W, H, 2500, 0.07);
    if (kind === 1) { g.fillStyle = 'rgba(0,0,0,.25)'; for (let r = 0; r < rows; r++) g.fillRect(0, r * rh, W, 4); }
    drawWin(g, false);
  });
  const emi = canvasTex(W, H, (g) => { g.fillStyle = '#000'; g.fillRect(0, 0, W, H); drawWin(g, true); });
  return { map, emi };
}
const roofTex = canvasTex(256, 256, (g, W, H) => {
  g.fillStyle = '#958a7b'; g.fillRect(0, 0, W, H); grain(g, W, H, 5000, 0.08);
  for (let i = 0; i < 7; i++) { const x = R() * W, y = R() * H, r = 20 + R() * 50; const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, 'rgba(40,30,20,.18)'); gr.addColorStop(1, 'rgba(40,30,20,0)'); g.fillStyle = gr; g.fillRect(0, 0, W, H); }
  g.strokeStyle = 'rgba(0,0,0,.22)'; g.lineWidth = 2;
  for (let i = 0; i <= 4; i++) { g.beginPath(); g.moveTo(i * 64, 0); g.lineTo(i * 64, H); g.moveTo(0, i * 64); g.lineTo(W, i * 64); g.stroke(); }
});
const roadTex = canvasTex(256, 256, (g, W, H) => {
  g.fillStyle = '#8f8576'; g.fillRect(0, 0, W, H); grain(g, W, H, 3000, 0.06);
  const rw = 34; g.fillStyle = '#2d2c31';
  g.fillRect(0, 0, rw, H); g.fillRect(W - rw, 0, rw, H); g.fillRect(0, 0, W, rw); g.fillRect(0, H - rw, W, rw);
  g.fillStyle = '#e8c94a';
  for (let i = rw + 8; i < H - rw; i += 22) { g.fillRect(0, i, 2, 11); g.fillRect(W - 2, i, 2, 11); g.fillRect(i, 0, 11, 2); g.fillRect(i, H - 2, 11, 2); }
  g.fillStyle = '#bdb3a2'; g.fillRect(rw, rw, 3, H - 2 * rw); g.fillRect(W - rw - 3, rw, 3, H - 2 * rw); g.fillRect(rw, rw, W - 2 * rw, 3); g.fillRect(rw, H - rw - 3, W - 2 * rw, 3);
});
const checkTex = canvasTex(128, 128, (g) => {
  for (let y = 0; y < 8; y++) for (let x = 0; x < 8; x++) { g.fillStyle = (x + y) % 2 ? '#d7263d' : '#f4efe4'; g.fillRect(x * 16, y * 16, 16, 16); }
  g.fillStyle = '#d7263d'; g.fillRect(0, 0, 128, 6); g.fillRect(0, 122, 128, 6);
});
const crateTex = canvasTex(128, 128, (g) => {
  g.fillStyle = '#c62828'; g.fillRect(0, 0, 128, 128);
  g.fillStyle = '#ffd23f'; for (let i = -128; i < 128; i += 32) { g.beginPath(); g.moveTo(i, 128); g.lineTo(i + 16, 128); g.lineTo(i + 144, 0); g.lineTo(i + 128, 0); g.fill(); }
  g.fillStyle = '#3a0d0d'; g.fillRect(0, 0, 128, 10); g.fillRect(0, 118, 128, 10);
});

// ---------------------------------------------------------------- geometry helpers
function buf() { return { p: [], n: [], u: [] }; }
function quad(B, a, b, c, d, n, uv) {
  const v = [a, b, c, a, c, d], t = [uv[0], uv[1], uv[2], uv[0], uv[2], uv[3]];
  for (let i = 0; i < 6; i++) { B.p.push(v[i][0], v[i][1], v[i][2]); B.n.push(n[0], n[1], n[2]); B.u.push(t[i][0], t[i][1]); }
}
function block(S, T, x, z, w, d, y0, y1, tile = TILE, uoff = 0) {
  const x0 = x - w / 2, x1 = x + w / 2, z0 = z - d / 2, z1 = z + d / 2, v0 = y0 / tile, v1 = y1 / tile;
  if (S) {
    const side = (a, b, c, e, n, len) => quad(S, a, b, c, e, n, [[uoff, v0], [uoff + len / tile, v0], [uoff + len / tile, v1], [uoff, v1]]);
    side([x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1], [0, 0, 1], w);
    side([x1, y0, z0], [x0, y0, z0], [x0, y1, z0], [x1, y1, z0], [0, 0, -1], w);
    side([x1, y0, z1], [x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [1, 0, 0], d);
    side([x0, y0, z0], [x0, y0, z1], [x0, y1, z1], [x0, y1, z0], [-1, 0, 0], d);
  }
  if (T) { const s = 1 / 8; quad(T, [x0, y1, z1], [x1, y1, z1], [x1, y1, z0], [x0, y1, z0], [0, 1, 0], [[x0 * s, -z1 * s], [x1 * s, -z1 * s], [x1 * s, -z0 * s], [x0 * s, -z0 * s]]); }
}
function toGeo(B) {
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(B.p, 3));
  g.setAttribute('normal', new THREE.Float32BufferAttribute(B.n, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(B.u, 2));
  g.computeBoundingSphere();
  return g;
}
function addMesh(geo, mat, cast = true, recv = true, parent = scene) {
  const m = new THREE.Mesh(geo, mat); m.castShadow = cast; m.receiveShadow = recv; parent.add(m); return m;
}
const std = (color, o = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.75, ...o });

// ---------------------------------------------------------------- city
const CELL = 21, N = 4;
const cellC = (i) => (i - 1.5) * CELL;
const facades = [facade(0), facade(1), facade(2)];
const sideMats = facades.map((f, k) => new THREE.MeshStandardMaterial({ map: f.map, emissiveMap: f.emi, emissive: 0xffffff, emissiveIntensity: 1.25, roughness: k === 1 ? 0.18 : 0.85, metalness: k === 1 ? 0.55 : 0 }));
const roofMat = new THREE.MeshStandardMaterial({ map: roofTex, roughness: 0.92 });
const sideB = [buf(), buf(), buf()], topB = buf(), parB = buf(), hutB = buf();

const roofs = [];   // play rooftops: {x0,x1,z0,z1,top,cx,cz,i,j}
const solids = [];  // everything the player can stand on / bump into
const bridges = []; // walkable planks between roofs
for (let i = 0; i < N; i++) for (let j = 0; j < N; j++) {
  const w = rr(15.8, 18.2), d = rr(15.8, 18.2), cx = cellC(i) + rr(-0.5, 0.5), cz = cellC(j) + rr(-0.5, 0.5);
  const top = (i === 1 && j === 2) ? 23.2 : 22 + Math.floor(rr(0, 4)) * 0.8;
  const r = { cx, cz, w, d, x0: cx - w / 2, x1: cx + w / 2, z0: cz - d / 2, z1: cz + d / 2, top, i, j, props: [] };
  roofs.push(r);
  solids.push({ x0: r.x0, x1: r.x1, z0: r.z0, z1: r.z1, bot: 0, top });
  block(sideB[Math.floor(R() * 3)], topB, cx, cz, w, d, 0, top, TILE, Math.floor(R() * 8) / 8);
  const t = 0.32, ph = 0.55;
  block(parB, parB, cx, r.z0 + t / 2, w, t, top, top + ph, 4);
  block(parB, parB, cx, r.z1 - t / 2, w, t, top, top + ph, 4);
  block(parB, parB, r.x0 + t / 2, cz, t, d - 2 * t, top, top + ph, 4);
  block(parB, parB, r.x1 - t / 2, cz, t, d - 2 * t, top, top + ph, 4);
}
const roofAt = (i, j) => roofs[i * N + j];
const startRoof = roofAt(1, 2);

// outer city
for (let i = -12; i <= 15; i++) for (let j = -12; j <= 15; j++) {
  if (i >= 0 && i < N && j >= 0 && j < N) continue;
  const x = cellC(i), z = cellC(j);
  if (z < -150) continue;
  if (R() > 0.9) continue;
  const near = i >= -1 && i <= N && j >= -1 && j <= N;
  const dist = Math.hypot(x, z);
  let h = near ? rr(7, 17) : rr(10, 32) + (dist > 130 ? rr(0, 45) : 0) + (R() < 0.07 ? rr(40, 95) : 0);
  const kind = h > 45 ? (R() < 0.7 ? 1 : 0) : Math.floor(R() * 3);
  const w = rr(12, 17), d = rr(12, 17);
  block(sideB[kind], topB, x + rr(-1, 1), z + rr(-1, 1), w, d, 0, h, TILE, Math.floor(R() * 8) / 8);
  if (h > 60 && R() < 0.5) block(sideB[1], topB, x, z, w * 0.6, d * 0.6, h, h + rr(10, 30), TILE);
}

// planks between neighbouring roofs
function addBridge(a, b, axis) {
  if (Math.abs(a.top - b.top) > 1.7) return;
  const W2 = 1.1;
  if (axis === 'x') {
    const lo = Math.max(a.z0, b.z0) + 2, hi = Math.min(a.z1, b.z1) - 2; if (hi <= lo) return;
    const zc = rr(lo, hi), s0 = a.x1 - 0.4, s1 = b.x0 + 0.4;
    bridges.push({ axis, x0: s0, x1: s1, z0: zc - W2, z1: zc + W2, a0: s0, a1: s1, ta: a.top, tb: b.top });
  } else {
    const lo = Math.max(a.x0, b.x0) + 2, hi = Math.min(a.x1, b.x1) - 2; if (hi <= lo) return;
    const xc = rr(lo, hi), s0 = a.z1 - 0.4, s1 = b.z0 + 0.4;
    bridges.push({ axis, x0: xc - W2, x1: xc + W2, z0: s0, z1: s1, a0: s0, a1: s1, ta: a.top, tb: b.top });
  }
}
for (let i = 0; i < N; i++) for (let j = 0; j < N; j++) {
  if (i < N - 1 && R() < 0.45) addBridge(roofAt(i, j), roofAt(i + 1, j), 'x');
  if (j < N - 1 && R() < 0.45) addBridge(roofAt(i, j), roofAt(i, j + 1), 'z');
}
addBridge(startRoof, roofAt(2, 2), 'x');
const plankMat = std(0x9a6a3c, { roughness: 0.85 });
const plankTex = canvasTex(64, 256, (g, W, H) => { g.fillStyle = '#a7743f'; g.fillRect(0, 0, W, H); grain(g, W, H, 600, 0.12); g.fillStyle = 'rgba(60,30,10,.5)'; for (let y = 0; y < H; y += 32) g.fillRect(0, y, W, 3); });
plankMat.map = plankTex;
for (const b of bridges) {
  const len = Math.hypot(b.a1 - b.a0, b.tb - b.ta);
  const g = b.axis === 'x' ? new THREE.BoxGeometry(len, 0.22, 2.2) : new THREE.BoxGeometry(2.2, 0.22, len);
  const m = addMesh(g, plankMat);
  const mid = (b.ta + b.tb) / 2 - 0.11;
  if (b.axis === 'x') { m.position.set((b.x0 + b.x1) / 2, mid, (b.z0 + b.z1) / 2); m.rotation.z = Math.atan2(b.tb - b.ta, b.a1 - b.a0); }
  else { m.position.set((b.x0 + b.x1) / 2, mid, (b.z0 + b.z1) / 2); m.rotation.x = -Math.atan2(b.tb - b.ta, b.a1 - b.a0); }
}

// ziplines: from the higher roof to the lower one
const zips = [];
const cableMat = std(0x222222, { metalness: 0.8, roughness: 0.3 });
const poleMat = std(0xf2b233, { metalness: 0.4, roughness: 0.4 });
function addZip(A, B) {
  if (B.top > A.top) [A, B] = [B, A];
  const dx = B.cx - A.cx, dz = B.cz - A.cz, L = Math.hypot(dx, dz), ux = dx / L, uz = dz / L;
  const pa = new THREE.Vector3(A.cx + ux * (Math.min(A.w, A.d) / 2 - 2.2), A.top, A.cz + uz * (Math.min(A.w, A.d) / 2 - 2.2));
  const pb = new THREE.Vector3(B.cx - ux * (Math.min(B.w, B.d) / 2 - 2.2), B.top, B.cz - uz * (Math.min(B.w, B.d) / 2 - 2.2));
  const ha = 4.4, hb = 2.6;
  for (const [p, h] of [[pa, ha], [pb, hb]]) {
    const pole = addMesh(new THREE.CylinderGeometry(0.12, 0.16, h, 10), poleMat); pole.position.set(p.x, p.y + h / 2, p.z);
    const cap = addMesh(new THREE.SphereGeometry(0.2, 12, 8), poleMat); cap.position.set(p.x, p.y + h, p.z);
  }
  const a = pa.clone().setY(pa.y + ha - 0.1), b = pb.clone().setY(pb.y + hb - 0.1);
  const mid = a.clone().lerp(b, 0.5); mid.y -= 1.4;
  const curve = new THREE.QuadraticBezierCurve3(a, mid, b);
  addMesh(new THREE.TubeGeometry(curve, 40, 0.035, 6), cableMat, true, false);
  const ring = addMesh(new THREE.TorusGeometry(0.75, 0.06, 8, 32), new THREE.MeshBasicMaterial({ color: new THREE.Color(3, 2.2, 0.6), toneMapped: false }), false, false);
  ring.rotation.x = -Math.PI / 2; ring.position.set(pa.x, pa.y + 0.06, pa.z);
  zips.push({ A, B, pa, curve, len: curve.getLength(), ring });
  A.props.push({ x: pa.x, z: pa.z, r: 1.6 }); B.props.push({ x: pb.x, z: pb.z, r: 1.6 });
}
addZip(roofAt(0, 0), roofAt(2, 1));
addZip(roofAt(3, 0), roofAt(3, 2));
addZip(roofAt(0, 3), roofAt(2, 3));
addZip(roofAt(0, 1), roofAt(0, 3));
addZip(startRoof, roofAt(3, 3));

// rooftop props
function freeSpot(r, rad, inset = 1.6) {
  for (let k = 0; k < 30; k++) {
    const x = rr(r.x0 + inset + rad, r.x1 - inset - rad), z = rr(r.z0 + inset + rad, r.z1 - inset - rad);
    if (r === startRoof && Math.hypot(x - r.cx, z - r.cz) < 4) continue;
    if (r.props.every((p) => Math.hypot(p.x - x, p.z - z) > p.r + rad + 0.6)) { r.props.push({ x, z, r: rad }); return { x, z }; }
  }
  return null;
}
const acs = [], tanks = [], dishes = [], tramps = [];
for (const r of roofs) {
  const n = 2 + Math.floor(R() * 3);
  for (let k = 0; k < n; k++) { const s = freeSpot(r, 1.1); if (s) acs.push({ ...s, y: r.top, rot: Math.floor(R() * 2) * Math.PI / 2 }); }
  if (R() < 0.7) { const s = freeSpot(r, 1.3); if (s) tanks.push({ ...s, y: r.top }); }
  if (R() < 0.55) { const s = freeSpot(r, 2); if (s) { block(hutB, hutB, s.x, s.z, 3.2, 3.2, r.top, r.top + 2.7, 4); solids.push({ x0: s.x - 1.6, x1: s.x + 1.6, z0: s.z - 1.6, z1: s.z + 1.6, bot: r.top, top: r.top + 2.7 }); } }
  if (R() < 0.5) { const s = freeSpot(r, 0.6); if (s) dishes.push({ ...s, y: r.top }); }
  if (r !== startRoof && R() < 0.4) { const s = freeSpot(r, 1.3); if (s) tramps.push({ ...s, top: r.top + 0.45, rad: 1.15, sq: 0 }); }
}
{
  const acGeo = new THREE.BoxGeometry(1.8, 1.1, 1.2); acGeo.translate(0, 0.55, 0);
  const acMesh = new THREE.InstancedMesh(acGeo, std(0xcfd2d4, { metalness: 0.35, roughness: 0.45 }), acs.length);
  const fanGeo = new THREE.CylinderGeometry(0.42, 0.42, 0.06, 20); fanGeo.translate(0, 1.13, 0);
  const fanMesh = new THREE.InstancedMesh(fanGeo, std(0x2a2d31, { metalness: 0.5 }), acs.length);
  const m = new THREE.Matrix4(), q = new THREE.Quaternion(), s1 = new THREE.Vector3(1, 1, 1);
  acs.forEach((a, k) => {
    q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), a.rot); m.compose(new THREE.Vector3(a.x, a.y, a.z), q, s1);
    acMesh.setMatrixAt(k, m); fanMesh.setMatrixAt(k, m);
    const hw = a.rot ? 0.6 : 0.9, hd = a.rot ? 0.9 : 0.6;
    solids.push({ x0: a.x - hw, x1: a.x + hw, z0: a.z - hd, z1: a.z + hd, bot: a.y, top: a.y + 1.1 });
  });
  for (const im of [acMesh, fanMesh]) { im.castShadow = im.receiveShadow = true; scene.add(im); }
  const standGeo = new THREE.BoxGeometry(2, 0.7, 2); standGeo.translate(0, 0.35, 0);
  const tankGeo = new THREE.CylinderGeometry(0.95, 0.95, 1.7, 24); tankGeo.translate(0, 1.55, 0);
  const capGeo = new THREE.CylinderGeometry(0.35, 0.35, 0.2, 16); capGeo.translate(0, 2.5, 0);
  const stM = new THREE.InstancedMesh(standGeo, std(0x6d6a66, { metalness: 0.5, roughness: 0.5 }), tanks.length);
  const tkM = new THREE.InstancedMesh(tankGeo, std(0xf1efe8, { roughness: 0.35 }), tanks.length);
  const cpM = new THREE.InstancedMesh(capGeo, std(0x2d6fd0, { roughness: 0.4 }), tanks.length);
  tanks.forEach((t, k) => { m.makeTranslation(t.x, t.y, t.z); stM.setMatrixAt(k, m); tkM.setMatrixAt(k, m); cpM.setMatrixAt(k, m); solids.push({ x0: t.x - 1, x1: t.x + 1, z0: t.z - 1, z1: t.z + 1, bot: t.y, top: t.y + 2.4 }); });
  for (const im of [stM, tkM, cpM]) { im.castShadow = im.receiveShadow = true; scene.add(im); }
  const dishGeo = mergeGeometries([
    new THREE.CylinderGeometry(0.05, 0.05, 1.2, 6).translate(0, 0.6, 0),
    new THREE.SphereGeometry(0.6, 16, 8, 0, TAU, 0, 0.9).rotateX(-1.1).translate(0, 1.25, 0.15),
  ]);
  const dM = new THREE.InstancedMesh(dishGeo, std(0xeeeeee, { side: THREE.DoubleSide, roughness: 0.4 }), dishes.length);
  dishes.forEach((d, k) => { q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), R() * TAU); m.compose(new THREE.Vector3(d.x, d.y, d.z), q, s1); dM.setMatrixAt(k, m); });
  dM.castShadow = true; scene.add(dM);
}
for (const t of tramps) {
  const g = new THREE.Group(); g.position.set(t.x, t.top - 0.45, t.z);
  const rim = addMesh(new THREE.TorusGeometry(1.15, 0.12, 10, 32), std(0xe8343f, { roughness: 0.4 }), true, true, g); rim.rotation.x = Math.PI / 2; rim.position.y = 0.45;
  const pad = addMesh(new THREE.CircleGeometry(1.08, 32), std(0x1d3fbf, { roughness: 0.6 }), false, true, g); pad.rotation.x = -Math.PI / 2; pad.position.y = 0.4;
  for (let k = 0; k < 4; k++) { const leg = addMesh(new THREE.CylinderGeometry(0.05, 0.05, 0.45, 6), std(0x333333), true, false, g); leg.position.set(Math.cos(k * TAU / 4) * 1.05, 0.22, Math.sin(k * TAU / 4) * 1.05); }
  t.pad = pad; t.group = g; scene.add(g);
}
addMesh(toGeo(topB), roofMat, false, true);
sideB.forEach((B, k) => addMesh(toGeo(B), sideMats[k], true, true));
addMesh(toGeo(parB), std(0xd8c9b0, { roughness: 0.9 }), true, true);
addMesh(toGeo(hutB), std(0xece0c8, { roughness: 0.8 }), true, true);

// clotheslines with colourful laundry (decoration)
{
  const colors = [0xe8343f, 0x2d6fd0, 0xffd23f, 0x3fbf6a, 0xff8a1f, 0xf4efe4];
  const clothGeo = new THREE.PlaneGeometry(0.6, 0.8); clothGeo.translate(0, -0.4, 0);
  const lines = [];
  for (const r of roofs) if (R() < 0.45) lines.push(r);
  const count = lines.length * 6;
  const cm = new THREE.InstancedMesh(clothGeo, new THREE.MeshStandardMaterial({ side: THREE.DoubleSide, roughness: 0.9 }), count);
  const m = new THREE.Matrix4(), q = new THREE.Quaternion(); let k = 0;
  for (const r of lines) {
    const z = R() < 0.5 ? r.z0 + 1 : r.z1 - 1, y = r.top + 2.1, x0 = r.x0 + 2, x1 = r.x0 + 9;
    const line = addMesh(new THREE.CylinderGeometry(0.015, 0.015, x1 - x0, 4), cableMat, false, false); line.rotation.z = Math.PI / 2; line.position.set((x0 + x1) / 2, y, z);
    for (const xx of [x0, x1]) { const p = addMesh(new THREE.CylinderGeometry(0.05, 0.05, 2.1, 6), cableMat); p.position.set(xx, r.top + 1.05, z); }
    for (let c = 0; c < 6; c++) { q.setFromAxisAngle(new THREE.Vector3(1, 0, 0), rr(-0.15, 0.15)); m.compose(new THREE.Vector3(x0 + 0.7 + c * 1.1, y, z), q, new THREE.Vector3(rr(0.8, 1.3), rr(0.8, 1.2), 1)); cm.setMatrixAt(k, m); cm.setColorAt(k, new THREE.Color(colors[Math.floor(R() * colors.length)])); k++; }
  }
  cm.castShadow = true; scene.add(cm);
}

// ground, water and skyline landmarks
{
  roadTex.repeat.set(1600 / CELL, 1600 / CELL); roadTex.offset.set(((800 / CELL) % 1) * -1 + 1, ((800 / CELL) % 1) * -1 + 1);
  const ground = addMesh(new THREE.PlaneGeometry(1600, 1600), new THREE.MeshStandardMaterial({ map: roadTex, roughness: 0.95 }), false, true);
  ground.rotation.x = -Math.PI / 2;
  const water = addMesh(new THREE.PlaneGeometry(2400, 900), new THREE.MeshStandardMaterial({ color: 0x2b6a86, roughness: 0.06, metalness: 0.35 }), false, false);
  water.rotation.x = -Math.PI / 2; water.position.set(0, 0.25, -160 - 450);
  const towerMat = std(0xeeeeee, { roughness: 0.4 }), ballMat = std(0x1f7a8c, { metalness: 0.6, roughness: 0.25 });
  const towers = new THREE.Group(); towers.position.set(70, 0, -300);
  const spire = (h, r, balls, x) => {
    addMesh(new THREE.CylinderGeometry(r * 0.25, r, h, 16), towerMat, false, false, towers).position.set(x, h / 2, 0);
    for (const [f, br] of balls) addMesh(new THREE.SphereGeometry(br, 24, 16), ballMat, false, false, towers).position.set(x, h * f, 0);
  };
  spire(187, 2.2, [[0.43, 16], [0.65, 9]], 0); spire(147, 1.8, [[0.48, 10]], 26); spire(113, 1.1, [], -14);
  scene.add(towers);
  // palms
  const fronds = []; for (let k = 0; k < 7; k++) { const f = new THREE.ConeGeometry(0.35, 3.2, 4); f.scale(1, 1, 0.15); f.translate(0, 1.6, 0); f.rotateX(1.95); f.rotateY(k * TAU / 7); fronds.push(f); }
  const frondGeo = mergeGeometries(fronds); frondGeo.translate(0, 7, 0);
  const trunkGeo = new THREE.CylinderGeometry(0.18, 0.3, 7, 7); trunkGeo.translate(0, 3.5, 0);
  const spots = []; for (let i = -6; i <= 9; i++) for (let j = -6; j <= 9; j++) if (R() < 0.35) spots.push([i * CELL + 4.2 * (R() < 0.5 ? 1 : -1), j * CELL + rr(-8, 8)]);
  const tM = new THREE.InstancedMesh(trunkGeo, std(0x8b6a45), spots.length), fM = new THREE.InstancedMesh(frondGeo, std(0x4f8f3a, { side: THREE.DoubleSide }), spots.length);
  const m = new THREE.Matrix4(); spots.forEach(([x, z], k) => { m.makeRotationY(R() * TAU).setPosition(x, 0, z); tM.setMatrixAt(k, m); fM.setMatrixAt(k, m); });
  tM.castShadow = fM.castShadow = true; scene.add(tM, fM);
}

// traffic
const cars = [];
const carMesh = (() => {
  const body = new THREE.BoxGeometry(1.9, 0.7, 4.2); body.translate(0, 0.55, 0);
  const cab = new THREE.BoxGeometry(1.7, 0.6, 2.2); cab.translate(0, 1.2, -0.2);
  const im = new THREE.InstancedMesh(mergeGeometries([body, cab]), std(0xffffff, { metalness: 0.5, roughness: 0.3 }), 90);
  const pal = [0xe8343f, 0xf4efe4, 0x1d1d22, 0x2d6fd0, 0xffd23f, 0x9aa0a8, 0x3fbf6a];
  for (let k = 0; k < 90; k++) {
    const alongX = R() < 0.5, lane = Math.floor(rr(-6, 9)) * CELL, dir = R() < 0.5 ? 1 : -1;
    cars.push({ alongX, lane: lane + dir * 1.4, dir, s: rr(-260, 260), v: rr(8, 15) });
    im.setColorAt(k, new THREE.Color(pal[k % pal.length]));
  }
  im.castShadow = true; im.frustumCulled = false; scene.add(im); return im;
})();
function updateCars(dt) {
  const m = new THREE.Matrix4();
  cars.forEach((c, k) => {
    c.s += c.v * c.dir * dt; if (c.s > 280) c.s = -280; if (c.s < -280) c.s = 280;
    if (c.alongX) m.makeRotationY(c.dir > 0 ? Math.PI / 2 : -Math.PI / 2).setPosition(c.s, 0, c.lane);
    else m.makeRotationY(c.dir > 0 ? 0 : Math.PI).setPosition(c.lane, 0, c.s);
    carMesh.setMatrixAt(k, m);
  });
  carMesh.instanceMatrix.needsUpdate = true;
}

// ---------------------------------------------------------------- world queries
function bridgeTop(b, x, z) { const c = b.axis === 'x' ? x : z; return lerp(b.ta, b.tb, clamp((c - b.a0) / (b.a1 - b.a0), 0, 1)); }
// highest walkable surface under (x,z) that is not above maxY (used by the player)
function supportAt(x, z, maxY, rad = 0) {
  let best = -Infinity;
  for (const s of solids) if (x > s.x0 - rad && x < s.x1 + rad && z > s.z0 - rad && z < s.z1 + rad && s.top <= maxY && s.top > best) best = s.top;
  for (const b of bridges) if (x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1) { const t = bridgeTop(b, x, z); if (t <= maxY + 0.2 && t > best) best = t; }
  return best;
}
// rooftop/bridge height at (x,z), ignoring props (used by goons, coins)
function roofTopAt(x, z) {
  let best = -Infinity;
  for (const r of roofs) if (x > r.x0 && x < r.x1 && z > r.z0 && z < r.z1) { best = r.top; break; }
  for (const b of bridges) if (x > b.x0 && x < b.x1 && z > b.z0 && z < b.z1) best = Math.max(best, bridgeTop(b, x, z));
  return best;
}
function roofUnder(x, z) { for (const r of roofs) if (x > r.x0 - 0.5 && x < r.x1 + 0.5 && z > r.z0 - 0.5 && z < r.z1 + 0.5) return r; return null; }

// ---------------------------------------------------------------- Sheru Bhai
function buildSheru() {
  const fur = std(0xe3a03a, { roughness: 0.7 }), mane = std(0x9c4a18, { roughness: 0.9, flatShading: true });
  const kurta = std(0xf7f2e8, { roughness: 0.78 }), pyjama = std(0xebe4d6, { roughness: 0.8 });
  const gold = std(0xffc94a, { metalness: 1, roughness: 0.18 }), shade = std(0x09090c, { metalness: 0.7, roughness: 0.08 });
  const muzzle = std(0xf6dcae, { roughness: 0.8 }), nose = std(0x3a1e14, { roughness: 0.4 }), chappal = std(0x3b2416, { roughness: 0.7 });
  const root = new THREE.Group(), body = new THREE.Group(); root.add(body);
  const M = (g, m, p, parent = body) => addMesh(g, m, true, true, parent).position.set(...p) && parent.children[parent.children.length - 1];
  const leg = (sx) => {
    const g = new THREE.Group(); g.position.set(sx * 0.17, 0.86, 0); body.add(g);
    M(new THREE.CylinderGeometry(0.13, 0.12, 0.78, 12).translate(0, -0.39, 0), pyjama, [0, 0, 0], g);
    const paw = M(new THREE.SphereGeometry(0.14, 12, 8), fur, [0, -0.8, 0.06], g); paw.scale.set(1, 0.6, 1.4);
    M(new THREE.BoxGeometry(0.26, 0.05, 0.4), chappal, [0, -0.86, 0.06], g);
    return g;
  };
  const legL = leg(-1), legR = leg(1);
  M(new THREE.CylinderGeometry(0.34, 0.5, 1.08, 22), kurta, [0, 1.28, 0]);
  M(new THREE.CylinderGeometry(0.2, 0.22, 0.12, 16), kurta, [0, 1.86, 0]);
  for (let k = 0; k < 3; k++) M(new THREE.SphereGeometry(0.035, 8, 6), gold, [0, 1.72 - k * 0.14, 0.34 + k * 0.02]);
  const chainA = M(new THREE.TorusGeometry(0.27, 0.032, 8, 40), gold, [0, 1.74, 0.06]); chainA.rotation.x = Math.PI / 2 + 0.55;
  const chainB = M(new THREE.TorusGeometry(0.34, 0.04, 8, 40), gold, [0, 1.7, 0.08]); chainB.rotation.x = Math.PI / 2 + 0.75;
  const pend = M(new THREE.CylinderGeometry(0.1, 0.1, 0.035, 20), gold, [0, 1.42, 0.36]); pend.rotation.x = Math.PI / 2 - 0.25;
  const arm = (sx) => {
    const g = new THREE.Group(); g.position.set(sx * 0.42, 1.7, 0); body.add(g);
    const s = M(new THREE.CylinderGeometry(0.12, 0.15, 0.62, 12).translate(0, -0.31, 0), kurta, [0, 0, 0], g); s.rotation.z = sx * 0.12;
    M(new THREE.SphereGeometry(0.13, 12, 10), fur, [sx * 0.07, -0.66, 0], g);
    return g;
  };
  const armL = arm(-1), armR = arm(1);
  const head = new THREE.Group(); head.position.set(0, 2.18, 0.02); body.add(head);
  const mn = M(new THREE.IcosahedronGeometry(0.6, 1), mane, [0, 0.02, -0.12], head); mn.scale.set(1.05, 1.05, 0.78);
  for (let k = 0; k < 12; k++) {
    const a = k / 12 * TAU, c = M(new THREE.ConeGeometry(0.15, 0.42, 6), mane, [Math.cos(a) * 0.55, Math.sin(a) * 0.55 + 0.02, -0.18], head);
    c.rotation.z = a - Math.PI / 2;
  }
  const hd = M(new THREE.SphereGeometry(0.37, 24, 18), fur, [0, 0, 0.06], head); hd.scale.set(1, 0.95, 0.95);
  for (const sx of [-1, 1]) { M(new THREE.SphereGeometry(0.11, 12, 8), fur, [sx * 0.27, 0.3, 0.02], head); }
  const mz = M(new THREE.SphereGeometry(0.2, 16, 12), muzzle, [0, -0.11, 0.33], head); mz.scale.set(1.15, 0.78, 0.9);
  const ns = M(new THREE.SphereGeometry(0.075, 12, 8), nose, [0, -0.03, 0.5], head); ns.scale.set(1.35, 0.8, 1);
  for (const sx of [-1, 1]) { const l = M(new THREE.BoxGeometry(0.25, 0.13, 0.05), shade, [sx * 0.15, 0.08, 0.4], head); l.rotation.y = sx * 0.25; M(new THREE.BoxGeometry(0.03, 0.03, 0.34), shade, [sx * 0.29, 0.1, 0.24], head); }
  M(new THREE.BoxGeometry(0.1, 0.03, 0.03), gold, [0, 0.11, 0.44], head);
  const tailCurve = new THREE.CatmullRomCurve3([new THREE.Vector3(0, 1.05, -0.4), new THREE.Vector3(0, 0.85, -0.75), new THREE.Vector3(0, 1.1, -1.05), new THREE.Vector3(0, 1.45, -1.1)]);
  M(new THREE.TubeGeometry(tailCurve, 20, 0.05, 6), fur, [0, 0, 0]);
  M(new THREE.SphereGeometry(0.12, 10, 8), mane, [0, 1.5, -1.1]);
  // gamcha for gliding
  const clothGeo = new THREE.PlaneGeometry(1.9, 1.5, 10, 4);
  const pos = clothGeo.attributes.position; for (let k = 0; k < pos.count; k++) pos.setZ(k, -(pos.getX(k) ** 2) * 0.22);
  clothGeo.computeVertexNormals(); clothGeo.rotateX(-Math.PI / 2);
  const cloth = addMesh(clothGeo, new THREE.MeshStandardMaterial({ map: checkTex, side: THREE.DoubleSide, roughness: 0.9 }), true, false, body);
  cloth.position.set(0, 3.25, 0); cloth.visible = false;
  root.scale.setScalar(1.12);
  return { root, body, legL, legR, armL, armR, head, cloth };
}
const sheru = buildSheru();
scene.add(sheru.root);

// ---------------------------------------------------------------- goons (instanced)
const MAXE = 380;
const goonParts = (() => {
  const white = (o = {}) => new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.6, ...o });
  const defs = [
    ['torso', new THREE.BoxGeometry(0.64, 0.74, 0.38), white(), true, [0, 1.13, 0]],
    ['head', new THREE.SphereGeometry(0.25, 14, 10), white({ roughness: 0.7 }), true, [0, 1.72, 0.02]],
    ['band', new THREE.CylinderGeometry(0.262, 0.262, 0.1, 14), std(0xd7263d), false, [0, 1.85, 0.02]],
    ['shades', new THREE.BoxGeometry(0.38, 0.09, 0.07), std(0x060608, { metalness: 0.7, roughness: 0.1 }), false, [0, 1.74, 0.24]],
    ['chain', new THREE.TorusGeometry(0.18, 0.025, 6, 20).rotateX(Math.PI / 2 + 0.6), std(0xffc94a, { metalness: 1, roughness: 0.25 }), false, [0, 1.42, 0.08]],
    ['legL', new THREE.BoxGeometry(0.22, 0.76, 0.24).translate(0, -0.38, 0), std(0x17171b), false, null],
    ['legR', new THREE.BoxGeometry(0.22, 0.76, 0.24).translate(0, -0.38, 0), std(0x17171b), false, null],
    ['armL', new THREE.BoxGeometry(0.17, 0.64, 0.19).translate(0, -0.32, 0), white(), true, null],
    ['armR', new THREE.BoxGeometry(0.17, 0.64, 0.19).translate(0, -0.32, 0), white(), true, null],
  ];
  const out = {};
  for (const [name, g, mat, colored, off] of defs) {
    const im = new THREE.InstancedMesh(g, mat, MAXE);
    im.castShadow = true; im.receiveShadow = true; im.frustumCulled = false; im.count = 0;
    if (colored) im.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(MAXE * 3), 3);
    scene.add(im);
    out[name] = { im, colored, local: off ? new THREE.Matrix4().makeTranslation(...off) : null };
  }
  return out;
})();
const SUITS = [0x26262e, 0x2c2238, 0x1f2b35, 0x33261f].map((c) => new THREE.Color(c));
const SKINS = [0xc68a5e, 0x8d5a3b, 0xe0b08a, 0xa86f48].map((c) => new THREE.Color(c));
const BOSS = new THREE.Color(0xa3111f), FLASH = new THREE.Color(4, 4, 4);

// ---------------------------------------------------------------- effects: particles, rings, coins, projectiles
const PMAX = 1400;
const pMesh = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(0.5, 0), new THREE.MeshBasicMaterial({ toneMapped: false }), PMAX);
pMesh.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(PMAX * 3), 3);
pMesh.frustumCulled = false; pMesh.count = 0; scene.add(pMesh);
const parts = [];
function emit(x, y, z, n, o) {
  for (let k = 0; k < n && parts.length < PMAX; k++) {
    const a = Math.random() * TAU, sp = rnd(o.sp0 ?? 1, o.sp1 ?? 5), up = rnd(o.up0 ?? 1, o.up1 ?? 5);
    const c = o.colors[Math.floor(Math.random() * o.colors.length)];
    parts.push({ x: x + rnd(-1, 1) * (o.spread ?? 0.2), y, z: z + rnd(-1, 1) * (o.spread ?? 0.2), vx: Math.cos(a) * sp, vy: up, vz: Math.sin(a) * sp, life: 0, max: rnd(o.l0 ?? 0.4, o.l1 ?? 0.9), size: rnd(o.s0 ?? 0.1, o.s1 ?? 0.25), grow: o.grow ?? 0, g: o.g ?? 14, drag: o.drag ?? 1.5, c });
  }
}
const FIRE = [[5, 2.2, 0.4], [4, 1.2, 0.2], [6, 4, 1.2]], SMOKE = [[0.28, 0.25, 0.25], [0.18, 0.16, 0.17]], CHAI = [[1.4, 0.75, 0.35], [2.2, 1.3, 0.5], [3, 2, 0.8]];
const GOLD = [[5, 3.6, 0.7], [3, 2, 0.4]], DUST = [[0.6, 0.5, 0.42], [0.45, 0.38, 0.33]], HEAL = [[0.6, 4, 0.8], [2, 5, 1.6]];
function updateParticles(dt) {
  const a = pMesh.instanceMatrix.array, col = pMesh.instanceColor.array;
  let k = 0;
  for (let i = parts.length - 1; i >= 0; i--) {
    const p = parts[i]; p.life += dt;
    if (p.life >= p.max) { parts[i] = parts[parts.length - 1]; parts.pop(); continue; }
    const f = Math.exp(-p.drag * dt); p.vx *= f; p.vz *= f; p.vy = p.vy * f - p.g * dt;
    p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt;
  }
  for (const p of parts) {
    const t = p.life / p.max, s = p.size * (1 + p.grow * t) * (1 - t * t), o = k * 16;
    a[o] = s; a[o + 1] = 0; a[o + 2] = 0; a[o + 3] = 0; a[o + 4] = 0; a[o + 5] = s; a[o + 6] = 0; a[o + 7] = 0;
    a[o + 8] = 0; a[o + 9] = 0; a[o + 10] = s; a[o + 11] = 0; a[o + 12] = p.x; a[o + 13] = p.y; a[o + 14] = p.z; a[o + 15] = 1;
    col[k * 3] = p.c[0]; col[k * 3 + 1] = p.c[1]; col[k * 3 + 2] = p.c[2]; k++;
  }
  pMesh.count = k; pMesh.instanceMatrix.needsUpdate = true; pMesh.instanceColor.needsUpdate = true;
}
const rings = [];
for (let k = 0; k < 10; k++) {
  const m = new THREE.Mesh(new THREE.RingGeometry(0.86, 1, 64), new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false, side: THREE.DoubleSide }));
  m.rotation.x = -Math.PI / 2; m.visible = false; scene.add(m); rings.push({ m, t: 1, dur: 1, r0: 0, r1: 1 });
}
function ring(x, y, z, r1, color, dur = 0.45) {
  const g = rings.find((r) => r.t >= r.dur) || rings[0];
  g.t = 0; g.dur = dur; g.r1 = r1; g.m.position.set(x, y + 0.15, z); g.m.material.color.setRGB(...color); g.m.visible = true;
}
function updateRings(dt) {
  for (const g of rings) {
    if (g.t >= g.dur) { g.m.visible = false; continue; }
    g.t += dt; const t = Math.min(1, g.t / g.dur), s = 0.3 + g.r1 * (1 - (1 - t) ** 3);
    g.m.scale.setScalar(s); g.m.material.opacity = 1 - t;
  }
}
let flashT = 0;
function flash(x, y, z, power) { flashLight.position.set(x, y + 1.5, z); flashLight.intensity = Math.max(flashLight.intensity, power); flashT = 0.25; }

const coinMesh = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.24, 0.24, 0.07, 18).rotateX(Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0xffc94a, metalness: 1, roughness: 0.2, emissive: 0x6b4300, emissiveIntensity: 1.2 }), 600);
coinMesh.frustumCulled = false; coinMesh.count = 0; coinMesh.castShadow = true; scene.add(coinMesh);
const coins = [];
const flaskMesh = new THREE.InstancedMesh(mergeGeometries([new THREE.CylinderGeometry(0.11, 0.11, 0.34, 12), new THREE.CylinderGeometry(0.06, 0.08, 0.1, 10).translate(0, 0.22, 0)]),
  new THREE.MeshStandardMaterial({ color: 0xd5dbe3, metalness: 0.9, roughness: 0.2, emissive: 0xff7a1a, emissiveIntensity: 0.9 }), 160);
flaskMesh.frustumCulled = false; flaskMesh.count = 0; scene.add(flaskMesh);
const flasks = [];
const rocketMesh = new THREE.InstancedMesh(mergeGeometries([new THREE.ConeGeometry(0.16, 0.45, 10).rotateX(Math.PI / 2).translate(0, 0, 0.35), new THREE.CylinderGeometry(0.15, 0.15, 0.6, 10).rotateX(Math.PI / 2)]),
  new THREE.MeshStandardMaterial({ color: 0xe8343f, metalness: 0.4, roughness: 0.35, emissive: 0x401000 }), 80);
rocketMesh.frustumCulled = false; rocketMesh.count = 0; scene.add(rocketMesh);
const rockets = [];
const chainMeshes = [];
for (let k = 0; k < 6; k++) {
  const g = new THREE.Group();
  const t = new THREE.Mesh(new THREE.TorusGeometry(0.32, 0.09, 10, 24), new THREE.MeshStandardMaterial({ color: 0xffc94a, metalness: 1, roughness: 0.15, emissive: 0xff9a1a, emissiveIntensity: 0.9 }));
  const t2 = t.clone(); t2.rotation.y = Math.PI / 2; t2.position.x = 0.45; g.add(t, t2); g.visible = false; scene.add(g); chainMeshes.push(g);
}

// pickups (rocket crates, samosas)
const pickups = [];
const beamMat = new THREE.MeshBasicMaterial({ color: new THREE.Color(2.5, 1.4, 0.3), transparent: true, opacity: 0.35, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false });
function spawnPickup(type, x, z) {
  const top = roofTopAt(x, z); if (!isFinite(top)) return;
  const g = new THREE.Group(); g.position.set(x, top, z);
  if (type === 'rocket') { const b = addMesh(new THREE.BoxGeometry(1, 0.8, 0.8), new THREE.MeshStandardMaterial({ map: crateTex, roughness: 0.6 }), true, true, g); b.position.y = 0.6; }
  else { const s = addMesh(new THREE.ConeGeometry(0.5, 0.45, 3), std(0xd99a3e, { roughness: 0.6, emissive: 0x4a2000 }), true, true, g); s.rotation.x = Math.PI / 2; s.position.y = 0.7; s.scale.set(1, 1, 0.7); }
  const beam = new THREE.Mesh(new THREE.CylinderGeometry(0.5, 0.5, 14, 16, 1, true), beamMat); beam.position.y = 7; g.add(beam);
  scene.add(g); pickups.push({ type, x, z, y: top, g, t: 0 });
}

// ---------------------------------------------------------------- audio (synthesised)
let actx = null, master = null, noiseBuf = null;
const lastPlay = {};
function audioInit() {
  if (actx) { actx.resume?.(); return; }
  try {
    actx = new (window.AudioContext || window.webkitAudioContext)();
    master = actx.createGain(); master.gain.value = 0.45; master.connect(actx.destination);
    noiseBuf = actx.createBuffer(1, actx.sampleRate, actx.sampleRate);
    const d = noiseBuf.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  } catch (e) { actx = null; }
}
function env(g, vol, dur, at = 0.005) { const t = actx.currentTime; g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol, t + at); g.gain.exponentialRampToValueAtTime(0.0001, t + dur); }
function tone(type, f0, f1, dur, vol) {
  if (!actx) return; const o = actx.createOscillator(), g = actx.createGain(); o.type = type;
  o.frequency.setValueAtTime(f0, actx.currentTime); o.frequency.exponentialRampToValueAtTime(Math.max(20, f1), actx.currentTime + dur);
  env(g, vol, dur); o.connect(g).connect(master); o.start(); o.stop(actx.currentTime + dur + 0.05);
}
function noise(dur, vol, type, f0, f1) {
  if (!actx) return; const s = actx.createBufferSource(), f = actx.createBiquadFilter(), g = actx.createGain();
  s.buffer = noiseBuf; f.type = type; f.frequency.setValueAtTime(f0, actx.currentTime); f.frequency.exponentialRampToValueAtTime(f1, actx.currentTime + dur);
  env(g, vol, dur); s.connect(f).connect(g).connect(master); s.start(); s.stop(actx.currentTime + dur + 0.05);
}
const SFX = {
  throw: () => noise(0.12, 0.12, 'bandpass', 2600, 900),
  splash: () => { noise(0.18, 0.18, 'lowpass', 1800, 300); tone('square', 160, 70, 0.08, 0.07); },
  coin: () => tone('triangle', 1250, 1900, 0.08, 0.08),
  boom: () => { noise(0.6, 0.45, 'lowpass', 1400, 60); tone('sine', 120, 35, 0.5, 0.4); },
  roar: () => { noise(1.0, 0.5, 'lowpass', 900, 150); tone('sawtooth', 95, 50, 1.0, 0.22); tone('sawtooth', 142, 75, 0.9, 0.14); },
  jump: () => tone('sine', 320, 640, 0.12, 0.1),
  bounce: () => tone('sine', 180, 950, 0.32, 0.18),
  hurt: () => tone('sawtooth', 240, 110, 0.16, 0.12),
  level: () => [523, 659, 784, 1047].forEach((f, i) => setTimeout(() => tone('triangle', f, f, 0.2, 0.14), i * 90)),
  zip: () => noise(0.9, 0.08, 'highpass', 3000, 6000),
  heal: () => [660, 880].forEach((f, i) => setTimeout(() => tone('sine', f, f * 1.2, 0.15, 0.12), i * 80)),
  chain: () => tone('square', 900, 400, 0.05, 0.05),
};
function play(name, gap = 0.04) { if (!actx) return; const t = actx.currentTime; if ((lastPlay[name] ?? -1) + gap > t) return; lastPlay[name] = t; SFX[name](); }

// ---------------------------------------------------------------- input
const keys = new Set();
let jumpEdge = false, roarEdge = false, jumpHeldTouch = false;
const joy = { id: null, x0: 0, y0: 0, dx: 0, dy: 0 };
const JUMPK = ['Space', 'KeyK', 'KeyJ'], ROARK = ['ShiftLeft', 'ShiftRight', 'KeyQ', 'KeyE', 'KeyL'];
addEventListener('keydown', (e) => {
  if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)) e.preventDefault();
  keys.add(e.code);
  if (e.repeat) return;
  if (JUMPK.includes(e.code)) jumpEdge = true;
  if (ROARK.includes(e.code)) roarEdge = true;
  if (e.code === 'Escape' || e.code === 'KeyP') { if (mode === 'play') setMode('pause'); else if (mode === 'pause') setMode('play'); }
  if (mode === 'level' && /^Digit[1-3]$/.test(e.code)) pickCard(+e.code.slice(5) - 1);
  if (mode === 'menu' && e.code === 'Enter') startGame();
});
addEventListener('keyup', (e) => keys.delete(e.code));
addEventListener('blur', () => { keys.clear(); if (mode === 'play') setMode('pause'); });
const joyEl = $('joy'), knob = joyEl.firstElementChild;
addEventListener('pointerdown', (e) => {
  if (e.pointerType === 'mouse' || mode !== 'play') return;
  if (e.target.closest('button')) return;
  if (joy.id === null && e.clientX < innerWidth * 0.6) {
    joy.id = e.pointerId; joy.x0 = e.clientX; joy.y0 = e.clientY; joy.dx = joy.dy = 0;
    joyEl.style.display = 'block'; joyEl.style.left = e.clientX + 'px'; joyEl.style.top = e.clientY + 'px'; knob.style.transform = '';
  }
});
addEventListener('pointermove', (e) => {
  if (e.pointerId !== joy.id) return;
  let dx = e.clientX - joy.x0, dy = e.clientY - joy.y0; const l = Math.hypot(dx, dy), mx = 55;
  if (l > mx) { dx *= mx / l; dy *= mx / l; }
  joy.dx = dx / mx; joy.dy = dy / mx; knob.style.transform = `translate(${dx}px,${dy}px)`;
});
const endJoy = (e) => { if (e.pointerId === joy.id) { joy.id = null; joy.dx = joy.dy = 0; joyEl.style.display = 'none'; } };
addEventListener('pointerup', endJoy); addEventListener('pointercancel', endJoy);
const bjump = $('bjump'), broar = $('broar');
bjump.addEventListener('pointerdown', (e) => { e.preventDefault(); jumpEdge = true; jumpHeldTouch = true; bjump.setPointerCapture?.(e.pointerId); });
bjump.addEventListener('pointerup', () => { jumpHeldTouch = false; });
bjump.addEventListener('pointercancel', () => { jumpHeldTouch = false; });
broar.addEventListener('pointerdown', (e) => { e.preventDefault(); roarEdge = true; });
function inputVec() {
  let x = 0, z = 0;
  if (keys.has('KeyA') || keys.has('ArrowLeft')) x -= 1;
  if (keys.has('KeyD') || keys.has('ArrowRight')) x += 1;
  if (keys.has('KeyW') || keys.has('ArrowUp')) z -= 1;
  if (keys.has('KeyS') || keys.has('ArrowDown')) z += 1;
  x += joy.dx; z += joy.dy;
  const l = Math.hypot(x, z); if (l > 1) { x /= l; z /= l; }
  return [x, z];
}
const jumpHeld = () => jumpHeldTouch || JUMPK.some((k) => keys.has(k));

// ---------------------------------------------------------------- game state
let mode = 'menu';
const P = {};
const W = {};
let enemies = [], gtime = 0, kills = 0, coinCount = 0, level = 1, xp = 0, xpNeed = 6, spawnT = 0, bossT = 0, crateT = 0, fireT = 0, roarT = 0, chainAng = 0, shake = 0, hurtFlash = 0, toastT = 0, ups = {};
let saved = { best: 0, bestKills: 0, bank: 0 };
try { saved = { ...saved, ...JSON.parse(localStorage.getItem('sheruRampage') || '{}') }; } catch (e) { /* storage unavailable */ }
function persist() { try { localStorage.setItem('sheruRampage', JSON.stringify(saved)); } catch (e) { /* ignore */ } }

function resetGame() {
  Object.assign(P, { x: startRoof.cx, y: startRoof.top, z: startRoof.cz, vx: 0, vz: 0, vy: 0, yaw: Math.PI, grounded: true, jumps: 0, coyote: 0, hp: 100, maxhp: 100, speed: 7.6, glide: false, zip: null, zipT: 0, zipCd: 0, inv: 0, phase: 0, safe: { x: startRoof.cx, z: startRoof.cz, y: startRoof.top }, roarAnim: 0 });
  Object.assign(W, { dmg: 24, rate: 2.0, count: 1, aoe: 1.7, chains: 0, chainDmg: 20, roarR: 7.5, roarCd: 9, magnet: 2.8 });
  for (const e of enemies) e.state = 4;
  enemies = []; flasks.length = 0; rockets.length = 0; coins.length = 0; parts.length = 0;
  for (const p of pickups) scene.remove(p.g); pickups.length = 0;
  gtime = 0; kills = 0; coinCount = 0; level = 1; xp = 0; xpNeed = 6; spawnT = 1.2; bossT = 0; crateT = 0; fireT = 0; roarT = 0; ups = {};
}

// ---------------------------------------------------------------- player
function updatePlayer(dt) {
  P.inv = Math.max(0, P.inv - dt); P.zipCd = Math.max(0, P.zipCd - dt);
  const prevY = P.y;
  if (P.zip) {
    const z = P.zip; P.zipT += 17 * dt / z.len;
    const t = Math.min(1, P.zipT), p = z.curve.getPointAt(t), p2 = z.curve.getPointAt(Math.min(1, t + 0.02));
    P.x = p.x; P.y = p.y - 2.45; P.z = p.z; P.yaw = Math.atan2(p2.x - p.x, p2.z - p.z);
    if (Math.random() < 0.6) emit(p.x, p.y, p.z, 1, { colors: GOLD, sp0: 0.5, sp1: 2, up0: -1, up1: 1, l0: 0.2, l1: 0.4, s0: 0.05, s1: 0.1, g: 6 });
    if (t >= 1) { const d = Math.hypot(p2.x - p.x, p2.z - p.z) || 1; P.vx = (p2.x - p.x) / d * 6; P.vz = (p2.z - p.z) / d * 6; P.vy = 4; P.zip = null; P.zipCd = 1; P.grounded = false; P.jumps = 1; }
    return;
  }
  const [ix, iz] = inputVec(), il = Math.hypot(ix, iz);
  const acc = P.grounded ? 45 : 14;
  const tx = ix * P.speed, tz = iz * P.speed;
  P.vx += clamp(tx - P.vx, -acc * dt, acc * dt); P.vz += clamp(tz - P.vz, -acc * dt, acc * dt);
  if (il > 0.1) P.yaw = angLerp(P.yaw, Math.atan2(ix, iz), Math.min(1, 14 * dt));
  P.coyote = P.grounded ? 0.12 : Math.max(0, P.coyote - dt);
  if (jumpEdge) {
    if (P.grounded || P.coyote > 0) { P.vy = 10.8; P.grounded = false; P.coyote = 0; P.jumps = 1; play('jump'); emit(P.x, P.y + 0.1, P.z, 8, { colors: DUST, sp0: 1, sp1: 3, up0: 0.5, up1: 2, g: 4 }); }
    else if (P.jumps < 2) { P.vy = 9.8; P.jumps = 2; play('jump'); emit(P.x, P.y + 0.5, P.z, 10, { colors: GOLD, sp0: 1, sp1: 3, up0: -2, up1: 0, l0: 0.2, l1: 0.5, g: 2 }); }
  }
  P.vy -= 27 * dt;
  P.glide = !P.grounded && P.vy < 0 && jumpHeld() && P.jumps >= 1;
  if (P.glide) P.vy = Math.max(P.vy, -2.4);
  P.x += P.vx * dt; P.z += P.vz * dt; P.y += P.vy * dt;
  // push out of walls / props
  const RAD = 0.48;
  for (const s of solids) {
    if (s.top <= P.y + 0.5 || s.bot >= P.y + 2) continue;
    const cx = clamp(P.x, s.x0, s.x1), cz = clamp(P.z, s.z0, s.z1), dx = P.x - cx, dz = P.z - cz, d2 = dx * dx + dz * dz;
    if (d2 >= RAD * RAD) continue;
    if (d2 > 1e-6) { const d = Math.sqrt(d2), k = (RAD - d) / d; P.x += dx * k; P.z += dz * k; }
    else { // centre inside the box: leave by the nearest face
      const o = [P.x - s.x0, s.x1 - P.x, P.z - s.z0, s.z1 - P.z], m = Math.min(...o), i = o.indexOf(m);
      if (i === 0) P.x = s.x0 - RAD; else if (i === 1) P.x = s.x1 + RAD; else if (i === 2) P.z = s.z0 - RAD; else P.z = s.z1 + RAD;
    }
  }
  // trampolines
  for (const t of tramps) {
    if (P.vy < 0 && prevY >= t.top - 0.05 && P.y <= t.top + 0.05 && Math.hypot(P.x - t.x, P.z - t.z) < t.rad) {
      P.y = t.top; P.vy = 21; P.jumps = 1; P.grounded = false; t.sq = 1; play('bounce');
      emit(t.x, t.top, t.z, 14, { colors: GOLD, sp0: 2, sp1: 5, up0: 1, up1: 4, l0: 0.3, l1: 0.6 }); ring(t.x, t.top - 0.1, t.z, 2.2, [3, 2, 0.6], 0.4);
    }
  }
  const sup = supportAt(P.x, P.z, Math.max(prevY, P.y) + 0.45, 0.15);
  if (P.vy <= 0 && P.y <= sup) {
    if (!P.grounded && P.vy < -14) { emit(P.x, sup + 0.1, P.z, 12, { colors: DUST, sp0: 2, sp1: 4, up0: 0.5, up1: 2, g: 3 }); shake = Math.max(shake, 0.15); }
    P.y = sup; P.vy = 0; P.grounded = true; P.jumps = 0;
    const r = roofUnder(P.x, P.z); if (r) P.safe = { x: lerp(P.x, r.cx, 0.25), z: lerp(P.z, r.cz, 0.25), y: r.top };
  } else if (P.grounded && P.y > sup + 0.05) { P.grounded = false; P.jumps = 1; }
  // ziplines
  if (!P.zipCd) for (const z of zips) if (Math.hypot(P.x - z.pa.x, P.z - z.pa.z) < 0.9 && Math.abs(P.y - z.pa.y) < 1.2) { P.zip = z; P.zipT = 0; play('zip', 0.5); toast('Zipline!', 0.8); break; }
  // fell off the roofs
  if (P.y < 3) {
    P.x = P.safe.x; P.z = P.safe.z; P.y = P.safe.y + 6; P.vx = P.vz = 0; P.vy = 0; P.inv = 1.6;
    hurtPlayer(15, true); toast('Whoa! Watch the gap', 1.2);
  }
  P.phase += dt * (P.grounded ? Math.hypot(P.vx, P.vz) * 1.5 : 4);
  if (P.grounded && Math.hypot(P.vx, P.vz) > 2 && Math.random() < dt * 10) emit(P.x, P.y + 0.05, P.z, 1, { colors: DUST, sp0: 0.3, sp1: 1, up0: 0.3, up1: 1, l0: 0.3, l1: 0.5, g: 1, s0: 0.12, s1: 0.2 });
}
function hurtPlayer(d, force = false) {
  if (mode !== 'play' || (P.inv > 0 && !force)) return;
  P.hp -= d; hurtFlash = Math.min(1, hurtFlash + 0.5); play('hurt', 0.25);
  if (P.hp <= 0) { P.hp = 0; gameOver(); }
}
function animateSheru(dt, t) {
  const s = sheru, speed = Math.hypot(P.vx, P.vz), run = P.grounded ? clamp(speed / 6, 0, 1) : 0;
  s.root.position.set(P.x, P.y, P.z); s.root.rotation.y = P.yaw;
  const sw = Math.sin(P.phase) * 0.9 * run;
  if (P.zip) {
    s.armL.rotation.set(Math.PI, 0, -0.2); s.armR.rotation.set(Math.PI, 0, 0.2); s.legL.rotation.x = 0.5; s.legR.rotation.x = 0.2; s.body.rotation.x = 0;
  } else if (!P.grounded) {
    const tuck = P.jumps === 2 ? 1 : 0.5;
    s.legL.rotation.x = -0.9 * tuck; s.legR.rotation.x = -0.3 * tuck;
    s.armL.rotation.set(P.glide ? Math.PI * 0.95 : -1.2, 0, P.glide ? -0.3 : -0.4); s.armR.rotation.set(P.glide ? Math.PI * 0.95 : -1.2, 0, P.glide ? 0.3 : 0.4);
    s.body.rotation.x = P.jumps === 2 && P.vy > 0 ? s.body.rotation.x - dt * 14 : lerp(s.body.rotation.x % TAU, 0.15, Math.min(1, dt * 10));
  } else {
    s.legL.rotation.x = sw; s.legR.rotation.x = -sw;
    s.armL.rotation.set(-sw * 0.8, 0, -0.08); s.armR.rotation.set(sw * 0.8, 0, 0.08);
    s.body.rotation.x = lerp(s.body.rotation.x % TAU, 0.12 * run, Math.min(1, dt * 10));
  }
  s.body.position.y = P.grounded ? Math.abs(Math.sin(P.phase)) * 0.09 * run + Math.sin(t * 2) * 0.015 : 0;
  s.cloth.visible = P.glide; if (P.glide) s.cloth.rotation.z = Math.sin(t * 18) * 0.05;
  P.roarAnim = Math.max(0, P.roarAnim - dt * 2);
  s.head.scale.setScalar(1 + Math.sin(P.roarAnim * Math.PI) * 0.35);
  s.root.visible = !(P.inv > 0 && Math.floor(t * 20) % 2 === 0) || mode !== 'play';
}

// ---------------------------------------------------------------- goons
function spawnGoon(boss = false) {
  if (enemies.length >= MAXE - 20) return;
  const near = roofs.filter((r) => Math.hypot(r.cx - P.x, r.cz - P.z) < 42);
  for (let tries = 0; tries < 8; tries++) {
    const r = near[Math.floor(Math.random() * near.length)]; if (!r) return;
    const side = Math.floor(Math.random() * 4);
    let x = rnd(r.x0 + 0.8, r.x1 - 0.8), z = rnd(r.z0 + 0.8, r.z1 - 0.8);
    if (side === 0) x = r.x0 + 0.5; else if (side === 1) x = r.x1 - 0.5; else if (side === 2) z = r.z0 + 0.5; else z = r.z1 - 0.5;
    if (Math.hypot(x - P.x, z - P.z) < 9) continue;
    const hpScale = 1 + gtime / 75;
    enemies.push({
      x, z, y: r.top - 2.3, top: r.top, vy: 0, kx: 0, kz: 0, yaw: Math.atan2(P.x - x, P.z - z), state: 0, t: 0,
      hp: (boss ? 900 : 26) * hpScale, maxhp: (boss ? 900 : 26) * hpScale, speed: boss ? 3.4 : rnd(3.3, 4.7) + Math.min(1.6, gtime / 110),
      dps: boss ? 40 : 14, scale: boss ? 1.85 : rnd(0.92, 1.08), boss, flash: 0, phase: Math.random() * TAU, hitCd: 0,
      suit: boss ? BOSS : SUITS[Math.floor(Math.random() * SUITS.length)], skin: SKINS[Math.floor(Math.random() * SKINS.length)],
      dvx: 0, dvz: 0, spinA: 0, spinV: 0, grounded: false,
    });
    return;
  }
}
const HC = 2.5, hash = new Map();
const hkey = (ix, iz) => (ix + 2000) * 4096 + (iz + 2000);
function hashBuild() {
  for (const a of hash.values()) a.length = 0;
  for (const e of enemies) if (e.state < 3) { const k = hkey(Math.floor(e.x / HC), Math.floor(e.z / HC)); let a = hash.get(k); if (!a) { a = []; hash.set(k, a); } a.push(e); }
}
function query(x, z, r, cb) {
  const x0 = Math.floor((x - r) / HC), x1 = Math.floor((x + r) / HC), z0 = Math.floor((z - r) / HC), z1 = Math.floor((z + r) / HC);
  for (let ix = x0; ix <= x1; ix++) for (let iz = z0; iz <= z1; iz++) { const a = hash.get(hkey(ix, iz)); if (a) for (const e of a) cb(e); }
}
function damage(e, d, kx, kz) {
  if (e.state >= 3) return;
  e.hp -= d; e.flash = 0.12; e.kx += kx; e.kz += kz;
  if (e.hp <= 0) killGoon(e, kx, kz);
}
function killGoon(e, kx, kz, fell = false) {
  e.state = 3; e.t = 0; kills++;
  const l = Math.hypot(kx, kz) || 1;
  e.dvx = kx / l * rnd(5, 9) + rnd(-1, 1); e.dvz = kz / l * rnd(5, 9) + rnd(-1, 1); e.vy = rnd(6, 10);
  e.spinV = rnd(6, 12) * (Math.random() < 0.5 ? -1 : 1); e.spinAxis = Math.random() < 0.5;
  if (!fell) {
    const n = e.boss ? 18 : (Math.random() < 0.85 ? 1 : 2);
    for (let k = 0; k < n; k++) dropCoin(e.x, e.y + 1, e.z, e.boss);
    if (e.boss) { spawnPickup('rocket', e.x + 1.5, e.z); spawnPickup('samosa', e.x - 1.5, e.z); toast('Bada Don is down!', 1.6); shake = 0.6; }
    else if (Math.random() < 0.012) spawnPickup(Math.random() < 0.5 ? 'samosa' : 'rocket', e.x, e.z);
  }
  emit(e.x, e.y + 1.2, e.z, 6, { colors: DUST, sp0: 1, sp1: 4, up0: 1, up1: 4, l0: 0.3, l1: 0.6 });
}
function dropCoin(x, y, z, wide) { if (coins.length < 600) coins.push({ x, y, z, vx: rnd(-1, 1) * (wide ? 5 : 2), vz: rnd(-1, 1) * (wide ? 5 : 2), vy: rnd(4, 7), t: 0, mag: false, rest: false }); }
const mB = new THREE.Matrix4(), mL = new THREE.Matrix4(), mOut = new THREE.Matrix4(), qY = new THREE.Quaternion(), qS = new THREE.Quaternion(), vP = new THREE.Vector3(), vS = new THREE.Vector3(), AX = new THREE.Vector3(1, 0, 0), AY = new THREE.Vector3(0, 1, 0), AZ = new THREE.Vector3(0, 0, 1);
function updateGoons(dt) {
  const G = 24;
  for (let i = enemies.length - 1; i >= 0; i--) {
    const e = enemies[i];
    e.flash = Math.max(0, e.flash - dt); e.hitCd = Math.max(0, e.hitCd - dt);
    if (e.state === 3) { // knocked flying
      e.t += dt; e.vy -= G * dt; e.x += e.dvx * dt; e.z += e.dvz * dt; e.y += e.vy * dt; e.spinA += e.spinV * dt;
      const top = roofTopAt(e.x, e.z);
      if (e.y < top && e.y > top - 1 && e.vy < 0) { e.y = top; e.vy *= -0.3; e.dvx *= 0.5; e.dvz *= 0.5; e.spinV *= 0.5; }
      if (e.t > 1.8 || e.y < -2) { enemies[i] = enemies[enemies.length - 1]; enemies.pop(); }
      continue;
    }
    if (e.state === 0) { // climbing over the parapet
      e.t += dt; const k = Math.min(1, e.t / 0.7);
      e.y = e.top - 2.3 + 2.3 * (1 - (1 - k) ** 2) + Math.sin(k * Math.PI) * 0.6;
      e.phase += dt * 14; e.yaw = Math.atan2(P.x - e.x, P.z - e.z);
      if (k >= 1) { e.state = 1; e.y = e.top; e.grounded = true; }
      continue;
    }
    const dx = P.x - e.x, dz = P.z - e.z, dist = Math.hypot(dx, dz) || 1;
    let mx = dx / dist * e.speed, mz = dz / dist * e.speed;
    // keep apart from neighbours
    let sx = 0, sz = 0; const rad = 0.75 * e.scale;
    query(e.x, e.z, 1.2, (o) => { if (o === e) return; const ox = e.x - o.x, oz = e.z - o.z, d2 = ox * ox + oz * oz, rr2 = (rad + 0.75 * o.scale) ** 2; if (d2 < rr2 && d2 > 1e-5) { const d = Math.sqrt(d2), f = (Math.sqrt(rr2) - d) / d; sx += ox * f; sz += oz * f; } });
    mx += sx * 6 + e.kx; mz += sz * 6 + e.kz;
    const kd = Math.exp(-7 * dt); e.kx *= kd; e.kz *= kd;
    const nx = e.x + mx * dt, nz = e.z + mz * dt, top = roofTopAt(nx, nz);
    if (e.grounded) {
      if (top > e.y + 0.35) { if (top - e.y < 4) { e.vy = Math.sqrt(2 * G * (top - e.y + 0.7)); e.grounded = false; } }
      else if (top < e.y - 0.35) { e.vy = dist < 12 ? 9 : 7.5; e.grounded = false; e.x = nx; e.z = nz; e.airBoost = 1.45; }
      else { e.x = nx; e.z = nz; e.y = top; }
    } else {
      e.vy -= G * dt;
      if (!(top > e.y + 0.1)) { e.x += (nx - e.x) * (e.airBoost || 1); e.z += (nz - e.z) * (e.airBoost || 1); }
      e.y += e.vy * dt;
      const t2 = roofTopAt(e.x, e.z);
      if (e.vy <= 0 && e.y <= t2 && e.y > t2 - 1.2) { e.y = t2; e.grounded = true; e.vy = 0; e.airBoost = 1; }
      if (e.y < 4) { killGoon(e, 0, 0, true); continue; }
    }
    e.yaw = angLerp(e.yaw, Math.atan2(dx, dz), Math.min(1, dt * 8));
    e.phase += dt * e.speed * 2.4;
    // grab Sheru
    const reach = 0.95 * e.scale;
    if (dist < reach + 0.1 && Math.abs(P.y - e.y) < 1.5 && !P.zip) {
      hurtPlayer(e.dps * dt);
      const push = (reach - dist) / dist; if (push > 0) { e.x -= dx * push; e.z -= dz * push; }
    }
  }
}
function drawGoons(t) {
  let k = 0;
  for (const e of enemies) {
    if (e.state > 3) continue;
    qY.setFromAxisAngle(AY, e.yaw);
    if (e.state === 3) { qS.setFromAxisAngle(e.spinAxis ? AX : AZ, e.spinA); qY.multiply(qS); }
    const fade = e.state === 3 ? Math.min(1, Math.max(0, (1.8 - e.t) / 0.4)) : 1;
    vS.setScalar(e.scale * fade); vP.set(e.x, e.y, e.z);
    mB.compose(vP, qY, vS);
    const sw = e.state === 3 ? 0.6 : Math.sin(e.phase) * 0.75, armBase = e.state === 1 ? -1.25 : e.state === 0 ? -2.6 : -2.4;
    for (const name in goonParts) {
      const gp = goonParts[name];
      if (gp.local) mOut.multiplyMatrices(mB, gp.local);
      else {
        if (name === 'legL') mL.makeRotationX(e.grounded || e.state !== 1 ? sw : -0.6).setPosition(-0.15, 0.76, 0);
        else if (name === 'legR') mL.makeRotationX(e.grounded || e.state !== 1 ? -sw : 0.3).setPosition(0.15, 0.76, 0);
        else if (name === 'armL') mL.makeRotationX(armBase + sw * 0.35).setPosition(-0.41, 1.44, 0);
        else mL.makeRotationX(armBase - sw * 0.35).setPosition(0.41, 1.44, 0);
        mOut.multiplyMatrices(mB, mL);
      }
      gp.im.setMatrixAt(k, mOut);
      if (gp.colored) gp.im.setColorAt(k, e.flash > 0 ? FLASH : name === 'head' ? e.skin : e.suit);
    }
    k++;
  }
  for (const name in goonParts) { const gp = goonParts[name]; gp.im.count = k; gp.im.instanceMatrix.needsUpdate = true; if (gp.colored) gp.im.instanceColor.needsUpdate = true; }
}

// ---------------------------------------------------------------- weapons
const tmpM = new THREE.Matrix4(), tmpQ = new THREE.Quaternion(), tmpE = new THREE.Euler(), tmpV = new THREE.Vector3(), one = new THREE.Vector3(1, 1, 1);
function nearestGoons(n, range) {
  const out = [];
  for (const e of enemies) {
    if (e.state !== 1 && e.state !== 0) continue;
    const d = (e.x - P.x) ** 2 + (e.z - P.z) ** 2; if (d > range * range) continue;
    if (out.length < n) { out.push([d, e]); out.sort((a, b) => a[0] - b[0]); }
    else if (d < out[n - 1][0]) { out[n - 1] = [d, e]; out.sort((a, b) => a[0] - b[0]); }
  }
  return out.map((o) => o[1]);
}
function updateWeapons(dt) {
  fireT -= dt;
  if (fireT <= 0) {
    const targets = nearestGoons(W.count, 17);
    if (targets.length) {
      fireT = 1 / W.rate;
      targets.forEach((e, k) => {
        const sx = P.x + Math.cos(P.yaw) * 0.3 * (k % 2 ? 1 : -1), sy = P.y + 2.2, sz = P.z;
        const d = Math.hypot(e.x - sx, e.z - sz), T = clamp(d / 17, 0.25, 0.85);
        const tx = e.x + (P.x - e.x) * 0.0, tz = e.z, ty = e.y + 1;
        flasks.push({ x: sx, y: sy, z: sz, vx: (tx - sx) / T, vz: (tz - sz) / T, vy: (ty - sy + 0.5 * 22 * T * T) / T, t: 0, T, spin: Math.random() * TAU });
      });
      play('throw', 0.08);
      P.yaw = Math.atan2(targets[0].x - P.x, targets[0].z - P.z);
      sheru.armR.rotation.x = -2.6;
    }
  }
  for (let i = flasks.length - 1; i >= 0; i--) {
    const f = flasks[i]; f.t += dt; f.vy -= 22 * dt; f.x += f.vx * dt; f.y += f.vy * dt; f.z += f.vz * dt; f.spin += dt * 18;
    let hit = f.t > f.T + 0.05;
    if (!hit) query(f.x, f.z, 0.9, (e) => { if (!hit && e.state < 3 && (e.x - f.x) ** 2 + (e.z - f.z) ** 2 < 0.8 && f.y > e.y && f.y < e.y + 2.2 * e.scale) hit = true; });
    if (!hit && f.y < roofTopAt(f.x, f.z)) hit = true;
    if (hit) {
      const r = W.aoe;
      query(f.x, f.z, r, (e) => { const dx = e.x - f.x, dz = e.z - f.z; if (dx * dx + dz * dz < r * r && Math.abs(e.y + 1 - f.y) < 2.5) { const l = Math.hypot(dx, dz) || 1; damage(e, W.dmg, dx / l * 5, dz / l * 5); } });
      emit(f.x, f.y, f.z, 14, { colors: CHAI, sp0: 2, sp1: 6, up0: 1, up1: 5, l0: 0.25, l1: 0.55, s0: 0.08, s1: 0.2 });
      emit(f.x, f.y, f.z, 4, { colors: SMOKE, sp0: 0.5, sp1: 1.5, up0: 1, up1: 2, l0: 0.5, l1: 0.9, s0: 0.3, s1: 0.5, grow: 2, g: -1 });
      ring(f.x, f.y - 0.6, f.z, r, [2.2, 1.1, 0.4], 0.3); play('splash', 0.05);
      flasks[i] = flasks[flasks.length - 1]; flasks.pop();
    }
  }
  // gold chain orbit
  chainAng += dt * 3.6;
  for (let k = 0; k < chainMeshes.length; k++) {
    const g = chainMeshes[k]; g.visible = k < W.chains && mode === 'play';
    if (!g.visible) continue;
    const a = chainAng + k * TAU / W.chains, x = P.x + Math.cos(a) * 2.8, z = P.z + Math.sin(a) * 2.8, y = P.y + 1.1;
    g.position.set(x, y, z); g.rotation.set(chainAng * 3, a, 0);
    query(x, z, 1.1, (e) => { if (e.state < 3 && e.hitCd <= 0 && (e.x - x) ** 2 + (e.z - z) ** 2 < 1.2 && Math.abs(e.y + 1 - y) < 1.8) { e.hitCd = 0.45; damage(e, W.chainDmg, -Math.sin(a) * 8, Math.cos(a) * 8); emit(x, y, z, 5, { colors: GOLD, l0: 0.2, l1: 0.4 }); play('chain', 0.05); } });
  }
  // roar
  roarT = Math.max(0, roarT - dt);
  if (roarEdge && roarT <= 0) {
    roarT = W.roarCd; P.roarAnim = 1; shake = Math.max(shake, 0.55); play('roar', 0.5);
    ring(P.x, P.y, P.z, W.roarR, [4, 2.4, 0.5], 0.55); ring(P.x, P.y + 0.6, P.z, W.roarR * 0.7, [3, 1.2, 0.3], 0.4);
    emit(P.x, P.y + 1, P.z, 40, { colors: GOLD, sp0: 6, sp1: 14, up0: 0, up1: 3, l0: 0.3, l1: 0.6, drag: 3, g: 2 });
    flash(P.x, P.y, P.z, 30);
    const r = W.roarR;
    query(P.x, P.z, r, (e) => { const dx = e.x - P.x, dz = e.z - P.z, d = Math.hypot(dx, dz) || 1; if (d < r && Math.abs(e.y - P.y) < 3) damage(e, 70 * (1 + gtime / 150), dx / d * 16, dz / d * 16); });
  }
  roarEdge = false;
  // rockets
  for (let i = rockets.length - 1; i >= 0; i--) {
    const r = rockets[i]; r.t += dt;
    if (r.t > 0.35) {
      if (!r.target || r.target.state >= 3) { const n = nearestGoons(6, 40); r.target = n[Math.floor(Math.random() * n.length)] || null; }
      if (r.target) { tmpV.set(r.target.x - r.x, r.target.y + 1 - r.y, r.target.z - r.z).normalize().multiplyScalar(26); r.vx = lerp(r.vx, tmpV.x, dt * 5); r.vy = lerp(r.vy, tmpV.y, dt * 5); r.vz = lerp(r.vz, tmpV.z, dt * 5); }
      else r.vy -= 10 * dt;
    }
    r.x += r.vx * dt; r.y += r.vy * dt; r.z += r.vz * dt;
    emit(r.x, r.y, r.z, 1, { colors: SMOKE, sp0: 0, sp1: 0.5, up0: 0, up1: 0.5, l0: 0.5, l1: 0.9, s0: 0.2, s1: 0.3, grow: 2.5, g: -0.5, spread: 0.05 });
    emit(r.x, r.y, r.z, 1, { colors: FIRE, sp0: 0, sp1: 0.3, up0: 0, up1: 0.3, l0: 0.1, l1: 0.2, s0: 0.15, s1: 0.25, g: 0, spread: 0.02 });
    const near = r.target && (r.target.x - r.x) ** 2 + (r.target.z - r.z) ** 2 + (r.target.y + 1 - r.y) ** 2 < 1.5;
    if (near || r.t > 3.2 || r.y < roofTopAt(r.x, r.z)) { explode(r.x, r.y, r.z, 3.4, 110); rockets[i] = rockets[rockets.length - 1]; rockets.pop(); }
  }
}
function explode(x, y, z, r, dmg) {
  query(x, z, r, (e) => { const dx = e.x - x, dz = e.z - z, d = Math.hypot(dx, dz) || 1; if (d < r && Math.abs(e.y + 1 - y) < 3) damage(e, dmg, dx / d * 14, dz / d * 14); });
  emit(x, y, z, 26, { colors: FIRE, sp0: 3, sp1: 10, up0: 2, up1: 9, l0: 0.25, l1: 0.6, s0: 0.2, s1: 0.45, drag: 2.5 });
  emit(x, y, z, 10, { colors: SMOKE, sp0: 1, sp1: 3, up0: 1, up1: 3, l0: 0.7, l1: 1.3, s0: 0.5, s1: 0.8, grow: 2.5, g: -1.5 });
  ring(x, y - 0.8, z, r * 1.2, [4, 1.8, 0.4], 0.4); flash(x, y, z, 40); shake = Math.max(shake, 0.3); play('boom', 0.06);
}
function launchRockets(n) {
  for (let k = 0; k < n; k++) { const a = k / n * TAU; rockets.push({ x: P.x, y: P.y + 2, z: P.z, vx: Math.cos(a) * 4, vy: rnd(11, 15), vz: Math.sin(a) * 4, t: -k * 0.06, target: null }); }
}
function drawProjectiles() {
  flasks.forEach((f, k) => { tmpE.set(f.spin, 0, f.spin * 0.5); tmpQ.setFromEuler(tmpE); tmpM.compose(tmpV.set(f.x, f.y, f.z), tmpQ, one); flaskMesh.setMatrixAt(k, tmpM); });
  flaskMesh.count = flasks.length; flaskMesh.instanceMatrix.needsUpdate = true;
  rockets.forEach((r, k) => { tmpQ.setFromUnitVectors(AZ, tmpV.set(r.vx, r.vy, r.vz).normalize()); tmpM.compose(tmpV.set(r.x, r.y, r.z), tmpQ, one); rocketMesh.setMatrixAt(k, tmpM); });
  rocketMesh.count = rockets.length; rocketMesh.instanceMatrix.needsUpdate = true;
}

// ---------------------------------------------------------------- coins & pickups
function updateCoins(dt, t) {
  for (let i = coins.length - 1; i >= 0; i--) {
    const c = coins[i]; c.t += dt;
    const dx = P.x - c.x, dy = P.y + 1 - c.y, dz = P.z - c.z, d = Math.hypot(dx, dy, dz);
    if (d < W.magnet && c.t > 0.3) c.mag = true;
    if (c.mag) { const sp = 16 + c.t * 4; c.x += dx / d * sp * dt; c.y += dy / d * sp * dt; c.z += dz / d * sp * dt; }
    else if (!c.rest) {
      c.vy -= 20 * dt; c.x += c.vx * dt; c.z += c.vz * dt; c.y += c.vy * dt;
      const top = roofTopAt(c.x, c.z);
      if (c.y < top + 0.3 && c.y > top - 1) { c.y = top + 0.3; c.rest = true; }
      if (c.y < 2) { coins[i] = coins[coins.length - 1]; coins.pop(); continue; }
    }
    if (d < 0.9) {
      coinCount++; xp++; play('coin', 0.03);
      emit(c.x, c.y, c.z, 3, { colors: GOLD, l0: 0.15, l1: 0.3, s0: 0.05, s1: 0.1, sp0: 1, sp1: 2 });
      coins[i] = coins[coins.length - 1]; coins.pop();
      if (xp >= xpNeed) levelUp();
      continue;
    }
    if (c.t > 25 && !c.mag) { coins[i] = coins[coins.length - 1]; coins.pop(); }
  }
  coins.forEach((c, k) => { tmpQ.setFromAxisAngle(AY, t * 4 + k); tmpM.compose(tmpV.set(c.x, c.y + (c.rest ? Math.sin(t * 3 + k) * 0.08 : 0), c.z), tmpQ, one); coinMesh.setMatrixAt(k, tmpM); });
  coinMesh.count = coins.length; coinMesh.instanceMatrix.needsUpdate = true;
  for (let i = pickups.length - 1; i >= 0; i--) {
    const p = pickups[i]; p.t += dt; p.g.children[0].rotation.y += dt * 2; p.g.children[0].position.y = 0.6 + Math.sin(p.t * 3) * 0.12;
    if (Math.hypot(P.x - p.x, P.z - p.z) < 1.4 && Math.abs(P.y - p.y) < 2) {
      if (p.type === 'rocket') { launchRockets(10); toast('Rocket barrage!', 1.2); }
      else { P.hp = Math.min(P.maxhp, P.hp + 35); play('heal'); toast('Hot samosa! +35 HP', 1.2); emit(P.x, P.y + 1, P.z, 20, { colors: HEAL, sp0: 1, sp1: 3, up0: 2, up1: 5, l0: 0.4, l1: 0.8, g: -2 }); }
      scene.remove(p.g); pickups.splice(i, 1);
    } else if (p.t > 40) { scene.remove(p.g); pickups.splice(i, 1); }
  }
}

// ---------------------------------------------------------------- level-ups
const UPG = [
  { id: 'dmg', name: 'Kadak Chai', desc: 'Flask damage +30%', max: 6, apply: () => { W.dmg *= 1.3; } },
  { id: 'rate', name: 'Quick Hands', desc: 'Throw 25% faster', max: 6, apply: () => { W.rate *= 1.25; } },
  { id: 'multi', name: 'Double Cutting', desc: '+1 flask every throw', max: 4, apply: () => { W.count++; } },
  { id: 'aoe', name: 'Hot Splash', desc: 'Splash radius +25%', max: 4, apply: () => { W.aoe *= 1.25; } },
  { id: 'chain', name: 'Gold Chain Orbit', desc: 'A heavy gold chain circles Sheru Bhai', max: 5, apply: () => { W.chains++; W.chainDmg *= 1.1; } },
  { id: 'roar', name: 'Louder Roar', desc: 'Roar reaches 20% further and recharges 15% faster', max: 5, apply: () => { W.roarR *= 1.2; W.roarCd *= 0.85; } },
  { id: 'hp', name: 'Thick Mane', desc: 'Max HP +25 and a full heal', max: 5, apply: () => { P.maxhp += 25; P.hp = P.maxhp; } },
  { id: 'spd', name: 'Swift Paws', desc: 'Run 10% faster', max: 4, apply: () => { P.speed *= 1.1; } },
  { id: 'mag', name: 'Coin Magnet', desc: 'Grab coins from 50% further', max: 3, apply: () => { W.magnet *= 1.5; } },
];
let offer = [];
function levelUp() {
  xp -= xpNeed; level++; xpNeed = Math.round(6 + level * 4.5 + level * level * 0.35);
  const pool = UPG.filter((u) => (ups[u.id] || 0) < u.max);
  offer = [];
  while (offer.length < 3 && pool.length) offer.push(pool.splice(Math.floor(Math.random() * pool.length), 1)[0]);
  $('cards').innerHTML = offer.map((u, k) => `<button data-k="${k}"><small>${k + 1} · Level ${(ups[u.id] || 0) + 1}</small><b>${u.name}</b>${u.desc}</button>`).join('');
  play('level'); setMode('level');
  setTimeout(() => $('cards').querySelector('button')?.focus(), 50);
}
$('cards').addEventListener('click', (e) => { const b = e.target.closest('button'); if (b) pickCard(+b.dataset.k); });
function pickCard(k) {
  const u = offer[k]; if (!u || mode !== 'level') return;
  ups[u.id] = (ups[u.id] || 0) + 1; u.apply(); toast(u.name + '!', 1);
  setMode('play');
  if (xp >= xpNeed) setTimeout(levelUp, 200);
}

// ---------------------------------------------------------------- UI
function toast(msg, dur = 1.2) { const t = $('toast'); t.textContent = msg; t.classList.add('on'); toastT = dur; }
const fmt = (s) => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;
function showBest() { $('best').textContent = saved.best > 0 ? `Best: ${fmt(saved.best)} survived · ${saved.bestKills} goons · ${saved.bank} coins collected in total` : ''; }
function setMode(m) {
  mode = m;
  $('start').classList.toggle('hide', m !== 'menu');
  $('hud').classList.toggle('hide', m === 'menu');
  $('touch').classList.toggle('hide', !(isTouch && m === 'play'));
  $('level').classList.toggle('hide', m !== 'level');
  $('pause').classList.toggle('hide', m !== 'pause');
  $('over').classList.toggle('hide', m !== 'over');
  document.body.classList.toggle('over', m === 'over');
  if (m === 'level' || m === 'over') { $('toast').classList.remove('on'); toastT = 0; }
  if (m === 'over' || m === 'menu') { hurtFlash = 0; hurtEl.style.opacity = 0; }
  if (m !== 'play') { joy.id = null; joy.dx = joy.dy = 0; joyEl.style.display = 'none'; jumpHeldTouch = false; }
  jumpEdge = roarEdge = false;
}
function startGame() { audioInit(); resetGame(); setMode('play'); toast('Survive the Kaala Gang!', 1.8); }
function gameOver() {
  saved.bank += coinCount;
  const newBest = gtime > saved.best;
  saved.best = Math.max(saved.best, gtime); saved.bestKills = Math.max(saved.bestKills, kills); persist();
  $('o_time').textContent = fmt(gtime); $('o_kills').textContent = kills; $('o_coins').textContent = coinCount;
  $('overmsg').textContent = newBest ? 'New best time! The gang only won by numbers.' : `Best so far: ${fmt(saved.best)}. Go again, Bhai.`;
  setTimeout(() => { if (mode === 'over') $('again').focus(); }, 100);
  setMode('over');
}
$('play').onclick = startGame; $('again').onclick = startGame;
$('home').onclick = $('quit').onclick = () => { resetGame(); showBest(); setMode('menu'); };
$('resume').onclick = () => setMode('play');
$('pausebtn').onclick = () => setMode('pause');
if (isTouch) { $('hint').classList.add('hide'); $('keys').textContent = 'Drag on the left to move · JUMP (tap twice to double jump, hold to glide) · ROAR'; }
const hpBar = $('hp').firstElementChild, xpBar = $('xp').firstElementChild, hurtEl = $('hurt');
let uiT = 0;
function updateHUD(dt) {
  uiT -= dt;
  hurtFlash = Math.max(0, hurtFlash - dt * 1.6); hurtEl.style.opacity = hurtFlash.toFixed(2);
  if (toastT > 0) { toastT -= dt; if (toastT <= 0) $('toast').classList.remove('on'); }
  if (uiT > 0) return; uiT = 0.1;
  hpBar.style.width = (P.hp / P.maxhp * 100).toFixed(1) + '%';
  xpBar.style.width = Math.min(100, xp / xpNeed * 100).toFixed(1) + '%';
  $('lv').textContent = level; $('time').textContent = fmt(gtime); $('kills').textContent = kills; $('coins').textContent = coinCount;
  broar.style.setProperty('--p', (1 - roarT / W.roarCd).toFixed(3));
}

// ---------------------------------------------------------------- spawning director
function director(dt) {
  gtime += dt;
  const rate = Math.min(16, 1.3 + gtime * 0.075);
  spawnT -= dt;
  while (spawnT <= 0) { spawnT += 1 / rate; spawnGoon(false); }
  bossT += dt; if (bossT > 55) { bossT = 0; spawnGoon(true); toast('Bada Don has arrived!', 1.8); }
  crateT += dt;
  if (crateT > 22) {
    crateT = 0; const r = roofs.filter((q) => Math.hypot(q.cx - P.x, q.cz - P.z) < 40 && q !== roofUnder(P.x, P.z));
    const q = r[Math.floor(Math.random() * r.length)]; if (q) spawnPickup(Math.random() < 0.55 ? 'rocket' : 'samosa', rnd(q.x0 + 2, q.x1 - 2), rnd(q.z0 + 2, q.z1 - 2));
  }
}

// ---------------------------------------------------------------- camera & loop
const camPos = new THREE.Vector3(), camLook = new THREE.Vector3();
function updateCamera(dt, t) {
  if (mode === 'menu') {
    const a = t * 0.06 + 0.4, cx = startRoof.cx, cz = startRoof.cz;
    camPos.set(cx + Math.sin(a) * 15, startRoof.top + 7, cz + Math.cos(a) * 15);
    camera.position.lerp(camPos, 0.08); camLook.set(cx, startRoof.top + 2.2, cz); camera.lookAt(camLook);
  } else {
    const portrait = camera.aspect < 0.8, back = portrait ? 15 : 12.5, up = portrait ? 11 : 8.5;
    camPos.set(P.x, P.y + up, P.z + back);
    camera.position.lerp(camPos, 1 - Math.exp(-dt * 6));
    camLook.set(lerp(camLook.x, P.x, 1 - Math.exp(-dt * 10)), lerp(camLook.y, P.y + 1.2, 1 - Math.exp(-dt * 6)), lerp(camLook.z, P.z - 2.5, 1 - Math.exp(-dt * 10)));
    camera.lookAt(camLook);
    if (shake > 0) { camera.position.x += rnd(-1, 1) * shake; camera.position.y += rnd(-1, 1) * shake; shake = Math.max(0, shake - dt * 1.8); }
  }
  const fx = mode === 'menu' ? startRoof.cx : P.x, fz = mode === 'menu' ? startRoof.cz : P.z;
  sun.target.position.set(fx, 20, fz); sun.position.set(fx + lightDir.x * 100, 20 + lightDir.y * 100, fz + lightDir.z * 100);
}

const clock = new THREE.Clock();
let slow = 0, frames = 0, ftAcc = 0;
function frame() {
  const raw = clock.getDelta(), dt = Math.min(raw, 1 / 30), t = clock.elapsedTime;
  // adapt resolution if the device struggles
  frames++; ftAcc += raw;
  if (ftAcc > 2) { const avg = ftAcc / frames; if (avg > 1 / 40 && pixelRatio > 0.9) { pixelRatio = Math.max(0.85, pixelRatio - 0.25); renderer.setPixelRatio(pixelRatio); resize(); } frames = 0; ftAcc = 0; }
  if (mode === 'play') {
    director(dt); updatePlayer(dt); hashBuild(); updateGoons(dt); updateWeapons(dt); updateCoins(dt, t);
    jumpEdge = false;
  }
  if (mode !== 'level' && mode !== 'pause') { updateParticles(dt); updateRings(dt); updateCars(dt); }
  if (mode === 'menu') { P.vx = P.vz = 0; P.grounded = true; }
  for (const tr of tramps) { tr.sq = Math.max(0, tr.sq - dt * 3); tr.pad.position.y = 0.4 - Math.sin(tr.sq * Math.PI * 3) * tr.sq * 0.25; }
  for (const z of zips) z.ring.scale.setScalar(1 + Math.sin(t * 4) * 0.08);
  if (flashT > 0) { flashT -= dt; flashLight.intensity *= Math.exp(-dt * 12); } else flashLight.intensity = 0;
  if (mode !== 'level' && mode !== 'pause' && mode !== 'over') animateSheru(dt, t);
  drawGoons(t); drawProjectiles();
  updateCamera(dt, t);
  if (mode !== 'menu') updateHUD(dt);
  composer.render();
  requestAnimationFrame(frame);
}

// keep the player's records across a page reload
const hot = window.claude?.hot;
hot?.snapshot?.(() => ({ saved }));
function boot(data) {
  if (data?.saved) saved = { ...saved, ...data.saved };
  resetGame(); resize(); showBest(); setMode('menu');
  $('play').disabled = false; $('loading').remove();
  requestAnimationFrame(frame);
}
// test hook: advance the simulation without rendering (used by automated checks)
window.sheruDebug = { advance(sec, inputs = {}) { for (let i = 0; i < sec * 30; i++) { if (mode !== 'play') break; const dt = 1 / 30; if (inputs.jumpEvery && i % inputs.jumpEvery === 0) jumpEdge = true; director(dt); updatePlayer(dt); hashBuild(); updateGoons(dt); updateWeapons(dt); updateCoins(dt, i * dt); jumpEdge = false; updateParticles(dt); } return { mode, gtime, kills, coins: coinCount, level, hp: P.hp, goons: enemies.length, y: P.y }; } };
if (hot?.ready) hot.ready(boot); else boot(hot?.data ?? {});
