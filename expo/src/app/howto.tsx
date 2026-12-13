import { useState } from "react";
import { Pressable, View } from "react-native";
import { router } from "expo-router";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import Svg, { Circle, G, Line, Polygon, Rect, Text as SvgText } from "react-native-svg";
import { fonts, theme } from "../theme";
import { ArrowButton, Dots, Pill, T } from "../ui/kit";
import { SignVideo } from "../ui/SignVideo";

/** Prototype 1: "How to Play", a full screen of six steps with a close button, opened from the "?" button anywhere. */
const STEPS = [
  { title: "Pick a theme", body: "Choose a word theme. Starter themes are best if you're new to ASL." },
  { title: "Practice the words", body: "Watch each sign before the level. Slow the video down if you need to." },
  { title: "Watch the sign", body: "In a level, the video shows the sign for the bubble loaded in your cannon." },
  { title: "Find the match", body: "Find bubbles with the same word. 3 or more touching bubbles pop." },
  { title: "Aim", body: "Drag the slider. The dots show where your bubble will go, even off the walls." },
  { title: "Shoot", body: "Press the \"Shoot\" button to release the ball. Stuck on a sign? Tap Skip." },
];

export default function HowTo() {
  const [i, setI] = useState(0);
  const insets = useSafeAreaInsets();
  const s = STEPS[i];
  const last = i === STEPS.length - 1;
  return (
    <View style={{ flex: 1, backgroundColor: "#EEF4F2", paddingTop: insets.top + 16, paddingBottom: insets.bottom + 18, paddingHorizontal: 20 }}>
      <View style={{ flex: 1, width: "100%", maxWidth: 460, alignSelf: "center", gap: 18 }}>
        <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "center", minHeight: 48 }}>
          <T style={{ fontFamily: fonts.extra, fontSize: 32, color: theme.navy }}>How to Play</T>
          <Pressable
            accessibilityRole="button"
            accessibilityLabel="Close"
            hitSlop={12}
            onPress={() => router.back()}
            style={{ position: "absolute", right: 0, width: 40, height: 40, borderRadius: 20, borderWidth: 2.5, borderColor: theme.navy, backgroundColor: "white", alignItems: "center", justifyContent: "center" }}
          >
            <Svg width={14} height={14} viewBox="0 0 14 14">
              <Line x1="2" y1="2" x2="12" y2="12" stroke={theme.navy} strokeWidth={2.6} strokeLinecap="round" />
              <Line x1="12" y1="2" x2="2" y2="12" stroke={theme.navy} strokeWidth={2.6} strokeLinecap="round" />
            </Svg>
          </Pressable>
        </View>
        <View
          style={{
            backgroundColor: "white",
            borderRadius: 14,
            borderLeftWidth: 5,
            borderLeftColor: theme.teal,
            paddingVertical: 18,
            paddingHorizontal: 16,
            alignItems: "center",
            gap: 4,
            shadowColor: "#000",
            shadowOpacity: 0.08,
            shadowRadius: 8,
            shadowOffset: { width: 0, height: 3 },
            elevation: 2,
          }}
        >
          <T style={{ fontFamily: fonts.bold, fontSize: 11, color: theme.navy, letterSpacing: 1 }}>STEP {i + 1}</T>
          <T style={{ fontFamily: fonts.extra, fontSize: 26, color: theme.navy }}>{s.title}</T>
          <T style={{ fontFamily: fonts.bold, fontSize: 15, color: theme.body, textAlign: "center", lineHeight: 20 }}>{s.body}</T>
        </View>
        <View style={{ height: 230, borderRadius: 14, borderWidth: 5, borderColor: theme.hill, backgroundColor: "#F3F7F6", overflow: "hidden", justifyContent: "center", alignItems: "center" }}>
          {i === 1 || i === 2 ? (
            <View style={{ width: "100%" }}>
              <SignVideo word={i === 1 ? "yellow" : "blue"} height={220} showWord />
            </View>
          ) : (
            <Illustration step={i} />
          )}
        </View>
        <View style={{ flex: 1 }} />
        {last && <Pill label="Got it" onPress={() => router.back()} />}
        <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "space-between" }}>
          <ArrowButton dir={-1} disabled={i === 0} onPress={() => setI(i - 1)} />
          <Dots count={STEPS.length} index={i} />
          <ArrowButton dir={1} disabled={last} onPress={() => setI(i + 1)} />
        </View>
      </View>
    </View>
  );
}

