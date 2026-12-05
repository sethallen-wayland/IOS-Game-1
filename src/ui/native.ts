import { Capacitor } from '@capacitor/core';
import { Haptics, ImpactStyle } from '@capacitor/haptics';
import { StatusBar, Style } from '@capacitor/status-bar';

/** True inside the installed iPhone or iPad app, false in a browser. */
export const isNative = Capacitor.isNativePlatform();

/** One-time set-up for the installed app: light status bar text over the game's dark top bar. */
export function startNative(): void {
  if (!isNative) return;
  document.documentElement.classList.add('native');
  void StatusBar.setStyle({ style: Style.Dark }).catch(() => { /* not every device has one */ });
}
let on = true;
export const setHaptics = (v: boolean) => { on = v; };
/** A short tap in the hand; does nothing in a browser. */
export function buzz(kind: 'light' | 'medium' | 'heavy' = 'light'): void {
  if (!isNative || !on) return;
  const style = kind === 'heavy' ? ImpactStyle.Heavy : kind === 'medium' ? ImpactStyle.Medium : ImpactStyle.Light;
  void Haptics.impact({ style }).catch(() => { /* optional */ });
}
