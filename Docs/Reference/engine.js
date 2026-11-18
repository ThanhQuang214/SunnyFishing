// Sunny Fishing v5 — luật thuần, không đụng DOM, chạy được trong Node.
// Khác v4: xô tự lên tàu từ hàng đợi (không chọn tay). Giỏ cá "đổ" chiếm một ô trên tàu.
import { LEVELS, picOf } from './levels.js';

export const DIRS = ['L', 'U', 'R', 'D']; // chiều kim đồng hồ
export const DV = { L: [-1, 0], U: [0, -1], R: [1, 0], D: [0, 1] };
const CRATE_SHAPES = [[1, 2], [2, 1], [1, 3], [3, 1], [2, 2], [2, 3], [3, 2]];
const STONE_SHAPES = [[1, 2], [2, 1], [1, 3], [3, 1]];

// ---------- RNG có seed (mulberry32, trạng thái nằm trong state để hoàn tác được)
function rnd(r) {
  r.s = (r.s + 0x6D2B79F5) >>> 0;
  let t = r.s;
  t = Math.imul(t ^ (t >>> 15), t | 1);
  t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}
const ri = (r, a, b) => a + Math.floor(rnd(r) * (b - a + 1));

// ---------- dựng màn
export function newGame(idx, opts = {}) {
  const lv = LEVELS[idx];
  const pic = picOf(lv);
  const PW = pic[0].length, PH = pic.length;
  const W = PW + 2, H = PH + 2;
  const c = new Array(W * H).fill(null);
  for (let y = 0; y < PH; y++) for (let x = 0; x < PW; x++) {
    const ch = pic[y][x];
    if (ch !== '.') c[(y + 1) * W + (x + 1)] = ch;
  }
  const st = {
    lv: idx, W, H, c,
    obT: new Array(W * H).fill(null), // null | 'S' (đá) | 'C' (thùng gỗ)
    obId: new Array(W * H).fill(-1),
    iceOf: new Array(W * H).fill(-1),
    crates: [], stones: [], ices: [],
    dir: DIRS.indexOf(lv.dir), rot: lv.rot || 0, rotLeft: lv.rot || 0,
    slots: opts.slots || lv.slots || 3, boat: [], queue: [], qLen: lv.q ?? 2,
    cap: lv.cap, slack: (lv.slack || 0) + (opts.slackDelta || 0),
    blind: (lv.blind || 0) + (opts.blindDelta || 0), depth: opts.depth || lv.depth || 1,
    maxDef: opts.maxDef ?? lv.maxDef ?? 2, started: false,
    preLater: [], nextId: 1, made: 0,
    rng: { s: (lv.seed * 2654435761) >>> 0 },
    moves: 0, undoUsed: 0, undoLeft: 5, hintLeft: 3,
    state: 'play', total: 0,
  };
  placeObstacles(st, lv);
  for (let s = 0; s < st.slots; s++) st.boat.push(null);
  let s = 0;
  for (const p of lv.pre || []) {
    const b = { id: st.nextId++, kind: 'pre', col: p.col, n: p.n, cap: p.n, sea: !!p.sea };
    if (!p.at && s < st.slots) st.boat[s++] = b; else st.preLater.push({ ...b, at: p.at || 0 });
  }
  st.total = c.filter(Boolean).length + (lv.pre || []).reduce((a, p) => a + p.n, 0);
  const ev = [];
  refill(st, ev);
  settle(st, ev);
  updateStatus(st);
  st.started = true;
  return st;
}

