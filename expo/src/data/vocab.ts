/**
 * Themed vocabulary and level plan (Prototype 3: Word Themes).
 *
 * Every theme has 8 words and 6 levels. Every word has a real sign video from PopSign ASL v2.1, which
 * is why the lists use "mom"/"dad" and skip words the dataset doesn't have (purple, pink, cookie...).
 * Each theme has 6 levels. Each level introduces a few new words and brings back
 * words from earlier levels, and the board and move budget grow level by level ("later levels get
 * harder in steps"). Themes go Starter -> Easy -> Medium, so players with different ASL experience
 * can start where they fit. All themes are open; levels inside a theme unlock in order.
 */
import { theme as palette } from "../theme";
import { TUNING } from "./tuning";

export type Difficulty = "Starter" | "Easy" | "Medium";
export type ThemeIcon = "colors" | "family" | "animals" | "food";

export interface Theme {
  id: string;
  name: string;
  difficulty: Difficulty;
  icon: ThemeIcon;
  words: string[];
  /** Optional fixed bubble colour per word (used by Colors, so "red" is a red bubble). */
  wordColors?: Record<string, string>;
}

export interface LevelDef {
  id: string;
  theme: Theme;
  /** 1-based number inside the theme. */
  number: number;
  newWords: string[];
  reviewWords: string[];
  /** newWords followed by reviewWords: the word set on the board. Index = bubble word id. */
  words: string[];
  colors: string[];
  rows: number;
  moves: number;
  seed: number;
}

export const THEMES: Theme[] = [
  {
    id: "colors",
    name: "Colors",
    difficulty: "Starter",
    icon: "colors",
    words: ["red", "yellow", "blue", "green", "orange", "brown", "black", "white"],
    wordColors: {
      red: "#EE5A6F",
      yellow: "#F5C82E",
      blue: "#5B9BE6",
      green: "#7BC74D",
      orange: "#F59A3C",
      brown: "#A47551",
      black: "#3A3F47",
      white: "#FFFFFF",
    },
  },
  {
    id: "family",
    name: "Family",
    difficulty: "Starter",
    icon: "family",
    words: ["dad", "mom", "sister", "brother", "baby", "grandma", "grandpa", "aunt"],
  },
  {
    id: "animals",
    name: "Animals",
    difficulty: "Easy",
    icon: "animals",
    words: ["owl", "elephant", "cat", "dog", "bird", "fish", "horse", "cow"],
  },
  {
    id: "food",
    name: "Food",
    difficulty: "Medium",
    icon: "food",
    words: ["apple", "milk", "water", "cheese", "juice", "pizza", "cereal", "carrot"],
  },
];

/** Word indices per level, and how big the level is. Level 6 is a mixed review ("mastery"). */
const PLAN: { fresh: number[]; review: number[]; rows: number; moves: number }[] = [
  { fresh: [0, 1, 2], review: [], rows: 3, moves: 14 },
  { fresh: [3, 4], review: [0, 1], rows: 4, moves: 20 },
  { fresh: [5], review: [2, 3, 4], rows: 4, moves: 22 },
  { fresh: [6], review: [5, 0, 1, 3], rows: 5, moves: 30 },
  { fresh: [7], review: [6, 2, 4, 5], rows: 5, moves: 30 },
  { fresh: [], review: [1, 3, 5, 6, 7], rows: 6, moves: 34 },
];

/** Harder themes add rows (more bubbles to clear) without adding moves at the same rate. */
const STEP: Record<Difficulty, { rows: number; moves: number }> = {
  Starter: { rows: 0, moves: 0 },
  Easy: { rows: 1, moves: 4 },
  Medium: { rows: 2, moves: 7 },
};

export const LEVELS_PER_THEME = PLAN.length;

function build(themeDef: Theme, index: number, themeIndex: number): LevelDef {
  const plan = PLAN[index];
  const newWords = plan.fresh.map((i) => themeDef.words[i]);
  const reviewWords = plan.review.map((i) => themeDef.words[i]);
  const words = [...newWords, ...reviewWords];
  const colors = words.map((w, i) => themeDef.wordColors?.[w] ?? palette.bubbles[i % palette.bubbles.length]);
  const id = `${themeDef.id}-${index + 1}`;
  return {
    id,
    theme: themeDef,
    number: index + 1,
    newWords,
    reviewWords,
    words,
    colors,
    rows: plan.rows + STEP[themeDef.difficulty].rows,
    // Seed and budget come from the tuner when it has run (see src/game/tune.ts); the plan is the fallback.
    moves: TUNING[id]?.moves ?? plan.moves + STEP[themeDef.difficulty].moves,
    seed: TUNING[id]?.seed ?? 7919 * (themeIndex * 10 + index + 1),
  };
}

export const LEVELS: LevelDef[] = THEMES.flatMap((t, ti) => PLAN.map((_, i) => build(t, i, ti)));

export function getTheme(id: string | undefined) {
  return THEMES.find((t) => t.id === id);
}

export function getLevel(id: string | undefined) {
  return LEVELS.find((l) => l.id === id);
}

export function levelsOf(themeId: string) {
  return LEVELS.filter((l) => l.theme.id === themeId);
}

export function nextLevelOf(level: LevelDef) {
  return LEVELS.find((l) => l.theme.id === level.theme.id && l.number === level.number + 1);
}

/** Dark text on light bubbles (white, yellow, pink), white text elsewhere. */
export function isLight(hex: string) {
  const n = parseInt(hex.slice(1), 16);
  const r = (n >> 16) & 255;
  const g = (n >> 8) & 255;
  const b = n & 255;
  return 0.2126 * r + 0.7152 * g + 0.0722 * b > 200;
}
