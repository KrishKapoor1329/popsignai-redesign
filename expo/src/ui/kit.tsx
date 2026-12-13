/**
 * Shared components: the style guide in code. Every screen builds from these, so buttons, cards,
 * chips and headers look and behave the same everywhere (deliverable #6, "One style guide across all screens").
 */
import type { ReactNode } from "react";
import { Pressable, ScrollView, StyleSheet, Text, View, type StyleProp, type TextProps, type ViewStyle } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import Svg, { Circle, Path, Polygon, Rect } from "react-native-svg";
import type { ThemeIcon as IconName } from "../data/vocab";
import { fonts, theme } from "../theme";

export function T(props: TextProps) {
  return <Text allowFontScaling={false} {...props} />;
}

export const type = {
  display: { fontFamily: fonts.extra, fontSize: 34, color: theme.teal, letterSpacing: 0.5 },
  title: { fontFamily: fonts.extra, fontSize: 26, color: theme.teal },
  heading: { fontFamily: fonts.bold, fontSize: 18, color: theme.body },
  body: { fontFamily: fonts.semi, fontSize: 15, color: theme.body, lineHeight: 21 },
  caption: { fontFamily: fonts.semi, fontSize: 12, color: theme.grey },
  /** Light, large card title used on the prototype cards ("Practice", "Level 4", "Review"). */
  cardTitle: { fontFamily: fonts.regular, fontSize: 38, color: theme.teal, lineHeight: 46 },
  eyebrow: { fontFamily: fonts.bold, fontSize: 12, color: theme.darkTeal, letterSpacing: 0.4 },
} as const;

/** Rolling hills along the bottom, as on the slides and in the original app. */
export function Hills() {
  return (
    <View pointerEvents="none" style={StyleSheet.absoluteFill}>
      <View style={[styles.hill, { left: "-25%", right: "35%", bottom: -70, height: 170, backgroundColor: theme.hill }]} />
      <View style={[styles.hill, { left: "40%", right: "-30%", bottom: -60, height: 150, backgroundColor: theme.hillDark }]} />
      <View style={[styles.hill, { left: "-10%", right: "-10%", bottom: -110, height: 160, backgroundColor: "#5FBFA6" }]} />
    </View>
  );
}

export function Cloud({ size = 90, style }: { size?: number; style?: StyleProp<ViewStyle> }) {
  return (
    <View pointerEvents="none" style={[{ position: "absolute" }, style]}>
      <Svg width={size} height={size * 0.55} viewBox="0 0 100 55">
        <Circle cx="30" cy="35" r="20" fill="white" />
        <Circle cx="55" cy="25" r="25" fill="white" />
        <Circle cx="78" cy="37" r="17" fill="white" />
        <Rect x="12" y="35" width="80" height="20" rx="10" fill="white" />
      </Svg>
    </View>
  );
}

/** Background, hills, clouds and safe-area padding. Content is capped at 560 wide for tablets. */
export function Screen({ children, scroll = true, hills = true }: { children: ReactNode; scroll?: boolean; hills?: boolean }) {
  const insets = useSafeAreaInsets();
  const inner = <View style={{ width: "100%", maxWidth: 560, alignSelf: "center", paddingHorizontal: 18 }}>{children}</View>;
  return (
    <View style={{ flex: 1, backgroundColor: theme.bg }}>
      {hills && <Hills />}
      <Cloud size={110} style={{ top: insets.top + 6, right: -18 }} />
      <Cloud size={70} style={{ top: insets.top + 56, left: -14 }} />
      {scroll ? (
        <ScrollView contentContainerStyle={{ paddingTop: insets.top + 8, paddingBottom: insets.bottom + 110 }}>{inner}</ScrollView>
      ) : (
        <View style={{ flex: 1, paddingTop: insets.top + 8, paddingBottom: insets.bottom + 8 }}>{inner}</View>
      )}
    </View>
  );
}

