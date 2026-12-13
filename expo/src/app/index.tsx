import { useState } from "react";
import { View } from "react-native";
import { router } from "expo-router";
import { useStore } from "../state/store";
import { fonts, theme } from "../theme";
import { Ball, Card, Dots, LinkText, Pill, Screen, Segmented, T, type } from "../ui/kit";

/** First-launch onboarding: three short cards, then the home screen. */
const ONBOARDING = [
  { title: "Learn ASL by popping bubbles", body: "Each bubble is a word. Watch the sign, then shoot your bubble at the matching ones. 3 in a row pop!" },
  { title: "Practice first", body: "Before every level you see the new words signed, at the speed you choose. Review them any time in a level." },
  { title: "Pick a theme", body: "Words come in themes like Colors and Animals. Start with a Starter theme if you're new to ASL." },
];

export default function Home() {
  const store = useStore();
  const [step, setStep] = useState(0);

  if (!store.onboarded) {
    const s = ONBOARDING[step];
    const last = step === ONBOARDING.length - 1;
    return (
      <Screen scroll={false}>
        <View style={{ flex: 1, justifyContent: "center", gap: 22 }}>
          <Logo />
          <Card style={{ gap: 12 }}>
            <T style={type.eyebrow}>WELCOME · {step + 1} OF {ONBOARDING.length}</T>
            <T style={type.title}>{s.title}</T>
            <T style={type.body}>{s.body}</T>
            <Dots count={ONBOARDING.length} index={step} />
            <Pill label={last ? "Let's play" : "Next"} onPress={() => (last ? store.setOnboarded() : setStep(step + 1))} />
            {!last && (
              <View style={{ alignItems: "center" }}>
                <LinkText label="Skip intro" onPress={store.setOnboarded} />
              </View>
            )}
          </Card>
        </View>
      </Screen>
    );
  }

  const played = Object.keys(store.stars).length;
  return (
    <Screen scroll={false}>
      <View style={{ flex: 1, justifyContent: "center", gap: 14 }}>
        <Logo />
        <T style={[type.body, { textAlign: "center", marginBottom: 6 }]}>Learn American Sign Language one bubble at a time.</T>
        <Pill size="lg" label={played > 0 ? "Continue" : "Play"} onPress={() => router.push("/themes")} />
        <Pill label="How to play" variant="outline" onPress={() => router.push("/howto")} />
        <Pill label="User study" variant="outline" onPress={() => router.push("/study")} />
        <View style={{ marginTop: 8, gap: 6 }}>
          <T style={[type.eyebrow, { textAlign: "center" }]}>GAME VERSION</T>
          <Segmented
            value={store.version}
            onChange={store.setVersion}
            options={[
              { value: "original", label: "Original", caption: "arrows, fixed grid" },
              { value: "redesign", label: "Redesign", caption: "slider, fit, skip, tutorial" },
            ]}
          />
        </View>
        <View style={{ alignItems: "center", marginTop: 6 }}>
          <LinkText label="Style guide" onPress={() => router.push("/style")} />
        </View>
        {/* CC BY 4.0 requires credit wherever the clips are used. */}
        <T style={[type.caption, { textAlign: "center", marginTop: 4 }]}>
          Sign videos: PopSign ASL v2.1, Georgia Tech and NTID, CC BY 4.0
        </T>
      </View>
    </Screen>
  );
}

function Logo() {
  return (
    <View style={{ alignItems: "center", gap: 4 }}>
      <View style={{ flexDirection: "row", gap: 8, marginBottom: 2 }}>
        <Ball size={22} color={theme.bubbles[1]} />
        <Ball size={30} color={theme.bubbles[4]} />
        <Ball size={18} color={theme.bubbles[2]} />
        <Ball size={24} color={theme.bubbles[3]} />
      </View>
      <T style={{ fontFamily: fonts.extra, fontSize: 52, color: theme.teal, letterSpacing: 0.5 }}>PopSignAI</T>
    </View>
  );
}
