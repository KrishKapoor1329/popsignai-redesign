/**
 * Bubble-shooter rules ported from the Unity prototype
 * (BubbleGrid.cs, AimControl.cs, GameController.cs).
 *
 * Field space: origin at the top centre of the playfield, +x right, +y up.
 * Bubble rows sit at negative y. Aim angle is degrees from straight up;
 * positive angles point right.
 */

export const COLUMNS = 10;
export const MAX_ROWS = 11;
export const MAX_ANGLE = 75;
export const STAR_AT = [0.3, 0.6, 0.95] as const;
const SQRT3 = Math.sqrt(3);
const LEGACY_RADIUS = 58;
const ARROW_SPEED = 40;

export type Fit = "screen" | "legacy";
export type Phase = "aim" | "fly" | "fx";

export interface Point {
  x: number;
  y: number;
}

export interface Bubble {
  id: number;
  word: number;
  row: number;
  col: number;
}

export type Modal =
  | { kind: "pause" }
  | { kind: "win"; stars: number }
  | { kind: "lose"; title: string; body: string }
  | { kind: "review" };

export type FxDraw =
  | { kind: "pop"; id: number; word: number; x: number; y: number; k: number }
  | { kind: "drop"; id: number; word: number; x: number; y: number; alpha: number }
  | { kind: "text"; id: number; text: string; x: number; y: number; alpha: number };

type PopFx = { kind: "pop"; id: number; word: number; x: number; y: number; delay: number };
type DropFx = {
  kind: "drop";
  id: number;
  word: number;
  x: number;
  y: number;
  vx: number;
  vy: number;
  age: number;
};
type TextFx = { kind: "text"; id: number; text: string; x: number; y: number; age: number };

export interface Snap {
  redesign: boolean;
  hint: boolean;
  angle: number;
  moves: number;
  budget: number;
  progress: number;
  /** Stars the player would get if the board were cleared right now. */
  starsNow: number;
  nextWord: number;
  skipsLeft: number;
  canSkip: boolean;
  phase: Phase;
  over: boolean;
  radius: number;
  gridWidth: number;
  showBoard: boolean;
  bubbles: { id: number; word: number; x: number; y: number }[];
  flying: { word: number; x: number; y: number } | null;
  effects: FxDraw[];
  modal: Modal | null;
  ready: boolean;
  stats: Stats;
}

export interface Stats {
  shots: number;
  /** Shots that popped nothing. */
  misses: number;
  skips: number;
  /** Seconds of unpaused play. */
  playTime: number;
}

/** Everything a level needs from the vocabulary data. */
export interface LevelSpec {
  wordCount: number;
  rows: number;
  moves: number;
  seed: number;
}

export const SKIPS_PER_LEVEL = 3;

/** Star rating from the share of the move budget left over. */
export function starsFor(movesLeft: number, budget: number) {
  const left = budget > 0 ? movesLeft / budget : 0;
  return left >= 0.35 ? 3 : left >= 0.15 ? 2 : 1;
}

export function clamp(v: number, lo: number, hi: number) {
  return Math.max(lo, Math.min(hi, v));
}

export function direction(angle: number): Point {
  const r = (angle * Math.PI) / 180;
  return { x: Math.sin(r), y: Math.cos(r) };
}

export function dist(a: Point, b: Point) {
  const dx = a.x - b.x;
  const dy = a.y - b.y;
  return Math.hypot(dx, dy);
}

export function pathLength(path: Point[]) {
  let length = 0;
  for (let i = 1; i < path.length; i++) length += dist(path[i - 1], path[i]);
  return length;
}

export function pointAt(path: Point[], distance: number): Point {
  let d = distance;
  for (let i = 1; i < path.length; i++) {
    const seg = dist(path[i - 1], path[i]);
    if (d <= seg) {
      const t = seg > 0 ? d / seg : 0;
      return {
        x: path[i - 1].x + (path[i].x - path[i - 1].x) * t,
        y: path[i - 1].y + (path[i].y - path[i - 1].y) * t,
      };
    }
    d -= seg;
  }
  return path[path.length - 1];
}

export function aimDots(path: Point[], radius: number): Point[] {
  const spacing = radius * 1.1;
  const total = pathLength(path) - radius * 0.6;
  const dots: Point[] = [];
  for (let d = spacing * 0.9; d < total; d += spacing) dots.push(pointAt(path, d));
  return dots;
}

