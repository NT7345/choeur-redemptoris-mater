import { createRouter, createWebHistory } from "vue-router";
import HomePage from "./pages/HomePage.vue";

// Mêmes adresses que la version précédente du site.
const routes = [
  { path: "/", name: "accueil", component: HomePage },
  { path: "/a-propos", name: "apropos", component: () => import("./pages/AboutPage.vue") },
  { path: "/actualites", name: "actualites", component: () => import("./pages/NewsPage.vue") },
  { path: "/actualites/:id", name: "news-detail", component: () => import("./pages/NewsDetailPage.vue"), meta: { section: "actualites" } },
  { path: "/evenements", name: "evenements", component: () => import("./pages/EventsPage.vue") },
  { path: "/evenements/:id", name: "event-detail", component: () => import("./pages/EventDetailPage.vue"), meta: { section: "evenements" } },
  { path: "/souvenirs", name: "souvenirs", component: () => import("./pages/MemoriesPage.vue") },
  { path: "/dons", name: "dons", component: () => import("./pages/DonatePage.vue") },
  { path: "/contact", name: "contact", component: () => import("./pages/ContactPage.vue") },
  { path: "/concert", component: () => import("./pages/ConcertShortcut.vue") },
  { path: "/concert/billets", component: () => import("./pages/ConcertShortcut.vue"), props: { tickets: true } },
  { path: "/admin", name: "admin", component: () => import("./admin/AdminPage.vue") },
  { path: "/:pathMatch(.*)*", redirect: "/" }
];

export const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior(to, from, saved) {
    if (saved) return saved;
    // Les ancres (#billets) sont gérées par la page, une fois le contenu chargé.
    if (to.hash) return false;
    return new Promise(resolve => setTimeout(() => resolve({ top: 0 }), 260));
  }
});
