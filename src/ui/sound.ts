import { buzz } from './native';

let ctx: AudioContext | null = null;
let enabled = true;

export const setSound = (on: boolean) => { enabled = on; };

function tone(freq: number, dur: number, type: OscillatorType = 'triangle', gain = 0.06, when = 0) {
  if (!enabled) return;
  try {
    ctx ??= new (window.AudioContext || (window as any).webkitAudioContext)();
    if (ctx.state === 'suspended') void ctx.resume();
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.type = type; o.frequency.value = freq;
    const t = ctx.currentTime + when;
    g.gain.setValueAtTime(gain, t);
    g.gain.exponentialRampToValueAtTime(0.0001, t + dur);
    o.connect(g).connect(ctx.destination);
    o.start(t); o.stop(t + dur);
  } catch { /* sound is optional */ }
}

export const sfx = {
  tap: () => tone(520, 0.05, 'sine', 0.04),
  move: () => { tone(330, 0.08); buzz('light'); },
  attack: () => { buzz('heavy'); tone(140, 0.12, 'sawtooth', 0.07); tone(90, 0.18, 'square', 0.04, 0.04); },
  build: () => { buzz('medium'); tone(392, 0.09); tone(523, 0.12, 'triangle', 0.06, 0.08); },
  turn: () => { tone(262, 0.15, 'sine', 0.05); buzz('medium'); },
  learn: () => { tone(523, 0.1); tone(659, 0.1, 'triangle', 0.06, 0.09); tone(784, 0.16, 'triangle', 0.06, 0.18); },
  win: () => [523, 659, 784, 1047].forEach((f, i) => tone(f, 0.22, 'triangle', 0.07, i * 0.13)),
  lose: () => [330, 262, 196].forEach((f, i) => tone(f, 0.3, 'sine', 0.07, i * 0.18)),
};
