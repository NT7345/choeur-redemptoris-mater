<script setup>
import { onBeforeUnmount, ref } from "vue";
import jsQR from "jsqr";
import { request } from "../composables/api.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
const emit = defineEmits(["changed"]);

const video = ref(null);
const code = ref("");
const cameraOn = ref(false);
const feedback = ref(null);   // { ok: boolean, message: string }
let stream;
let frame;
let timer;

async function start() {
  const detector = "BarcodeDetector" in window ? new window.BarcodeDetector({ formats: ["qr_code"] }) : null;
  try {
    stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "environment" } });
    video.value.srcObject = stream;
    await video.value.play();
    cameraOn.value = true;
    const canvas = document.createElement("canvas");
    const context = canvas.getContext("2d", { willReadFrequently: true });
    const scan = async () => {
      if (!stream || !video.value?.videoWidth) {
        if (stream) timer = setTimeout(() => { frame = requestAnimationFrame(scan); }, 200);
        return;
      }
      try {
        if (detector) {
          const codes = await detector.detect(video.value);
          if (codes.length) return validate(codes[0].rawValue);
        } else {
          canvas.width = video.value.videoWidth;
          canvas.height = video.value.videoHeight;
          context.drawImage(video.value, 0, 0, canvas.width, canvas.height);
          const image = context.getImageData(0, 0, canvas.width, canvas.height);
          const found = jsQR(image.data, image.width, image.height, { inversionAttempts: "attemptBoth" });
          if (found) return validate(found.data);
        }
      } catch (error) {
        showToast(`Impossible de lire le QR code : ${error.message}`);
        stop();
        return;
      }
      timer = setTimeout(() => { frame = requestAnimationFrame(scan); }, 200);
    };
    scan();
  } catch (error) {
    showToast(`Accès à la caméra impossible : ${error.message}. Utilisez le champ de saisie.`);
    stop();
  }
}

function stop() {
  cancelAnimationFrame(frame);
  clearTimeout(timer);
  stream?.getTracks().forEach(track => track.stop());
  stream = null;
  if (video.value) video.value.srcObject = null;
  cameraOn.value = false;
}

async function validate(value) {
  stop();
  try {
    const result = await request("/api/admin/scan", { method: "POST", body: JSON.stringify({ code: value }) });
    feedback.value = { ok: true, message: result.message };
    code.value = "";
    emit("changed");
  } catch (error) {
    feedback.value = { ok: false, message: error.message };
  }
}

onBeforeUnmount(stop);
</script>

<template>
  <div>
    <p class="dialog-intro">Scannez le QR code présenté sur le billet ou saisissez son code manuellement. Chaque billet ne peut être validé qu'une seule fois.</p>
    <div class="scanner-box">
      <div class="scanner-frame" :class="{ active: cameraOn }">
        <video ref="video" class="scanner-video" playsinline muted></video>
        <span class="scanner-line" aria-hidden="true"></span>
      </div>
      <button class="button button-gold" type="button" :disabled="cameraOn" @click="start">{{ cameraOn ? "Caméra activée" : "Activer la caméra" }}</button>
      <form class="form-grid" @submit.prevent="validate(code)"><label>Code du billet<input v-model="code" placeholder="RM-…" required /></label><button class="button" type="submit">Vérifier le billet →</button></form>
      <div aria-live="polite">
        <Transition name="pop" mode="out-in">
          <div v-if="feedback" :key="feedback.message + feedback.ok" class="scan-result" :class="{ error: !feedback.ok }">{{ feedback.ok ? "✓" : "✕" }} {{ feedback.message }}</div>
        </Transition>
      </div>
    </div>
  </div>
</template>
