// Respecte le réglage « réduire les animations » du visiteur.
export function prefersReducedMotion() {
  return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
}
