const adminContent = document.querySelector("#admin-content");
const bookingDialog = document.querySelector("#booking-dialog");
const bookingContent = document.querySelector("#booking-content");
const toast = document.querySelector("#toast");
const routePaths = {
  accueil: "/",
  apropos: "/a-propos",
  actualites: "/actualites",
  evenements: "/evenements",
  souvenirs: "/souvenirs",
  dons: "/dons",
  contact: "/contact",
  admin: "/admin"
};
const englishText = {
  home: "Home",
  openMenu: "Open menu",
  mainNavigation: "Main navigation",
  navHome: "Home",
  navAbout: "About",
  navNews: "News",
  navEvents: "Events",
  navMemories: "Memories",
  navDonate: "Donate",
  donationEyebrow: "Support the choir",
  donationTitle: "Your generosity helps<br /><em>our voices grow.</em>",
  donationIntro: "Choose to make a donation now or pledge to give by a date that works for you.",
  languageLabel: "Language",
  choirSubtitle: "Children's Choir",
  heroEyebrow: "One voice, one heart, one family",
  heroTitle: "Singing together,<br /><em>growing in harmony.</em>",
  heroIntro: "Welcome to the Redemptoris Mater Children's Choir. Discover our news and share the joy of music with us.",
  discoverConcerts: "Discover our concerts",
  ourNews: "Our news",
  heroNote: "Voices that bring us together,<br /><strong>memories that stay with us.</strong>",
  whoSings: "Whoever sings well",
  praysTwice: "prays twice",
  location: "Goma, Democratic Republic of the Congo",
  listenShare: "Listen · Share · Be inspired",
  scrollDiscover: "Scroll to discover ↓",
  ourChoir: "Our choir",
  choirInPictures: "The choir in pictures",
  welcomePhotos: "Welcome to our <em>world.</em>",
  photoMoments: "A few moments from our life and music",
  galleryOurChoir: "Life in our choir",
  aboutPhotosTitle: "Faces, voices,<br /><em>memories.</em>",
  choirInPictures: "The choir in pictures",
  welcomePhotos: "Welcome to our <em>world.</em>",
  photoMoments: "A few moments from our life and music",
  galleryOurChoir: "Life in our choir",
  aboutPhotosTitle: "Faces, voices,<br /><em>memories.</em>",
  musicLanguage: "Music is<br />our <em>common language.</em>",
  choirIntro: "Children, families and a shared passion: singing brings us together and helps us grow. Here, every voice matters and every concert is a wonderful opportunity to meet.",
  followJourney: "Follow our journey",
  ourStory: "Our story",
  choirFamily: "One choir, one family,<br /><em>one shared passion.</em>",
  choirStory: "The Redemptoris Mater Children's Choir brings together voices of all ages through singing, faith and fellowship. Rehearsals, gatherings and concerts bring this wonderful shared journey to life.",
  choirJournal: "The choir journal",
  latestNews: "Latest <em>news</em>",
  dailyLife: "The life of our choir, day by day",
  loadingNews: "Loading news…",
  loadingArticle: "Loading article…",
  saveTheDate: "Save the date",
  momentsTogether: "Moments to<br /><em>share together.</em>",
  concertsIntro: "Join us at a concert and book your seats in just a few clicks.",
  loadingEvents: "Loading concerts…",
  loadingEvent: "Loading event…",
  afterTheMusic: "After the final note",
  memoriesTitle: "Beautiful moments<br /><em>are meant to be shared.</em>",
  memoriesIntro: "Our concerts create precious memories. Browse the photo albums shared after each event.",
  noAlbums: "Memories will appear here as they become available.",
  whatsNext: "What comes next?",
  nextConcert: "A new concert,<br /><em>a new story.</em>",
  joinUs: "Join us at a concert",
  hereToHelp: "We are here to help",
  haveQuestion: "Have a question?<br /><em>Get in touch.</em>",
  contactIntro: "Having trouble with your booking or have a question about a concert? Contact the choir team directly on WhatsApp.",
  writeWhatsApp: "Message the choir on WhatsApp",
  backToSite: "← Back to the public site",
  musicUnitesUs: "Music brings us together.",
  adminLogin: "Administrator login",
  contactSupport: "Contact / support",
  inHarmony: "Together in harmony",
  close: "Close"
};
let siteContent = { news: [], events: [], whatsapp: "243971023985", donationPaymentDetails: {} };
let currentLanguage = localStorage.getItem("choir-language") === "en" ? "en" : "fr";
let adminUser;
let toastTimer;
let scannerStream;
let scannerFrame;
let scannerTimer;
let locationMap;
let locationMarker;
let geocodeResults = [];
let geocodeRequest;
let locationSearchTimer;
let lastGeocodeAt = 0;
let countdownTimer;
let welcomeDismissTimer;
let welcomeHideTimer;
let welcomeDismissed = false;
let routeTransitionId = 0;
let routeAnimations = [];
let paymentPollInProgress = false;
let hasResumedPayment = false;
const EVENT_DURATION_MS = 4 * 60 * 60 * 1000;
const TICKET_SALES_DURATION_MS = 2 * 60 * 60 * 1000;

document.querySelector("#year").textContent = new Date().getFullYear();
document.querySelector("#language-select").value = currentLanguage;
startWelcomeAnimation();
document.querySelector("#language-select").addEventListener("change", event => {
  setLanguage(event.currentTarget.value);
});
document.addEventListener("click", event => {
  const newsLink = event.target.closest("[data-news-id]");
  if (newsLink) {
    event.preventDefault();
    navigateNews(newsLink.dataset.newsId);
    return;
  }
  const eventLink = event.target.closest("[data-event-id]");
  if (eventLink) {
    event.preventDefault();
    navigateEvent(eventLink.dataset.eventId);
    return;
  }
  const routeLink = event.target.closest("a[data-route]");
  if (!routeLink) return;
  event.preventDefault();
  navigate(routeLink.dataset.route);
});
document.querySelector("#menu-toggle").addEventListener("click", () => {
  const nav = document.querySelector("#main-nav");
  const open = nav.classList.toggle("open");
  document.querySelector("#menu-toggle").setAttribute("aria-expanded", String(open));
});
document.querySelectorAll("#main-nav a").forEach(link => link.addEventListener("click", () => {
  document.querySelector("#main-nav").classList.remove("open");
  document.querySelector("#menu-toggle").setAttribute("aria-expanded", "false");
}));
window.addEventListener("popstate", () => transitionRoute(showRoute));
bookingDialog.addEventListener("close", () => { bookingContent.innerHTML = ""; });
showRoute();
applyLanguage();
loadContent();

function startWelcomeAnimation() {
  const screen = document.querySelector("#welcome-screen");
  if (sessionStorage.getItem("choir-welcome-seen") === "true" ||
      window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    screen.hidden = true;
    return;
  }

  sessionStorage.setItem("choir-welcome-seen", "true");
  const english = currentLanguage === "en";
  screen.setAttribute("aria-label", english ? "Welcome" : "Bienvenue");
  document.querySelector("#welcome-kicker").textContent = english ? "Children's Choir" : "Chœur des petits chanteurs";
  document.querySelector("#welcome-title").textContent = "Redemptoris Mater";
  document.querySelector("#welcome-message").textContent = english ? "Music brings us together." : "La musique nous unit.";
  document.querySelector("#welcome-skip").innerHTML = `${english ? "Enter the website" : "Entrer sur le site"} <span aria-hidden="true">→</span>`;
  screen.hidden = false;
  screen.setAttribute("aria-hidden", "false");
  document.body.classList.add("welcome-active");
  document.querySelectorAll(".site-header, main, .site-footer").forEach(element => { element.inert = true; });
  document.querySelector("#welcome-skip").focus();
  document.querySelector("#welcome-skip").addEventListener("click", dismissWelcome, { once: true });
  welcomeDismissTimer = setTimeout(dismissWelcome, 2100);
}

function dismissWelcome() {
  if (welcomeDismissed) return;
  welcomeDismissed = true;
  clearTimeout(welcomeDismissTimer);
  const screen = document.querySelector("#welcome-screen");
  screen.classList.add("is-leaving");
  document.body.classList.remove("welcome-active");
  document.querySelectorAll(".site-header, main, .site-footer").forEach(element => { element.inert = false; });
  document.querySelector(".site-header .brand").focus();
  screen.setAttribute("aria-hidden", "true");
  welcomeHideTimer = setTimeout(() => {
    screen.hidden = true;
    screen.classList.remove("is-leaving");
  }, 550);
}

function setLanguage(language) {
  currentLanguage = language === "en" ? "en" : "fr";
  localStorage.setItem("choir-language", currentLanguage);
  applyLanguage();
  renderNews(siteContent.news);
  renderEvents(siteContent.events);
  renderGalleries(siteContent.events);
  renderChoirPhotos(siteContent.choirPhotos || []);
  renderDonationPage();
  resumePendingPayment();
  if (location.pathname.startsWith("/actualites/") || location.pathname.startsWith("/evenements/"))
    showRoute();
  const currencyNote = document.querySelector("#currency-rate-note");
  if (currencyNote)
    currencyNote.textContent = text(`Tarifs en USD · taux indicatif : ${currencyRateLabel()}.`, `Prices in USD · indicative rate: ${currencyRateLabel()}.`);
}

function applyLanguage() {
  document.documentElement.lang = currentLanguage;
  document.querySelector("#language-select").value = currentLanguage;
  document.querySelectorAll("[data-i18n]").forEach(element => {
    if (!Object.hasOwn(englishText, element.dataset.i18n)) return;
    if (!element.dataset.i18nFr)
      element.dataset.i18nFr = element.innerHTML;
    element.innerHTML = currentLanguage === "en"
      ? englishText[element.dataset.i18n]
      : element.dataset.i18nFr;
  });
  document.querySelectorAll("[data-i18n-aria]").forEach(element => {
    const key = element.dataset.i18nAria;
    if (!element.dataset.i18nAriaFr)
      element.dataset.i18nAriaFr = element.getAttribute("aria-label") || "";
    element.setAttribute("aria-label", currentLanguage === "en"
      ? englishText[key] || element.dataset.i18nAriaFr
      : element.dataset.i18nAriaFr);
  });
  document.title = currentLanguage === "en"
    ? "Redemptoris Mater Children's Choir"
    : "Chœur des petits chanteurs Redemptoris Mater";
  document.querySelector('meta[name="description"]').content = currentLanguage === "en"
    ? "News, concerts and tickets from the Redemptoris Mater Children's Choir."
    : "Actualités, concerts et billets du Chœur des petits chanteurs Redemptoris Mater.";
}

function text(french, english) {
  return currentLanguage === "en" ? english : french;
}

