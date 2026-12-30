import { ref } from "vue";

export const toastMessage = ref("");
export const toastVisible = ref(false);
let timer;

export function showToast(message) {
  toastMessage.value = message;
  toastVisible.value = true;
  clearTimeout(timer);
  timer = setTimeout(() => { toastVisible.value = false; }, 3200);
}
