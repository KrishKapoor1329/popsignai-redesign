import { Alert, Share, TextInput, View } from "react-native";
import { router } from "expo-router";
import { getLevel } from "../data/vocab";
import { useStore, type AttemptLog, type SurveyResult, type Version } from "../state/store";
import { fonts, theme } from "../theme";
import { Card, LinkText, Pill, Screen, Segmented, T, TopBar, type } from "../ui/kit";

/**
 * User study tools (deliverable #7, "Original game vs our redesign"): participant ID, version switch,
 * gameplay logs (completion, attempts, time per level, missed shots, skips), SUS results, and export.
 */
export default function Study() {
  const store = useStore();
  const me = store.participant || "anonymous";
  const mine = store.logs.filter((l) => l.participant === me);

  return (
    <Screen>
      <TopBar back="Home" onBack={() => router.back()} />
      <T style={[type.display, { marginBottom: 10 }]}>User study</T>

      <Card style={{ gap: 10 }}>
        <T style={type.heading}>Session</T>
        <T style={type.caption}>Participant ID</T>
        <TextInput
          value={store.participant}
          onChangeText={store.setParticipant}
          placeholder="e.g. P07"
          autoCapitalize="characters"
          autoCorrect={false}
          style={{ height: 46, borderRadius: 12, borderWidth: 2, borderColor: theme.track, paddingHorizontal: 12, fontFamily: fonts.bold, fontSize: 17, color: theme.body, backgroundColor: "#FAFCFB" }}
        />
        <T style={type.caption}>Version being tested</T>
        <Segmented<Version>
          value={store.version}
          onChange={store.setVersion}
          options={[
            { value: "original", label: "Original", caption: "arrows, fixed grid" },
            { value: "redesign", label: "Redesign", caption: "slider, fit, skip" },
          ]}
        />
        <T style={type.body}>
          Have each participant play both versions (swap which goes first between participants), then fill in the
          questionnaire after each version.
        </T>
        <Pill label="Play" onPress={() => router.push("/themes")} />
        <Pill label={`Questionnaire for ${store.version === "redesign" ? "Redesign" : "Original"}`} variant="outline" onPress={() => router.push("/survey")} />
      </Card>

      <T style={[type.heading, { marginTop: 18, marginBottom: 8 }]}>Results, all participants</T>
      <View style={{ flexDirection: "row", gap: 10 }}>
        <Summary title="Original" logs={store.logs.filter((l) => l.version === "original")} surveys={store.surveys.filter((s) => s.version === "original")} />
        <Summary title="Redesign" logs={store.logs.filter((l) => l.version === "redesign")} surveys={store.surveys.filter((s) => s.version === "redesign")} />
      </View>

      <Card style={{ marginTop: 14, gap: 6 }}>
        <T style={type.heading}>Recent attempts · {me}</T>
        {mine.length === 0 && <T style={type.caption}>No levels played yet for this participant.</T>}
        {mine
          .slice(-12)
          .reverse()
          .map((l) => (
            <View key={l.at} style={{ flexDirection: "row", justifyContent: "space-between", borderTopWidth: 1, borderTopColor: "#EEF3F1", paddingTop: 6 }}>
              <T style={[type.body, { flex: 1 }]}>
                {levelName(l.levelId)} <T style={{ color: theme.grey }}>· {l.version} · try {l.attempt}</T>
              </T>
              <T style={[type.body, { color: l.result === "win" ? theme.darkTeal : "#C0544F", fontFamily: fonts.bold }]}>
                {l.result} {Math.round(l.seconds)}s
              </T>
            </View>
          ))}
      </Card>

      <View style={{ gap: 10, marginTop: 14 }}>
        <Pill label="Export data (CSV)" variant="outline" onPress={() => exportData(store.logs, store.surveys)} />
        <View style={{ flexDirection: "row", justifyContent: "space-around" }}>
          <LinkText
            label="Clear study data"
            onPress={() =>
              Alert.alert("Clear study data?", "Deletes all logs and questionnaire answers on this phone.", [
                { text: "Cancel", style: "cancel" },
                { text: "Clear", style: "destructive", onPress: store.clearStudy },
              ])
            }
          />
          <LinkText
            label="Reset game progress"
            onPress={() =>
              Alert.alert("Reset progress?", "Clears stars, unlocks, the intro and the tutorial, so the next player starts fresh.", [
                { text: "Cancel", style: "cancel" },
                { text: "Reset", style: "destructive", onPress: store.resetProgress },
              ])
            }
          />
        </View>
      </View>
    </Screen>
  );
}

function levelName(id: string) {
  const l = getLevel(id);
  return l ? `${l.theme.name} ${l.number}` : id;
}

function Summary({ title, logs, surveys }: { title: string; logs: AttemptLog[]; surveys: SurveyResult[] }) {
  const finished = logs.length;
  const wins = logs.filter((l) => l.result === "win");
  const avg = (xs: number[]) => (xs.length ? xs.reduce((a, b) => a + b, 0) / xs.length : NaN);
  const fmt = (x: number, d = 0) => (Number.isFinite(x) ? x.toFixed(d) : "–");
  const sus = avg(surveys.map((s) => s.susScore));
  const rows: [string, string][] = [
    ["Attempts", String(finished)],
    ["Completion", finished ? `${Math.round((wins.length / finished) * 100)}%` : "–"],
    ["Time / win", `${fmt(avg(wins.map((w) => w.seconds)))}s`],
    ["Missed / try", fmt(avg(logs.map((l) => l.missedShots)), 1)],
    ["Skips / try", fmt(avg(logs.map((l) => l.skips)), 1)],
    ["SUS (n)", Number.isFinite(sus) ? `${fmt(sus, 1)} (${surveys.length})` : "–"],
  ];
  return (
    <Card style={{ flex: 1, padding: 12, gap: 4 }}>
      <T style={{ fontFamily: fonts.extra, fontSize: 17, color: theme.teal }}>{title}</T>
      {rows.map(([k, v]) => (
        <View key={k} style={{ flexDirection: "row", justifyContent: "space-between" }}>
          <T style={type.caption}>{k}</T>
          <T style={{ fontFamily: fonts.bold, fontSize: 13, color: k.startsWith("SUS") && sus >= 68 ? theme.darkTeal : theme.body }}>{v}</T>
        </View>
      ))}
    </Card>
  );
}

function csv(rows: (string | number)[][]) {
  return rows.map((r) => r.map((c) => (/[",\n]/.test(String(c)) ? `"${String(c).replace(/"/g, '""')}"` : String(c))).join(",")).join("\n");
}

function exportData(logs: AttemptLog[], surveys: SurveyResult[]) {
  const a = csv([
    ["time", "participant", "version", "level", "attempt", "result", "stars", "seconds", "shots", "missed_shots", "skips", "moves_left"],
    ...logs.map((l) => [l.at, l.participant, l.version, l.levelId, l.attempt, l.result, l.stars, l.seconds, l.shots, l.missedShots, l.skips, l.movesLeft]),
  ]);
  const b = csv([
    ["time", "participant", "version", "sus_score", ...Array.from({ length: 10 }, (_, i) => `sus_q${i + 1}`), "fun", "frustrated", "learned_signs", "knew_what_next", "comment"],
    ...surveys.map((s) => [s.at, s.participant, s.version, s.susScore, ...s.sus, ...s.experience, s.comment]),
  ]);
  Share.share({ title: "PopSignAI study data", message: `# gameplay_logs.csv\n${a}\n\n# questionnaires.csv\n${b}\n` }).catch(() => {});
}
