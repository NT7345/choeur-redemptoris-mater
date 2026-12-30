import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import { rmSync } from "node:fs";
import { fileURLToPath } from "node:url";

// Le site est servi par ASP.NET depuis ../wwwroot. On y écrit index.html et assets/
// sans toucher aux dossiers gérés par le serveur (uploads/, images/).
const wwwroot = fileURLToPath(new URL("../wwwroot", import.meta.url));

function cleanPreviousBuild() {
  return {
    name: "clean-previous-build",
    apply: "build",
    buildStart() {
      rmSync(`${wwwroot}/assets`, { recursive: true, force: true });
      rmSync(`${wwwroot}/index.html`, { force: true });
    }
  };
}

export default defineConfig({
  plugins: [vue(), cleanPreviousBuild()],
  build: {
    outDir: wwwroot,
    emptyOutDir: false
  },
  server: {
    port: 5173,
    // En développement, Vite relaie l'API et les fichiers téléversés vers ASP.NET.
    proxy: {
      "/api": "http://localhost:5187",
      "/uploads": "http://localhost:5187",
      "/images": "http://localhost:5187"
    }
  }
});