function localizeApiMessage(message) {
  if (currentLanguage !== "en") return message;
  const messages = {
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
  return messages[message] || message;
}

async function request(url, options = {}) {
  const headers = { ...(options.headers || {}) };
  if (options.body && !(options.body instanceof FormData)) headers["Content-Type"] = "application/json";
  const response = await fetch(url, { ...options, headers });
  if (response.status === 401)
    throw new Error(text("Session expirée ou identifiants incorrects. Reconnectez-vous.", "Your session has expired or the login details are incorrect. Please sign in again."));
  if (!response.ok) {
    let message = `Erreur (${response.status}).`;
    try { message = localizeApiMessage((await response.json()).message || message); } catch { /* The response may have no JSON body. */ }
    throw new Error(message);
  }
  return response.status === 204 ? null : response.json();
}

async function loadTicketSummary() {
  const target = document.querySelector("#ticket-statistics");
  try {
    const summary = await request("/api/admin/ticket-summary");
    if (!target?.isConnected) return;
    target.innerHTML = `<article><span>Billets délivrés</span><strong>${summary.reserved}</strong></article>
      <article><span>Places en attente</span><strong>${summary.pending}</strong></article>
      <article><span>Entrées validées</span><strong>${summary.used}</strong></article>
      <article><span>Places restantes</span><strong>${summary.remaining}</strong></article>
      <article><span>Montant encaissé</span><strong>${formatPrice(summary.revenue)}</strong></article>
      <article><span>Paiements à vérifier</span><strong>${summary.needsReview}</strong></article>
      ${summary.events.map(event => `<article class="event-stat"><span>${escapeHtml(event.title)}</span><strong>${event.reserved} réservé(s) · ${event.pending} en attente · ${event.used} utilisé(s) · ${event.remaining} restant(s)</strong>
        <small>${event.categories.map(category => `<i style="--ticket-color:${escapeHtml(category.color)}"></i>${escapeHtml(category.name)} : ${category.reserved} réservé(s), ${category.remaining} restant(s)`).join(" · ")}</small></article>`).join("")}`;
  } catch (error) {
    if (target?.isConnected)
      target.innerHTML = `<p class="form-error">Compteurs indisponibles : ${escapeHtml(error.message)}</p>`;
  }
}

function navigate(route) {
  transitionRoute(() => {
    history.pushState({}, "", routePaths[route] || "/");
    showRoute();
    window.scrollTo({ top: 0, behavior: "smooth" });
  });
}

function navigateEvent(eventId) {
  transitionRoute(() => {
    history.pushState({}, "", `/evenements/${encodeURIComponent(eventId)}`);
    showRoute();
    window.scrollTo({ top: 0, behavior: "smooth" });
  });
}

function navigateNews(newsId) {
  transitionRoute(() => {
    history.pushState({}, "", `/actualites/${encodeURIComponent(newsId)}`);
    showRoute();
    window.scrollTo({ top: 0, behavior: "smooth" });
  });
}

function transitionRoute(changeRoute) {
  routeTransitionId++;
  routeAnimations.forEach(animation => animation.cancel());
  routeAnimations = [];
  document.querySelectorAll("[data-page].page-transition-out").forEach(page => page.classList.remove("page-transition-out"));
  const currentPage = document.querySelector("[data-page].page-visible");
  if (!currentPage || window.matchMedia("(prefers-reduced-motion: reduce)").matches ||
      typeof currentPage.animate !== "function") {
    changeRoute();
    return;
  }

  currentPage.classList.add("page-transition-out");
  changeRoute();
  const nextPage = document.querySelector("[data-page].page-visible");
  if (!nextPage || nextPage === currentPage) {
    currentPage.classList.remove("page-transition-out");
    return;
  }
  const animations = [
    currentPage.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 280, easing: "ease-in-out", fill: "forwards" }),
    nextPage.animate([{ opacity: 0 }, { opacity: 1 }], { duration: 280, easing: "ease-in-out" })
  ];
  routeAnimations = animations;
  animations[0].finished.then(() => {
    currentPage.classList.remove("page-transition-out");
    animations.forEach(animation => animation.cancel());
    if (routeAnimations === animations)
      routeAnimations = [];
  }).catch(() => {});
}

function showRoute() {
  const eventMatch = location.pathname.match(/^\/evenements\/([^/]+)$/);
  const eventId = eventMatch ? decodeURIComponent(eventMatch[1]) : null;
  const newsMatch = location.pathname.match(/^\/actualites\/([^/]+)$/);
  const newsId = newsMatch ? decodeURIComponent(newsMatch[1]) : null;
  const route = eventId ? "event-detail" : newsId ? "news-detail" :
    Object.keys(routePaths).find(key => routePaths[key] === location.pathname) || "accueil";
  document.body.classList.add("has-page-routing");
  document.querySelectorAll("[data-page]").forEach(section => {
    section.classList.toggle("page-visible", section.dataset.page === route);
  });
  document.querySelectorAll("#main-nav [data-route]").forEach(link => {
    const activeRoute = route === "event-detail" ? "evenements" :
      route === "news-detail" ? "actualites" : route;
    link.classList.toggle("active", link.dataset.route === activeRoute);
  });
  document.querySelector("#main-nav").classList.remove("open");
  document.querySelector("#menu-toggle").setAttribute("aria-expanded", "false");
  if (route === "admin") openAdmin();
  if (route === "event-detail") {
    const event = siteContent.events.find(item => item.id === eventId);
    if (event) renderEventDetail(event);
    else document.querySelector("#event-detail-content").innerHTML = '<p class="empty-state">Chargement de l’événement…</p>';
  }
  if (route === "news-detail") {
    const news = siteContent.news.find(item => item.id === newsId);
    if (news) renderNewsDetail(news);
    else document.querySelector("#news-detail-content").innerHTML = '<p class="empty-state">Chargement de l’actualité…</p>';
  }
  if (route === "dons") renderDonationPage();
  stopScanner();
}

function renderDonationPage() {
  const content = document.querySelector("#donation-content");
  if (!content) return;
  content.innerHTML = `<div class="donation-choice-grid" role="group" aria-label="${text("Choisissez votre type de don", "Choose your donation type")}">
    <button class="donation-choice" type="button" data-donation-type="gift">
      <span class="donation-choice-number">01</span><strong>${text("Faire un don", "Make a donation")}</strong>
      <small>${text("J'ai déjà effectué mon transfert", "I have already made my transfer")}</small><span class="donation-choice-arrow" aria-hidden="true">→</span>
    </button>
    <button class="donation-choice" type="button" data-donation-type="pledge">
      <span class="donation-choice-number">02</span><strong>${text("Souscrire un don", "Pledge a donation")}</strong>
      <small>${text("Je m'engage à donner avant une date choisie", "I pledge to give by a date I choose")}</small><span class="donation-choice-arrow" aria-hidden="true">→</span>
    </button>
  </div><div id="donation-form-content" aria-live="polite"></div>`;
  content.querySelectorAll("[data-donation-type]").forEach(button => button.addEventListener("click", () => {
    content.querySelectorAll("[data-donation-type]").forEach(choice => {
      choice.classList.toggle("selected", choice === button);
      choice.setAttribute("aria-pressed", String(choice === button));
    });
    renderDonationForm(button.dataset.donationType);
  }));
}

function renderDonationForm(type) {
  const target = document.querySelector("#donation-form-content");
  if (!target) return;
  const isPledge = type === "pledge";
  const paymentDetails = siteContent.donationPaymentDetails || {};
  const methods = [
    { id: "mobile-money", label: "Mobile Money", details: paymentDetails.mobileMoney },
    { id: "bank-transfer", label: text("Virement bancaire", "Bank transfer"), details: paymentDetails.bankTransfer }
  ].filter(method => typeof method.details === "string" && method.details.trim());
  const whatsappUrl = `https://wa.me/${encodeURIComponent(siteContent.whatsapp || "243971023985")}`;
  if (!isPledge && methods.length === 0) {
    target.innerHTML = `<div class="donation-notice" role="status">
      <strong>${text("Les coordonnées de paiement ne sont pas encore disponibles.", "Payment details are not available yet.")}</strong>
      <p>${text("Vous pouvez souscrire un engagement ou contacter le chœur pour obtenir les coordonnées de transfert.", "You can make a pledge or contact the choir for transfer details.")}</p>
      <a class="button button-gold" href="${whatsappUrl}" target="_blank" rel="noopener noreferrer">${text("Demander les coordonnées", "Request payment details")} <span aria-hidden="true">↗</span></a>
    </div>`;
    return;
  }
  const methodMarkup = isPledge ? "" : `<label>${text("Moyen de paiement", "Payment method")}
      <select name="paymentMethod" id="donation-method" required>
        <option value="">${text("Choisir un moyen", "Choose a method")}</option>
        ${methods.map(method => `<option value="${method.id}">${escapeHtml(method.label)}</option>`).join("")}
      </select>
    </label><div class="donation-payment-details" id="donation-payment-details" hidden></div>
    <label class="full">${text("Référence du transfert (facultatif)", "Transfer reference (optional)")}
      <input name="transferReference" maxlength="120" autocomplete="off" placeholder="${text("Numéro de transaction ou référence", "Transaction number or reference")}" />
    </label>`;
  target.innerHTML = `<div class="donation-form-card">
    <div class="donation-form-heading"><div><span class="section-label">${isPledge ? text("Engagement de don", "Donation pledge") : text("Don effectué", "Donation sent")}</span>
      <h3>${isPledge ? text("Votre engagement", "Your pledge") : text("Vos coordonnées d'expéditeur", "Your sender details")}</h3></div>
      <button class="donation-back" type="button" data-donation-back>${text("Changer de choix", "Change choice")}</button>
    </div>
    <p class="donation-form-intro">${isPledge
      ? text("Indiquez le montant que vous souhaitez donner et la date limite à laquelle vous pensez pouvoir le verser.", "Enter the amount you plan to give and the deadline by which you expect to pay.")
      : text("Après avoir envoyé votre don au compte indiqué, renseignez ces informations pour que l'équipe puisse identifier votre transfert.", "After sending your donation to the account shown, enter these details so the team can identify your transfer.")}</p>
    <p class="donation-privacy">${text("Vos coordonnées seront consultées uniquement par l'équipe administratrice pour le suivi du don.", "Your contact details will only be accessed by the choir's administrators to track the donation.")}</p>
    <form class="donation-form" id="donation-form">
      <label>${text("Nom complet", "Full name")}<input name="name" autocomplete="name" maxlength="100" required /></label>
      <label>${text("Adresse e-mail", "Email address")}<input type="email" name="email" autocomplete="email" maxlength="254" required /></label>
      <label>${text("Téléphone", "Phone number")}<input type="tel" name="phoneNumber" autocomplete="tel" inputmode="tel" maxlength="40" placeholder="+243…" required /></label>
      <label>${text("Montant (USD)", "Amount (USD)")}<input type="number" name="amount" min="0.01" max="10000000" step="0.01" inputmode="decimal" required /></label>
      ${isPledge ? `<label>${text("Date butoir", "Deadline")}<input type="date" name="dueDate" min="${new Date().toISOString().slice(0, 10)}" required /></label>` : methodMarkup}
      <p class="donation-form-error full" id="donation-form-error" role="alert"></p>
      <button class="button button-gold donation-submit" type="submit">${isPledge ? text("Enregistrer mon engagement", "Record my pledge") : text("Envoyer les détails du don", "Send donation details")} <span aria-hidden="true">→</span></button>
    </form>
  </div>`;
  target.querySelector("[data-donation-back]").addEventListener("click", renderDonationPage);
  const methodSelect = target.querySelector("#donation-method");
  if (methodSelect) methodSelect.addEventListener("change", () => {
    const method = methods.find(option => option.id === methodSelect.value);
    const details = target.querySelector("#donation-payment-details");
    details.hidden = !method;
    details.innerHTML = method
      ? `<strong>${escapeHtml(method.label)}</strong><p>${escapeHtml(method.details)}</p>`
      : "";
  });
  target.querySelector("#donation-form").addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    const submit = form.querySelector("[type=submit]");
    const errorTarget = form.querySelector("#donation-form-error");
    submit.disabled = true;
    errorTarget.textContent = "";
    const values = Object.fromEntries(new FormData(form));
    const payload = {
      type,
      name: values.name,
      email: values.email,
      phoneNumber: values.phoneNumber,
      amount: Number(values.amount),
      dueDate: values.dueDate || null,
      paymentMethod: values.paymentMethod || null,
      transferReference: values.transferReference || null
    };
    try {
      await request("/api/donations", { method: "POST", body: JSON.stringify(payload) });
      target.innerHTML = `<div class="donation-success" role="status"><span aria-hidden="true">✓</span>
        <h3>${text("Merci pour votre générosité.", "Thank you for your generosity.")}</h3>
        <p>${isPledge
          ? text("Votre engagement de don a bien été enregistré.", "Your donation pledge has been recorded.")
          : text("Votre déclaration de don a bien été envoyée. Le chœur vérifiera le transfert.", "Your donation details have been sent. The choir will verify the transfer.")}</p>
        <button class="donation-back" type="button" data-donation-reset>${text("Faire un autre don", "Make another donation")}</button>
      </div>`;
      target.querySelector("[data-donation-reset]").addEventListener("click", renderDonationPage);
    } catch (error) {
      errorTarget.textContent = error.message;
      submit.disabled = false;
    }
  });
}

