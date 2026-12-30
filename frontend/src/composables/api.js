import { t, localizeApiMessage } from "./i18n.js";

// Appel à l'API ASP.NET. Lève une Error avec un message lisible en cas d'échec.
export async function request(url, options = {}) {
  const headers = { ...(options.headers || {}) };
  if (options.body && !(options.body instanceof FormData)) headers["Content-Type"] = "application/json";
  const response = await fetch(url, { ...options, headers });
  if (response.status === 401)
    throw new Error(t("Session expirée ou identifiants incorrects. Reconnectez-vous.", "Your session has expired or the login details are incorrect. Please sign in again."));
  if (!response.ok) {
    let message = `Erreur (${response.status}).`;
    try { message = localizeApiMessage((await response.json()).message || message); } catch { /* La réponse peut ne pas contenir de JSON. */ }
    throw new Error(message);
  }
  return response.status === 204 ? null : response.json();
}

export async function uploadImage(file) {
  const body = new FormData();
  body.append("image", file);
  const result = await request("/api/admin/images", { method: "POST", body });
  return result.imageUrl;
}

export async function uploadAudio(file) {
  const body = new FormData();
  body.append("audio", file);
  const result = await request("/api/admin/audio", { method: "POST", body });
  return result.audioUrl;
}
