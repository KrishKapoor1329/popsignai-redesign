import { useEffect } from "react";
import { Stack } from "expo-router";
import { useFonts } from "expo-font";
import { Nunito_400Regular } from "@expo-google-fonts/nunito/400Regular";
import { Nunito_600SemiBold } from "@expo-google-fonts/nunito/600SemiBold";
import { Nunito_700Bold } from "@expo-google-fonts/nunito/700Bold";
import { Nunito_800ExtraBold } from "@expo-google-fonts/nunito/800ExtraBold";
import * as SplashScreen from "expo-splash-screen";
import { StatusBar } from "expo-status-bar";
import { SafeAreaProvider } from "react-native-safe-area-context";
import { StoreProvider, useStore } from "../state/store";
import { fonts, theme } from "../theme";

SplashScreen.preventAutoHideAsync().catch(() => {});

function Root() {
  const store = useStore();
  const [fontsLoaded, fontError] = useFonts({
    [fonts.regular]: Nunito_400Regular,
    [fonts.semi]: Nunito_600SemiBold,
    [fonts.bold]: Nunito_700Bold,
    [fonts.extra]: Nunito_800ExtraBold,
  });
  const ready = (fontsLoaded || !!fontError) && store.loaded;

  useEffect(() => {
    if (ready) SplashScreen.hideAsync().catch(() => {});
  }, [ready]);

  if (!ready) return null;
  return (
    <>
      <StatusBar style="dark" />
      <Stack screenOptions={{ headerShown: false, contentStyle: { backgroundColor: theme.bg }, animation: "slide_from_right" }}>
        <Stack.Screen name="play/[id]" options={{ gestureEnabled: false, animation: "fade" }} />
        <Stack.Screen name="howto" options={{ presentation: "fullScreenModal", animation: "slide_from_bottom" }} />
      </Stack>
    </>
  );
}

export default function Layout() {
  return (
    <SafeAreaProvider>
      <StoreProvider>
        <Root />
      </StoreProvider>
    </SafeAreaProvider>
  );
}