// ---------- tiện ích ô
export const xy = (st, i) => [i % st.W, (i / st.W) | 0];
export function frontOf(st, i, d = st.dir) {
  const x = i % st.W, y = (i / st.W) | 0;
  const [dx, dy] = DV[DIRS[d]];
  const nx = x + dx, ny = y + dy;
  if (nx < 0 || ny < 0 || nx >= st.W || ny >= st.H) return -1;
  return ny * st.W + nx;
}
export function iced(st, i) { const g = st.iceOf[i]; return g >= 0 && st.ices[g].n > 0; }
const isFree = (st, j) => st.c[j] === null && st.obT[j] === null;
export function takeable(st, i) {
  if (!st.c[i] || iced(st, i)) return false;
  const j = frontOf(st, i);
  return j < 0 || isFree(st, j);
}
function nbrs(st, i) {
  const x = i % st.W, y = (i / st.W) | 0, out = [];
  if (x > 0) out.push(i - 1);
  if (x < st.W - 1) out.push(i + 1);
  if (y > 0) out.push(i - st.W);
  if (y < st.H - 1) out.push(i + st.W);
  return out;
}
export function groupOf(st, i) {
  const col = st.c[i];
  if (!col || iced(st, i)) return [];
  const seen = new Set([i]), q = [i];
  while (q.length) {
    const k = q.pop();
    for (const j of nbrs(st, k)) if (!seen.has(j) && st.c[j] === col && !iced(st, j)) { seen.add(j); q.push(j); }
  }
  return [...seen];
}
// thứ tự "lớp ngoài cùng trước": ô gần mép thoát nhất đi trước
function frontKey(st, i) {
  const [x, y] = xy(st, i);
  return [x, y, -x, -y][st.dir];
}

// ---------- vật cản (seed cố định)
function placeObstacles(st, lv) {
  const r = { s: (lv.seed * 7919 + 17) >>> 0 };
  const { W, H } = st;
  const inG = (x, y) => x >= 0 && y >= 0 && x < W && y < H;
  const dirsUsed = st.rot ? [0, 1, 2, 3] : [st.dir];
  // ô phía trước của cá → có ích khi chặn
  const blockScore = (cells) => {
    let s = 0;
    for (const j of cells) for (const d of dirsUsed) {
      const [dx, dy] = DV[DIRS[d]];
      const x = j % W - dx, y = ((j / W) | 0) - dy;
      if (inG(x, y) && st.c[y * W + x]) s++;
    }
    return s;
  };
  const nearOb = (cells, gap) => cells.some(j => {
    const x = j % W, y = (j / W) | 0;
    for (let dy = -gap; dy <= gap; dy++) for (let dx = -gap; dx <= gap; dx++) {
      const a = x + dx, b = y + dy;
      if (inG(a, b) && st.obT[b * W + a] !== null) return true;
    }
    return false;
  });
  const tryPlace = (shapes, gap, minScore) => {
    let best = null;
    for (let t = 0; t < 400; t++) {
      const [w, h] = shapes[ri(r, 0, shapes.length - 1)];
      const x0 = ri(r, 0, W - w), y0 = ri(r, 0, H - h);
      const cells = [];
      let ok = true;
      for (let y = y0; y < y0 + h && ok; y++) for (let x = x0; x < x0 + w; x++) {
        const j = y * W + x;
        if (st.c[j] || st.obT[j] !== null) { ok = false; break; }
        cells.push(j);
      }
      if (!ok || nearOb(cells, gap)) continue;
      const sc = blockScore(cells) + rnd(r) * 0.5;
      if (sc >= minScore && (!best || sc > best.sc)) best = { sc, cells, x0, y0, w, h };
      if (best && t > 120) break;
    }
    return best;
  };
  for (let k = 0; k < (lv.stones || 0); k++) {
    const p = tryPlace(STONE_SHAPES, 2, 1);
    if (!p) continue;
    const id = st.stones.length;
    st.stones.push({ id, x: p.x0, y: p.y0, w: p.w, h: p.h, cells: p.cells });
    for (const j of p.cells) { st.obT[j] = 'S'; st.obId[j] = id; }
  }
  for (const [n] of lv.crates || []) {
    const p = tryPlace(CRATE_SHAPES, 1, 2) || tryPlace(CRATE_SHAPES, 1, 1);
    if (!p) continue;
    const id = st.crates.length;
    st.crates.push({ id, x: p.x0, y: p.y0, w: p.w, h: p.h, cells: p.cells, n });
    for (const j of p.cells) { st.obT[j] = 'C'; st.obId[j] = id; }
  }
  for (const [n] of lv.ice || []) {
    // chọn một đàn cá cùng màu ≥3 con chưa bị băng, phủ 3–6 con
    for (let t = 0; t < 200; t++) {
      const i = ri(r, 0, W * H - 1);
      if (!st.c[i] || st.iceOf[i] >= 0) continue;
      const g = groupOf(st, i).filter(j => st.iceOf[j] < 0);
      if (g.length < 4) continue;
      const want = Math.min(ri(r, 3, 6), g.length - 1);
      const seen = new Set([i]), q = [i];
      while (q.length && seen.size < want) {
        const k = q.shift();
        for (const j of nbrs(st, k)) if (seen.size < want && !seen.has(j) && st.c[j] === st.c[i] && st.iceOf[j] < 0) { seen.add(j); q.push(j); }
      }
      if (seen.size < 3) continue;
      const id = st.ices.length;
      st.ices.push({ id, cells: [...seen], n, col: st.c[i] });
      for (const j of seen) st.iceOf[j] = id;
      break;
    }
  }
}

