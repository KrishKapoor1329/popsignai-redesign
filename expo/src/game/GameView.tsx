import { useEffect, useRef, useState } from "react";
import { PanResponder, Platform, Pressable, StyleSheet, View, useWindowDimensions, type LayoutChangeEvent } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import Svg, { Circle, G, Polygon, Rect, Text as SvgText } from "react-native-svg";
import * as Haptics from "expo-haptics";
import { isLight, type LevelDef } from "../data/vocab";
import { fonts, theme } from "../theme";
import { ArrowButton, Card, Dots, Hills, LinkText, Pill, Stars, T, type } from "../ui/kit";
import { SignVideo } from "../ui/SignVideo";
import { Game, MAX_ANGLE, aimDots, direction, type Point, type Snap, type Stats } from "./logic";

export interface GameResult {
  result: "win" | "lose" | "quit";
  stars: number;
  stats: Stats;
  movesLeft: number;
}

function buzz(style: Haptics.ImpactFeedbackStyle) {
  Haptics.impactAsync(style).catch(() => {});
}

function bubbleFont(word: string, radius: number) {
  const byCap = radius * 0.56;
  const byLen = (radius * 1.7) / Math.max(1, word.length * 0.52);
  return Math.max(5, Math.min(byCap, byLen));
}

/** Cannon centre, muzzle and button positions, in the same units as the Unity layout. */
function rig(fieldW: number, fieldH: number, controlsH: number, u: number, angle: number, redesign: boolean) {
  const base = (redesign ? 350 : 250) * u;
  const barrel = 200 * u;
  const cannonY = fieldH + (controlsH - base);
  const rad = (angle * Math.PI) / 180;
  const tipX = fieldW / 2 + Math.sin(rad) * barrel;
  const tipY = cannonY - Math.cos(rad) * barrel;
  const muzzle: Point = { x: tipX - fieldW / 2, y: -tipY };
  return {
    barrel,
    barrelW: 130 * u,
    cannonR: 145 * u,
    shootR: 90 * u,
    cannonY,
    muzzle,
    shootCenterY: cannonY + 40 * u,
    rowY: fieldH + (controlsH - ((redesign ? 350 : 250) + 40) * u),
  };
}

function BubbleGlyph({ cx, cy, r, word, color, alpha = 1, scale = 1 }: { cx: number; cy: number; r: number; word: string; color: string; alpha?: number; scale?: number }) {
  const fontSize = bubbleFont(word, r);
  const light = isLight(color);
  return (
    <G opacity={alpha} transform={`translate(${cx}, ${cy}) scale(${scale})`}>
      <Circle r={r * 0.98} fill={color} stroke={light ? "#C9D3D0" : "none"} strokeWidth={light ? 1.5 : 0} />
      <Circle cx={r * 0.32} cy={-r * 0.32} r={r * 0.2} fill={light ? "rgba(0,0,0,0.06)" : "rgba(255,255,255,0.38)"} />
      <SvgText
        fill={light ? theme.body : "white"}
        stroke={light ? "none" : "rgba(0,0,0,0.35)"}
        strokeWidth={light ? 0 : 0.6}
        fontSize={fontSize}
        fontFamily={fonts.bold}
        textAnchor="middle"
        alignmentBaseline="central"
        y={fontSize * 0.05}
      >
        {word}
      </SvgText>
    </G>
  );
}

const TUTORIAL = [
  { title: "Watch the sign", body: (w: string) => `The video shows a sign. This one is “${w}”. In the full app a real signer plays here.`, at: "top", next: true },
  { title: "Find the match", body: (w: string) => `Look for the “${w}” bubbles on the board. Your bubble at the cannon is the same colour.`, at: "top", next: true },
  { title: "Aim", body: () => "Drag the slider. The white dots show exactly where your bubble will go, bounces included.", at: "bottom", next: false },
  { title: "Shoot", body: () => "Tap Shoot.", at: "bottom", next: false },
  { title: "Pop!", body: () => "3 or more matching bubbles pop, and anything left hanging falls. Don't know a sign? Tap Skip.", at: "top", next: true },
] as const;

