import { Game, Grid, aimDots, direction, pathLength } from "./logic";

function assert(cond: boolean, message: string) {
  if (!cond) throw new Error(message);
}

const fit = new Grid("screen");
fit.layout(390, 640);
const byWidth = 390 / 20;
assert(Math.abs(fit.radius - byWidth) < 1e-6, "tall phone is width-limited");
assert(fit.countInRow(0) === 10 && fit.countInRow(1) === 9, "shifted rows hold 9 bubbles");
for (let row = 0; row < 11; row++) {
  for (let col = 0; col < fit.countInRow(row); col++) {
    const p = fit.cellPos(row, col);
    assert(Math.abs(p.x) + fit.radius <= fit.wallHalfWidth + 0.02, `row ${row} col ${col} hangs off`);
  }
}

const legacy = new Grid("legacy");
legacy.layout(390, 640);
const hung = legacy.cellPos(1, 9);
assert(Math.abs(hung.x) + legacy.radius > legacy.wallHalfWidth, "legacy offset row crosses the screen edge");

const empty = new Grid("screen");
empty.layout(400, 800);
const shot = empty.tracePath({ x: 0, y: -500 }, { x: 0, y: 1 });
const end = shot[shot.length - 1];
assert(end.y >= -empty.radius - 8 && end.y < empty.radius, "straight shot stops at the ceiling");
assert(pathLength(shot) > 100, "shot travels");

const bounce = new Grid("screen");
bounce.layout(400, 800);
const bounced = bounce.tracePath({ x: -100, y: -400 }, direction(-70));
assert(bounced.length >= 3, "angled shot records a wall bounce");
const minX = Math.min(...bounced.map((p) => p.x));
assert(minX > -bounce.wallHalfWidth, "bounce stays inside the wall");

const linked = new Grid("screen");
linked.layout(400, 800);
const a = linked.place(0, 0, 0);
linked.place(0, 1, 0);
linked.place(1, 0, 0);
linked.place(3, 0, 1);
assert(linked.cluster(a).length === 3, "three touching matches cluster");
assert(linked.floating().length === 1, "a bubble off the ceiling falls");

const dots = aimDots(shot, empty.radius);
assert(dots.length > 3, "aim preview has dots");
assert(dots[0].y < dots[dots.length - 1].y, "dots run upward");

const game = new Game({ wordCount: 5, rows: 6, moves: 30, seed: 7919 }, true);
assert(game.resize(360, 620), "first layout starts a level");
assert(game.grid.count > 40, "a level fills six rows");
game.grid.clear();
game.grid.place(4, 4, 0);
game.nextWord = 0;
game.angle = 0;
assert(game.shoot({ x: 0, y: -700 }), "shot starts");
for (let i = 0; i < 400 && game.phase !== "aim"; i++) game.tick(1 / 60);
assert(game.moves === 29, "a shot spends a move");
assert(game.phase === "aim", "shot settles");
assert(game.stats.shots === 1 && game.stats.misses === 1, "a shot that pops nothing counts as a miss");

const skipper = new Game({ wordCount: 3, rows: 3, moves: 20, seed: 11 }, true);
skipper.resize(360, 620);
const before = skipper.nextWord;
assert(skipper.skip(), "skip works in the redesign");
assert(skipper.nextWord !== before && skipper.skipsLeft === 2, "skip swaps the word and uses one skip");
skipper.skip();
skipper.skip();
assert(!skipper.skip(), "only three skips per level");
const original = new Game({ wordCount: 3, rows: 3, moves: 20, seed: 11 }, false);
original.resize(360, 620);
assert(!original.skip(), "the original version has no skip");

const d = direction(45);
assert(Math.abs(d.x - Math.SQRT1_2) < 1e-6 && d.y > 0, "+45° aims up-right");

console.log("selfcheck ok");