async function loadContent() {
  try {
    siteContent = await request("/api/content");
    renderBranding(siteContent.logoUrl);
    renderNews(siteContent.news);
    renderEvents(siteContent.events);
    renderGalleries(siteContent.events);
    renderChoirPhotos(siteContent.choirPhotos || []);
    if (location.pathname === "/dons") showRoute();
    const currencyNote = document.querySelector("#currency-rate-note");
    if (currencyNote)
      currencyNote.textContent = text(`Tarifs en USD · taux indicatif : ${currencyRateLabel()}.`, `Prices in USD · indicative rate: ${currencyRateLabel()}.`);
    if (location.pathname.startsWith("/evenements/")) showRoute();
    if (location.pathname.startsWith("/actualites/")) showRoute();
    const contactLink = document.querySelector("#contact-link");
    contactLink.href = `https://wa.me/${encodeURIComponent(siteContent.whatsapp)}`;
  } catch (error) {
    document.querySelector("#news-list").innerHTML = `<p class="empty-state">${text("Les actualités n’ont pas pu être chargées.", "News could not be loaded.")} ${escapeHtml(error.message)}</p>`;
    document.querySelector("#events-list").innerHTML = `<p class="empty-state empty-dark">${text("Les concerts n’ont pas pu être chargés.", "Concerts could not be loaded.")} ${escapeHtml(error.message)}</p>`;
  }
}

function renderBranding(logoUrl) {
  document.querySelectorAll(".brand").forEach(brand => {
    const image = brand.querySelector(".brand-logo");
    const mark = brand.querySelector(".brand-mark");
    if (logoUrl && safeImageUrl(logoUrl)) {
      image.src = logoUrl;
      image.hidden = false;
      mark.hidden = true;
    } else {
      image.hidden = true;
      image.removeAttribute("src");
      mark.hidden = false;
    }
  });
}

function renderNews(items) {
  const target = document.querySelector("#news-list");
  if (!items.length) {
    target.innerHTML = `<p class="empty-state">${text("Les prochaines nouvelles du chœur apparaîtront ici.", "The choir's latest news will appear here.")}</p>`;
    return;
  }
  target.innerHTML = items.map((item, index) => `
    <a class="news-card" href="/actualites/${encodeURIComponent(item.id)}" data-news-id="${escapeHtml(item.id)}" aria-label="${text("Lire l’actualité", "Read news article")}: ${escapeHtml(item.title)}">
      ${safeImageUrl(newsImages(item)[0]) ? `<img class="news-image" src="${escapeHtml(newsImages(item)[0])}" alt="${escapeHtml(item.title)}" loading="${index > 2 ? "lazy" : "eager"}" />` : ""}
      <span class="news-date">${text("Publié le", "Published on")} ${formatDate(item.publishedAt)}</span>
      <h3>${escapeHtml(item.title)}</h3>
      <p>${escapeHtml(item.body)}</p>
      <span class="news-arrow">${text("Lire l’article", "Read article")} ${index === 0 ? "✳" : "↗"}</span>
    </a>`).join("");
}

function newsImages(item) {
  const images = Array.isArray(item.imageUrls) ? item.imageUrls : [];
  return images.length ? images : item.imageUrl ? [item.imageUrl] : [];
}

function renderNewsDetail(item) {
  const target = document.querySelector("#news-detail-content");
  target.innerHTML = `<a class="underlined-link news-back" href="/actualites" data-route="actualites">${text("← Toutes les actualités", "← All news")}</a>
    <article class="news-detail-article">
      <div class="news-detail-gallery">${newsImages(item).filter(safeImageUrl).map((imageUrl, index) =>
        `<img class="news-detail-image" src="${escapeHtml(imageUrl)}" alt="${escapeHtml(item.title)} · ${index + 1}" loading="${index > 2 ? "lazy" : "eager"}" />`).join("")}</div>
      <div class="news-detail-copy">
        <div class="section-label"><span>${text("Le journal du chœur", "The choir journal")}</span></div>
        <h1>${escapeHtml(item.title)}</h1>
        <p class="news-detail-date">${text("Publié le", "Published on")} ${formatDate(item.publishedAt)}</p>
        <div class="news-detail-body">${escapeHtml(item.body)}</div>
      </div>
    </article>`;
}

function renderChoirPhotos(photos) {
  const render = items => {
    if (!items.length)
      return `<p class="choir-photo-empty">${text("Les photos du chœur seront bientôt ajoutées.", "Choir photos will be added soon.")}</p>`;
    return items.map((photo, index) => `<figure class="choir-photo-card">
      <img src="${escapeHtml(photo.imageUrl)}" alt="${text("Photo du chœur", "Choir photo")} ${index + 1}" loading="${index > 2 ? "lazy" : "eager"}" />
      <figcaption>${text("Chœur Redemptoris Mater", "Redemptoris Mater Choir")}</figcaption>
    </figure>`).join("");
  };
  document.querySelector("#home-choir-photo-list").innerHTML = render(photos.slice(0, 4));
  document.querySelector("#about-choir-photo-list").innerHTML = render(photos);
}

function renderEvents(items) {
  const target = document.querySelector("#events-list");
  if (!items.length) {
    target.innerHTML = `<p class="empty-state empty-dark">${text("Aucun concert annoncé pour le moment.", "No concerts have been announced yet.")}</p>`;
    return;
  }
  const ordered = [...items].sort((a, b) => new Date(a.date) - new Date(b.date));
  target.innerHTML = ordered.map(event => {
    const date = new Date(event.date);
    const status = getEventStatus(event.date);
    const past = status === "past";
    const month = new Intl.DateTimeFormat(dateLocale(), { month: "short" }).format(date).replace(".", "");
    const day = new Intl.DateTimeFormat("fr-BE", { day: "2-digit" }).format(date);
    const time = new Intl.DateTimeFormat("fr-BE", { hour: "2-digit", minute: "2-digit" }).format(date);
    const mapLink = googleMapsDirections(event);
    return `<article class="event-card ${past ? "past-event" : ""}">
      <div class="event-date"><span class="month">${escapeHtml(month)}</span><span class="day">${day}</span></div>
      ${safeImageUrl(event.imageUrl) ? `<img class="event-poster" src="${escapeHtml(event.imageUrl)}" alt="${text("Affiche", "Poster")}: ${escapeHtml(event.title)}" loading="lazy" />` : ""}
      <div class="event-info"><h3>${escapeHtml(event.title)}</h3>
        <div class="event-meta">${formatDate(event.date)} · ${time}<br />${escapeHtml(event.venue)}
          ${mapLink ? `<br /><a class="map-link" href="${escapeHtml(mapLink)}" target="_blank" rel="noopener noreferrer">📍 ${escapeHtml(event.address || text("Lieu du concert", "Concert venue"))} · ${text("Itinéraire Google Maps", "Google Maps directions")} ↗</a>` : ""}
        </div>
      </div>
      <div class="event-description">${escapeHtml(event.description)}<span class="event-status" data-event-status="${escapeHtml(event.date)}" data-status-event-id="${escapeHtml(event.id)}" data-status-state="${status}"></span></div>
      <div class="event-buy" data-event-actions="${escapeHtml(event.id)}">${renderEventListActions(event, status)}</div>
    </article>`;
  }).join("");
  startCountdowns();
}

function renderEventDetail(event) {
  const target = document.querySelector("#event-detail-content");
  const status = getEventStatus(event.date);
  const categories = (event.categories || []).map(category => {
    const remaining = category.remaining ?? category.capacity;
    return `<article class="detail-category" style="--ticket-color:${escapeHtml(category.color)}">
      <span class="detail-category-name">${escapeHtml(category.name)}</span>
      <strong>${priceLabel(category.price)}</strong>
      <small>${remaining} ${text("place(s) restante(s)", "seat(s) remaining")}</small>
    </article>`;
  }).join("");
  const mapLink = googleMapsDirections(event);
  const audio = safeAudioUrl(event.audioUrl)
    ? `<div class="event-audio"><span>${text("Ambiance musicale", "Event soundtrack")}</span><audio id="event-audio-player" src="${escapeHtml(event.audioUrl)}" autoplay controls preload="auto"></audio><p id="audio-status" aria-live="polite">${text("La lecture automatique peut être bloquée par votre navigateur.", "Autoplay may be blocked by your browser.")}</p></div>`
    : "";
  target.innerHTML = `<a class="underlined-link event-back" href="/evenements" data-route="evenements">${text("← Tous les événements", "← All events")}</a>
    <div class="event-detail-grid">
      <div class="event-detail-poster">${safeImageUrl(event.imageUrl) ? `<img src="${escapeHtml(event.imageUrl)}" alt="${text("Affiche", "Poster")}: ${escapeHtml(event.title)}" />` : ""}</div>
      <div class="event-detail-copy">
        <div class="section-label"><span>${text("Événement du chœur", "Choir event")}</span></div>
        <h1>${escapeHtml(event.title)}</h1>
        <p class="detail-date">${formatDate(event.date)} · ${new Intl.DateTimeFormat(dateLocale(), { hour: "2-digit", minute: "2-digit" }).format(new Date(event.date))}</p>
        <div class="detail-countdown event-status" data-event-status="${escapeHtml(event.date)}" data-status-event-id="${escapeHtml(event.id)}" data-status-state="${status}" data-booking-state="${getTicketSalesState(event.date)}"></div>
        <p class="detail-description">${escapeHtml(event.description)}</p>
        <div class="detail-venue"><strong>${escapeHtml(event.venue)}</strong><span>${escapeHtml(event.address)}</span>
          ${mapLink ? `<a class="map-link" href="${escapeHtml(mapLink)}" target="_blank" rel="noopener noreferrer">📍 ${text("Itinéraire Google Maps", "Google Maps directions")} ↗</a>` : ""}
        </div>
        ${audio}
        <div id="detail-event-actions" data-event-actions="${escapeHtml(event.id)}">${renderEventDetailActions(event, status, categories)}</div>
      </div>
    </div>`;
  target.querySelector("#detail-book")?.addEventListener("click", () => openBooking(event.id));
  const player = target.querySelector("#event-audio-player");
  if (player) {
    player.play().then(() => {
      target.querySelector("#audio-status").textContent = text("La musique accompagne votre visite.", "Enjoy the music as you explore.");
    }).catch(() => {
      target.querySelector("#audio-status").textContent = text("Appuyez sur lecture pour écouter la musique de l’événement.", "Press play to hear the event soundtrack.");
    });
  }
  startCountdowns();
}