export function GameView({
  level,
  redesign,
  tutorial,
  onResult,
  onTutorialDone,
  onNext,
  onLevels,
  onPractice,
  onHowTo,
}: {
  level: LevelDef;
  redesign: boolean;
  tutorial: boolean;
  onResult: (r: GameResult) => void;
  onTutorialDone: () => void;
  onNext?: () => void;
  onLevels: () => void;
  onPractice: () => void;
  onHowTo: () => void;
}) {
  const { width } = useWindowDimensions();
  const insets = useSafeAreaInsets();
  const u = Math.min(width, 560) / 1080;
  const game = useRef<Game | null>(null);
  if (!game.current) {
    game.current = new Game({ wordCount: level.words.length, rows: level.rows, moves: level.moves, seed: level.seed }, redesign);
  }
  const g = game.current;
  const [snap, setSnap] = useState<Snap>(() => g.snapshot());
  const [field, setField] = useState({ w: 0, h: 0 });
  const [coach, setCoach] = useState(tutorial && redesign ? 0 : -1);
  const [reviewIndex, setReviewIndex] = useState(0);
  const reported = useRef(false);
  const coachStart = useRef({ angle: 0, shot: 0 });
  const refresh = () => setSnap(g.snapshot());

  useEffect(() => {
    let frame = 0;
    let last = performance.now();
    const loop = (now: number) => {
      const dt = (now - last) / 1000;
      last = now;
      const before = g.popped;
      const hadModal = g.modal;
      if (g.tick(dt)) {
        if (g.popped > before) buzz(Haptics.ImpactFeedbackStyle.Medium);
        if (!hadModal && g.modal?.kind === "win") buzz(Haptics.ImpactFeedbackStyle.Heavy);
        setSnap(g.snapshot());
      }
      frame = requestAnimationFrame(loop);
    };
    frame = requestAnimationFrame(loop);
    return () => cancelAnimationFrame(frame);
  }, [g]);

  // Report a finished level exactly once.
  useEffect(() => {
    const m = snap.modal;
    if (!m || (m.kind !== "win" && m.kind !== "lose") || reported.current) return;
    reported.current = true;
    onResult({ result: m.kind, stars: m.kind === "win" ? m.stars : 0, stats: snap.stats, movesLeft: snap.moves });
  }, [snap.modal, snap.stats, snap.moves, onResult]);

  // Interactive tutorial: steps 2 and 3 advance when the player actually aims and shoots.
  useEffect(() => {
    if (coach === 2 && Math.abs(snap.angle - coachStart.current.angle) > 6) setCoach(3);
    if (coach === 3 && g.shotSerial > coachStart.current.shot) setCoach(4);
  }, [coach, snap.angle, snap.phase, g]);
  useEffect(() => {
    coachStart.current = { angle: g.angle, shot: g.shotSerial };
  }, [coach, g]);

  const controlsH = (redesign ? 560 : 440) * u;
  const layout = rig(field.w, field.h, controlsH, u, snap.angle, redesign);
  const layoutRef = useRef(layout);
  layoutRef.current = layout;
  const coachBlocksShot = coach >= 0 && coach < 3;

  function fire() {
    if (coachBlocksShot) return;
    if (g.shoot(layoutRef.current.muzzle)) {
      buzz(Haptics.ImpactFeedbackStyle.Light);
      refresh();
    }
  }
  const fireRef = useRef(fire);
  fireRef.current = fire;

  useEffect(() => {
    if (Platform.OS !== "web") return;
    const onKey = (event: KeyboardEvent) => {
      if (event.code === "Space") {
        event.preventDefault();
        fireRef.current();
      } else if (event.key === "ArrowLeft") {
        g.setAngle(g.angle - 3, true);
        refresh();
      } else if (event.key === "ArrowRight") {
        g.setAngle(g.angle + 3, true);
        refresh();
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [g]);

  function onField(event: LayoutChangeEvent) {
    const { width: w, height: h } = event.nativeEvent.layout;
    setField((prev) => (Math.abs(prev.w - w) < 0.5 && Math.abs(prev.h - h) < 0.5 ? prev : { w, h }));
    if (g.resize(w, h)) refresh();
  }

  const canShoot = snap.ready && snap.phase === "aim" && !snap.over && !snap.modal && !coachBlocksShot;
  const dots = snap.ready && snap.phase === "aim" && !snap.over && !snap.modal && snap.radius > 0
    ? aimDots(g.grid.tracePath(layout.muzzle, direction(snap.angle)), snap.radius)
    : [];
  const dotR = Math.max(4, Math.max(14 * u, snap.radius * 0.32) / 2);
  const toSvg = (p: Point) => ({ x: field.w / 2 + p.x, y: -p.y });
  const word = level.words[snap.nextWord] ?? "";
  const color = (i: number) => level.colors[i] ?? theme.grey;

  return (
    <View style={styles.root}>
      <Hills />
      <View style={{ flex: 1, paddingTop: insets.top + 4, paddingBottom: insets.bottom, width: "100%", maxWidth: 560, alignSelf: "center" }}>
        {/* HUD: sign video on the left, menu buttons on the right (same layout as the original). */}
        <View style={{ height: 300 * u, flexDirection: "row", paddingHorizontal: 28 * u, gap: 28 * u }}>
          <View style={{ flex: 1 }}>
            <SignVideo word={word} height={300 * u} />
            <View style={styles.wordTag}>
              <T style={{ fontFamily: fonts.semi, fontSize: 13, color: "white" }}>
                sign: <T style={{ fontFamily: fonts.extra }}>{word}</T>
              </T>
            </View>
          </View>
          <View style={{ width: 340 * u, height: 300 * u, justifyContent: "space-between" }}>
            <HudButton label="Pause" u={u} onPress={() => { g.pause(); refresh(); }} />
            <HudButton label="Review Signs" u={u} onPress={() => { setReviewIndex(0); g.review(); refresh(); }} />
            <HudButton label="How To Play" u={u} onPress={() => { g.pause(); refresh(); onHowTo(); }} />
          </View>
        </View>

        {/* Progress: how much of the board is cleared. */}
        <View style={{ height: 22, justifyContent: "center", marginTop: 6 }}>
          <View style={{ height: 12 * Math.max(u, 0.8), backgroundColor: "white", borderRadius: 6, marginHorizontal: 14, overflow: "hidden" }}>
            <View style={{ width: `${snap.progress * 100}%`, height: "100%", backgroundColor: theme.darkTeal }} />
          </View>
        </View>

        <View style={{ flex: 1 }} collapsable={false}>
          <View style={{ flex: 1 }} collapsable={false} onLayout={onField} />
          <View style={{ height: controlsH }} />
          {field.w > 0 && (
            <Svg width={field.w} height={field.h + controlsH} style={StyleSheet.absoluteFill} pointerEvents="none">
              {snap.showBoard && (
                <Rect x={(field.w - snap.gridWidth) / 2 - 8} y={4} width={snap.gridWidth + 16} height={Math.max(0, field.h - 8)} rx={16} fill="rgba(255,255,255,0.55)" />
              )}
              {snap.bubbles.map((b) => {
                const p = toSvg(b);
                return <BubbleGlyph key={b.id} cx={p.x} cy={p.y} r={snap.radius} word={level.words[b.word]} color={color(b.word)} />;
              })}
              {snap.effects.map((e) => {
                const p = toSvg(e);
                if (e.kind === "text") {
                  const fs = Math.max(16, snap.radius * 0.8);
                  // White outline drawn underneath, then the teal fill, so the text reads over any bubble.
                  return (
                    <G key={`t${e.id}`} opacity={e.alpha}>
                      <SvgText x={p.x} y={p.y} fill="white" stroke="white" strokeWidth={5} strokeLinejoin="round" fontSize={fs} fontFamily={fonts.extra} textAnchor="middle">
                        {e.text}
                      </SvgText>
                      <SvgText x={p.x} y={p.y} fill={theme.darkTeal} fontSize={fs} fontFamily={fonts.extra} textAnchor="middle">
                        {e.text}
                      </SvgText>
                    </G>
                  );
                }
                if (e.kind === "drop") {
                  return <BubbleGlyph key={`d${e.id}`} cx={p.x} cy={p.y} r={snap.radius} word={level.words[e.word]} color={color(e.word)} alpha={e.alpha} />;
                }
                const scale = e.k < 0 ? 1 : (1 + 0.25 * e.k) * (1 - e.k * e.k);
                const alpha = e.k < 0 ? 1 : 1 - e.k;
                return (
                  <G key={`p${e.id}`}>
                    {e.k >= 0 && (
                      <Circle cx={p.x} cy={p.y} r={snap.radius * (1 + 1.1 * e.k)} fill="none" stroke={`rgba(255,255,255,${alpha})`} strokeWidth={Math.max(2, snap.radius * 0.08)} />
                    )}
                    <BubbleGlyph cx={p.x} cy={p.y} r={snap.radius} word={level.words[e.word]} color={color(e.word)} alpha={alpha} scale={scale} />
                  </G>
                );
              })}
              {dots.map((dot, i) => {
                const p = toSvg(dot);
                return <Circle key={i} cx={p.x} cy={p.y} r={dotR} fill="rgba(255,255,255,0.95)" />;
              })}
              {snap.flying && (
                <G>
                  <Circle cx={toSvg(snap.flying).x} cy={toSvg(snap.flying).y} r={snap.radius * 0.98} fill={color(snap.flying.word)} />
                  <Circle cx={toSvg(snap.flying).x} cy={toSvg(snap.flying).y} r={snap.radius * 0.98} fill="none" stroke="white" strokeWidth={3} />
                </G>
              )}
              {snap.radius > 0 && (
                <G transform={`translate(${field.w / 2}, ${layout.cannonY}) rotate(${snap.angle})`}>
                  <Rect x={-layout.barrelW / 2} y={-layout.barrel} width={layout.barrelW} height={layout.barrel} rx={layout.barrelW / 2} fill={theme.purple} />
                </G>
              )}
              <Circle cx={field.w / 2} cy={layout.cannonY} r={layout.cannonR} fill={theme.purple} />
              <Circle cx={field.w / 2 + layout.cannonR * 0.28} cy={layout.cannonY - layout.cannonR * 0.28} r={layout.cannonR * 0.22} fill="rgba(255,255,255,0.16)" />
              {snap.phase === "aim" && !snap.over && snap.radius > 0 && (
                <G transform={`translate(${field.w / 2}, ${layout.cannonY}) rotate(${snap.angle})`}>
                  <Circle cy={-layout.barrel} r={snap.radius * 0.98} fill={color(snap.nextWord)} />
                  <Circle cy={-layout.barrel} r={snap.radius * 0.98} fill="none" stroke="white" strokeWidth={Math.max(2, 4 * u)} />
                </G>
              )}
            </Svg>
          )}
          {field.h > 0 && (
            <View pointerEvents="box-none" style={[StyleSheet.absoluteFill, { top: field.h }]}>
              {/* Moves left, and the stars you'd get if you cleared the board now. */}
              <View pointerEvents="none" style={{ position: "absolute", left: 28 * u, top: layout.rowY - field.h - 52 * u, gap: 2 }}>
                <T style={{ color: theme.darkTeal, fontFamily: fonts.bold, fontSize: Math.max(15, 46 * u) }}>{snap.moves} moves left</T>
                <Stars count={snap.starsNow} size={Math.max(14, 40 * u)} />
              </View>
              {redesign && (
                <Pressable
                  accessibilityRole="button"
                  accessibilityLabel="Skip this word"
                  disabled={!snap.canSkip || coachBlocksShot}
                  onPress={() => {
                    if (g.skip()) {
                      buzz(Haptics.ImpactFeedbackStyle.Light);
                      refresh();
                    }
                  }}
                  style={({ pressed }) => ({
                    position: "absolute",
                    right: 28 * u,
                    top: layout.rowY - field.h - 40 * u,
                    paddingHorizontal: 16,
                    height: Math.max(36, 92 * u),
                    borderRadius: 999,
                    backgroundColor: "white",
                    borderWidth: 2.5,
                    borderColor: theme.teal,
                    alignItems: "center",
                    justifyContent: "center",
                    opacity: !snap.canSkip || coachBlocksShot ? 0.4 : pressed ? 0.7 : 1,
                  })}
                >
                  <T style={{ fontFamily: fonts.bold, fontSize: Math.max(14, 38 * u), color: theme.darkTeal }}>Skip ({snap.skipsLeft})</T>
                </Pressable>
              )}
              {redesign ? (
                <AimSlider u={u} angle={snap.angle} hint={snap.hint} onAngle={(a) => { g.setAngle(a, true); refresh(); }} />
              ) : (
                <ArrowButtons u={u} width={field.w} controlsH={controlsH} onDown={(d) => { g.pointerDown(d); refresh(); }} onUp={(d) => g.pointerUp(d)} />
              )}
              <Pressable
                accessibilityRole="button"
                accessibilityLabel="Shoot"
                onPress={fire}
                style={({ pressed }) => ({
                  position: "absolute",
                  left: field.w / 2 - layout.shootR,
                  top: layout.shootCenterY - field.h - layout.shootR,
                  width: layout.shootR * 2,
                  height: layout.shootR * 2,
                  borderRadius: layout.shootR,
                  backgroundColor: theme.shoot,
                  borderWidth: Math.max(3, 5 * u),
                  borderColor: "white",
                  alignItems: "center",
                  justifyContent: "center",
                  opacity: !canShoot ? 0.55 : pressed ? 0.85 : 1,
                })}
              >
                <T style={{ color: "white", fontFamily: fonts.extra, fontSize: 46 * u }}>Shoot</T>
              </Pressable>
            </View>
          )}
          {coach >= 0 && coach < TUTORIAL.length && !snap.modal && field.h > 0 && (
            <CoachCard
              step={coach}
              word={word}
              top={TUTORIAL[coach].at === "top" ? 10 : undefined}
              bottom={TUTORIAL[coach].at === "bottom" ? controlsH + 8 : undefined}
              onNext={() => {
                if (coach === TUTORIAL.length - 1) {
                  setCoach(-1);
                  onTutorialDone();
                } else setCoach(coach + 1);
              }}
              onSkip={() => {
                setCoach(-1);
                onTutorialDone();
              }}
            />
          )}
        </View>
      </View>

      {snap.modal && (
        <View style={styles.dim}>
          {snap.modal.kind === "review" ? (
            <ReviewCard
              level={level}
              index={reviewIndex}
              onIndex={setReviewIndex}
              onClose={() => { g.resume(); refresh(); }}
            />
          ) : (
            <Card style={{ width: "100%", maxWidth: 420, alignItems: "stretch", gap: 12 }}>
              {snap.modal.kind === "pause" && (
                <>
                  <T style={styles.modalTitle}>Paused</T>
                  <T style={styles.modalBody}>{level.theme.name} · Level {level.number}</T>
                  <Pill label="Resume" onPress={() => { g.resume(); refresh(); }} />
                  <Pill label="Restart level" variant="outline" onPress={() => { reported.current = false; g.restart(); refresh(); }} />
                  <Pill label="How to play" variant="outline" onPress={onHowTo} />
                  <Pill
                    label="Quit to levels"
                    variant="ghost"
                    onPress={() => {
                      if (!reported.current) onResult({ result: "quit", stars: 0, stats: g.stats, movesLeft: g.moves });
                      reported.current = true;
                      onLevels();
                    }}
                  />
                </>
              )}
              {snap.modal.kind === "win" && (
                <>
                  <T style={styles.modalTitle}>LEVEL CLEARED!</T>
                  <View style={{ alignItems: "center" }}>
                    <Stars count={snap.modal.stars} size={54} gap={8} />
                  </View>
                  <T style={styles.modalBody}>
                    {snap.moves} moves left · {snap.stats.misses} missed {snap.stats.misses === 1 ? "shot" : "shots"}
                    {snap.stats.skips > 0 ? ` · ${snap.stats.skips} skipped` : ""}
                  </T>
                  <T style={[styles.modalBody, { fontSize: 13 }]}>Words practised: {level.words.join(", ")}</T>
                  {onNext ? <Pill label="Next Level" onPress={onNext} /> : <T style={styles.modalBody}>You finished this theme!</T>}
                  <Pill label="Level select" variant="outline" onPress={onLevels} />
                </>
              )}
              {snap.modal.kind === "lose" && (
                <>
                  <T style={styles.modalTitle}>{snap.modal.title}</T>
                  <T style={styles.modalBody}>{snap.modal.body}</T>
                  <Pill label="Try again" onPress={() => { reported.current = false; g.restart(); refresh(); }} />
                  <Pill label="Practice the words" variant="outline" onPress={onPractice} />
                  <Pill label="Level select" variant="ghost" onPress={onLevels} />
                </>
              )}
            </Card>
          )}
        </View>
      )}
    </View>
  );
}

function HudButton({ label, u, onPress }: { label: string; u: number; onPress: () => void }) {
  const h = 84 * u;
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => ({ height: h, borderRadius: h / 2, backgroundColor: theme.teal, alignItems: "center", justifyContent: "center", paddingHorizontal: 8, opacity: pressed ? 0.8 : 1 })}
    >
      <T numberOfLines={1} adjustsFontSizeToFit minimumFontScale={0.6} style={{ color: "white", fontFamily: fonts.bold, fontSize: 38 * u }}>
        {label}
      </T>
    </Pressable>
  );
}

/** Prototype 2's review card: "Example 1 of 5 · Review", word, video, dots, Continue, "Skip review". */
function ReviewCard({ level, index, onIndex, onClose }: { level: LevelDef; index: number; onIndex: (i: number) => void; onClose: () => void }) {
  const n = level.words.length;
  const word = level.words[index];
  return (
    <Card style={{ width: "100%", maxWidth: 420, gap: 12 }}>
      <View style={{ flexDirection: "row", justifyContent: "space-between", alignItems: "flex-start" }}>
        <View>
          <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.body }}>Example {index + 1} of {n}</T>
          <T style={type.cardTitle}>Review</T>
        </View>
        <LinkText label="Skip review" onPress={onClose} />
      </View>
      <T style={{ fontFamily: fonts.bold, fontSize: 30, color: theme.body, textAlign: "center" }}>{word}</T>
      <SignVideo word={word} height={180} />
      <View style={{ flexDirection: "row", alignItems: "center", justifyContent: "space-between" }}>
        <ArrowButton plain dir={-1} disabled={index === 0} onPress={() => onIndex(index - 1)} />
        <Dots count={n} index={index} />
        <ArrowButton plain dir={1} disabled={index === n - 1} onPress={() => onIndex(index + 1)} />
      </View>
      <Pill label="Continue" onPress={onClose} />
    </Card>
  );
}

