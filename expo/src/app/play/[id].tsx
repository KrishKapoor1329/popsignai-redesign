import { useCallback } from "react";
import { router, useLocalSearchParams } from "expo-router";
import { getLevel, nextLevelOf } from "../../data/vocab";
import { GameView, type GameResult } from "../../game/GameView";
import { useStore } from "../../state/store";

export default function Play() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const level = getLevel(id);
  const store = useStore();
  const { recordAttempt } = store;
  const onResult = useCallback(
    (r: GameResult) => {
      if (!level) return;
      recordAttempt(level, {
        result: r.result,
        stars: r.stars,
        seconds: Math.round(r.stats.playTime * 10) / 10,
        shots: r.stats.shots,
        missedShots: r.stats.misses,
        skips: r.stats.skips,
        movesLeft: r.movesLeft,
      });
    },
    [level, recordAttempt],
  );
  if (!level) return null;
  const next = nextLevelOf(level);
  const redesign = store.version === "redesign";

  return (
    <GameView
      // A new level or version means a fresh game.
      key={`${level.id}-${store.version}`}
      level={level}
      redesign={redesign}
      tutorial={redesign && !store.tutorialDone}
      onResult={onResult}
      onTutorialDone={() => store.setTutorialDone(true)}
      onNext={next ? () => router.replace({ pathname: "/level/[id]", params: { id: next.id } }) : undefined}
      onLevels={() => router.dismissTo({ pathname: "/theme/[id]", params: { id: level.theme.id } })}
      onPractice={() => router.replace({ pathname: "/practice/[id]", params: { id: level.id } })}
      onHowTo={() => router.push("/howto")}
    />
  );
}