function startCountdowns() {
  clearInterval(countdownTimer);
  const update = () => document.querySelectorAll("[data-event-status]").forEach(element => {
    const start = new Date(element.dataset.eventStatus).getTime();
    const remaining = start - Date.now();
    const status = getEventStatus(element.dataset.eventStatus);
    const bookingState = getTicketSalesState(element.dataset.eventStatus);
    element.closest(".event-card")?.classList.toggle("past-event", status === "past");
    element.classList.toggle("is-in-progress", status === "in-progress");
    element.classList.toggle("is-past", status === "past");
    if (element.dataset.statusState !== status || element.dataset.bookingState !== bookingState) {
      element.dataset.statusState = status;
      element.dataset.bookingState = bookingState;
      const event = siteContent.events.find(item => item.id === element.dataset.statusEventId);
      const actions = element.closest(".event-card")?.querySelector("[data-event-actions]") || document.querySelector("#detail-event-actions");
      if (actions && event) {
        if (actions.closest(".event-card"))
          actions.innerHTML = renderEventListActions(event, status);
        else {
          const categories = (event.categories || []).map(category => {
            const remaining = category.remaining ?? category.capacity;
            return `<article class="detail-category" style="--ticket-color:${escapeHtml(category.color)}">
              <span class="detail-category-name">${escapeHtml(category.name)}</span><strong>${priceLabel(category.price)}</strong>
              <small>${remaining} ${text("place(s) restante(s)", "seat(s) remaining")}</small></article>`;
          }).join("");
          actions.innerHTML = renderEventDetailActions(event, status, categories);
          actions.querySelector("#detail-book")?.addEventListener("click", () => openBooking(event.id));
        }
      }
    }
    if (status === "in-progress") {
      element.textContent = text("En cours…", "In progress…");
      return;
    }
    if (status === "past") {
      element.textContent = text("Événement déjà passé", "Event has ended");
      return;
    }
    const seconds = Math.floor(remaining / 1000);
    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const secs = seconds % 60;
    element.textContent = currentLanguage === "en"
      ? `In ${days} d · ${String(hours).padStart(2, "0")} h · ${String(minutes).padStart(2, "0")} min · ${String(secs).padStart(2, "0")} sec`
      : `Dans ${days} j · ${String(hours).padStart(2, "0")} h · ${String(minutes).padStart(2, "0")} min · ${String(secs).padStart(2, "0")} s`;
  });
  update();
  if (document.querySelector("[data-event-status]"))
    countdownTimer = setInterval(update, 1000);
}

function renderGalleries(events) {
  const galleries = events.filter(event => event.galleryUrl && safeUrl(event.galleryUrl) && getEventStatus(event.date) === "past");
  document.querySelector("#gallery-list").innerHTML = galleries.length
    ? galleries.map(event => `<a class="gallery-item" href="${escapeHtml(event.galleryUrl)}" target="_blank" rel="noopener noreferrer"><span>${escapeHtml(event.title)} · ${formatDate(event.date)}</span><span aria-hidden="true">↗</span></a>`).join("")
    : `<p class="gallery-empty">${text("Les souvenirs s’afficheront ici dès qu’ils seront disponibles.", "Memories will appear here as they become available.")}</p>`;
}

function getEventStatus(startDate) {
  const start = new Date(startDate).getTime();
  const now = Date.now();
  if (now < start) return "upcoming";
  if (now < start + EVENT_DURATION_MS) return "in-progress";
  return "past";
}

function getTicketSalesState(startDate) {
  return Date.now() < new Date(startDate).getTime() + TICKET_SALES_DURATION_MS ? "open" : "closed";
}

function renderEventListActions(event, status) {
  if (status === "past")
    return safeUrl(event.galleryUrl)
      ? `<a class="button" href="${escapeHtml(event.galleryUrl)}" target="_blank" rel="noopener noreferrer">${text("Voir les souvenirs", "View memories")} ↗</a>`
      : `<a class="button" href="/souvenirs" data-route="souvenirs">${text("Voir les souvenirs", "View memories")} →</a>`;
  return `<a class="button event-more" href="/evenements/${encodeURIComponent(event.id)}" data-event-id="${escapeHtml(event.id)}">${text("Voir plus", "View details")} <span aria-hidden="true">→</span></a>`;
}

function renderEventDetailActions(event, status, categories) {
  if (status === "past")
    return safeUrl(event.galleryUrl)
      ? `<a class="button button-gold" href="${escapeHtml(event.galleryUrl)}" target="_blank" rel="noopener noreferrer">${text("Voir les souvenirs", "View memories")} ↗</a>`
      : `<a class="button button-gold" href="/souvenirs" data-route="souvenirs">${text("Voir les souvenirs", "View memories")} →</a>`;
  if (getTicketSalesState(event.date) === "closed")
    return `<p class="event-meta">${text("La billetterie est fermée depuis deux heures après le début de l’activité.", "Ticket sales closed two hours after the event began.")}</p>`;
  return `<h2 class="ticket-options-title">${text("Choisissez votre billet", "Choose your ticket")}</h2><p class="currency-note">${currencyRateLabel()} · ${text("taux indicatif", "indicative rate")}</p><div class="detail-categories">${categories}</div><button class="button button-gold" id="detail-book" type="button">${text("Réserver mes billets", "Book tickets")} <span>→</span></button>`;
}

function openBooking(eventId) {
  const pendingReservationId = sessionStorage.getItem("choir-payment-reservation");
  const pendingAccessToken = sessionStorage.getItem("choir-payment-token");
  if (pendingReservationId && pendingAccessToken) {
    renderPaymentPending("", "USD", pendingReservationId);
    bookingDialog.showModal();
    pollPaymentStatus(pendingReservationId, pendingAccessToken);
    return;
  }
  const event = siteContent.events.find(item => item.id === eventId);
  if (!event) return;
  const selectableCategories = (event.categories || []).filter(category =>
    (category.remaining ?? category.capacity) > 0 && (category.price === 0 || siteContent.paymentsEnabled));
  if (!selectableCategories.length) {
    bookingContent.innerHTML = `<div class="section-label"><span>${text("Réservation", "Booking")}</span></div>
      <h2>${escapeHtml(event.title)}</h2>
      <p class="dialog-intro">${text("Aucune catégorie n’est actuellement réservable. La billetterie payante n’est pas encore activée ou les places sont épuisées.", "No ticket category is currently available. Paid ticketing is not enabled yet or seats are sold out.")}</p>`;
    bookingDialog.showModal();
    return;
  }
  const categories = (event.categories || []).map(category => {
    const remaining = category.remaining ?? category.capacity;
    const unavailablePayment = category.price > 0 && !siteContent.paymentsEnabled;
    return `<option value="${escapeHtml(category.id)}" data-remaining="${remaining}" data-paid="${category.price > 0}" ${remaining === 0 || unavailablePayment ? "disabled" : ""}>${escapeHtml(category.name)} — ${priceLabel(category.price)}${remaining ? ` (${remaining} ${text("places", "seats")})` : ` · ${text("complet", "sold out")}`}${unavailablePayment ? ` · ${text("paiement bientôt disponible", "payment not yet available")}` : ""}</option>`;
  }).join("");
  const mapLink = googleMapsDirections(event);
  bookingContent.innerHTML = `<div class="section-label"><span>${text("Réservation", "Booking")}</span></div>
    <h2>${escapeHtml(event.title)}</h2>
    ${safeImageUrl(event.imageUrl) ? `<img class="booking-poster" src="${escapeHtml(event.imageUrl)}" alt="${text("Affiche", "Poster")}: ${escapeHtml(event.title)}" />` : ""}
    <p class="dialog-intro">${formatDate(event.date)} · ${escapeHtml(event.venue)}<br />
      ${escapeHtml(event.address || text("Lieu du concert", "Concert venue"))} · ${mapLink ? `<a class="map-link" href="${escapeHtml(mapLink)}" target="_blank" rel="noopener noreferrer">${text("Ouvrir l’itinéraire Google Maps", "Open Google Maps directions")} ↗</a>` : ""}<br />
      ${siteContent.paymentsEnabled
        ? text("Le paiement se fait par demande Mobile Money sur le numéro indiqué.", "A Mobile Money payment request will be sent to the number you provide.")
        : text("Les réservations payantes sont temporairement indisponibles. Les billets gratuits restent réservables.", "Paid bookings are temporarily unavailable. Free tickets can still be booked.")}</p>
    <form class="form-grid" id="booking-form">
      <label>${text("Catégorie de billet", "Ticket category")}<select name="categoryId" required>${categories}</select></label>
      <label>${text("Nom complet", "Full name")}<input name="name" autocomplete="name" maxlength="100" required /></label>
      <label>${text("Adresse e-mail", "Email address")}<input name="email" type="email" autocomplete="email" maxlength="254" required /></label>
      <label id="mobile-money-field" hidden>${text("Numéro Mobile Money RDC", "DRC Mobile Money number")}<input name="phoneNumber" type="tel" autocomplete="tel" placeholder="+243…" /></label>
      <label>${text("Nombre de billets", "Number of tickets")}<select name="quantity">${Array.from({ length: 8 }, (_, i) => `<option value="${i + 1}">${i + 1} ${i === 0 ? text("billet", "ticket") : text("billets", "tickets")}</option>`).join("")}</select></label>
      <p class="form-error" id="booking-error" role="alert"></p>
      <button class="button button-gold" type="submit">${text("Obtenir mes billets", "Get my tickets")} <span>→</span></button>
    </form>`;
  bookingDialog.showModal();
  const categorySelect = document.querySelector("#booking-form select[name=categoryId]");
  const quantitySelect = document.querySelector("#booking-form select[name=quantity]");
  const phoneField = document.querySelector("#mobile-money-field");
  const phoneInput = phoneField.querySelector("input");
  const firstEnabledCategory = [...categorySelect.options].findIndex(option => !option.disabled);
  if (firstEnabledCategory >= 0)
    categorySelect.selectedIndex = firstEnabledCategory;
  categorySelect.addEventListener("change", () => {
    const remaining = Number(categorySelect.selectedOptions[0]?.dataset.remaining || 0);
    [...quantitySelect.options].forEach(option => { option.disabled = Number(option.value) > remaining; });
    const paid = categorySelect.selectedOptions[0]?.dataset.paid === "true";
    phoneField.hidden = !paid;
    phoneInput.required = paid;
  });
  categorySelect.dispatchEvent(new Event("change"));
  document.querySelector("#booking-form").addEventListener("submit", async eventSubmit => {
    eventSubmit.preventDefault();
    const form = new FormData(eventSubmit.currentTarget);
    const error = document.querySelector("#booking-error");
    const button = eventSubmit.currentTarget.querySelector("button[type=submit]");
    button.disabled = true;
    error.textContent = "";
    try {
      const result = await request("/api/tickets", {
        method: "POST",
        body: JSON.stringify({
          eventId,
          categoryId: form.get("categoryId"),
          name: form.get("name"),
          email: form.get("email"),
          phoneNumber: form.get("phoneNumber"),
          quantity: Number(form.get("quantity"))
        })
      });
      if (result.status === "pending") {
        sessionStorage.setItem("choir-payment-reservation", result.reservationId);
        sessionStorage.setItem("choir-payment-token", result.accessToken);
        renderPaymentPending(result.amount, result.currency, result.reservationId);
        pollPaymentStatus(result.reservationId, result.accessToken);
      } else {
        renderTicketConfirmation(result.tickets, result.emailSent, false);
      }
    } catch (requestError) {
      error.textContent = requestError.message;
      button.disabled = false;
    }
  });
}

function renderTicketConfirmation(tickets, emailSent, paid) {
  bookingContent.innerHTML = `<div class="section-label"><span>${text("À très bientôt !", "See you soon!")}</span></div>
    <h2>${text("Vos billets sont prêts.", "Your tickets are ready.")}</h2>
    <p class="dialog-intro">${text("Enregistrez ou imprimez cette page et présentez un QR code par personne à l’entrée.", "Save or print this page and present one QR code per person at the entrance.")}</p>
    <div class="demo-banner">${paid
      ? text("Paiement confirmé.", "Payment confirmed.")
      : text("Aucun paiement n’a été prélevé.", "No payment has been charged.")} ${emailSent
      ? text("La confirmation a été envoyée par e-mail ; un rappel partira environ six heures avant le concert.", "A confirmation email has been sent; a reminder will be sent about six hours before the concert.")
      : text("La confirmation n’a pas pu être envoyée par e-mail. Conservez vos billets affichés ici.", "The confirmation email could not be sent. Please keep the tickets displayed here.")}</div>
    <div class="ticket-results">${tickets.map(ticket => `<article class="ticket-result" style="--ticket-color:${escapeHtml(ticket.color)}">
      ${safeImageUrl(ticket.imageUrl) ? `<img class="ticket-poster" src="${escapeHtml(ticket.imageUrl)}" alt="Affiche : ${escapeHtml(ticket.eventTitle)}" />` : ""}
      <div><span class="ticket-category">${escapeHtml(ticket.categoryName)}</span><h3>${escapeHtml(ticket.eventTitle)}</h3>
        <p>${formatDate(ticket.eventDate)} · ${escapeHtml(ticket.eventVenue)}</p>
        <p>${escapeHtml(ticket.eventAddress)}</p>${googleMapsDirections(ticket) ? `<p><a class="map-link" href="${escapeHtml(googleMapsDirections(ticket))}" target="_blank" rel="noopener noreferrer">${text("Itinéraire Google Maps", "Google Maps directions")} ↗</a></p>` : ""}<p>${priceLabel(ticket.price)}</p>
        <p class="ticket-code">${escapeHtml(ticket.code)}</p></div>
      <img class="ticket-qr" src="${ticket.qrData}" alt="QR code unique du billet ${escapeHtml(ticket.code)}" />
    </article>`).join("")}</div>
    <button class="button button-gold" type="button" onclick="window.print()">${text("Imprimer les billets", "Print tickets")} <span>↗</span></button>`;
}