function CoachCard({ step, word, top, bottom, onNext, onSkip }: { step: number; word: string; top?: number; bottom?: number; onNext: () => void; onSkip: () => void }) {
  const s = TUTORIAL[step];
  return (
    <View pointerEvents="box-none" style={{ position: "absolute", left: 14, right: 14, top, bottom, alignItems: "center" }}>
      <View style={styles.coach}>
        <View style={{ flexDirection: "row", justifyContent: "space-between", alignItems: "center" }}>
          <T style={{ fontFamily: fonts.bold, fontSize: 11, color: theme.darkTeal, letterSpacing: 0.6 }}>
            TUTORIAL · STEP {step + 1} OF {TUTORIAL.length}
          </T>
          <LinkText label="Skip tutorial" onPress={onSkip} />
        </View>
        <T style={{ fontFamily: fonts.extra, fontSize: 20, color: theme.navy }}>{s.title}</T>
        <T style={{ fontFamily: fonts.semi, fontSize: 14, color: theme.body, lineHeight: 19 }}>{s.body(word)}</T>
        {s.next ? (
          <View style={{ alignItems: "flex-end" }}>
            <Pill label={step === TUTORIAL.length - 1 ? "Got it" : "Next"} size="sm" onPress={onNext} />
          </View>
        ) : (
          <T style={{ fontFamily: fonts.bold, fontSize: 12, color: theme.teal }}>{step === 2 ? "↓ Try the slider below" : "↓ Tap the green button"}</T>
        )}
      </View>
    </View>
  );
}

