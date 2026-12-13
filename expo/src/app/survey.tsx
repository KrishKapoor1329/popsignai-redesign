import { useState } from "react";
import { Pressable, TextInput, View } from "react-native";
import { router } from "expo-router";
import { susScore, useStore } from "../state/store";
import { fonts, theme } from "../theme";
import { Card, Pill, Screen, T, TopBar, type } from "../ui/kit";

/** The 10 standard System Usability Scale items (Brooke, 1986), with "system" read as "game". */
const SUS = [
  "I think that I would like to play this game frequently.",
  "I found the game unnecessarily complex.",
  "I thought the game was easy to use.",
  "I think that I would need the support of a technical person to be able to play this game.",
  "I found the various functions in this game were well integrated.",
  "I thought there was too much inconsistency in this game.",
  "I would imagine that most people would learn to play this game very quickly.",
  "I found the game very cumbersome to use.",
  "I felt very confident playing the game.",
  "I needed to learn a lot of things before I could get going with this game.",
];

/** Short game-experience items for our own analysis (not a standard instrument). */
const EXPERIENCE = ["The game was fun.", "I felt frustrated while playing.", "I learned new ASL signs.", "I always knew what to do next."];

export default function Survey() {
  const store = useStore();
  const [sus, setSus] = useState<number[]>(Array(SUS.length).fill(0));
  const [exp, setExp] = useState<number[]>(Array(EXPERIENCE.length).fill(0));
  const [comment, setComment] = useState("");
  const [done, setDone] = useState<number | null>(null);
  const complete = sus.every((x) => x > 0) && exp.every((x) => x > 0);

  if (done !== null) {
    return (
      <Screen>
        <Card style={{ gap: 12, marginTop: 40, alignItems: "center" }}>
          <T style={type.title}>Thank you!</T>
          <T style={type.body}>SUS score</T>
          <T style={{ fontFamily: fonts.extra, fontSize: 56, color: done >= 68 ? theme.darkTeal : "#C0544F" }}>{done.toFixed(1)}</T>
          <T style={[type.body, { textAlign: "center" }]}>
            {done >= 68 ? "At or above 68, the average usability benchmark (our target)." : "Below 68, the average usability benchmark."}
          </T>
          <Pill label="Back to study" onPress={() => router.back()} style={{ alignSelf: "stretch" }} />
        </Card>
      </Screen>
    );
  }

  return (
    <Screen>
      <TopBar back="Study" onBack={() => router.back()} />
      <T style={type.display}>Questionnaire</T>
      <T style={[type.body, { marginBottom: 10 }]}>
        Participant <T style={{ fontFamily: fonts.bold }}>{store.participant || "anonymous"}</T> · version{" "}
        <T style={{ fontFamily: fonts.bold }}>{store.version === "redesign" ? "Redesign" : "Original"}</T>. 1 = strongly disagree, 5 = strongly agree.
      </T>
      <View style={{ gap: 10 }}>
        {SUS.map((q, i) => (
          <Item key={q} n={i + 1} text={q} value={sus[i]} onChange={(v) => setSus(sus.map((x, j) => (j === i ? v : x)))} />
        ))}
        <T style={[type.heading, { marginTop: 8 }]}>About the game</T>
        {EXPERIENCE.map((q, i) => (
          <Item key={q} n={i + 1} text={q} value={exp[i]} onChange={(v) => setExp(exp.map((x, j) => (j === i ? v : x)))} />
        ))}
        <TextInput
          value={comment}
          onChangeText={setComment}
          placeholder="Anything else? (optional)"
          multiline
          style={{ minHeight: 80, borderRadius: 14, borderWidth: 2, borderColor: theme.track, padding: 12, fontFamily: fonts.semi, fontSize: 15, color: theme.body, backgroundColor: "white", textAlignVertical: "top" }}
        />
        <Pill
          label={complete ? "Submit" : "Answer every question to submit"}
          disabled={!complete}
          onPress={() => {
            const score = susScore(sus);
            store.addSurvey({ sus, susScore: score, experience: exp, comment });
            setDone(score);
          }}
        />
      </View>
    </Screen>
  );
}

function Item({ n, text, value, onChange }: { n: number; text: string; value: number; onChange: (v: number) => void }) {
  return (
    <Card style={{ padding: 12, gap: 8, borderWidth: 2 }}>
      <T style={type.body}>
        <T style={{ fontFamily: fonts.bold }}>{n}. </T>
        {text}
      </T>
      <View style={{ flexDirection: "row", justifyContent: "space-between", alignItems: "center" }}>
        <T style={[type.caption, { width: 52 }]}>Disagree</T>
        {[1, 2, 3, 4, 5].map((v) => (
          <Pressable
            key={v}
            accessibilityRole="radio"
            accessibilityState={{ selected: value === v }}
            accessibilityLabel={`${v}`}
            onPress={() => onChange(v)}
            hitSlop={6}
            style={{ width: 36, height: 36, borderRadius: 18, borderWidth: 2, borderColor: theme.teal, alignItems: "center", justifyContent: "center", backgroundColor: value === v ? theme.teal : "white" }}
          >
            <T style={{ fontFamily: fonts.bold, fontSize: 15, color: value === v ? "white" : theme.darkTeal }}>{v}</T>
          </Pressable>
        ))}
        <T style={[type.caption, { width: 44, textAlign: "right" }]}>Agree</T>
      </View>
    </Card>
  );
}
