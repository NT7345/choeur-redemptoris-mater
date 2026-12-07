import { prefersReducedMotion } from "../composables/motion.js";

// v-reveal : l'élément apparaît en douceur quand il entre dans l'écran.
//   v-reveal            → montée + fondu
//   v-reveal="'left'"   → glisse depuis la gauche ('right', 'zoom' aussi possibles)
//   v-reveal:stagger    → ses enfants apparaissent l'un après l'autre
let observer;

function getObserver() {
  if (observer) return observer;
  observer = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      entry.target.classList.add("is-revealed");
      observer.unobserve(entry.target);
    }
  }, { rootMargin: "0px 0px -8% 0px", threshold: 0.12 });
  return observer;
}

function prepareStagger(el) {
  [...el.children].forEach((child, index) => {
    child.style.setProperty("--reveal-index", String(index));
  });
}

export const reveal = {
  mounted(el, binding) {
    if (prefersReducedMotion() || !("IntersectionObserver" in window)) return;
    el.classList.add("reveal");
    if (binding.value) el.classList.add(`reveal-${binding.value}`);
    if (binding.arg === "stagger") {
      el.classList.add("reveal-stagger");
      prepareStagger(el);
    }
    getObserver().observe(el);
  },
  updated(el, binding) {
    if (binding.arg === "stagger") prepareStagger(el);
  },
  unmounted(el) {
    observer?.unobserve(el);
  }
};