function AimSlider({ u, angle, hint, onAngle }: { u: number; angle: number; hint: boolean; onAngle: (angle: number) => void }) {
  const [trackW, setTrackW] = useState(0);
  const thumb = 116 * u;
  const pick = (x: number) => {
    if (trackW <= thumb) return;
    const t = Math.max(0, Math.min(1, (x - thumb / 2) / (trackW - thumb)));
    onAngle(-MAX_ANGLE + t * MAX_ANGLE * 2);
  };
  const pickRef = useRef(pick);
  pickRef.current = pick;
  const pan = useRef(
    PanResponder.create({
      onStartShouldSetPanResponder: () => true,
      onMoveShouldSetPanResponder: () => true,
      onPanResponderTerminationRequest: () => false,
      onPanResponderGrant: (event) => pickRef.current(event.nativeEvent.locationX),
      onPanResponderMove: (event) => pickRef.current(event.nativeEvent.locationX),
    }),
  ).current;
  const t = (angle + MAX_ANGLE) / (MAX_ANGLE * 2);
  const thumbLeft = trackW > 0 ? t * Math.max(0, trackW - thumb) : 0;
  const thumbCenter = thumbLeft + thumb / 2;
  const mid = trackW / 2;

  return (
    <View
      accessibilityLabel="Aim"
      onLayout={(event) => setTrackW(event.nativeEvent.layout.width)}
      {...pan.panHandlers}
      style={{ position: "absolute", left: 40 * u, right: 40 * u, bottom: 16 * u, height: 156 * u }}
    >
      <T pointerEvents="none" style={{ textAlign: "center", color: theme.darkTeal, fontFamily: fonts.semi, fontSize: 32 * u, opacity: hint ? 1 : 0 }}>
        Slide to aim
      </T>
      <View pointerEvents="none" style={{ position: "absolute", left: 0, right: 0, bottom: 36 * u, height: 30 * u, justifyContent: "center" }}>
        <View style={{ height: 30 * u, borderRadius: 15 * u, backgroundColor: theme.track }} />
        {trackW > 0 && (
          <View style={{ position: "absolute", left: Math.min(mid, thumbCenter), width: Math.abs(thumbCenter - mid), height: 30 * u, borderRadius: 15 * u, backgroundColor: theme.teal }} />
        )}
        <View style={{ position: "absolute", left: mid - 4 * u, top: -12 * u, width: 8 * u, height: 54 * u, borderRadius: 4 * u, backgroundColor: theme.darkTeal }} />
      </View>
      <View
        pointerEvents="none"
        style={{
          position: "absolute",
          left: trackW > 0 ? thumbLeft : "50%",
          marginLeft: trackW > 0 ? 0 : -thumb / 2,
          bottom: 36 * u + 15 * u - thumb / 2,
          width: thumb,
          height: thumb,
          borderRadius: thumb / 2,
          backgroundColor: theme.teal,
          borderWidth: Math.max(3, 6 * u),
          borderColor: "white",
          alignItems: "center",
          justifyContent: "center",
        }}
      >
        <View style={{ transform: [{ rotate: `${angle}deg` }] }}>
          <Svg width={58 * u} height={58 * u} viewBox="0 0 64 64">
            <Polygon points="32,6 50,30 40,30 40,56 24,56 24,30 14,30" fill="white" />
          </Svg>
        </View>
      </View>
    </View>
  );
}