function mulberry32(seed: number) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const EVEN_N: ReadonlyArray<readonly [number, number]> = [
  [0, -1],
  [0, 1],
  [-1, -1],
  [-1, 0],
  [1, -1],
  [1, 0],
];
const ODD_N: ReadonlyArray<readonly [number, number]> = [
  [0, -1],
  [0, 1],
  [-1, 0],
  [-1, 1],
  [1, 0],
  [1, 1],
];

export class Grid {
  radius = 0;
  gridWidth = 0;
  wallHalfWidth = 0;
  readonly cells: (Bubble | null)[][];
  all: Bubble[] = [];
  private nextId = 1;

  constructor(public fit: Fit) {
    this.cells = Array.from({ length: MAX_ROWS + 1 }, () => Array<Bubble | null>(COLUMNS).fill(null));
  }

  get count() {
    return this.all.length;
  }

  get rowHeight() {
    return this.radius * SQRT3;
  }

  /** Bubble size from the field. Screen-fit keeps every row on screen. Legacy uses a fixed size. */
  layout(width: number, height: number) {
    if (this.fit === "screen") {
      const byWidth = width / (2 * COLUMNS);
      const byHeight = height / (2 + (MAX_ROWS - 1) * SQRT3);
      this.radius = Math.min(byWidth, byHeight);
      this.gridWidth = COLUMNS * 2 * this.radius;
      this.wallHalfWidth = this.gridWidth * 0.5;
    } else {
      this.radius = LEGACY_RADIUS * (width / 1080);
      this.gridWidth = COLUMNS * 2 * this.radius + this.radius;
      this.wallHalfWidth = width * 0.5;
    }
  }

  countInRow(row: number) {
    return this.fit === "screen" && (row & 1) === 1 ? COLUMNS - 1 : COLUMNS;
  }

  cellPos(row: number, col: number): Point {
    const left = -this.gridWidth * 0.5;
    const x = left + this.radius + col * 2 * this.radius + ((row & 1) === 1 ? this.radius : 0);
    const y = -(this.radius + row * this.rowHeight);
    return { x, y };
  }

  inBounds(row: number, col: number) {
    return row >= 0 && row <= MAX_ROWS && col >= 0 && col < this.countInRow(row);
  }

  neighbours(row: number, col: number) {
    const table = (row & 1) === 1 ? ODD_N : EVEN_N;
    const found: [number, number][] = [];
    for (const [dr, dc] of table) {
      const r = row + dr;
      const c = col + dc;
      if (this.inBounds(r, c)) found.push([r, c]);
    }
    return found;
  }

  clear() {
    this.all = [];
    for (const row of this.cells) row.fill(null);
  }

  /** Fills the top rows with clumps of word indices 0..wordCount-1. Deterministic for a seed. */
  populate(rows: number, seed: number, wordCount: number) {
    this.clear();
    const rand = mulberry32(seed);
    for (let r = 0; r < rows; r++) {
      for (let c = 0; c < this.countInRow(r); c++) {
        let word: number;
        if (c > 0 && rand() < 0.5) {
          word = this.cells[r][c - 1]!.word;
        } else if (r > 0 && rand() < 0.5) {
          const above: number[] = [];
          for (const [nr, nc] of this.neighbours(r, c)) {
            if (nr < r && this.cells[nr][nc]) above.push(this.cells[nr][nc]!.word);
          }
          word = above.length > 0 ? above[Math.floor(rand() * above.length)] : Math.floor(rand() * wordCount);
        } else {
          word = Math.floor(rand() * wordCount);
        }
        this.place(r, c, word);
      }
    }
  }

  place(row: number, col: number, word: number) {
    const bubble: Bubble = { id: this.nextId++, word, row, col };
    this.cells[row][col] = bubble;
    this.all.push(bubble);
    return bubble;
  }

  remove(bubble: Bubble) {
    if (this.cells[bubble.row][bubble.col] === bubble) this.cells[bubble.row][bubble.col] = null;
    this.all = this.all.filter((item) => item !== bubble);
  }

  wordsPresent() {
    return [...new Set(this.all.map((bubble) => bubble.word))];
  }

  cluster(start: Bubble) {
    const result: Bubble[] = [];
    const seen = new Set<Bubble>([start]);
    const queue = [start];
    while (queue.length > 0) {
      const bubble = queue.shift()!;
      result.push(bubble);
      for (const [r, c] of this.neighbours(bubble.row, bubble.col)) {
        const next = this.cells[r][c];
        if (next && next.word === start.word && !seen.has(next)) {
          seen.add(next);
          queue.push(next);
        }
      }
    }
    return result;
  }