function renderPaymentPending(amount, currency, reservationId, requiresAdminReview = false) {
  const supportLink = `https://wa.me/${encodeURIComponent(siteContent.whatsapp || "243971023985")}`;
  const amountText = amount === "" ? "" : `${text("Montant", "Amount")} : ${amount} ${currency}. `;
  bookingContent.innerHTML = `<div class="section-label"><span>${text("Paiement Mobile Money", "Mobile Money payment")}</span></div>
    <h2>${requiresAdminReview
      ? text("Vérification en cours", "Verification in progress")
      : text("Confirmez la demande sur votre téléphone", "Confirm the request on your phone")}</h2>
    <p class="dialog-intro">${amountText}${text("Vérifiez la demande de paiement envoyée à votre numéro Mobile Money et saisissez votre code PIN sur votre téléphone uniquement.", "Approve the payment prompt sent to your Mobile Money number. Enter your PIN on your phone only.")}</p>
    <div class="demo-banner" id="payment-status-message" role="status" aria-live="polite">${requiresAdminReview
      ? text("Le paiement est toujours en attente. L’équipe doit vérifier la transaction ; vos places restent retenues.", "Payment is still pending. The team must review the transaction; your seats remain held.")
      : text("En attente de confirmation du prestataire. Ne fermez pas cette fenêtre ; vos billets seront affichés dès confirmation.", "Waiting for provider confirmation. Keep this window open; your tickets will appear once confirmed.")}</div>
    <p class="field-help">${text(`Référence de réservation : ${reservationId}`, `Reservation reference: ${reservationId}`)} · <a href="${supportLink}" target="_blank" rel="noopener noreferrer">${text("Besoin d’aide ?", "Need help?")}</a></p>`;
}

async function pollPaymentStatus(reservationId, accessToken) {
  if (paymentPollInProgress) return;
  paymentPollInProgress = true;
  try {
    while (bookingDialog.open) {
      await new Promise(resolve => setTimeout(resolve, 4000));
      if (!bookingDialog.open) break;
      const status = await request(`/api/payments/${encodeURIComponent(reservationId)}`, {
        headers: { "X-Payment-Token": accessToken }
      });
      if (status.status === "complete") {
        clearPendingPayment();
        renderTicketConfirmation(status.tickets, status.emailSent, true);
        break;
      }
      if (status.status === "failed" || status.status === "released" || status.status === "paid_needs_review") {
        clearPendingPayment();
        renderPaymentOutcome(status);
        break;
      }
      if (status.requiresAdminReview)
        renderPaymentPending(status.amount, status.currency, reservationId, true);
    }
  } catch (error) {
    const message = document.querySelector("#payment-status-message");
    if (message)
      message.textContent = `${text("Impossible de vérifier le paiement pour le moment. La réservation reste protégée ; réessayez en laissant cette fenêtre ouverte.", "Payment status could not be checked. Your reservation remains protected; retry while keeping this window open.")} ${error.message}`;
  } finally {
    paymentPollInProgress = false;
  }
}

function renderPaymentOutcome(status) {
  const supportLink = `https://wa.me/${encodeURIComponent(siteContent.whatsapp || "243971023985")}`;
  const message = status.failureReason || text("Le paiement n’a pas été confirmé.", "The payment was not confirmed.");
  bookingContent.innerHTML = `<div class="section-label"><span>${text("État du paiement", "Payment status")}</span></div>
    <h2>${status.status === "paid_needs_review"
      ? text("Vérification nécessaire", "Review required")
      : text("Paiement non confirmé", "Payment not confirmed")}</h2>
    <p class="dialog-intro">${escapeHtml(message)}</p>
    <p><a class="button button-gold" href="${supportLink}" target="_blank" rel="noopener noreferrer">${text("Contacter le chœur", "Contact the choir")} →</a></p>`;
}

function clearPendingPayment() {
  sessionStorage.removeItem("choir-payment-reservation");
  sessionStorage.removeItem("choir-payment-token");
}

function resumePendingPayment() {
  if (hasResumedPayment) return;
  hasResumedPayment = true;
  const reservationId = sessionStorage.getItem("choir-payment-reservation");
  const accessToken = sessionStorage.getItem("choir-payment-token");
  if (!reservationId || !accessToken || paymentPollInProgress) return;
  setTimeout(() => {
    if (bookingDialog.open) return;
    renderPaymentPending("", "USD", reservationId);
    bookingDialog.showModal();
    pollPaymentStatus(reservationId, accessToken);
  }, 1000);
}

async function openAdmin() {
  stopScanner();
  await loadContent();
  try {
    adminUser = await request("/api/admin/me");
    await renderAdminDashboard("events");
  } catch {
    adminUser = null;
    renderAdminLogin();
  }
}

function renderAdminLogin(message = "") {
  stopScanner();
  const hint = siteContent.developmentMode
    ? '<div class="demo-banner">Compte local de démonstration : <strong>admin@redemptorismater.local</strong> · Mot de passe <strong>chorale-demo</strong>. Configurez CHOIR_ADMIN_PASSWORD en production.</div>'
    : "";
  adminContent.innerHTML = `<div class="admin-login-card">
    <div class="section-label"><span>Espace sécurisé</span></div>
    <h1>Connexion<br /><em>administrateur.</em></h1>
    <p class="dialog-intro">Connectez-vous pour gérer le site du chœur.</p>${hint}
    <form class="form-grid" id="admin-login">
      <label>Adresse e-mail<input type="email" name="email" autocomplete="username" required /></label>
      <label>Mot de passe<input type="password" name="password" autocomplete="current-password" required /></label>
      <p class="form-error" role="alert">${escapeHtml(message)}</p>
      <button class="button button-gold" type="submit">Se connecter <span>→</span></button>
    </form></div>`;
  document.querySelector("#admin-login").addEventListener("submit", async event => {
    event.preventDefault();
    const button = event.currentTarget.querySelector("button[type=submit]");
    button.disabled = true;
    const values = Object.fromEntries(new FormData(event.currentTarget));
    try {
      adminUser = await request("/api/admin/login", { method: "POST", body: JSON.stringify(values) });
      await renderAdminDashboard("events");
    } catch (error) {
      renderAdminLogin(error.message);
    }
    if (button.isConnected) button.disabled = false;
  });
}

async function renderAdminDashboard(tab) {
  stopScanner();
  await loadContent();
  adminContent.innerHTML = `<div class="admin-dashboard-heading">
    <div><div class="section-label"><span>Outils du chœur</span></div><h1>Bonjour, ${escapeHtml(adminUser?.name || "équipe")}.</h1></div>
    <button class="admin-link" id="admin-logout" type="button">Déconnexion</button>
    </div><div class="ticket-statistics" id="ticket-statistics"><span>Chargement des compteurs…</span></div>
    <div class="admin-tabs" role="tablist">
      <button data-tab="events" class="${tab === "events" ? "active" : ""}">Événements</button>
      <button data-tab="news" class="${tab === "news" ? "active" : ""}">Actualités</button>
      <button data-tab="photos" class="${tab === "photos" ? "active" : ""}">Photos du chœur</button>
      <button data-tab="scanner" class="${tab === "scanner" ? "active" : ""}">Scanner</button>
      <button data-tab="tickets" class="${tab === "tickets" ? "active" : ""}">Billets</button>
      <button data-tab="donations" class="${tab === "donations" ? "active" : ""}">Dons</button>
      <button data-tab="accounts" class="${tab === "accounts" ? "active" : ""}">Admins</button>
      <button data-tab="branding" class="${tab === "branding" ? "active" : ""}">Identité</button>
    </div><div id="admin-panel">Chargement…</div>`;
  adminContent.querySelector("#admin-logout").addEventListener("click", async () => {
    try { await request("/api/admin/logout", { method: "POST" }); }
    finally { adminUser = null; renderAdminLogin(); }
  });
  adminContent.querySelectorAll("[data-tab]").forEach(button => button.addEventListener("click", () => renderAdminDashboard(button.dataset.tab)));
  const panel = document.querySelector("#admin-panel");
  loadTicketSummary();
  try {
    if (tab === "events") renderEventAdmin(panel);
    if (tab === "news") renderNewsAdmin(panel);
    if (tab === "photos") renderChoirPhotosAdmin(panel);
    if (tab === "scanner") renderScannerAdmin(panel);
    if (tab === "tickets") await renderTicketsAdmin(panel);
    if (tab === "donations") await renderDonationsAdmin(panel);
    if (tab === "accounts") await renderAccountsAdmin(panel);
    if (tab === "branding") renderBrandingAdmin(panel);
  } catch (error) {
    panel.innerHTML = `<p class="form-error">${escapeHtml(error.message)}</p>`;
  }
}