/** Top bar: a back link on the left, an optional "?" help button on the right. */
export function TopBar({ back, onBack, onHelp, onMenu }: { back?: string; onBack?: () => void; onHelp?: () => void; onMenu?: () => void }) {
  return (
    <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "space-between", minHeight: 44 }}>
      {onMenu ? (
        <Pressable accessibilityRole="button" accessibilityLabel="Menu" onPress={onMenu} hitSlop={12} style={{ width: 40, height: 40, justifyContent: "center" }}>
          <Svg width={30} height={22} viewBox="0 0 30 22">
            {[2, 11, 20].map((y) => (
              <Path key={y} d={`M2 ${y} H28`} stroke={theme.teal} strokeWidth={3.2} strokeLinecap="round" />
            ))}
          </Svg>
        </Pressable>
      ) : back && onBack ? (
        <Pressable accessibilityRole="button" onPress={onBack} hitSlop={12} style={{ flexDirection: "row", alignItems: "center", gap: 6 }}>
          <Svg width={22} height={22} viewBox="0 0 24 24">
            <Polygon points="16,4 6,12 16,20" fill={theme.teal} />
          </Svg>
          <T style={{ fontFamily: fonts.bold, fontSize: 16, color: theme.body }}>{back}</T>
        </Pressable>
      ) : (
        <View />
      )}
      {onHelp && <HelpButton onPress={onHelp} />}
    </View>
  );
}

export function HelpButton({ onPress }: { onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel="How to play"
      onPress={onPress}
      hitSlop={10}
      style={({ pressed }) => ({
        width: 40,
        height: 40,
        borderRadius: 20,
        borderWidth: 2.5,
        borderColor: theme.teal,
        backgroundColor: "white",
        alignItems: "center",
        justifyContent: "center",
        opacity: pressed ? 0.7 : 1,
      })}
    >
      <T style={{ fontFamily: fonts.extra, fontSize: 20, color: theme.teal, marginTop: -1 }}>?</T>
    </Pressable>
  );
}

type PillVariant = "solid" | "outline" | "ghost";

/** The main button. A darker bottom edge gives the slides' raised look. */
export function Pill({
  label,
  onPress,
  variant = "solid",
  size = "md",
  disabled,
  style,
}: {
  label: string;
  onPress: () => void;
  variant?: PillVariant;
  size?: "sm" | "md" | "lg";
  disabled?: boolean;
  style?: StyleProp<ViewStyle>;
}) {
  const h = size === "lg" ? 58 : size === "sm" ? 38 : 50;
  const fs = size === "lg" ? 21 : size === "sm" ? 15 : 18;
  const solid = variant === "solid";
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={onPress}
      style={({ pressed }) => [
        {
          height: h,
          borderRadius: h / 2,
          paddingHorizontal: 20,
          alignItems: "center",
          justifyContent: "center",
          backgroundColor: solid ? theme.teal : variant === "outline" ? "white" : "transparent",
          borderWidth: variant === "outline" ? 2.5 : 0,
          borderColor: theme.teal,
          borderBottomWidth: solid ? 4 : variant === "outline" ? 2.5 : 0,
          borderBottomColor: solid ? theme.darkTeal : theme.teal,
          opacity: disabled ? 0.45 : pressed ? 0.85 : 1,
          transform: [{ translateY: pressed && solid ? 2 : 0 }],
        },
        style,
      ]}
    >
      <T numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.7} style={{ fontFamily: fonts.bold, fontSize: fs, color: solid ? "white" : theme.darkTeal }}>
        {label}
      </T>
    </Pressable>
  );
}

export function LinkText({ label, onPress }: { label: string; onPress: () => void }) {
  return (
    <Pressable accessibilityRole="link" onPress={onPress} hitSlop={10}>
      <T style={{ fontFamily: fonts.bold, fontSize: 14, color: theme.darkTeal, textDecorationLine: "underline" }}>{label}</T>
    </Pressable>
  );
}

