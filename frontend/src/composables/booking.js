import { reactive } from "vue";

// État de la fenêtre de réservation, ouverte depuis n'importe quelle page.
export const booking = reactive({
  open: false,
  eventId: null,
  // Une demande d'ouverture incrémente ce compteur ; BookingDialog réagit.
  requestId: 0,
  resume: false
});

export function openBooking(eventId) {
  booking.eventId = eventId;
  booking.resume = false;
  booking.requestId++;
}

export function resumePendingPayment() {
  if (!sessionStorage.getItem("choir-payment-reservation") || !sessionStorage.getItem("choir-payment-token")) return;
  booking.eventId = null;
  booking.resume = true;
  booking.requestId++;
}
