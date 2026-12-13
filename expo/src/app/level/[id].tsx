import { Pressable, View } from "react-native";
import { router, useLocalSearchParams } from "expo-router";
import Svg, { Circle, Polygon } from "react-native-svg";
import { getLevel } from "../../data/vocab";
import { useStore } from "../../state/store";
import { fonts, theme } from "../../theme";
import { Card, Chip, LinkText, Pill, Screen, Stars, T, hexA, type } from "../../ui/kit";

/** Prototype 3, screen 3: the level intro card. Shows what's new, what's coming back, moves and stars. */
export default function LevelIntro() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const level = getLevel(id);
  const store = useStore();
  if (!level) return null;
  const best = store.stars[level.id] ?? 0;
  const n = level.newWords.length;
  const r = level.reviewWords.length;
  const summary =
    n && r
      ? `You will learn ${n} new ${n === 1 ? "word" : "words"} and see ${r} ${r === 1 ? "word" : "words"} from earlier levels again.`
      : n
        ? `You will learn ${n} new words.`
        : `A review level: all ${r} words are ones you've seen before.`;

  return (
    <Screen>
      <Card style={{ gap: 12, marginTop: 30 }}>
        <View style={{ flexDirection: "row", justifyContent: "space-between" }}>
          <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.body }}>
            {level.theme.name} · {level.theme.difficulty}
          </T>
          <LinkText label="All themes" onPress={() => router.dismissTo("/themes")} />
        </View>
        <T style={type.cardTitle}>Level {level.number}</T>
        <T style={type.body}>{summary}</T>

        {n > 0 && (
          <>
            <T style={type.heading}>New in this level</T>
            <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 10 }}>
              {level.newWords.map((w, i) => (
                <Pressable
                  key={w}
                  accessibilityRole="button"
                  accessibilityLabel={`Practice ${w}`}
                  onPress={() => router.push({ pathname: "/practice/[id]", params: { id: level.id, start: String(i) } })}
                  style={{ width: 92, height: 82, borderRadius: 14, alignItems: "center", justifyContent: "center", gap: 6, backgroundColor: hexA(level.colors[i], 0.25), borderWidth: 1.5, borderColor: hexA(level.colors[i], 0.6) }}
                >
                  <Svg width={26} height={26} viewBox="0 0 24 24">
                    <Circle cx="12" cy="12" r="11" fill={theme.navy} />
                    <Polygon points="10,7 10,17 17,12" fill="white" />
                  </Svg>
                  <T style={{ fontFamily: fonts.bold, fontSize: 15, color: theme.body }}>{w}</T>
                </Pressable>
              ))}
            </View>
          </>
        )}
        {r > 0 && (
          <>
            <T style={type.heading}>{n ? "Back from earlier" : "Words in this level"}</T>
            <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 6 }}>
              {level.reviewWords.map((w, i) => (
                <Chip key={w} label={w} color={level.colors[n + i]} />
              ))}
            </View>
          </>
        )}
        <View style={{ height: 1, backgroundColor: theme.track, marginVertical: 2 }} />
        <View style={{ flexDirection: "row", justifyContent: "space-between", alignItems: "flex-end" }}>
          <View>
            <T style={type.caption}>Moves</T>
            <T style={{ fontFamily: fonts.extra, fontSize: 26, color: theme.body }}>{level.moves}</T>
          </View>
          <View style={{ alignItems: "flex-end", gap: 4 }}>
            <T style={type.caption}>Your stars</T>
            <Stars count={best} size={24} />
          </View>
        </View>
        <Pill label="Practice the words" onPress={() => router.push({ pathname: "/practice/[id]", params: { id: level.id } })} />
        <View style={{ alignItems: "center" }}>
          <LinkText label="Skip practice and play" onPress={() => router.push({ pathname: "/play/[id]", params: { id: level.id } })} />
        </View>
      </Card>
    </Screen>
  );
}