/** White rounded card with the teal border used for every panel and modal. */
export function Card({ children, style }: { children: ReactNode; style?: StyleProp<ViewStyle> }) {
  return <View style={[styles.card, style]}>{children}</View>;
}

const STAR = "12,1.6 14.9,8.2 22,9 16.9,13.8 18.4,20.8 12,17.2 5.6,20.8 7.1,13.8 2,9 9.1,8.2";

export function Star({ size, filled }: { size: number; filled: boolean }) {
  return (
    <Svg width={size} height={size} viewBox="0 0 24 24">
      <Polygon points={STAR} fill={filled ? theme.gold : "#C9D3D0"} />
    </Svg>
  );
}

export function Stars({ count, size = 16, gap = 2 }: { count: number; size?: number; gap?: number }) {
  return (
    <View style={{ flexDirection: "row", gap }}>
      {[0, 1, 2].map((i) => (
        <Star key={i} size={size} filled={i < count} />
      ))}
    </View>
  );
}

/** A word tag. Tinted with its bubble colour. */
export function Chip({ label, color, strong }: { label: string; color?: string; strong?: boolean }) {
  return (
    <View
      style={{
        paddingHorizontal: 10,
        paddingVertical: 4,
        borderRadius: 999,
        backgroundColor: color ? hexA(color, strong ? 0.9 : 0.22) : "#EEF3F1",
        borderWidth: color && !strong ? 1 : 0,
        borderColor: color ? hexA(color, 0.6) : "transparent",
      }}
    >
      <T style={{ fontFamily: fonts.bold, fontSize: 13, color: strong ? "white" : theme.body }}>{label}</T>
    </View>
  );
}

export function Dots({ count, index }: { count: number; index: number }) {
  return (
    <View style={{ flexDirection: "row", gap: 9, justifyContent: "center" }}>
      {Array.from({ length: count }, (_, i) => (
        <View
          key={i}
          style={{
            width: 14,
            height: 14,
            borderRadius: 7,
            borderWidth: 2,
            borderColor: theme.teal,
            backgroundColor: i === index ? theme.teal : "white",
          }}
        />
      ))}
    </View>
  );
}

export function ArrowButton({ dir, onPress, disabled, plain }: { dir: -1 | 1; onPress: () => void; disabled?: boolean; plain?: boolean }) {
  if (plain) {
    // Bare chevron, as on the Practice and Review cards in the prototypes.
    return (
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={dir < 0 ? "Previous" : "Next"}
        disabled={disabled}
        onPress={onPress}
        hitSlop={14}
        style={({ pressed }) => ({ width: 32, height: 44, alignItems: "center", justifyContent: "center", opacity: disabled ? 0.25 : pressed ? 0.6 : 1 })}
      >
        <Svg width={14} height={22} viewBox="0 0 14 24">
          <Path d={dir < 0 ? "M11 3 L3 12 L11 21" : "M3 3 L11 12 L3 21"} stroke={theme.darkTeal} strokeWidth={3} fill="none" strokeLinecap="round" strokeLinejoin="round" />
        </Svg>
      </Pressable>
    );
  }
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={dir < 0 ? "Previous" : "Next"}
      disabled={disabled}
      onPress={onPress}
      hitSlop={10}
      style={({ pressed }) => ({
        width: 44,
        height: 44,
        borderRadius: 22,
        backgroundColor: theme.teal,
        alignItems: "center",
        justifyContent: "center",
        opacity: disabled ? 0.25 : pressed ? 0.75 : 1,
      })}
    >
      <Svg width={20} height={20} viewBox="0 0 24 24">
        <Path d={dir < 0 ? "M15 4 L7 12 L15 20" : "M9 4 L17 12 L9 20"} stroke="white" strokeWidth={3.4} fill="none" strokeLinecap="round" strokeLinejoin="round" />
      </Svg>
    </Pressable>
  );
}