  floating() {
    const seen = new Set<Bubble>();
    const queue: Bubble[] = [];
    for (let c = 0; c < this.countInRow(0); c++) {
      const bubble = this.cells[0][c];
      if (bubble && !seen.has(bubble)) {
        seen.add(bubble);
        queue.push(bubble);
      }
    }
    while (queue.length > 0) {
      const bubble = queue.shift()!;
      for (const [r, c] of this.neighbours(bubble.row, bubble.col)) {
        const next = this.cells[r][c];
        if (next && !seen.has(next)) {
          seen.add(next);
          queue.push(next);
        }
      }
    }
    return this.all.filter((bubble) => !seen.has(bubble));
  }

  hits(p: Point) {
    if (p.y >= -this.radius) return true;
    const reach = 2 * this.radius * 0.85;
    const reach2 = reach * reach;
    for (const bubble of this.all) {
      const center = this.cellPos(bubble.row, bubble.col);
      const dx = center.x - p.x;
      const dy = center.y - p.y;
      if (dx * dx + dy * dy < reach2) return true;
    }
    return false;
  }

  tracePath(origin: Point, dir: Point) {
    const points: Point[] = [{ ...origin }];
    let p = { ...origin };
    let d = { ...dir };
    const step = Math.max(0.5, this.radius * 0.2);
    const minX = -this.wallHalfWidth + this.radius;
    const maxX = this.wallHalfWidth - this.radius;
    for (let i = 0; i < 5000; i++) {
      p = { x: p.x + d.x * step, y: p.y + d.y * step };
      if (p.x < minX) {
        p = { x: 2 * minX - p.x, y: p.y };
        d = { x: -d.x, y: d.y };
        points.push({ ...p });
      } else if (p.x > maxX) {
        p = { x: 2 * maxX - p.x, y: p.y };
        d = { x: -d.x, y: d.y };
        points.push({ ...p });
      }
      if (this.hits(p)) break;
    }
    points.push({ ...p });
    return points;
  }

  nearestFree(p: Point) {
    let best = { row: 0, col: 0 };
    let bestD = Infinity;
    for (let r = 0; r <= MAX_ROWS; r++) {
      for (let c = 0; c < this.countInRow(r); c++) {
        if (this.cells[r][c]) continue;
        let attached = r === 0;
        if (!attached) {
          for (const [nr, nc] of this.neighbours(r, c)) {
            if (this.cells[nr][nc]) {
              attached = true;
              break;
            }
          }
        }
        if (!attached) continue;
        const pos = this.cellPos(r, c);
        const dd = (pos.x - p.x) ** 2 + (pos.y - p.y) ** 2;
        if (dd < bestD) {
          bestD = dd;
          best = { row: r, col: c };
        }
      }
    }
    return best;
  }
}


export class Game {
  readonly redesign: boolean;
  readonly spec: LevelSpec;
  moves: number;
  popped = 0;
  initial = 0;
  nextWord = 0;
  angle = 0;
  over = false;
  hint = true;
  phase: Phase = "aim";
  modal: Modal | null = null;
  grid: Grid;
  ready = false;
  fieldW = 0;
  fieldH = 0;
  holdDir = 0;
  skipsLeft = SKIPS_PER_LEVEL;
  stats: Stats = { shots: 0, misses: 0, skips: 0, playTime: 0 };
  /** Increments on every shot, so the screen can react (tutorial, haptics). */
  shotSerial = 0;
  private path: Point[] = [];
  private flyDist = 0;
  private flyWord = 0;
  private effects: (PopFx | DropFx | TextFx)[] = [];
  private fxTime = 0;
  private fxDur = 0;
  private fxId = 1;
  private pending: "win" | "close" | "moves" | null = null;

  constructor(spec: LevelSpec, redesign: boolean) {
    this.spec = spec;
    this.redesign = redesign;
    this.moves = spec.moves;
    this.grid = new Grid(redesign ? "screen" : "legacy");
  }

  resize(width: number, height: number) {
    if (width < 2 || height < 2) return false;
    if (Math.abs(width - this.fieldW) < 0.5 && Math.abs(height - this.fieldH) < 0.5) return false;
    this.fieldW = width;
    this.fieldH = height;
    this.grid.layout(width, height);
    if (!this.ready) {
      this.ready = true;
      this.restart();
    }
    return true;
  }

  setAngle(angle: number, fromUser = false) {
    this.angle = clamp(angle, -MAX_ANGLE, MAX_ANGLE);
    if (fromUser) this.hint = false;
  }

