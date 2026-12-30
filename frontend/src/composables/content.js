import { reactive, ref, computed } from "vue";
import { request } from "./api.js";

// Contenu public du site (/api/content), partagé par toutes les pages.
export const site = reactive({
  news: [],
  events: [],
  choirPhotos: [],
  whatsapp: "243971023985",
  donationPaymentDetails: {},
  currency: { code: "USD", cdfPerUsd: 2400 },
  paymentsEnabled: false,
  practiceLocation: "",
  rehearsalSchedule: "",
  socialLinks: {},
  paymentProvider: null,
  paymentSandbox: false,
  developmentMode: false,
  logoUrl: ""
});
export const contentLoaded = ref(false);
export const contentError = ref("");

export async function loadContent() {
  try {
    const data = await request("/api/content");
    Object.assign(site, {
      news: [],
      events: [],
      choirPhotos: [],
      donationPaymentDetails: {},
      ...data
    });
    contentError.value = "";
  } catch (error) {
    contentError.value = error.message;
  } finally {
    contentLoaded.value = true;
  }
}

export const whatsappUrl = computed(() => `https://wa.me/${encodeURIComponent(site.whatsapp || "243971023985")}`);

// Horloge partagée : fait vivre les comptes à rebours et l'état des concerts.
export const now = ref(Date.now());
setInterval(() => { now.value = Date.now(); }, 1000);

export const EVENT_DURATION_MS = 4 * 60 * 60 * 1000;
export const TICKET_SALES_DURATION_MS = 2 * 60 * 60 * 1000;

export function eventStatus(startDate, at = now.value) {
  const start = new Date(startDate).getTime();
  if (at < start) return "upcoming";
  if (at < start + EVENT_DURATION_MS) return "in-progress";
  return "past";
}

export function ticketSalesState(startDate, at = now.value) {
  return at < new Date(startDate).getTime() + TICKET_SALES_DURATION_MS ? "open" : "closed";
}

export const sortedEvents = computed(() => [...site.events].sort((a, b) => new Date(a.date) - new Date(b.date)));

// Événement épinglé par l'équipe, tant qu'il n'est pas terminé.
export const pinnedEvent = computed(() => site.events.find(event => event.isPinned && eventStatus(event.date) !== "past") || null);

// Concert mis en avant sur l'accueil : l'événement épinglé, sinon le prochain.
export const nextEvent = computed(() => pinnedEvent.value || sortedEvents.value.find(event => eventStatus(event.date) !== "past") || null);

export function newsImages(item) {
  const images = Array.isArray(item?.imageUrls) ? item.imageUrls : [];
  return images.length ? images : item?.imageUrl ? [item.imageUrl] : [];
}