export function Segmented<V extends string>({
  options,
  value,
  onChange,
}: {
  options: { value: V; label: string; caption?: string }[];
  value: V;
  onChange: (v: V) => void;
}) {
  return (
    <View style={{ flexDirection: "row", backgroundColor: "white", borderRadius: 999, padding: 4, borderWidth: 2, borderColor: theme.track }}>
      {options.map((o) => {
        const on = o.value === value;
        return (
          <Pressable
            key={o.value}
            accessibilityRole="button"
            accessibilityState={{ selected: on }}
            onPress={() => onChange(o.value)}
            style={{ flex: 1, alignItems: "center", borderRadius: 999, paddingVertical: 6, backgroundColor: on ? theme.teal : "transparent" }}
          >
            <T style={{ fontFamily: fonts.bold, fontSize: 15, color: on ? "white" : theme.darkTeal }}>{o.label}</T>
            {o.caption && <T style={{ fontFamily: fonts.semi, fontSize: 11, color: on ? "rgba(255,255,255,0.9)" : theme.body }}>{o.caption}</T>}
          </Pressable>
        );
      })}
    </View>
  );
}

/** Small glossy bubble, used as a numbered badge and in the theme icons. */
export function Ball({ size, color, children }: { size: number; color: string; children?: ReactNode }) {
  return (
    <View style={{ width: size, height: size, borderRadius: size / 2, backgroundColor: color, alignItems: "center", justifyContent: "center" }}>
      <View
        style={{
          position: "absolute",
          top: size * 0.14,
          left: size * 0.2,
          width: size * 0.28,
          height: size * 0.17,
          borderRadius: size,
          backgroundColor: "rgba(255,255,255,0.45)",
        }}
      />
      {children}
    </View>
  );
}

export function ThemeIcon({ icon, size = 48 }: { icon: IconName; size?: number }) {
  return (
    <View style={{ width: size, height: size, borderRadius: size / 2, backgroundColor: theme.teal, alignItems: "center", justifyContent: "center" }}>
      <Svg width={size * 0.62} height={size * 0.62} viewBox="0 0 32 32">
        {icon === "colors" && (
          <>
            <Circle cx="12" cy="12" r="8" fill="#EE5A6F" />
            <Circle cx="20" cy="12" r="8" fill="#F5C82E" opacity={0.9} />
            <Circle cx="16" cy="19" r="8" fill="#5B9BE6" opacity={0.85} />
          </>
        )}
        {icon === "family" && (
          <>
            <Circle cx="10" cy="9" r="4.5" fill="white" />
            <Circle cx="22" cy="9" r="4.5" fill="white" />
            <Rect x="4" y="15" width="12" height="12" rx="6" fill="white" />
            <Rect x="16" y="15" width="12" height="12" rx="6" fill="white" />
          </>
        )}
        {icon === "animals" && (
          <>
            <Circle cx="16" cy="21" r="7" fill="white" />
            <Circle cx="7" cy="13" r="3.4" fill="white" />
            <Circle cx="12.5" cy="7.5" r="3.4" fill="white" />
            <Circle cx="19.5" cy="7.5" r="3.4" fill="white" />
            <Circle cx="25" cy="13" r="3.4" fill="white" />
          </>
        )}
        {icon === "food" && (
          <>
            <Circle cx="16" cy="19" r="10" fill="white" />
            <Rect x="15" y="3" width="2.6" height="7" rx="1.3" fill="white" />
            <Path d="M18 7 C21 3, 26 4, 26 4 C25 8, 21 9, 18 8 Z" fill="white" />
          </>
        )}
      </Svg>
    </View>
  );
}

export function hexA(hex: string, alpha: number) {
  const n = parseInt(hex.slice(1), 16);
  return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${alpha})`;
}

const styles = StyleSheet.create({
  hill: { position: "absolute", borderRadius: 999 },
  card: {
    backgroundColor: "white",
    borderRadius: 24,
    borderWidth: 3,
    borderColor: theme.teal,
    padding: 18,
    shadowColor: "#2B8C7E",
    shadowOpacity: 0.12,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 4 },
    elevation: 3,
  },
});
