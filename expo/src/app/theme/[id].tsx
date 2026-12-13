import { Pressable, View } from "react-native";
import { router, useLocalSearchParams } from "expo-router";
import Svg, { Path, Rect } from "react-native-svg";
import { getTheme, levelsOf } from "../../data/vocab";
import { useStore } from "../../state/store";
import { fonts, theme } from "../../theme";
import { Card, Chip, Screen, Stars, T, ThemeIcon, TopBar, type } from "../../ui/kit";

/** Level select inside one theme: six levels, stars above finished ones, later levels locked. */
export default function ThemeLevels() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const t = getTheme(id);
  const store = useStore();
  if (!t) return null;
  const levels = levelsOf(t.id);
  const learned = new Set(levels.filter((l) => (store.stars[l.id] ?? 0) > 0).flatMap((l) => l.words));
  const nextUp = levels.find((l) => store.isUnlocked(l) && !(store.stars[l.id] ?? 0));

  return (
    <Screen>
      <TopBar back="All themes" onBack={() => router.back()} onHelp={() => router.push("/howto")} />
      <View style={{ alignItems: "center", gap: 6, marginBottom: 14 }}>
        <ThemeIcon icon={t.icon} size={58} />
        <T style={type.display}>{t.name.toUpperCase()}</T>
        <T style={[type.caption, { fontSize: 13 }]}>{t.difficulty} · {store.version === "redesign" ? "levels 1-5 open, finish level 5 for the review level" : "levels unlock in order"}</T>
      </View>
      <View style={{ flexDirection: "row", flexWrap: "wrap", justifyContent: "center", gap: 18, rowGap: 22 }}>
        {levels.map((l) => {
          const stars = store.stars[l.id] ?? 0;
          const open = store.isUnlocked(l);
          const current = nextUp?.id === l.id;
          return (
            <Pressable
              key={l.id}
              accessibilityRole="button"
              accessibilityLabel={open ? `Level ${l.number}, ${stars} stars` : `Level ${l.number}, locked`}
              disabled={!open}
              onPress={() => router.push({ pathname: "/level/[id]", params: { id: l.id } })}
              style={({ pressed }) => ({ alignItems: "center", gap: 4, width: 86, opacity: pressed ? 0.8 : 1 })}
            >
              <View style={{ height: 18 }}>{stars > 0 && <Stars count={stars} size={17} />}</View>
              <View
                style={{
                  width: 76,
                  height: 76,
                  borderRadius: 38,
                  alignItems: "center",
                  justifyContent: "center",
                  backgroundColor: !open ? "#BFC7C5" : stars > 0 ? theme.darkTeal : theme.teal,
                  borderWidth: current ? 4 : 0,
                  borderColor: theme.gold,
                }}
              >
                {open ? (
                  <T style={{ fontFamily: fonts.extra, fontSize: 32, color: "white" }}>{l.number}</T>
                ) : (
                  <Svg width={30} height={30} viewBox="0 0 24 24">
                    <Rect x="5" y="10" width="14" height="11" rx="2.5" fill="#7E8886" />
                    <Path d="M8 10 V7.5 a4 4 0 0 1 8 0 V10" stroke="#7E8886" strokeWidth={2.4} fill="none" />
                  </Svg>
                )}
              </View>
              <T style={{ fontFamily: fonts.semi, fontSize: 11, color: theme.grey }}>
                {l.newWords.length ? `${l.newWords.length} new` : "review"}
              </T>
            </Pressable>
          );
        })}
      </View>
      <Card style={{ marginTop: 22, gap: 10 }}>
        <T style={type.heading}>Words in {t.name}</T>
        <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 6 }}>
          {t.words.map((w, i) => (
            <Chip key={w} label={learned.has(w) ? `✓ ${w}` : w} color={t.wordColors?.[w] ?? theme.bubbles[i % 5]} strong={learned.has(w) && !t.wordColors} />
          ))}
        </View>
        <T style={type.caption}>Ticked words are ones you have cleared a level with.</T>
      </Card>
    </Screen>
  );
}