function renderEventAdmin(panel, editing = null) {
  const dateValue = editing ? new Date(new Date(editing.date).getTime() - new Date(editing.date).getTimezoneOffset() * 60000).toISOString().slice(0, 16) : "";
  const initialCategories = editing?.categories?.length
    ? editing.categories
    : [
        { name: "Adulte", price: 12, capacity: 70, color: "#782b40", id: "" },
        { name: "Enfant", price: 6, capacity: 35, color: "#c29a55", id: "" },
        { name: "Soutien", price: 20, capacity: 15, color: "#314d40", id: "" }
      ];
  const categoryRows = initialCategories.map(categoryRow).join("");
  panel.innerHTML = `<p class="dialog-intro">${editing ? "Modifiez l'affiche, le lieu, les catégories de billets ou ajoutez le lien des photos après le concert." : "Créez un concert, ajoutez son affiche et ses tarifs. Vous pourrez déposer le lien de la galerie après l'événement."}</p>
    <form class="admin-form" id="event-form">
      <input type="hidden" name="id" value="${escapeHtml(editing?.id || "")}" />
      <label class="full">Titre<input name="title" maxlength="120" value="${escapeHtml(editing?.title || "")}" required /></label>
      <label>Date et heure<input name="date" type="datetime-local" value="${dateValue}" required /></label>
      <label>Nom du lieu<input name="venue" maxlength="200" value="${escapeHtml(editing?.venue || "")}" required /></label>
      <label class="full">Adresse du lieu<input id="location-search" type="search" autocomplete="street-address" value="${escapeHtml(editing?.address || "")}" placeholder="Saisissez une adresse ou recherchez un lieu" aria-autocomplete="list" aria-controls="location-results" /><span class="field-help">Saisissez l’adresse manuellement, choisissez une suggestion ou cliquez sur la carte. La carte et ses coordonnées sont facultatives.</span></label>
      <div id="location-results" class="location-results full" role="listbox"></div>
      <input type="hidden" name="address" value="${escapeHtml(editing?.address || "")}" />
      <input type="hidden" name="latitude" value="${editing?.latitude ?? ""}" />
      <input type="hidden" name="longitude" value="${editing?.longitude ?? ""}" />
      <div id="event-location-map" class="event-location-map full" role="application" aria-label="Carte pour sélectionner le lieu du concert"></div>
      <div id="location-selection" class="location-selection full" aria-live="polite">${editing?.latitude != null && editing?.longitude != null ? `Lieu actuel : ${escapeHtml(editing.address || editing.venue)}` : "Aucun emplacement sélectionné. Choisissez un résultat ou cliquez sur la carte."}</div>
      <label class="full">Description<textarea name="description" maxlength="1000" required>${escapeHtml(editing?.description || "")}</textarea></label>
      <label class="full">Affiche du concert · JPG, PNG ou WebP, 5 Mo maximum<input name="image" type="file" accept="image/png,image/jpeg,image/webp" ${editing?.imageUrl ? "" : "required"} /></label>
      <div class="image-preview full" id="event-image-preview">${editing?.imageUrl ? `<img src="${escapeHtml(editing.imageUrl)}" alt="Affiche actuelle" />` : "<span>Aucune affiche sélectionnée.</span>"}</div>
      <input type="hidden" name="audioUrl" value="${escapeHtml(editing?.audioUrl || "")}" />
      <label class="full">Musique de l’événement · MP3, 15 Mo maximum<input name="audio" type="file" accept="audio/mpeg,.mp3" /></label>
      <div class="full">${safeAudioUrl(editing?.audioUrl) ? `<audio controls src="${escapeHtml(editing.audioUrl)}"></audio><span class="field-help">La musique se lancera à l’ouverture de la page détaillée, si le navigateur l’autorise.</span>` : "<span class=\"field-help\">Facultatif. L’autoplay dépend des règles du navigateur du visiteur.</span>"}</div>
      <label class="full">Catégories et tarifs des billets · prix en USD</label>
      <div class="ticket-category-editor full" id="category-rows">${categoryRows}</div>
      <button class="admin-secondary" id="add-category" type="button">+ Ajouter une catégorie</button>
      <label class="full">Lien de la galerie photo après le concert (facultatif)<input name="galleryUrl" type="url" placeholder="https://…" value="${escapeHtml(editing?.galleryUrl || "")}" /></label>
      <button class="button button-gold" type="submit">${editing ? "Enregistrer les modifications" : "Publier l’événement"} <span>→</span></button>
    </form><div class="admin-list">${siteContent.events.map(item => `<div class="admin-list-item"><span>${escapeHtml(item.title)} · ${formatDate(item.date)}</span><span class="admin-list-actions"><button data-edit-event="${escapeHtml(item.id)}">Modifier</button><button data-delete-event="${escapeHtml(item.id)}">Supprimer</button></span></div>`).join("")}</div>`;
  const form = panel.querySelector("#event-form");
  connectImagePreview(form.elements.image, panel.querySelector("#event-image-preview"));
  initializeLocationPicker(form, panel, editing);
  panel.querySelector("#add-category").addEventListener("click", () => {
    panel.querySelector("#category-rows").insertAdjacentHTML("beforeend", categoryRow({ name: "", price: 0, capacity: 20, color: "#782b40", id: "" }));
  });
  panel.querySelector("#category-rows").addEventListener("click", event => {
    const remove = event.target.closest("[data-remove-category]");
    if (remove) remove.closest(".ticket-category-row").remove();
  });
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = form.querySelector("button[type=submit]");
    button.disabled = true;
    try {
      const address = form.elements.address.value.trim() ||
        form.querySelector("#location-search").value.trim() ||
        form.elements.venue.value.trim();
      if (!address)
        throw new Error("Indiquez l’adresse du lieu ou sélectionnez un emplacement sur la carte.");
      const file = form.elements.image.files[0];
      const imageUrl = file ? await uploadImage(file) : editing?.imageUrl;
      const audioFile = form.elements.audio.files[0];
      const audioUrl = audioFile ? await uploadAudio(audioFile) : editing?.audioUrl || "";
      const categories = [...panel.querySelectorAll(".ticket-category-row")].map(row => ({
        id: row.querySelector("[name=categoryId]").value,
        name: row.querySelector("[name=categoryName]").value,
        price: Number(row.querySelector("[name=categoryPrice]").value),
        capacity: Number(row.querySelector("[name=categoryCapacity]").value),
        color: row.querySelector("[name=categoryColor]").value
      }));
      const values = Object.fromEntries(new FormData(form));
      values.date = new Date(values.date).toISOString();
      values.address = address;
      const hasCoordinates = Boolean(values.latitude && values.longitude);
      values.latitude = hasCoordinates ? Number(values.latitude) : null;
      values.longitude = hasCoordinates ? Number(values.longitude) : null;
      values.capacity = categories.reduce((total, category) => total + category.capacity, 0);
      values.price = categories.length ? Math.min(...categories.map(category => category.price)) : 0;
      values.imageUrl = imageUrl;
      values.audioUrl = audioUrl;
      values.categories = categories;
      delete values.image;
      delete values.audio;
      await request("/api/admin/events", { method: "POST", body: JSON.stringify(values) });
      await loadContent();
      await renderAdminDashboard("events");
      showToast("Événement enregistré.");
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  });
  panel.querySelectorAll("[data-edit-event]").forEach(button => button.addEventListener("click", () => {
    const event = siteContent.events.find(item => item.id === button.dataset.editEvent);
    if (event) renderEventAdmin(panel, event);
  }));
  panel.querySelectorAll("[data-delete-event]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Supprimer cet événement ? Les billets déjà réservés resteront enregistrés.")) return;
    try {
      await request(`/api/admin/events/${encodeURIComponent(button.dataset.deleteEvent)}`, { method: "DELETE" });
      await loadContent();
      await renderAdminDashboard("events");
    } catch (error) { showToast(error.message); }
  }));
}

function initializeLocationPicker(form, panel, editing) {
  const mapElement = panel.querySelector("#event-location-map");
  const search = panel.querySelector("#location-search");
  const results = panel.querySelector("#location-results");
  const selection = panel.querySelector("#location-selection");
  locationMap?.remove();
  locationMap = null;
  locationMarker = null;
  if (!window.L) {
    selection.textContent = "La carte n’a pas pu être chargée. Vérifiez votre connexion puis rechargez la page.";
    return;
  }

  const initialPosition = editing?.latitude != null && editing?.longitude != null
    ? [editing.latitude, editing.longitude]
    : [-4.325, 15.3222];
  locationMap = L.map(mapElement).setView(initialPosition, editing?.latitude != null ? 16 : 5);
  L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap</a>'
  }).addTo(locationMap);

  const latitude = Number(form.elements.latitude.value);
  const longitude = Number(form.elements.longitude.value);
  if (Number.isFinite(latitude) && Number.isFinite(longitude) &&
      form.elements.latitude.value !== "" && form.elements.longitude.value !== "") {
    locationMarker = L.marker([latitude, longitude]).addTo(locationMap);
  }

  locationMap.on("click", async event => {
    const lat = event.latlng.lat;
    const lon = event.latlng.lng;
    geocodeRequest?.abort();
    const controller = new AbortController();
    geocodeRequest = controller;
    setLocation({ lat, lon, display_name: `Position choisie sur la carte (${lat.toFixed(5)}, ${lon.toFixed(5)})` });
    selection.textContent = "Repère placé. Recherche de l’adresse…";
    try {
      const location = await lookupLocation(
        `https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${encodeURIComponent(lat)}&lon=${encodeURIComponent(lon)}&zoom=18&addressdetails=1`,
        controller.signal
      );
      if (!controller.signal.aborted && Number(form.elements.latitude.value) === lat && Number(form.elements.longitude.value) === lon) {
        setLocation({ ...location, lat, lon });
      }
    } catch (error) {
      if (error.name !== "AbortError")
        selection.textContent = `Repère sélectionné (${lat.toFixed(5)}, ${lon.toFixed(5)}). Adresse non disponible : ${error.message}`;
    }
  });

  search.addEventListener("input", () => {
    clearTimeout(locationSearchTimer);
    geocodeRequest?.abort();
    results.innerHTML = "";
    const query = search.value.trim();
    if (query.length < 3) return;
    results.innerHTML = '<div class="location-search-status">Recherche du lieu…</div>';
    locationSearchTimer = setTimeout(() => searchLocations(query, results, selection, form), 1200);
  });

  results.addEventListener("click", event => {
    const option = event.target.closest("[data-location-result]");
    if (!option) return;
    const result = geocodeResults[Number(option.dataset.locationResult)];
    if (result) {
      setLocation(result);
      locationMap.setView([result.lat, result.lon], 17);
      results.innerHTML = "";
    }
  });

  setTimeout(() => locationMap?.invalidateSize(), 100);
}

async function searchLocations(query, results, selection, form) {
  const controller = new AbortController();
  geocodeRequest = controller;
  try {
    const url = `https://nominatim.openstreetmap.org/search?format=jsonv2&addressdetails=1&limit=6&q=${encodeURIComponent(query)}`;
    geocodeResults = await lookupLocation(url, controller.signal);
    if (controller.signal.aborted) return;
    if (!geocodeResults.length) {
      results.innerHTML = '<div class="location-search-status">Aucun lieu trouvé. Essayez un nom plus précis ou cliquez sur la carte.</div>';
      return;
    }
    results.innerHTML = geocodeResults.map((item, index) => `
      <button class="location-result" type="button" role="option" data-location-result="${index}">
        <strong>${escapeHtml(item.name || item.display_name.split(",")[0])}</strong>
        <span>${escapeHtml(item.display_name)}</span>
      </button>`).join("");
  } catch (error) {
    if (error.name !== "AbortError")
      selection.textContent = `Recherche du lieu impossible : ${error.message}. Vous pouvez aussi cliquer directement sur la carte.`;
  }
}

async function lookupLocation(url, signal) {
  const delay = Math.max(0, 1100 - (Date.now() - lastGeocodeAt));
  if (delay) await new Promise(resolve => setTimeout(resolve, delay));
  if (signal?.aborted) throw new DOMException("Recherche annulée.", "AbortError");
  lastGeocodeAt = Date.now();
  const response = await fetch(url, {
    headers: { Accept: "application/json" },
    signal
  });
  if (!response.ok)
    throw new Error(`Le service cartographique a répondu ${response.status}.`);
  const data = await response.json();
  if (!Array.isArray(data))
    return normalizeGeocodedLocation(data);
  return data.map(normalizeGeocodedLocation);
}

function normalizeGeocodedLocation(result) {
  const lat = Number(result.lat);
  const lon = Number(result.lon);
  if (!Number.isFinite(lat) || !Number.isFinite(lon))
    throw new Error("Les coordonnées de ce résultat sont invalides.");
  const address = result.address || {};
  const name = result.name || address.amenity || address.building || address.shop ||
    address.tourism || address.leisure || address.road || result.display_name?.split(",")[0] || "";
  return {
    lat,
    lon,
    name,
    display_name: result.display_name || `${lat.toFixed(5)}, ${lon.toFixed(5)}`
  };
}

function setLocation(location) {
  if (!locationMap || !Number.isFinite(location.lat) || !Number.isFinite(location.lon)) return;
  const form = document.querySelector("#event-form");
  if (!form) return;
  form.elements.latitude.value = location.lat;
  form.elements.longitude.value = location.lon;
  form.elements.address.value = location.display_name;
  if (!form.elements.venue.value.trim() && location.name)
    form.elements.venue.value = location.name;
  if (locationMarker) locationMarker.setLatLng([location.lat, location.lon]);
  else locationMarker = L.marker([location.lat, location.lon]).addTo(locationMap);
  panelLocationMessage(location.display_name, location.lat, location.lon);
}

