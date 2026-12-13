import { useState } from "react";
import { View } from "react-native";
import { router, useLocalSearchParams } from "expo-router";
import { getLevel } from "../../data/vocab";
import { fonts, theme } from "../../theme";
import { ArrowButton, Card, Dots, LinkText, Pill, Screen, T, type } from "../../ui/kit";
import { SignVideo, SpeedSlider } from "../../ui/SignVideo";

/**
 * Prototype 3, screen 2 / Prototype 2: Practice. One word at a time, with the sign video, a speed slider
 * and progress dots. Replaces the original's "Put down your phone and practice the words!" screen.
 */
export default function Practice() {
  const { id, start } = useLocalSearchParams<{ id: string; start?: string }>();
  const level = getLevel(id);
  const [index, setIndex] = useState(() => Math.max(0, Number(start ?? 0) || 0));
  const [speed, setSpeed] = useState(1);
  if (!level) return null;
  const n = level.words.length;
  const word = level.words[index];
  const last = index === n - 1;
  const play = () => router.replace({ pathname: "/play/[id]", params: { id: level.id } });

  return (
    <Screen>
      <Card style={{ gap: 12, marginTop: 30 }}>
        <View style={{ flexDirection: "row", justifyContent: "space-between" }}>
          <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.body }}>
            Word {index + 1} of {n} · {level.theme.name}
          </T>
          <LinkText label="Back to themes" onPress={() => router.dismissTo("/themes")} />
        </View>
        <T style={type.cardTitle}>Practice</T>
        <T style={{ fontFamily: fonts.semi, fontSize: 38, color: theme.body, textAlign: "center" }}>{word}</T>
        <SignVideo word={word} speed={speed} height={190} />
        <SpeedSlider value={speed} onChange={setSpeed} />
        <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "space-between" }}>
          <ArrowButton plain dir={-1} disabled={index === 0} onPress={() => setIndex(index - 1)} />
          <Dots count={n} index={index} />
          <ArrowButton plain dir={1} disabled={last} onPress={() => setIndex(index + 1)} />
        </View>
        <Pill label={last ? "Start level" : "Next word"} onPress={() => (last ? play() : setIndex(index + 1))} />
      </Card>
    </Screen>
  );
}
