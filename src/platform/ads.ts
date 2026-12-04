export interface Ads {
  /** Resolves true if the player watched to the end and earned the reward. */
  showRewarded(): Promise<boolean>;
  showInterstitial(): Promise<void>;
}

/** Stand-in for an ad network: shows a placeholder for a few seconds. Replaced by the ad plugin at wrap time. */
export function createWebAds(show: (kind: 'rewarded' | 'interstitial') => Promise<boolean>): Ads {
  return {
    showRewarded: () => show('rewarded'),
    showInterstitial: async () => { await show('interstitial'); },
  };
}