// ---------- tính toán xô
function boxes(st, where = 'boat') {
  return (where === 'boat' ? st.boat : st.queue).filter(b => b && b.kind === 'box');
}
// số cá màu k lấy ra được nếu chỉ lấy màu k (không giới hạn xô)
export function availability(st, k) {
  const { W, H } = st, c = st.c.slice();
  const [dx, dy] = DV[DIRS[st.dir]];
  let cnt = 0, changed = true;
  while (changed) {
    changed = false;
    for (let i = 0; i < c.length; i++) {
      if (c[i] !== k || iced(st, i)) continue;
      const x = i % W + dx, y = ((i / W) | 0) + dy;
      if (x < 0 || y < 0 || x >= W || y >= H || (c[y * W + x] === null && st.obT[y * W + x] === null)) {
        c[i] = null; cnt++; changed = true;
      }
    }
  }
  return cnt;
}
// số cá mỗi màu sẽ lấy được sau khi dọn tối đa `depth` lớp cá phía trước (mọi màu)
export function nearAvail(st, depth) {
  const { W, H } = st, c = st.c.slice();
  const [dx, dy] = DV[DIRS[st.dir]];
  const out = {};
  for (let d = 0; d <= depth; d++) {
    const layer = [];
    for (let i = 0; i < c.length; i++) {
      if (!c[i] || iced(st, i)) continue;
      const x = i % W + dx, y = ((i / W) | 0) + dy;
      if (x < 0 || y < 0 || x >= W || y >= H || (c[y * W + x] === null && st.obT[y * W + x] === null)) layer.push(i);
    }
    for (const i of layer) { out[c[i]] = (out[c[i]] || 0) + 1; c[i] = null; }
  }
  return out;
}
function colorStats(st) {
  const supply = {}, committed = {}, preBoat = {};
  for (const ch of st.c) if (ch) supply[ch] = (supply[ch] || 0) + 1;
  const pres = [...st.boat, ...st.queue, ...st.preLater].filter(b => b && b.kind === 'pre');
  // giỏ "chỉ đổ ra biển" không được tính: tàu không sinh xô riêng cho chúng
  for (const p of pres) if (!p.sea) supply[p.col] = (supply[p.col] || 0) + p.n;
  for (const b of st.boat) if (b && b.kind === 'pre' && !b.sea) preBoat[b.col] = (preBoat[b.col] || 0) + b.n;
  for (const b of [...boxes(st, 'boat'), ...boxes(st, 'queue')]) committed[b.col] = (committed[b.col] || 0) + (b.cap - b.n);
  return { supply, committed, preBoat };
}
function genBox(st) {
  const { supply, committed, preBoat } = colorStats(st);
  const [lo, hi] = st.cap;
  // tổng "thiếu hụt": số cá các xô đang cần mà hiện chưa lấy được. Giữ ≤ slack.
  const info = {};
  let deficit = 0;
  for (const k of Object.keys(supply)) {
    const av = availability(st, k) + (preBoat[k] || 0);
    const free = av - (committed[k] || 0);
    info[k] = { unc: supply[k] - (committed[k] || 0), free };
    if (free < 0) deficit -= free;
  }
  // số xô (trên tàu + hàng chờ) đang cần cá chưa lấy được; giữ ≤ slots-1 để luôn còn đường gỡ
  const left = {};
  for (const k of Object.keys(info)) left[k] = Math.max(0, info[k].free + (committed[k] || 0));
  let defBuckets = st.boat.filter(b => b && b.kind === 'pre' && b.n > 0).length;
  for (const b of [...st.boat, ...st.queue]) {
    if (!b || b.kind !== 'box') continue;
    const need = b.cap - b.n, got = Math.min(need, left[b.col] || 0);
    left[b.col] = (left[b.col] || 0) - got;
    if (got < need) defBuckets++;
  }
  const extra = defBuckets >= (st.started ? st.maxDef : st.slots - 1) ? 0 : Math.max(0, st.slack - deficit);
  const cands = [];
  const near = st.blind && extra >= 2 ? nearAvail(st, st.depth) : null;
  let blindN = 0;
  for (const k of Object.keys(info).sort()) {
    const { unc, free } = info[k];
    if (unc <= 0) continue;
    if (free >= 1) {
      const want = Math.min(lo, unc);
      cands.push({ k, unc, free, w: free >= want ? free + 3 : free + 0.5 });
    } else if (near && (near[k] || 0) - (committed[k] || 0) - Math.max(0, -free) * 0 >= 1) {
      cands.push({ k, unc, free: 0, w: 0, blind: true }); blindN++;
    }
  }
  for (const c of cands) if (c.blind) c.w = st.blind / blindN;
  if (!cands.length) return null;
  let tot = cands.reduce((a, c) => a + c.w, 0), x = rnd(st.rng) * tot, pick = cands[0];
  for (const c of cands) { x -= c.w; if (x <= 0) { pick = c; break; } }
  const lim = pick.free + extra;
  const maxCap = Math.max(1, Math.min(hi, pick.unc, lim));
  const minCap = Math.min(lo, maxCap);
  // nghiêng về xô to khi được phép
  let cap = ri(st.rng, minCap, maxCap);
  if (extra > 0) cap = Math.max(cap, ri(st.rng, minCap, maxCap));
  const rem = pick.unc - cap;
  if (rem > 0 && rem < Math.ceil(lo / 2) && cap + rem <= lim && cap + rem <= hi + 3) cap += rem;
  return { id: st.nextId++, kind: 'box', col: pick.k, cap, n: 0 };
}
function nextBucket(st) {
  const pi = st.preLater.findIndex(p => p.at <= st.made);
  if (pi >= 0) { const [p] = st.preLater.splice(pi, 1); delete p.at; return p; }
  const b = genBox(st);
  if (b) st.made++;
  return b;
}
function topUpQueue(st) {
  while (st.queue.length < st.qLen) {
    const b = nextBucket(st);
    if (!b) break;
    st.queue.push(b);
  }
}
function refill(st, ev) {
  topUpQueue(st);
  for (let s = 0; s < st.slots; s++) {
    if (st.boat[s] === null) {
      if (!st.queue.length) topUpQueue(st);
      if (!st.queue.length) break;
      const b = st.queue.shift();
      st.boat[s] = b;
      ev.push({ t: 'enter', id: b.id, slot: s });
      topUpQueue(st);
    }
  }
}