  pointerDown(dir: -1 | 1) {
    if (this.modal || this.over) return;
    this.holdDir = dir;
    this.setAngle(this.angle + dir * 2, true);
  }

  pointerUp(dir: -1 | 1) {
    if (this.holdDir === dir) this.holdDir = 0;
  }

  shoot(muzzle: Point) {
    if (!this.ready || this.phase !== "aim" || this.over || this.modal || this.grid.radius <= 0) return false;
    this.path = this.grid.tracePath(muzzle, direction(this.angle));
    this.flyDist = 0;
    this.flyWord = this.nextWord;
    this.phase = "fly";
    this.holdDir = 0;
    this.stats.shots += 1;
    this.shotSerial += 1;
    return true;
  }

  /** Skip is for a sign the player doesn't know, or one with no matching bubble: it swaps the loaded word. */
  canSkip() {
    return (
      this.redesign &&
      this.skipsLeft > 0 &&
      this.phase === "aim" &&
      !this.over &&
      !this.modal &&
      this.grid.wordsPresent().length > 1
    );
  }

  skip() {
    if (!this.canSkip()) return false;
    const others = this.grid.wordsPresent().filter((w) => w !== this.nextWord);
    this.nextWord = others[Math.floor(Math.random() * others.length)];
    this.skipsLeft -= 1;
    this.stats.skips += 1;
    return true;
  }

  pause() {
    if (this.modal || this.over) return;
    this.holdDir = 0;
    this.modal = { kind: "pause" };
  }

  resume() {
    if (this.modal?.kind === "pause" || this.modal?.kind === "review") this.modal = null;
  }

  review() {
    if (this.modal || this.over) return;
    this.holdDir = 0;
    this.modal = { kind: "review" };
  }

  restart() {
    this.over = false;
    this.modal = null;
    this.phase = "aim";
    this.holdDir = 0;
    this.popped = 0;
    this.moves = this.spec.moves;
    this.skipsLeft = SKIPS_PER_LEVEL;
    this.stats = { shots: 0, misses: 0, skips: 0, playTime: 0 };
    this.effects = [];
    this.fxTime = 0;
    this.pending = null;
    this.path = [];
    this.angle = 0;
    this.grid.populate(this.spec.rows, this.spec.seed, this.spec.wordCount);
    this.initial = this.grid.count;
    this.pickNext();
  }

  /** Advances the shot and the effects. Returns true when the picture changed. */
  tick(dt: number) {
    const step = Math.min(Math.max(dt, 0), 0.05);
    let dirty = false;
    if (this.ready && !this.modal && !this.over) this.stats.playTime += step;
    if (!this.modal && this.holdDir !== 0 && this.phase === "aim" && !this.over) {
      this.setAngle(this.angle + this.holdDir * ARROW_SPEED * step, true);
      dirty = true;
    }
    if (this.effects.some((e) => e.kind === "text") && !this.modal) {
      for (const effect of this.effects) if (effect.kind === "text") effect.age += this.phase === "fx" ? 0 : step;
      this.effects = this.effects.filter((e) => e.kind !== "text" || e.age < 0.9);
      dirty = true;
    }
    if (this.modal || this.phase === "aim") return dirty;

    if (this.phase === "fly") {
      this.flyDist += 2800 * (this.grid.radius / 54) * step;
      const total = pathLength(this.path);
      if (this.flyDist >= total) {
        this.flyDist = total;
        this.impact();
      }
      return true;
    }

    this.fxTime += step;
    const scale = this.grid.radius / 54;
    for (const effect of this.effects) {
      if (effect.kind === "drop") {
        effect.vy -= 4200 * scale * step;
        effect.x += effect.vx * step;
        effect.y += effect.vy * step;
        effect.age += step;
      } else if (effect.kind === "text") {
        effect.age += step;
      }
    }
    if (this.fxTime >= this.fxDur) this.finish();
    return true;
  }

