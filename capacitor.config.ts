import type { CapacitorConfig } from '@capacitor/cli';

const config: CapacitorConfig = {
  // Change this to your own reverse-domain identifier before the first App Store upload; it cannot change afterwards.
  appId: 'com.example.meridian',
  appName: 'Meridian',
  webDir: 'dist',
  backgroundColor: '#0e1719',
  ios: { contentInset: 'never', backgroundColor: '#0e1719', scrollEnabled: false, allowsLinkPreview: false },
  plugins: { StatusBar: { overlaysWebView: true, style: 'DARK' } },
};

export default config;
