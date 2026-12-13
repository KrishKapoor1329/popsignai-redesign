/**
 * ASL sign video. Plays a real recorded sign from the PopSign ASL v2.1 dataset (CC BY 4.0, see
 * assets/signs/SOURCES.txt), looped and muted, on the dark video panel from the prototypes.
 * The speed slider sets the playback rate, so "Slow" really slows the signer down.
 */
import { useEffect, useRef, useState } from "react";
import { PanResponder, View } from "react-native";
import { useVideoPlayer, VideoView } from "expo-video";
import { CLIPS } from "../data/clips";
import { fonts, theme } from "../theme";
import { T } from "./kit";

export function SignVideo({ word, speed = 1, height = 170, showWord = false }: { word: string; speed?: number; height?: number; showWord?: boolean }) {
  return (
    <View style={{ height, borderRadius: 6, borderWidth: 5, borderColor: theme.teal, backgroundColor: theme.video, overflow: "hidden", alignItems: "center", justifyContent: "center" }}>
      {CLIPS[word] != null ? (
        // Keyed by word: each sign gets a fresh player instead of swapping sources on a live one.
        <Clip key={word} source={CLIPS[word]} speed={speed} />
      ) : (
        <T style={{ fontFamily: fonts.semi, fontSize: 12, color: "rgba(255,255,255,0.7)" }}>No video for "{word}"</T>
      )}
      {showWord && (
        <View style={{ position: "absolute", bottom: 6, paddingHorizontal: 8, paddingVertical: 2, borderRadius: 8, backgroundColor: "rgba(0,0,0,0.35)" }}>
          <T style={{ fontFamily: fonts.bold, fontSize: 14, color: "white" }}>{word}</T>
        </View>
      )}
    </View>
  );
}

function Clip({ source, speed }: { source: number; speed: number }) {
  const player = useVideoPlayer(source, (p) => {
    p.loop = true;
    p.muted = true;
    p.play();
  });
  useEffect(() => {
    player.playbackRate = speed;
  }, [player, speed]);
  return <VideoView player={player} contentFit="contain" nativeControls={false} style={{ width: "100%", height: "100%" }} />;
}

/** Slow <-> Normal playback speed control (Prototype 2 / 3). Returns 0.4..1. */
export function SpeedSlider({ value, onChange }: { value: number; onChange: (v: number) => void }) {
  const [w, setW] = useState(0);
  const thumb = 26;
  const set = (x: number) => {
    if (w <= thumb) return;
    const k = Math.max(0, Math.min(1, (x - thumb / 2) / (w - thumb)));
    onChange(0.4 + k * 0.6);
  };
  const setRef = useRef(set);
  setRef.current = set;
  const pan = useRef(
    PanResponder.create({
      onStartShouldSetPanResponder: () => true,
      onMoveShouldSetPanResponder: () => true,
      onPanResponderTerminationRequest: () => false,
      onPanResponderGrant: (e) => setRef.current(e.nativeEvent.locationX),
      onPanResponderMove: (e) => setRef.current(e.nativeEvent.locationX),
    }),
  ).current;
  const k = (value - 0.4) / 0.6;
  return (
    <View style={{ flexDirection: "row", alignItems: "center", gap: 10 }}>
      <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.body }}>Slow</T>
      <View accessibilityLabel="Video speed" onLayout={(e) => setW(e.nativeEvent.layout.width)} {...pan.panHandlers} style={{ flex: 1, height: 34, justifyContent: "center" }}>
        <View pointerEvents="none" style={{ height: 6, borderRadius: 3, backgroundColor: theme.track }} />
        <View pointerEvents="none" style={{ position: "absolute", left: 0, width: thumb / 2 + k * Math.max(0, w - thumb), height: 6, borderRadius: 3, backgroundColor: theme.teal }} />
        <View
          pointerEvents="none"
          style={{ position: "absolute", left: k * Math.max(0, w - thumb), width: thumb, height: thumb, borderRadius: thumb / 2, backgroundColor: theme.teal, borderWidth: 3, borderColor: "white" }}
        />
      </View>
      <T style={{ fontFamily: fonts.semi, fontSize: 13, color: theme.body }}>Normal</T>
    </View>
  );
}
