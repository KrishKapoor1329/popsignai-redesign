/**
 * Difficulty check: a bot plays every level many times. Run: npx tsx src/game/sim.ts
 * The bot tries aim angles every 3 degrees and takes the shot that pops the most, so it plays like a
 * careful player who always knows the sign. Real players miss more, so budgets need headroom.
 */
import { LEVELS } from "../data/vocab";
import { Game, MAX_ANGLE, direction, type Point } from "./logic";

const FIELD_W = 390;
const FIELD_H = 470;
const BARREL = 72;

function muzzle(angle: number): Point {
  const r = (angle * Math.PI) / 180;
  return { x: Math.sin(r) * BARREL, y: -(FIELD_H + 76) + Math.cos(r) * BARREL };
}

function bestAngle(game: Game, noise: number) {
  const grid = game.grid;
  let best = 0;
  let bestScore = -1;
  for (let a = -MAX_ANGLE + 3; a <= MAX_ANGLE - 3; a += 3) {
    const path = grid.tracePath(muzzle(a), direction(a));
    const cell = grid.nearestFree(path[path.length - 1]);
    const placed = grid.place(cell.row, cell.col, game.nextWord);
    const group = grid.cluster(placed);
    let score = group.length >= 3 ? 10 + group.length : group.length;
    if (group.length >= 3) {
      for (const b of group) grid.remove(b);
      score += grid.floating().length;
      for (const b of group) if (b !== placed) grid.place(b.row, b.col, b.word);
    }
    grid.remove(placed);
    score += Math.random() * 0.5;
    if (score > bestScore) {
      bestScore = score;
      best = a;
    }
  }
  return best + (Math.random() * 2 - 1) * noise;
}

function play(levelIndex: number, noise: number) {
  const def = LEVELS[levelIndex];
  const game = new Game({ wordCount: def.words.length, rows: def.rows, moves: def.moves, seed: def.seed }, true);
  game.resize(FIELD_W, FIELD_H);
  for (let guard = 0; guard < 500 && !game.over; guard++) {
    game.setAngle(bestAngle(game, noise));
    game.shoot(muzzle(game.angle));
    for (let i = 0; i < 400 && game.phase !== "aim"; i++) game.tick(0.05);
  }
  const won = game.modal?.kind === "win";
  return { won, used: game.spec.moves - game.moves, stars: game.modal?.kind === "win" ? game.modal.stars : 0, misses: game.stats.misses };
}

const RUNS = 100;
const noiseLevels = [0, 6];
console.log(`level        budget | ${noiseLevels.map((n) => `noise ${n}deg: win%  medianUsed  avgStars`).join(" | ")}`);
LEVELS.forEach((def, i) => {
  const cols = noiseLevels.map((noise) => {
    const results = Array.from({ length: RUNS }, () => play(i, noise));
    const wins = results.filter((r) => r.won);
    const used = wins.map((r) => r.used).sort((a, b) => a - b);
    const median = used.length ? used[Math.floor(used.length / 2)] : NaN;
    const stars = wins.reduce((s, r) => s + r.stars, 0) / Math.max(1, wins.length);
    return `${String(Math.round((wins.length / RUNS) * 100)).padStart(13)}% ${String(median).padStart(11)} ${stars.toFixed(2).padStart(9)}`;
  });
  console.log(`${def.id.padEnd(12)} ${String(def.moves).padStart(6)} | ${cols.join(" | ")}`);
});
