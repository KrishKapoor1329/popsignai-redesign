import { View } from "react-native";
import { router } from "expo-router";
import { THEMES } from "../data/vocab";
import { fonts, theme } from "../theme";
import { ArrowButton, Ball, Card, Chip, Dots, HelpButton, LinkText, Pill, Screen, Stars, T, ThemeIcon, TopBar, type } from "../ui/kit";

/** Living style guide (deliverable #6): every token and component, rendered from the same code the app uses. */
export default function StyleGuide() {
  const colors: [string, string, string][] = [
    ["Teal", theme.teal, "buttons, borders, titles"],
    ["Dark teal", theme.darkTeal, "button edge, links, progress"],
    ["Navy", theme.navy, "tutorial headings"],
    ["Body", theme.body, "text"],
    ["Background", theme.bg, "every screen"],
    ["Purple", theme.purple, "cannon"],
    ["Shoot green", theme.shoot, "shoot button"],
    ["Gold", theme.gold, "stars, tutorial border"],
  ];
  return (
    <Screen>
      <TopBar back="Home" onBack={() => router.back()} />
      <T style={type.display}>Style guide</T>
      <T style={[type.body, { marginBottom: 12 }]}>One set of colours, type and components for every screen.</T>

      <Card style={{ gap: 10 }}>
        <T style={type.heading}>Colour</T>
        {colors.map(([name, hex, use]) => (
          <View key={name} style={{ flexDirection: "row", alignItems: "center", gap: 10 }}>
            <View style={{ width: 38, height: 38, borderRadius: 10, backgroundColor: hex, borderWidth: 1, borderColor: "#D5DEDB" }} />
            <View style={{ flex: 1 }}>
              <T style={{ fontFamily: fonts.bold, fontSize: 14, color: theme.body }}>
                {name} <T style={{ color: theme.grey, fontFamily: fonts.semi }}>{hex}</T>
              </T>
              <T style={type.caption}>{use}</T>
            </View>
          </View>
        ))}
        <T style={type.caption}>Bubble palette (one colour per word in a level)</T>
        <View style={{ flexDirection: "row", gap: 8 }}>
          {theme.bubbles.map((c) => (
            <Ball key={c} size={36} color={c} />
          ))}
        </View>
      </Card>

      <Card style={{ gap: 8, marginTop: 14 }}>
        <T style={type.heading}>Type · Nunito</T>
        <T style={type.display}>Display 34</T>
        <T style={type.title}>Title 26</T>
        <T style={type.heading}>Heading 18</T>
        <T style={type.body}>Body 15. Short sentences, plain words, sentence case.</T>
        <T style={type.eyebrow}>EYEBROW 12</T>
        <T style={type.caption}>Caption 12</T>
      </Card>

      <Card style={{ gap: 10, marginTop: 14 }}>
        <T style={type.heading}>Buttons</T>
        <Pill label="Primary action" onPress={() => {}} />
        <Pill label="Secondary action" variant="outline" onPress={() => {}} />
        <Pill label="Tertiary action" variant="ghost" onPress={() => {}} />
        <Pill label="Disabled" disabled onPress={() => {}} />
        <View style={{ flexDirection: "row", alignItems: "center", gap: 14 }}>
          <ArrowButton dir={-1} onPress={() => {}} />
          <ArrowButton dir={1} onPress={() => {}} />
          <HelpButton onPress={() => {}} />
          <LinkText label="Text link" onPress={() => {}} />
        </View>
      </Card>

      <Card style={{ gap: 10, marginTop: 14 }}>
        <T style={type.heading}>Feedback and progress</T>
        <View style={{ flexDirection: "row", alignItems: "center", gap: 16 }}>
          <Stars count={2} size={26} />
          <Dots count={5} index={1} />
        </View>
        <View style={{ flexDirection: "row", flexWrap: "wrap", gap: 6 }}>
          <Chip label="red" color="#EE5A6F" />
          <Chip label="new word" color={theme.teal} strong />
          <Chip label="neutral" />
        </View>
        <View style={{ flexDirection: "row", gap: 10 }}>
          {THEMES.map((t) => (
            <ThemeIcon key={t.id} icon={t.icon} size={44} />
          ))}
        </View>
      </Card>

      <Card style={{ gap: 6, marginTop: 14 }}>
        <T style={type.heading}>Rules</T>
        {[
          "Every screen has one solid teal primary button.",
          "Back links sit top-left; the ? help button sits top-right.",
          "Cards: white, 24 radius, 3px teal border.",
          "Touch targets are at least 44 points.",
          "Gold means reward or attention (stars, tutorial).",
        ].map((r) => (
          <T key={r} style={type.body}>
            • {r}
          </T>
        ))}
      </Card>
    </Screen>
  );
}
