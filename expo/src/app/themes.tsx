import { Pressable, View } from "react-native";
import { router } from "expo-router";
import { LEVELS_PER_THEME, THEMES, levelsOf } from "../data/vocab";
import { useStore } from "../state/store";
import { fonts, theme } from "../theme";
import { Chip, Screen, Stars, T, ThemeIcon, TopBar, type } from "../ui/kit";

/** Prototype 3, screen 1: Select Theme. */
export default function Themes() {
  const store = useStore();
  return (
    <Screen>
      <TopBar onMenu={() => router.dismissTo("/")} onHelp={() => router.push("/howto")} />
      <T style={{ fontFamily: fonts.regular, fontSize: 32, color: theme.teal, letterSpacing: 1, textAlign: "center", marginTop: 4 }}>SELECT THEME</T>
      <T style={[type.caption, { textAlign: "center", marginBottom: 14, fontSize: 13 }]}>Every level teaches words from one theme</T>
      <View style={{ gap: 14 }}>
        {THEMES.map((t) => {
          const levels = levelsOf(t.id);
          const done = levels.filter((l) => (store.stars[l.id] ?? 0) > 0).length;
          const total = levels.reduce((s, l) => s + (store.stars[l.id] ?? 0), 0);
          const avg = done ? Math.round(total / done) : 0;
          const colors = t.wordColors;
          return (
            <Pressable
              key={t.id}
              accessibilityRole="button"
              accessibilityLabel={`${t.name}, ${t.difficulty}, ${done} of ${LEVELS_PER_THEME} levels done`}
              onPress={() => router.push({ pathname: "/theme/[id]", params: { id: t.id } })}
              style={({ pressed }) => ({
                backgroundColor: "white",
                borderRadius: 22,
                borderWidth: 2.5,
                borderColor: theme.teal,
                padding: 14,
                gap: 10,
                opacity: pressed ? 0.85 : 1,
              })}
            >
              <View style={{ flexDirection: "row", alignItems: "center", gap: 12 }}>
                <ThemeIcon icon={t.icon} size={50} />
                <View style={{ flex: 1 }}>
                  <T style={{ fontFamily: fonts.semi, fontSize: 20, color: theme.body }}>{t.name}</T>
                  <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.grey }}>
                    {t.difficulty} · {done} of {LEVELS_PER_THEME} levels
                  </T>
                </View>
                <Stars count={avg} size={18} />
              </View>
              <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 6 }}>
                {t.words.slice(0, 5).map((w, i) => (
                  // Only Colors tints its chips (the chip shows the colour); other themes use neutral chips.
                  <Chip key={w} label={w} color={colors?.[w]} />
                ))}
              </View>
            </Pressable>
          );
        })}
      </View>
    </Screen>
  );
}