  snapshot(): Snap {
    const progress = this.initial > 0 ? Math.min(1, this.popped / this.initial) : 0;
    let flying: Snap["flying"] = null;
    if (this.phase === "fly" && this.path.length > 0) {
      const point = pointAt(this.path, this.flyDist);
      flying = { word: this.flyWord, x: point.x, y: point.y };
    }
    return {
      redesign: this.redesign,
      hint: this.hint,
      angle: this.angle,
      moves: this.moves,
      budget: this.spec.moves,
      progress,
      starsNow: starsFor(this.moves, this.spec.moves),
      nextWord: this.nextWord,
      skipsLeft: this.skipsLeft,
      canSkip: this.canSkip(),
      phase: this.phase,
      over: this.over,
      radius: this.grid.radius,
      gridWidth: this.grid.gridWidth,
      showBoard: this.redesign && this.grid.gridWidth < this.fieldW - 2,
      bubbles: this.grid.all.map((bubble) => ({ id: bubble.id, word: bubble.word, ...this.grid.cellPos(bubble.row, bubble.col) })),
      flying,
      effects: this.drawEffects(),
      modal: this.modal,
      ready: this.ready,
      stats: { ...this.stats },
    };
  }

  private pickNext() {
    const present = this.grid.wordsPresent();
    if (present.length === 0) return;
    this.nextWord = present[Math.floor(Math.random() * present.length)];
  }

  private impact() {
    const end = this.path[this.path.length - 1];
    const cell = this.grid.nearestFree(end);
    const placed = this.grid.place(cell.row, cell.col, this.flyWord);
    this.moves -= 1;
    const group = this.grid.cluster(placed);
    const survives = group.length < 3;
    this.effects = this.effects.filter((e) => e.kind === "text");
    this.fxTime = 0;
    if (!survives) {
      const pops = group.map((bubble) => ({ bubble, ...this.grid.cellPos(bubble.row, bubble.col) }));
      for (const bubble of group) this.grid.remove(bubble);
      const loose = this.grid.floating();
      const drops = loose.map((bubble) => ({ bubble, ...this.grid.cellPos(bubble.row, bubble.col) }));
      for (const bubble of loose) this.grid.remove(bubble);
      const total = group.length + loose.length;
      this.popped += total;
      pops.forEach((pop, index) => {
        this.effects.push({ kind: "pop", id: pop.bubble.id, word: pop.bubble.word, x: pop.x, y: pop.y, delay: index * 0.04 });
      });
      const scale = this.grid.radius / 54;
      for (const drop of drops) {
        this.effects.push({
          kind: "drop",
          id: drop.bubble.id,
          word: drop.bubble.word,
          x: drop.x,
          y: drop.y,
          vx: (Math.random() * 240 - 120) * scale,
          vy: 200 * scale,
          age: 0,
        });
      }
      const centre = pops[0];
      const label = total >= 8 ? `Amazing! +${total}` : total >= 5 ? `Great! +${total}` : `+${total}`;
      this.effects.push({ kind: "text", id: this.fxId++, text: label, x: centre.x, y: centre.y, age: 0 });
      this.fxDur = Math.max(0.26 + group.length * 0.04, loose.length > 0 ? 0.65 : 0);
    } else {
      this.stats.misses += 1;
      this.fxDur = 0.08;
    }
    this.pending =
      this.grid.count === 0 ? "win" : survives && placed.row >= MAX_ROWS ? "close" : this.moves <= 0 ? "moves" : null;
    this.phase = "fx";
  }

  private finish() {
    this.effects = this.effects.filter((e) => e.kind === "text");
    this.phase = "aim";
    if (this.pending === "win") {
      this.over = true;
      this.modal = { kind: "win", stars: starsFor(this.moves, this.spec.moves) };
    } else if (this.pending === "close") {
      this.over = true;
      this.modal = { kind: "lose", title: "Too close!", body: "The bubbles reached the cannon." };
    } else if (this.pending === "moves") {
      this.over = true;
      this.modal = { kind: "lose", title: "Out of moves", body: "Practice the words and try again." };
    } else {
      this.pickNext();
    }
    this.pending = null;
  }

  private drawEffects(): FxDraw[] {
    const drawn: FxDraw[] = [];
    for (const effect of this.effects) {
      if (effect.kind === "pop") {
        const t = this.fxTime - effect.delay;
        if (t >= 0.22) continue;
        drawn.push({ kind: "pop", id: effect.id, word: effect.word, x: effect.x, y: effect.y, k: t < 0 ? -1 : t / 0.22 });
      } else if (effect.kind === "drop") {
        const alpha = 1 - effect.age / 0.6;
        if (alpha <= 0) continue;
        drawn.push({ kind: "drop", id: effect.id, word: effect.word, x: effect.x, y: effect.y, alpha });
      } else {
        const alpha = Math.max(0, 1 - effect.age / 0.9);
        drawn.push({ kind: "text", id: effect.id, text: effect.text, x: effect.x, y: effect.y + effect.age * 60, alpha });
      }
    }
    return drawn;
  }
}