// ---------- kiểm tra nước đi
function anyTakeable(st, col) {
  for (let i = 0; i < st.c.length; i++) if (st.c[i] && (!col || st.c[i] === col) && takeable(st, i)) return true;
  return false;
}
export function hasMove(st) {
  for (const b of st.boat) {
    if (!b) continue;
    if (b.kind === 'box' && b.n < b.cap && anyTakeable(st, b.col)) return true;
    if (b.kind === 'pre' && b.n > 0 && st.boat.some(o => o && o.kind === 'box' && o.col === b.col && o.n < o.cap)) return true;
  }
  // giỏ chỉ đổ ra biển: đổ được ra biển cũng là một nước đi
  for (let s = 0; s < st.boat.length; s++) {
    const b = st.boat[s];
    if (b && b.kind === 'pre' && b.sea && b.n > 0 && pourTargets(st, s, true).some(t => t.kind === 'sea')) return true;
  }
  return false;
}
export function isWin(st) {
  if (st.c.some(Boolean)) return false;
  return ![...st.boat, ...st.queue, ...st.preLater].some(b => b && b.kind === 'pre' && b.n > 0);
}
function updateStatus(st) {
  st.state = isWin(st) ? 'win' : hasMove(st) ? 'play' : 'lose';
}
function weaken(st, ev) {
  let any = false;
  for (const cr of st.crates) if (cr.n > 0) { any = true; tickCrate(st, cr, ev); }
  for (const ic of st.ices) if (ic.n > 0) { any = true; tickIce(st, ic, ev); }
  return any;
}
function tickCrate(st, cr, ev) {
  cr.n--;
  if (cr.n <= 0) { for (const j of cr.cells) { st.obT[j] = null; st.obId[j] = -1; } ev.push({ t: 'crateBreak', id: cr.id }); }
}
function tickIce(st, ic, ev) {
  ic.n--;
  if (ic.n <= 0) { for (const j of ic.cells) st.iceOf[j] = -1; ev.push({ t: 'iceBreak', id: ic.id }); }
}
// lưới an toàn
function settle(st, ev) {
  let rots = 0;
  for (let guard = 0; guard < 10; guard++) {
    if (isWin(st) || hasMove(st)) break;
    const emptySlot = st.boat.some(b => b === null);
    // màn xoay: nếu kẹt khi hải lưu sắp đổi (còn ≤2 lượt), cho đổi luôn một lần
    if (st.rot && rots < 1 && st.rotLeft <= 2) {
      st.dir = (st.dir + 1) % 4; st.rotLeft = st.rot; rots++;
      ev.push({ t: 'rot', dir: st.dir, auto: true });
      refill(st, ev);
      continue;
    }
    if ((!anyTakeable(st) || emptySlot) && weaken(st, ev)) { ev.push({ t: 'weaken' }); refill(st, ev); continue; }
    break;
  }
}
function afterMove(st, ev) {
  st.moves++;
  let done = 0;
  for (let s = 0; s < st.slots; s++) {
    const b = st.boat[s];
    if (!b) continue;
    if (b.kind === 'box' && b.n >= b.cap) { ev.push({ t: 'done', id: b.id, slot: s }); st.boat[s] = null; done++; }
    else if (b.kind === 'pre' && b.n <= 0) { ev.push({ t: 'preEmpty', id: b.id, slot: s }); st.boat[s] = null; }
  }
  for (let k = 0; k < done; k++) {
    for (const cr of st.crates) if (cr.n > 0) tickCrate(st, cr, ev);
    for (const ic of st.ices) if (ic.n > 0) tickIce(st, ic, ev);
  }
  if (st.rot) {
    st.rotLeft--;
    if (st.rotLeft <= 0) { st.dir = (st.dir + 1) % 4; st.rotLeft = st.rot; ev.push({ t: 'rot', dir: st.dir }); }
  }
  refill(st, ev);
  settle(st, ev);
  updateStatus(st);
  return { ok: true, ev };
}