function ArrowButtons({ u, width, controlsH, onDown, onUp }: { u: number; width: number; controlsH: number; onDown: (dir: -1 | 1) => void; onUp: (dir: -1 | 1) => void }) {
  const size = 170 * u;
  const top = controlsH - 120 * u - size / 2;
  return (
    <>
      {([-1, 1] as const).map((dir) => (
        <Pressable
          key={dir}
          accessibilityRole="button"
          accessibilityLabel={dir < 0 ? "Aim left" : "Aim right"}
          onPressIn={() => onDown(dir)}
          onPressOut={() => onUp(dir)}
          style={{
            position: "absolute",
            top,
            left: width / 2 + dir * 340 * u - size / 2,
            width: size,
            height: size,
            borderRadius: size / 2,
            backgroundColor: "white",
            borderWidth: Math.max(3, 8 * u),
            borderColor: theme.hill,
            alignItems: "center",
            justifyContent: "center",
          }}
        >
          <View style={{ transform: [{ rotate: dir < 0 ? "-90deg" : "90deg" }] }}>
            <Svg width={70 * u} height={70 * u} viewBox="0 0 64 64">
              <Polygon points="32,8 54,52 10,52" fill={theme.hill} />
            </Svg>
          </View>
        </Pressable>
      ))}
    </>
  );
}

const styles = StyleSheet.create({
  root: { flex: 1, backgroundColor: theme.bg, overflow: "hidden" },
  wordTag: { position: "absolute", bottom: 8, alignSelf: "center", backgroundColor: "rgba(0,0,0,0.35)", borderRadius: 999, paddingHorizontal: 10, paddingVertical: 2 },
  dim: { position: "absolute", top: 0, right: 0, bottom: 0, left: 0, backgroundColor: "rgba(26,38,36,0.45)", alignItems: "center", justifyContent: "center", padding: 18 },
  modalTitle: { fontFamily: fonts.extra, fontSize: 28, color: theme.teal, textAlign: "center" },
  modalBody: { fontFamily: fonts.semi, fontSize: 15, color: theme.body, textAlign: "center" },
  coach: {
    width: "100%",
    maxWidth: 420,
    backgroundColor: "white",
    borderRadius: 18,
    borderWidth: 3,
    borderColor: theme.gold,
    padding: 14,
    gap: 6,
    shadowColor: "#000",
    shadowOpacity: 0.18,
    shadowRadius: 10,
    shadowOffset: { width: 0, height: 4 },
    elevation: 6,
  },
});