function panelLocationMessage(address, lat, lon) {
  const selection = document.querySelector("#location-selection");
  if (selection)
    selection.innerHTML = `Lieu sélectionné : <strong>${escapeHtml(address)}</strong><br /><span>${lat.toFixed(5)}, ${lon.toFixed(5)}</span>`;
}

function categoryRow(category) {
  return `<div class="ticket-category-row">
    <input type="hidden" name="categoryId" value="${escapeHtml(category.id || "")}" />
    <label>Nom<input name="categoryName" maxlength="60" value="${escapeHtml(category.name || "")}" placeholder="Ex. Adulte" required /></label>
    <label>Prix (USD)<input name="categoryPrice" type="number" min="0" max="100000" step="0.01" value="${Number(category.price) || 0}" required /></label>
    <label>Places<input name="categoryCapacity" type="number" min="0" max="10000" value="${Number(category.capacity) || 0}" required /></label>
    <label>Couleur<input name="categoryColor" type="color" value="${escapeHtml(/^#[0-9a-f]{6}$/i.test(category.color || "") ? category.color : "#782b40")}" /></label>
    <button class="remove-category" type="button" data-remove-category aria-label="Supprimer cette catégorie">×</button>
  </div>`;
}

function renderNewsAdmin(panel, editing = null) {
  const existingImages = editing ? newsImages(editing).filter(safeImageUrl) : [];
  panel.innerHTML = `<p class="dialog-intro">Publiez une actualité avec jusqu’à 10 photos JPG, PNG ou WebP (5 Mo maximum par photo).</p>
    <form class="admin-form" id="news-form">
      <input type="hidden" name="id" value="${escapeHtml(editing?.id || "")}" />
      <label class="full">Titre<input name="title" maxlength="120" value="${escapeHtml(editing?.title || "")}" required /></label>
      <label class="full">Texte<textarea name="body" maxlength="1500" required>${escapeHtml(editing?.body || "")}</textarea></label>
      <label class="full">Photos · JPG, PNG ou WebP, jusqu’à 10 photos<input name="images" type="file" accept="image/png,image/jpeg,image/webp" multiple ${existingImages.length ? "" : "required"} /></label>
      <div class="image-preview news-image-preview full" id="news-image-preview">${existingImages.length ? existingImages.map(imageUrl => `<img src="${escapeHtml(imageUrl)}" alt="Photo actuelle" />`).join("") : "<span>Aucune photo sélectionnée.</span>"}</div>
      <button class="button button-gold" type="submit">${editing ? "Enregistrer" : "Publier l’actualité"} <span>→</span></button>
    </form><div class="admin-list">${siteContent.news.map(item => `<div class="admin-list-item"><span>${escapeHtml(item.title)}</span><span class="admin-list-actions"><button data-edit-news="${escapeHtml(item.id)}">Modifier</button><button data-delete-news="${escapeHtml(item.id)}">Supprimer</button></span></div>`).join("")}</div>`;
  const form = panel.querySelector("#news-form");
  form.elements.images.addEventListener("change", () => {
    const files = [...form.elements.images.files];
    if (!files.length) return;
    panel.querySelector("#news-image-preview").innerHTML = files
      .map(file => `<img src="${URL.createObjectURL(file)}" alt="Aperçu de ${escapeHtml(file.name)}" />`).join("");
  });
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = form.querySelector("button[type=submit]");
    button.disabled = true;
    try {
      const selectedFiles = [...form.elements.images.files];
      if (selectedFiles.length > 10)
        throw new Error("Choisissez au maximum 10 photos pour une actualité.");
      const imageUrls = selectedFiles.length
        ? await Promise.all(selectedFiles.map(uploadImage))
        : existingImages;
      if (!imageUrls.length)
        throw new Error("Ajoutez au moins une photo à l’actualité.");
      const values = Object.fromEntries(new FormData(form));
      values.imageUrls = imageUrls;
      values.imageUrl = imageUrls[0];
      delete values.images;
      await request("/api/admin/news", { method: "POST", body: JSON.stringify(values) });
      await loadContent();
      await renderAdminDashboard("news");
      showToast("Actualité publiée.");
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  });
  panel.querySelectorAll("[data-edit-news]").forEach(button => button.addEventListener("click", () => {
    const news = siteContent.news.find(item => item.id === button.dataset.editNews);
    if (news) renderNewsAdmin(panel, news);
  }));
  panel.querySelectorAll("[data-delete-news]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Supprimer cette actualité ?")) return;
    try {
      await request(`/api/admin/news/${encodeURIComponent(button.dataset.deleteNews)}`, { method: "DELETE" });
      await loadContent();
      await renderAdminDashboard("news");
    } catch (error) { showToast(error.message); }
  }));
}

function connectImagePreview(input, preview) {
  input.addEventListener("change", () => {
    const file = input.files[0];
    if (!file) return;
    const image = document.createElement("img");
    image.alt = "Aperçu de l’image sélectionnée";
    image.src = URL.createObjectURL(file);
    preview.replaceChildren(image);
  });
}

async function uploadImage(file) {
  const body = new FormData();
  body.append("image", file);
  const result = await request("/api/admin/images", { method: "POST", body });
  return result.imageUrl;
}

async function uploadAudio(file) {
  const body = new FormData();
  body.append("audio", file);
  const result = await request("/api/admin/audio", { method: "POST", body });
  return result.audioUrl;
}

function renderScannerAdmin(panel) {
  panel.innerHTML = `<p class="dialog-intro">Scannez le QR code présenté sur le billet ou saisissez son code manuellement. Chaque billet ne peut être validé qu'une seule fois.</p>
    <div class="scanner-box">
      <video class="scanner-video" id="scanner-video" playsinline muted></video>
      <button class="button button-gold" id="start-camera" type="button">Activer la caméra</button>
      <form class="form-grid" id="scan-form"><label>Code du billet<input name="code" placeholder="RM-…" required /></label><button class="button" type="submit">Vérifier le billet →</button></form>
      <div id="scan-feedback" aria-live="polite"></div>
    </div>`;
  panel.querySelector("#start-camera").addEventListener("click", startScanner);
  panel.querySelector("#scan-form").addEventListener("submit", async event => {
    event.preventDefault();
    await validateTicket(new FormData(event.currentTarget).get("code"));
  });
}

async function startScanner() {
  const video = document.querySelector("#scanner-video");
  const button = document.querySelector("#start-camera");
  const nativeScanner = "BarcodeDetector" in window;
  if (!nativeScanner && typeof window.jsQR !== "function") {
    showToast("Le décodeur QR n’a pas pu être chargé. Vérifiez votre connexion ou saisissez le code du billet.");
    return;
  }
  try {
    const detector = nativeScanner ? new BarcodeDetector({ formats: ["qr_code"] }) : null;
    scannerStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "environment" } });
    video.srcObject = scannerStream;
    await video.play();
    button.textContent = "Caméra activée";
    const canvas = document.createElement("canvas");
    const context = canvas.getContext("2d", { willReadFrequently: true });
    const scan = async () => {
      if (!scannerStream || !video.videoWidth) return;
      try {
        if (detector) {
          const codes = await detector.detect(video);
          if (codes.length) {
            await validateTicket(codes[0].rawValue);
            return;
          }
        } else {
          canvas.width = video.videoWidth;
          canvas.height = video.videoHeight;
          context.drawImage(video, 0, 0, canvas.width, canvas.height);
          const image = context.getImageData(0, 0, canvas.width, canvas.height);
          const code = window.jsQR(image.data, image.width, image.height, { inversionAttempts: "attemptBoth" });
          if (code) {
            await validateTicket(code.data);
            return;
          }
        }
      } catch (error) {
        showToast(`Impossible de lire le QR code : ${error.message}`);
        stopScanner();
        return;
      }
      scannerTimer = setTimeout(() => { scannerFrame = requestAnimationFrame(scan); }, 200);
    };
    scan();
  } catch (error) {
    showToast(`Accès à la caméra impossible : ${error.message}. Utilisez le champ de saisie.`);
    stopScanner();
  }
}

function stopScanner() {
  if (scannerFrame) cancelAnimationFrame(scannerFrame);
  if (scannerTimer) clearTimeout(scannerTimer);
  scannerFrame = null;
  scannerTimer = null;
  scannerStream?.getTracks().forEach(track => track.stop());
  scannerStream = null;
  const video = document.querySelector("#scanner-video");
  if (video) video.srcObject = null;
}

async function validateTicket(code) {
  const feedback = document.querySelector("#scan-feedback");
  if (!feedback) return;
  try {
    const result = await request("/api/admin/scan", { method: "POST", body: JSON.stringify({ code }) });
    feedback.innerHTML = `<div class="scan-result">${escapeHtml(result.message)}</div>`;
    const input = document.querySelector("#scan-form input[name=code]");
    if (input) input.value = "";
    stopScanner();
  } catch (error) {
    feedback.innerHTML = `<div class="scan-result error">${escapeHtml(error.message)}</div>`;
    stopScanner();
  }
}

async function renderTicketsAdmin(panel) {
  const [tickets, reservations] = await Promise.all([
    request("/api/admin/tickets"),
    request("/api/admin/payment-reservations")
  ]);
  panel.innerHTML = `<p class="dialog-intro">${tickets.length} billet(s) délivré(s). Les billets payants ne sont créés qu’après confirmation du paiement ; les places en attente ne sont pas automatiquement libérées. Un rappel e-mail est envoyé environ six heures avant chaque concert.</p>
    ${reservations.length ? `<h3>Réservations Mobile Money en attente ou à vérifier</h3><div class="admin-list">${reservations.map(reservation => {
      const needsReview = reservation.status === "paid_needs_review";
      const reviewAfter = new Date(reservation.reviewAfter);
      const canRelease = !needsReview && Date.now() >= reviewAfter.getTime();
      const remainingMinutes = Math.max(1, Math.ceil((reviewAfter.getTime() - Date.now()) / 60000));
      return `<div class="ticket-admin-row"><span>${escapeHtml(reservation.name)} · ${escapeHtml(reservation.eventTitle)}<small>${escapeHtml(reservation.email)} · ${escapeHtml(reservation.phoneNumber)} · ${escapeHtml(reservation.categoryName)} · ${reservation.quantity} billet(s) · ${priceLabel(reservation.amount)} · ${needsReview ? escapeHtml(reservation.failureReason || "Paiement à vérifier manuellement.") : `En attente depuis ${formatDate(reservation.createdAt)}`}</small></span>
        ${needsReview
          ? `<button class="admin-secondary" data-issue-payment="${escapeHtml(reservation.id)}">${text("Confirmer et émettre", "Confirm and issue tickets")}</button>`
          : `<button class="admin-secondary" data-release-payment="${escapeHtml(reservation.id)}" ${canRelease ? "" : "disabled"}>${canRelease ? text("Libérer les places", "Release seats") : text(`Attendre ${remainingMinutes} min`, `Wait ${remainingMinutes} min`)}</button>`}</div>`;
    }).join("")}</div>` : ""}
    <h3>Billets délivrés</h3>
    <div class="admin-list">${tickets.length ? tickets.map(ticket => `<div class="ticket-admin-row"><span>${escapeHtml(ticket.name)} · ${escapeHtml(ticket.eventTitle)}<small>${escapeHtml(ticket.email)} · ${escapeHtml(ticket.categoryName)} · ${priceLabel(ticket.price)} · ${escapeHtml(ticket.code)}${ticket.reminderSentAt ? " · Rappel envoyé" : ""}</small></span><strong class="ticket-status ${ticket.isUsed ? "used" : ""}">${ticket.isUsed ? "Utilisé" : "À valider"}</strong></div>`).join("") : "<p class=\"empty-state\">Aucun billet délivré pour le moment.</p>"}</div>`;
  panel.querySelectorAll("[data-release-payment]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Avez-vous vérifié le statut de la transaction auprès de Relworx avant de libérer ces places ?"))
      return;
    button.disabled = true;
    try {
      await request(`/api/admin/payment-reservations/${encodeURIComponent(button.dataset.releasePayment)}/release`, { method: "POST" });
      await loadContent();
      await renderTicketsAdmin(panel);
      loadTicketSummary();
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  }));
  panel.querySelectorAll("[data-issue-payment]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Avez-vous vérifié dans le tableau de bord Relworx que le paiement est effectivement encaissé ? Les billets seront émis immédiatement."))
      return;
    button.disabled = true;
    try {
      await request(`/api/admin/payment-reservations/${encodeURIComponent(button.dataset.issuePayment)}/issue`, { method: "POST" });
      await loadContent();
      await renderTicketsAdmin(panel);
      loadTicketSummary();
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  }));
}

