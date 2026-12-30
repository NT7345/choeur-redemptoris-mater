import { t, dateLocale } from "./i18n.js";
import { site } from "./content.js";

export function formatDate(value) {
  return new Intl.DateTimeFormat(dateLocale(), { day: "numeric", month: "long", year: "numeric" }).format(new Date(value));
}

export function formatTime(value) {
  return new Intl.DateTimeFormat(dateLocale(), { hour: "2-digit", minute: "2-digit" }).format(new Date(value));
}

export function formatPrice(value) {
  const currency = site.currency || { code: "USD", cdfPerUsd: 2400 };
  const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: currency.code || "USD", maximumFractionDigits: 2 }).format(value);
  const cdf = new Intl.NumberFormat(dateLocale(), { maximumFractionDigits: 0 }).format(Number(value) * Number(currency.cdfPerUsd || 2400));
  return `${usd} (≈ ${cdf} CDF)`;
}

export function currencyRateLabel() {
  const rate = Number(site.currency?.cdfPerUsd || 2400);
  return `1 USD = ${new Intl.NumberFormat(dateLocale(), { maximumFractionDigits: 2 }).format(rate)} CDF`;
}

export function priceLabel(value) {
  return Number(value) === 0 ? t("Entrée libre", "Free entry") : formatPrice(value);
}

export function googleMapsDirections(location) {
  if (!location) return "";
  const hasCoordinates = Number.isFinite(Number(location.latitude)) &&
    Number.isFinite(Number(location.longitude)) &&
    location.latitude !== null && location.latitude !== "" && location.latitude !== undefined &&
    location.longitude !== null && location.longitude !== "" && location.longitude !== undefined;
  const destination = hasCoordinates
    ? `${location.latitude},${location.longitude}`
    : [location.venue || location.eventVenue, location.address || location.eventAddress].filter(Boolean).join(", ");
  return destination
    ? `https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(destination)}`
    : "";
}

export function safeUrl(value) {
  try { const url = new URL(value); return url.protocol === "https:" || url.protocol === "http:"; } catch { return false; }
}

export function safeImageUrl(value) {
  return safeUrl(value) || typeof value === "string" && (
    /^\/uploads\/[a-fA-F0-9]{32}\.(png|jpe?g|webp)$/i.test(value) ||
    value === "/images/news-placeholder.svg" ||
    value === "/images/event-placeholder.svg"
  );
}

export function safeAudioUrl(value) {
  return typeof value === "string" &&
    /^\/uploads\/[a-fA-F0-9]{32}\.(mp3|aac|ogg|oga|opus|m4a|wav|wave|flac|aiff|aif|aifc)$/i.test(value);
}

export function countdownParts(target, at) {
  const seconds = Math.max(0, Math.floor((new Date(target).getTime() - at) / 1000));
  return {
    days: Math.floor(seconds / 86400),
    hours: Math.floor((seconds % 86400) / 3600),
    minutes: Math.floor((seconds % 3600) / 60),
    seconds: seconds % 60
  };
}