// ---------- hành động
export function checkTap(st, i) {
  if (st.state !== 'play') return { ok: false, why: 'over' };
  const col = st.c[i];
  if (!col) return { ok: false, why: 'empty' };
  if (iced(st, i)) return { ok: false, why: 'ice' };
  const grp = groupOf(st, i);
  const space = st.boat.reduce((a, b) => a + (b && b.kind === 'box' && b.col === col ? b.cap - b.n : 0), 0);
  if (!grp.some(j => takeable(st, j))) return { ok: false, why: 'blocked', grp };
  if (!space) return { ok: false, why: 'nobucket', grp };
  return { ok: true, grp, space };
}
export function tap(st, i) {
  const chk = checkTap(st, i);
  if (!chk.ok) return chk;
  const col = st.c[i];
  const grp = new Set(chk.grp);
  let space = chk.space;
  const taken = [];
  while (space > 0) {
    const layer = [...grp].filter(j => takeable(st, j));
    if (!layer.length) break;
    layer.sort((a, b) => frontKey(st, a) - frontKey(st, b));
    for (const j of layer) {
      if (!space) break;
      st.c[j] = null; grp.delete(j); taken.push(j); space--;
    }
  }
  // đổ vào xô gần đầy trước
  const bs = st.boat.map((b, s) => ({ b, s })).filter(o => o.b && o.b.kind === 'box' && o.b.col === col && o.b.n < o.b.cap)
    .sort((a, b) => (a.b.cap - a.b.n) - (b.b.cap - b.b.n) || a.s - b.s);
  const ev = [];
  let k = 0;
  for (const { b, s } of bs) while (b.n < b.cap && k < taken.length) {
    b.n++; ev.push({ t: 'fish', cell: taken[k], col, to: b.id, slot: s, seq: k }); k++;
  }
  return afterMove(st, ev);
}
// đích đổ của giỏ ở ô `slot`
export function pourTargets(st, slot, any) {
  const p = st.boat[slot];
  if (!p || p.kind !== 'pre' || p.n <= 0 || (!any && st.state !== 'play')) return [];
  const out = [];
  st.boat.forEach((b, s) => { if (b && b.kind === 'box' && b.col === p.col && b.n < b.cap) out.push({ kind: 'bucket', slot: s }); });
  const seen = new Set();
  for (let i = 0; i < st.c.length; i++) {
    if (st.c[i] !== p.col || seen.has(i) || iced(st, i)) continue;
    const g = groupOf(st, i);
    g.forEach(j => seen.add(j));
    if (!g.some(j => takeable(st, j))) continue;
    if (seaCells(st, g, 1).length) out.push({ kind: 'sea', cell: g.find(j => takeable(st, j)), grp: g });
  }
  return out;
}
function seaCells(st, grp, want) {
  const dist = new Map(), q = [];
  for (const j of grp) { dist.set(j, 0); q.push(j); }
  const out = [];
  while (q.length && out.length < want) {
    const k = q.shift();
    const d = dist.get(k);
    if (d >= 2) continue;
    for (const j of nbrs(st, k)) {
      if (dist.has(j) || !isFree(st, j)) continue;
      dist.set(j, d + 1); q.push(j); out.push(j);
      if (out.length >= want) break;
    }
  }
  return out;
}
export function pour(st, slot, target) {
  const p = st.boat[slot];
  if (!p || p.kind !== 'pre' || p.n <= 0 || st.state !== 'play') return { ok: false, why: 'nopre' };
  const ev = [];
  if (target.kind === 'bucket') {
    const b = st.boat[target.slot];
    if (!b || b.kind !== 'box' || b.col !== p.col || b.n >= b.cap) return { ok: false, why: 'target' };
    const k = Math.min(b.cap - b.n, p.n);
    for (let q = 0; q < k; q++) ev.push({ t: 'pourFish', from: p.id, fromSlot: slot, to: b.id, slot: target.slot, col: p.col, seq: q });
    b.n += k; p.n -= k;
  } else {
    const i = target.cell;
    if (st.c[i] !== p.col || iced(st, i)) return { ok: false, why: 'target' };
    const g = groupOf(st, i);
    if (!g.some(j => takeable(st, j))) return { ok: false, why: 'target' };
    const cells = seaCells(st, g, p.n);
    if (!cells.length) return { ok: false, why: 'target' };
    cells.forEach((j, q) => { st.c[j] = p.col; ev.push({ t: 'seaFish', from: p.id, fromSlot: slot, cell: j, col: p.col, seq: q }); });
    p.n -= cells.length;
  }
  return afterMove(st, ev);
}