async function renderDonationsAdmin(panel) {
  const donations = await request("/api/admin/donations");
  panel.innerHTML = `<p class="dialog-intro">Demandes de dons et engagements reçus. Vérifiez le transfert sur le compte du chœur avant de marquer un don comme encaissé.</p>
    <div class="admin-list">${donations.length ? donations.map(donation => {
      const isPledge = donation.type === "pledge";
      const status = donation.status === "received" ? "Reçu" : isPledge ? "Engagement" : "À vérifier";
      const method = donation.paymentMethod === "mobile-money" ? "Mobile Money"
        : donation.paymentMethod === "bank-transfer" ? "Virement bancaire" : "";
      const details = [
        donation.email,
        donation.phoneNumber,
        method,
        donation.transferReference ? `Référence : ${donation.transferReference}` : "",
        isPledge && donation.dueDate ? `Échéance : ${formatDate(donation.dueDate)}` : "",
        `Reçu le ${formatDate(donation.createdAt)}`
      ].filter(Boolean).map(escapeHtml).join(" · ");
      return `<div class="ticket-admin-row donation-admin-row">
        <span>${escapeHtml(donation.name)} · ${isPledge ? "Souscription" : "Don"} · ${priceLabel(donation.amount)}
          <small>${details}</small></span>
        <span class="donation-admin-actions"><strong class="ticket-status ${donation.status === "received" ? "used" : ""}">${status}</strong>
          ${donation.status !== "received" ? `<button class="admin-secondary" data-mark-donation-received="${escapeHtml(donation.id)}">Marquer reçu</button>` : ""}</span>
      </div>`;
    }).join("") : "<p class=\"empty-state\">Aucun don enregistré pour le moment.</p>"}</div>`;
  panel.querySelectorAll("[data-mark-donation-received]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Avez-vous vérifié que le don a bien été reçu par le chœur ?")) return;
    button.disabled = true;
    try {
      await request(`/api/admin/donations/${encodeURIComponent(button.dataset.markDonationReceived)}/received`, { method: "POST" });
      await renderDonationsAdmin(panel);
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  }));
}

function renderChoirPhotosAdmin(panel) {
  const photos = siteContent.choirPhotos || [];
  panel.innerHTML = `<p class="dialog-intro">Ajoutez des photos du chœur. Elles apparaîtront en ouverture du site et dans la page « À propos ».</p>
    <form class="admin-form" id="choir-photos-form">
      <label class="full">Photos du chœur · JPG, PNG ou WebP, 5 Mo maximum par photo<input name="images" type="file" accept="image/png,image/jpeg,image/webp" multiple required /></label>
      <div class="image-preview news-image-preview full" id="choir-photos-preview"><span>Aucune photo sélectionnée.</span></div>
      <button class="button button-gold" type="submit">Ajouter les photos <span>→</span></button>
    </form>
    <div class="admin-photo-grid">${photos.length ? photos.map(photo => `<figure class="admin-photo-item">
      <img src="${escapeHtml(photo.imageUrl)}" alt="Photo du chœur" />
      <button type="button" class="admin-secondary" data-delete-choir-photo="${escapeHtml(photo.id)}">Supprimer</button>
    </figure>`).join("") : "<p class=\"empty-state\">Aucune photo du chœur n’a encore été ajoutée.</p>"}</div>`;
  const form = panel.querySelector("#choir-photos-form");
  form.elements.images.addEventListener("change", () => {
    const files = [...form.elements.images.files];
    panel.querySelector("#choir-photos-preview").innerHTML = files.length
      ? files.map(file => `<img src="${URL.createObjectURL(file)}" alt="Aperçu de ${escapeHtml(file.name)}" />`).join("")
      : "<span>Aucune photo sélectionnée.</span>";
  });
  form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = form.querySelector("button[type=submit]");
    const files = [...form.elements.images.files];
    if (files.length > 20) {
      showToast("Ajoutez au maximum 20 photos à la fois.");
      return;
    }
    button.disabled = true;
    try {
      for (const file of files) {
        const imageUrl = await uploadImage(file);
        await request("/api/admin/choir-photos", {
          method: "POST",
          body: JSON.stringify({ imageUrl })
        });
      }
      await loadContent();
      await renderAdminDashboard("photos");
      showToast("Photos du chœur ajoutées.");
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  });
  panel.querySelectorAll("[data-delete-choir-photo]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Supprimer cette photo du chœur ?")) return;
    try {
      await request(`/api/admin/choir-photos/${encodeURIComponent(button.dataset.deleteChoirPhoto)}`, { method: "DELETE" });
      await loadContent();
      await renderAdminDashboard("photos");
    } catch (error) {
      showToast(error.message);
    }
  }));
}

async function renderAccountsAdmin(panel) {
  const accounts = await request("/api/admin/accounts");
  panel.innerHTML = `<p class="dialog-intro">Chaque membre de l’équipe utilise son propre compte. Les mots de passe doivent contenir au moins 12 caractères.</p>
    <form class="admin-form" id="account-form">
      <label>Nom<input name="name" maxlength="100" required /></label>
      <label>Adresse e-mail<input name="email" type="email" maxlength="254" required /></label>
      <label class="full">Mot de passe temporaire<input name="password" type="password" minlength="12" maxlength="256" autocomplete="new-password" required /></label>
      <button class="button button-gold" type="submit">Créer le compte administrateur <span>→</span></button>
    </form><div class="admin-list">${accounts.map(account => `<div class="admin-list-item"><span>${escapeHtml(account.name)}<small>${escapeHtml(account.email)}</small></span><span class="admin-list-actions">${account.id === adminUser?.id ? "<strong>Votre compte</strong>" : `<button data-remove-account="${escapeHtml(account.id)}">Supprimer</button>`}</span></div>`).join("")}</div>`;
  panel.querySelector("#account-form").addEventListener("submit", async event => {
    event.preventDefault();
    const button = event.currentTarget.querySelector("button[type=submit]");
    button.disabled = true;
    try {
      const values = Object.fromEntries(new FormData(event.currentTarget));
      await request("/api/admin/accounts", { method: "POST", body: JSON.stringify(values) });
      await renderAdminDashboard("accounts");
      showToast("Compte administrateur créé.");
    } catch (error) {
      showToast(error.message);
      button.disabled = false;
    }
  });
  panel.querySelectorAll("[data-remove-account]").forEach(button => button.addEventListener("click", async () => {
    if (!confirm("Supprimer ce compte administrateur ?")) return;
    try {
      await request(`/api/admin/accounts/${encodeURIComponent(button.dataset.removeAccount)}`, { method: "DELETE" });
      await renderAdminDashboard("accounts");
    } catch (error) { showToast(error.message); }
  }));
}

function renderBrandingAdmin(panel) {
  panel.innerHTML = `<p class="dialog-intro">Remplacez le monogramme provisoire par le logo officiel du chœur. Un fichier image PNG, JPG ou WebP de moins de 5 Mo est accepté.</p>
    <form class="admin-form" id="branding-form">
      <label class="full">Logo du chœur<input name="image" type="file" accept="image/png,image/jpeg,image/webp" /></label>
      <div class="image-preview full" id="branding-preview">${siteContent.logoUrl ? `<img src="${escapeHtml(siteContent.logoUrl)}" alt="Logo actuel" />` : "<span>Monogramme provisoire RM.</span>"}</div>
      <button class="button button-gold" type="submit">Mettre à jour le logo <span>→</span></button>
      ${siteContent.logoUrl ? '<button class="admin-secondary" id="remove-logo" type="button">Réutiliser le monogramme RM</button>' : ""}
    </form><p class="dialog-intro">Contact WhatsApp du chœur : +${escapeHtml(siteContent.whatsapp)}. Pour le changer, modifiez la variable CHOIR_WHATSAPP avant de lancer le serveur.</p>`;
  const form = panel.querySelector("#branding-form");
  connectImagePreview(form.elements.image, panel.querySelector("#branding-preview"));
  form.addEventListener("submit", async event => {
    event.preventDefault();
    try {
      const file = form.elements.image.files[0];
      if (!file) throw new Error("Choisissez le fichier du logo avant de l’envoyer.");
      const logoUrl = await uploadImage(file);
      await request("/api/admin/branding", { method: "POST", body: JSON.stringify({ logoUrl }) });
      await loadContent();
      await renderAdminDashboard("branding");
      showToast("Logo mis à jour.");
    } catch (error) { showToast(error.message); }
  });
  panel.querySelector("#remove-logo")?.addEventListener("click", async () => {
    try {
      await request("/api/admin/branding", { method: "POST", body: JSON.stringify({ logoUrl: "" }) });
      await loadContent();
      await renderAdminDashboard("branding");
    } catch (error) { showToast(error.message); }
  });
}

function formatDate(value) {
  return new Intl.DateTimeFormat(dateLocale(), { day: "numeric", month: "long", year: "numeric" }).format(new Date(value));
}
function dateLocale() {
  return currentLanguage === "en" ? "en-GB" : "fr-BE";
}
function formatPrice(value) {
  const currency = siteContent.currency || { code: "USD", cdfPerUsd: 2400 };
  const usd = new Intl.NumberFormat("en-US", { style: "currency", currency: currency.code || "USD", maximumFractionDigits: 2 }).format(value);
  const cdf = new Intl.NumberFormat(dateLocale(), { maximumFractionDigits: 0 }).format(Number(value) * Number(currency.cdfPerUsd || 2400));
  return `${usd} (≈ ${cdf} CDF)`;
}
function currencyRateLabel() {
  const rate = Number(siteContent.currency?.cdfPerUsd || 2400);
  return `1 USD = ${new Intl.NumberFormat(dateLocale(), { maximumFractionDigits: 2 }).format(rate)} CDF`;
}
function priceLabel(value) {
  return Number(value) === 0 ? text("Entrée libre", "Free entry") : formatPrice(value);
}
function safeAudioUrl(value) {
  return typeof value === "string" && /^\/uploads\/[a-fA-F0-9]{32}\.mp3$/i.test(value);
}
function googleMapsDirections(location) {
  const hasCoordinates = Number.isFinite(Number(location.latitude)) &&
    Number.isFinite(Number(location.longitude)) &&
    location.latitude !== null && location.latitude !== "" &&
    location.longitude !== null && location.longitude !== "";
  const destination = hasCoordinates
    ? `${location.latitude},${location.longitude}`
    : [location.venue, location.address].filter(Boolean).join(", ");
  return destination
    ? `https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(destination)}`
    : "";
}
function safeUrl(value) {
  try { const url = new URL(value); return url.protocol === "https:" || url.protocol === "http:"; } catch { return false; }
}
function safeImageUrl(value) {
  return safeUrl(value) || typeof value === "string" && (
    /^\/uploads\/[a-fA-F0-9]{32}\.(png|jpe?g|webp)$/i.test(value) ||
    value === "/images/news-placeholder.svg" ||
    value === "/images/event-placeholder.svg"
  );
}
function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, char => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);
}
function showToast(message) {
  toast.textContent = message;
  toast.classList.add("visible");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => toast.classList.remove("visible"), 3200);
}
