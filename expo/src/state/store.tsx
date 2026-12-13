/**
 * App state saved on the device: level stars, settings, tutorial flags, and the user-study data
 * (gameplay logs and questionnaire answers). Stored as one JSON blob in AsyncStorage.
 */
import AsyncStorage from "@react-native-async-storage/async-storage";
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from "react";
import { LEVELS, type LevelDef } from "../data/vocab";

const KEY = "popsignai/v1";

export type Version = "redesign" | "original";

export interface AttemptLog {
  at: string;
  participant: string;
  version: Version;
  levelId: string;
  result: "win" | "lose" | "quit";
  stars: number;
  seconds: number;
  shots: number;
  missedShots: number;
  skips: number;
  movesLeft: number;
  /** Which try this was for this participant/version/level (1 = first). */
  attempt: number;
}

export interface SurveyResult {
  at: string;
  participant: string;
  version: Version;
  /** 10 SUS answers, 1..5. */
  sus: number[];
  susScore: number;
  /** Game experience answers, 1..5. */
  experience: number[];
  comment: string;
}

interface Saved {
  version: Version;
  stars: Record<string, number>;
  onboarded: boolean;
  tutorialDone: boolean;
  participant: string;
  logs: AttemptLog[];
  surveys: SurveyResult[];
}

const EMPTY: Saved = {
  version: "redesign",
  stars: {},
  onboarded: false,
  tutorialDone: false,
  participant: "",
  logs: [],
  surveys: [],
};

interface Store extends Saved {
  loaded: boolean;
  setVersion: (v: Version) => void;
  setParticipant: (p: string) => void;
  setOnboarded: () => void;
  setTutorialDone: (done: boolean) => void;
  recordAttempt: (level: LevelDef, entry: Omit<AttemptLog, "at" | "participant" | "version" | "levelId" | "attempt">) => void;
  addSurvey: (s: Omit<SurveyResult, "at" | "participant" | "version">) => void;
  clearStudy: () => void;
  resetProgress: () => void;
  isUnlocked: (level: LevelDef) => boolean;
}

const Ctx = createContext<Store | null>(null);

export function StoreProvider({ children }: { children: ReactNode }) {
  const [data, setData] = useState<Saved>(EMPTY);
  const [loaded, setLoaded] = useState(false);
  const first = useRef(true);

  useEffect(() => {
    AsyncStorage.getItem(KEY)
      .then((raw) => {
        if (raw) setData({ ...EMPTY, ...JSON.parse(raw) });
      })
      .catch(() => {})
      .finally(() => setLoaded(true));
  }, []);

  useEffect(() => {
    if (!loaded) return;
    if (first.current) {
      first.current = false;
      return;
    }
    AsyncStorage.setItem(KEY, JSON.stringify(data)).catch(() => {});
  }, [data, loaded]);

  const patch = useCallback((fn: (d: Saved) => Saved) => setData((d) => fn(d)), []);

  const store = useMemo<Store>(
    () => ({
      ...data,
      loaded,
      setVersion: (version) => patch((d) => ({ ...d, version })),
      setParticipant: (participant) => patch((d) => ({ ...d, participant })),
      setOnboarded: () => patch((d) => ({ ...d, onboarded: true })),
      setTutorialDone: (tutorialDone) => patch((d) => ({ ...d, tutorialDone })),
      recordAttempt: (level, entry) =>
        patch((d) => {
          const participant = d.participant || "anonymous";
          const attempt =
            d.logs.filter((l) => l.participant === participant && l.version === d.version && l.levelId === level.id).length + 1;
          const stars = entry.result === "win" ? Math.max(d.stars[level.id] ?? 0, entry.stars) : d.stars[level.id] ?? 0;
          return {
            ...d,
            stars: entry.result === "win" ? { ...d.stars, [level.id]: stars } : d.stars,
            logs: [...d.logs, { ...entry, at: new Date().toISOString(), participant, version: d.version, levelId: level.id, attempt }],
          };
        }),
      addSurvey: (s) =>
        patch((d) => ({
          ...d,
          surveys: [...d.surveys, { ...s, at: new Date().toISOString(), participant: d.participant || "anonymous", version: d.version }],
        })),
      clearStudy: () => patch((d) => ({ ...d, logs: [], surveys: [] })),
      resetProgress: () => patch((d) => ({ ...d, stars: {}, onboarded: false, tutorialDone: false })),
      isUnlocked: (level) => {
        if (level.number === 1) return true;
        // Prototype 1: the redesign opens levels 1-5 so players can pick by theme; the final review level
        // still needs the one before it. The original version keeps "only the next level is open".
        if (data.version === "redesign" && level.number <= 5) return true;
        const prev = LEVELS.find((l) => l.theme.id === level.theme.id && l.number === level.number - 1);
        return !!prev && (data.stars[prev.id] ?? 0) > 0;
      },
    }),
    [data, loaded, patch],
  );

  return <Ctx.Provider value={store}>{children}</Ctx.Provider>;
}

export function useStore() {
  const s = useContext(Ctx);
  if (!s) throw new Error("useStore outside StoreProvider");
  return s;
}

/** Standard SUS scoring: odd items (x-1), even items (5-x), sum times 2.5 -> 0..100. */
export function susScore(answers: number[]) {
  let sum = 0;
  answers.forEach((a, i) => {
    sum += i % 2 === 0 ? a - 1 : 5 - a;
  });
  return sum * 2.5;
}