// ---------- hoàn tác
export function clone(st) {
  return {
    ...st,
    c: st.c.slice(), obT: st.obT.slice(), obId: st.obId.slice(), iceOf: st.iceOf.slice(),
    crates: st.crates.map(o => ({ ...o })), stones: st.stones, ices: st.ices.map(o => ({ ...o })),
    boat: st.boat.map(b => (b ? { ...b } : null)), queue: st.queue.map(b => ({ ...b })),
    preLater: st.preLater.map(b => ({ ...b })), rng: { ...st.rng }, cap: st.cap,
  };
}

// ---------- danh sách nước đi + bot gợi ý
export function actions(st) {
  const acts = [];
  if (st.state !== 'play') return acts;
  const seen = new Set();
  for (let i = 0; i < st.c.length; i++) {
    if (!st.c[i] || seen.has(i) || iced(st, i)) continue;
    const chk = checkTap(st, i);
    const g = chk.grp || groupOf(st, i);
    g.forEach(j => seen.add(j));
    if (chk.ok) acts.push({ t: 'tap', cell: g.find(j => takeable(st, j)), grp: g });
  }
  st.boat.forEach((b, s) => {
    if (!b || b.kind !== 'pre' || b.n <= 0) return;
    for (const tg of pourTargets(st, s)) acts.push({ t: 'pour', slot: s, to: tg });
  });
  return acts;
}
export function act(st, a) {
  return a.t === 'tap' ? tap(st, a.cell) : pour(st, a.slot, a.to);
}
export function evaluate(st) {
  if (st.state === 'win') return 1e6;
  if (st.state === 'lose') return -1e6;
  let s = 0;
  const left = st.c.filter(Boolean).length + [...st.boat, ...st.queue, ...st.preLater].reduce((a, b) => a + (b && b.kind === 'pre' ? b.n : 0), 0);
  s -= left * 2;
  const av = {};
  for (const b of st.boat) {
    if (!b) { s += 6; continue; }
    if (b.kind === 'pre') { s -= b.n * 0.5; continue; }
    const k = b.col;
    if (av[k] === undefined) av[k] = availability(st, k);
    const space = b.cap - b.n;
    const ok = Math.min(space, av[k]);
    av[k] -= ok;
    s += ok * 1.5 - (space - ok) * 3;
  }
  for (const cr of st.crates) s -= cr.n * 1.2;
  for (const ic of st.ices) s -= ic.n * 1.2;
  return s;
}
export function bestMove(st, depth = 2) {
  const acts = actions(st);
  if (!acts.length) return null;
  const scored = acts.map(a => {
    const s1 = clone(st); act(s1, a);
    return { a, v: evaluate(s1), s1 };
  }).sort((x, y) => y.v - x.v);
  if (depth > 1) {
    for (const o of scored.slice(0, 5)) {
      if (o.s1.state !== 'play') continue;
      let best = -Infinity;
      for (const a2 of actions(o.s1)) {
        const s2 = clone(o.s1); act(s2, a2);
        best = Math.max(best, evaluate(s2));
      }
      if (best > -Infinity) o.v = o.v * 0.3 + best * 0.7;
    }
    scored.sort((x, y) => y.v - x.v);
  }
  return scored[0].a;
}
export function stars(st) { return st.undoUsed <= 1 ? 3 : st.undoUsed <= 3 ? 2 : 1; }
export { LEVELS };

// Gợi ý: Monte Carlo nhỏ — thử vài lượt chơi ngẫu nhiên cho mỗi nước, chọn nước thắng nhiều nhất.
export function hintMove(st, R = 4, rand = Math.random) {
  const acts = actions(st);
  if (acts.length <= 1) return acts[0] || null;
  let best = null, bv = -Infinity;
  for (const a of acts) {
    let v = 0;
    const s1 = clone(st); act(s1, a);
    for (let k = 0; k < R; k++) {
      const s = clone(s1);
      let m = 0;
      while (s.state === 'play' && m < 200) {
        const as = progressActions(s);
        if (!as.length) break;
        act(s, as[Math.floor(rand() * as.length)]); m++;
      }
      v += s.state === 'win' ? 1 : 0;
    }
    v += evaluate(s1) * 1e-4;
    if (v > bv) { bv = v; best = a; }
  }
  return best;
}

// nước đi có tiến triển (dùng cho bot/gợi ý): chạm, đổ vào xô, hoặc đổ giỏ "chỉ ra biển"
export function progressActions(st) {
  return actions(st).filter(x => x.t === 'tap' || x.to.kind === 'bucket' || (st.boat[x.slot] && st.boat[x.slot].sea));
}
