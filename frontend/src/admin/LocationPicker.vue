<script setup>
import { onMounted, onBeforeUnmount, ref } from "vue";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import markerIcon from "leaflet/dist/images/marker-icon.png";
import markerIcon2x from "leaflet/dist/images/marker-icon-2x.png";
import markerShadow from "leaflet/dist/images/marker-shadow.png";

// Choix du lieu d'un concert : recherche d'adresse (Nominatim) ou clic sur la carte.
L.Icon.Default.mergeOptions({ iconUrl: markerIcon, iconRetinaUrl: markerIcon2x, shadowUrl: markerShadow });

const address = defineModel("address", { default: "" });
const latitude = defineModel("latitude", { default: null });
const longitude = defineModel("longitude", { default: null });
const venue = defineModel("venue", { default: "" });

const mapElement = ref(null);
const search = ref(address.value || "");
const results = ref([]);
const searchStatus = ref("");
const selection = ref(
  latitude.value != null && longitude.value != null
    ? `Lieu actuel : ${address.value || venue.value}`
    : "Aucun emplacement sélectionné. Choisissez un résultat ou cliquez sur la carte."
);
let map;
let marker;
let searchTimer;
let controller;
let lastGeocodeAt = 0;

async function lookup(url, signal) {
  const delay = Math.max(0, 1100 - (Date.now() - lastGeocodeAt));
  if (delay) await new Promise(resolve => setTimeout(resolve, delay));
  if (signal?.aborted) throw new DOMException("Recherche annulée.", "AbortError");
  lastGeocodeAt = Date.now();
  const response = await fetch(url, { headers: { Accept: "application/json" }, signal });
  if (!response.ok) throw new Error(`Le service cartographique a répondu ${response.status}.`);
  const data = await response.json();
  return Array.isArray(data) ? data.map(normalize) : normalize(data);
}

function normalize(result) {
  const lat = Number(result.lat);
  const lon = Number(result.lon);
  if (!Number.isFinite(lat) || !Number.isFinite(lon)) throw new Error("Les coordonnées de ce résultat sont invalides.");
  const parts = result.address || {};
  const name = result.name || parts.amenity || parts.building || parts.shop || parts.tourism || parts.leisure || parts.road || result.display_name?.split(",")[0] || "";
  return { lat, lon, name, display_name: result.display_name || `${lat.toFixed(5)}, ${lon.toFixed(5)}` };
}

function setLocation(location) {
  latitude.value = location.lat;
  longitude.value = location.lon;
  address.value = location.display_name;
  if (!venue.value?.trim() && location.name) venue.value = location.name;
  if (map) {
    if (marker) marker.setLatLng([location.lat, location.lon]);
    else marker = L.marker([location.lat, location.lon]).addTo(map);
  }
  selection.value = `Lieu sélectionné : ${location.display_name} (${location.lat.toFixed(5)}, ${location.lon.toFixed(5)})`;
}

function onSearchInput() {
  address.value = search.value;
  clearTimeout(searchTimer);
  controller?.abort();
  results.value = [];
  searchStatus.value = "";
  const query = search.value.trim();
  if (query.length < 3) return;
  searchStatus.value = "Recherche du lieu…";
  searchTimer = setTimeout(() => runSearch(query), 1200);
}

async function runSearch(query) {
  controller = new AbortController();
  try {
    const found = await lookup(`https://nominatim.openstreetmap.org/search?format=jsonv2&addressdetails=1&limit=6&q=${encodeURIComponent(query)}`, controller.signal);
    results.value = found;
    searchStatus.value = found.length ? "" : "Aucun lieu trouvé. Essayez un nom plus précis ou cliquez sur la carte.";
  } catch (error) {
    if (error.name !== "AbortError") searchStatus.value = `Recherche du lieu impossible : ${error.message}. Vous pouvez aussi cliquer directement sur la carte.`;
  }
}

function choose(result) {
  setLocation(result);
  search.value = result.display_name;
  map?.setView([result.lat, result.lon], 17);
  results.value = [];
}

onMounted(() => {
  const hasPoint = latitude.value != null && longitude.value != null && latitude.value !== "" && longitude.value !== "";
  // Vue par défaut sur Goma.
  map = L.map(mapElement.value).setView(hasPoint ? [Number(latitude.value), Number(longitude.value)] : [-1.6792, 29.2228], hasPoint ? 16 : 12);
  L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap</a>'
  }).addTo(map);
  if (hasPoint) marker = L.marker([Number(latitude.value), Number(longitude.value)]).addTo(map);
  map.on("click", async event => {
    const lat = event.latlng.lat;
    const lon = event.latlng.lng;
    controller?.abort();
    controller = new AbortController();
    const signal = controller.signal;
    setLocation({ lat, lon, display_name: `Position choisie sur la carte (${lat.toFixed(5)}, ${lon.toFixed(5)})` });
    selection.value = "Repère placé. Recherche de l’adresse…";
    try {
      const location = await lookup(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${encodeURIComponent(lat)}&lon=${encodeURIComponent(lon)}&zoom=18&addressdetails=1`, signal);
      if (!signal.aborted && latitude.value === lat && longitude.value === lon) {
        setLocation({ ...location, lat, lon });
        search.value = location.display_name;
      }
    } catch (error) {
      if (error.name !== "AbortError") selection.value = `Repère sélectionné (${lat.toFixed(5)}, ${lon.toFixed(5)}). Adresse non disponible : ${error.message}`;
    }
  });
  setTimeout(() => map?.invalidateSize(), 150);
});

onBeforeUnmount(() => {
  clearTimeout(searchTimer);
  controller?.abort();
  map?.remove();
  map = null;
});
</script>

<template>
  <div class="location-picker">
    <label>Adresse du lieu
      <input v-model="search" type="search" autocomplete="street-address" placeholder="Saisissez une adresse ou recherchez un lieu" aria-autocomplete="list" @input="onSearchInput" />
      <span class="field-help">Saisissez l’adresse manuellement, choisissez une suggestion ou cliquez sur la carte. La carte et ses coordonnées sont facultatives.</span>
    </label>
    <div class="location-results" role="listbox">
      <div v-if="searchStatus" class="location-search-status">{{ searchStatus }}</div>
      <button v-for="(result, index) in results" :key="index" class="location-result" type="button" role="option" @click="choose(result)">
        <strong>{{ result.name || result.display_name.split(",")[0] }}</strong>
        <span>{{ result.display_name }}</span>
      </button>
    </div>
    <div ref="mapElement" class="event-location-map" role="application" aria-label="Carte pour sélectionner le lieu du concert"></div>
    <div class="location-selection" aria-live="polite">{{ selection }}</div>
  </div>
</template>