function Bub({ x, y, r, color, word, ring }: { x: number; y: number; r: number; color: string; word?: string; ring?: boolean }) {
  return (
    <G>
      <Circle cx={x} cy={y} r={r} fill={color} stroke={ring ? theme.gold : "none"} strokeWidth={ring ? 3 : 0} />
      {word && (
        <SvgText x={x} y={y + 3.5} fontSize={10} fontFamily={fonts.bold} fill="white" textAnchor="middle">
          {word}
        </SvgText>
      )}
    </G>
  );
}

function Illustration({ step }: { step: number }) {
  const [blue, pink, yellow, lav, green] = theme.bubbles;
  if (step === 0) {
    return (
      <Svg width={300} height={160} viewBox="0 0 300 160">
        {["Colors", "Family", "Animals"].map((name, k) => (
          <G key={name}>
            <Rect x={40} y={14 + k * 46} width={220} height={38} rx={12} fill="white" stroke={theme.teal} strokeWidth={k === 0 ? 3 : 1.5} />
            <Circle cx={62} cy={33 + k * 46} r={12} fill={theme.teal} />
            <SvgText x={84} y={38 + k * 46} fontSize={14} fontFamily={fonts.bold} fill={theme.body}>
              {name}
            </SvgText>
            <SvgText x={250} y={38 + k * 46} fontSize={10} fontFamily={fonts.semi} fill={theme.grey} textAnchor="end">
              {k < 2 ? "Starter" : "Easy"}
            </SvgText>
          </G>
        ))}
      </Svg>
    );
  }
  if (step === 3) {
    return (
      <Svg width={300} height={160} viewBox="0 0 300 160">
        {[0, 1, 2, 3, 4, 5].map((c) => (
          <Bub key={`a${c}`} x={60 + c * 36} y={30} r={17} color={[blue, blue, pink, yellow, yellow, lav][c]} word={["blue", "blue", "red", "milk", "milk", "owl"][c]} ring={c < 2} />
        ))}
        {[0, 1, 2, 3, 4].map((c) => (
          <Bub key={`b${c}`} x={78 + c * 36} y={61} r={17} color={[blue, green, pink, pink, yellow][c]} word={["blue", "cat", "red", "red", "milk"][c]} ring={c === 0} />
        ))}
        <Bub x={150} y={135} r={17} color={blue} word="blue" ring />
        <SvgText x={182} y={140} fontSize={12} fontFamily={fonts.bold} fill={theme.darkTeal}>
          your bubble
        </SvgText>
      </Svg>
    );
  }
  if (step === 4) {
    return (
      <Svg width={300} height={160} viewBox="0 0 300 160">
        {[0, 1, 2, 3, 4].map((k) => (
          <Circle key={k} cx={150 - 14 * (k + 1)} cy={100 - 17 * (k + 1)} r={4} fill="white" stroke={theme.grey} strokeWidth={0.5} />
        ))}
        <Bub x={70} y={14} r={14} color={blue} />
        <Rect x={40} y={132} width={220} height={8} rx={4} fill={theme.track} />
        <Rect x={110} y={132} width={40} height={8} rx={4} fill={theme.teal} />
        <Circle cx={110} cy={136} r={15} fill={theme.teal} stroke="white" strokeWidth={3} />
        <G transform="translate(110,136) rotate(-40)">
          <Polygon points="0,-9 6,-1 2,-1 2,8 -2,8 -2,-1 -6,-1" fill="white" />
        </G>
        <SvgText x={150} y={124} fontSize={11} fontFamily={fonts.semi} fill={theme.darkTeal} textAnchor="middle">
          drag
        </SvgText>
        <Circle cx={150} cy={108} r={14} fill={theme.purple} />
      </Svg>
    );
  }
  return (
    <Svg width={300} height={160} viewBox="0 0 300 160">
      <Bub x={120} y={30} r={18} color={blue} word="blue" />
      <Bub x={156} y={30} r={18} color={blue} word="blue" />
      <Bub x={138} y={61} r={18} color={blue} word="blue" ring />
      <Circle cx={138} cy={45} r={46} fill="none" stroke="white" strokeWidth={4} opacity={0.9} />
      <SvgText x={200} y={50} fontSize={18} fontFamily={fonts.extra} fill={theme.darkTeal}>
        +3
      </SvgText>
      <Circle cx={150} cy={130} r={26} fill={theme.shoot} stroke="white" strokeWidth={4} />
      <SvgText x={150} y={135} fontSize={13} fontFamily={fonts.extra} fill="white" textAnchor="middle">
        Shoot
      </SvgText>
    </Svg>
  );
}
