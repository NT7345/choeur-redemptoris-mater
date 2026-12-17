import { ref, watchEffect } from "vue";

// Le site est en français uniquement (choix de l'équipe, décembre 2026) : les visiteurs peuvent utiliser la
// traduction de leur navigateur. Les textes anglais passés à t() sont conservés au cas où une version
// bilingue reviendrait, mais ils ne sont plus affichés.
export const language = ref("fr");
localStorage.removeItem("choir-language");

// t("texte français", "English text") : renvoie le texte de la langue active.
export function t(french, english) {
  return language.value === "en" ? english : french;
}

export function dateLocale() {
  return language.value === "en" ? "en-GB" : "fr-BE";
}

watchEffect(() => {
  document.documentElement.lang = language.value;
  document.title = t("Chœur des petits chanteurs Redemptoris Mater", "Redemptoris Mater Children's Choir");
  const description = document.querySelector('meta[name="description"]');
  if (description)
    description.content = t(
      "Actualités, concerts et billets du Chœur des petits chanteurs Redemptoris Mater.",
      "News, concerts and tickets from the Redemptoris Mater Children's Choir."
    );
});

const apiMessages = {
  "Ce concert n'est plus disponible.": "This concert is no longer available.",
  "La billetterie de ce concert est fermée.": "Ticket sales for this event are closed.",
  "Indiquez un nom valide (100 caractères maximum).": "Please enter a valid name (up to 100 characters).",
  "Indiquez une adresse e-mail valide.": "Please enter a valid email address.",
  "Vous pouvez réserver de 1 à 8 billets.": "You can book between 1 and 8 tickets.",
  "Choisissez une catégorie de billet valide.": "Please choose a valid ticket category.",
  "Il ne reste pas assez de places dans cette catégorie.": "There are not enough seats left in this category.",
  "Choisissez un type de don valide.": "Please choose a valid donation type.",
  "Indiquez un numéro de téléphone valide.": "Please enter a valid phone number.",
  "Indiquez un montant supérieur à zéro et inférieur ou égal à 10 000 000 USD.": "Enter an amount above zero and no more than USD 10,000,000.",
  "Choisissez une date butoir valide, aujourd'hui ou ultérieure.": "Choose a valid deadline of today or later.",
  "Ce moyen de paiement n'est pas encore configuré. Contactez le chœur pour obtenir ses coordonnées.": "This payment method is not configured yet. Contact the choir for its payment details.",
  "La référence du transfert ne peut pas dépasser 120 caractères.": "The transfer reference cannot exceed 120 characters."
};

export function localizeApiMessage(message) {
  if (language.value !== "en") return message;
  return apiMessages[message] || message;
}
