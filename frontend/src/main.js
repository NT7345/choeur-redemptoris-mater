import { createApp } from "vue";
import App from "./App.vue";
import { router } from "./router.js";
import { reveal } from "./directives/reveal.js";
import "./styles/base.css";
import "./styles/motion.css";
import "./styles/sections.css";

createApp(App)
  .use(router)
  .directive("reveal", reveal)
  .mount("#app");
