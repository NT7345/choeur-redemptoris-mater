# Chœur des petits chanteurs Redemptoris Mater

Site en français avec des pages distinctes (accueil, à propos, actualités, événements, souvenirs et contact), un espace d'administration connecté, les affiches et images, les catégories de billets avec couleurs et quotas, les QR codes nominatifs et le contrôle des entrées. Le stockage principal du contenu et des comptes administrateur utilise SQL Server Express.

Le site public propose un sélecteur français/anglais dans la navigation. Le choix de langue est mémorisé sur l’appareil du visiteur. Les textes saisis par les administrateurs (actualités, descriptions d’événements, catégories et adresses) restent dans leur langue d’origine : ils ne sont pas traduits automatiquement. L’espace d’administration reste en français.

## Lancer le site en local

Prérequis : le SDK .NET 11, **Node.js 20 ou plus récent** (pour l’interface Vue) et le service SQL Server Express (`SQLEXPRESS`) en cours d’exécution.

La chaîne locale par défaut dans `appsettings.json` cible `.\SQLEXPRESS`, avec authentification Windows et la base `ChoirRedemptorisMater`. Créez cette base une fois avec SQL Server Management Studio ou `sqlcmd` si elle n’existe pas, puis lancez le site. Au premier démarrage, l’application crée ses tables et importe automatiquement `App_Data\content.json` et `App_Data\admins.json` si les tables correspondantes sont vides ; les fichiers JSON d’origine ne sont pas supprimés.

Dans PowerShell, ouvrez le dossier du projet et exécutez :

```powershell
cd "C:\Users\Bryan NTAMBWE\Documents\VSprojects"
dotnet run --urls http://localhost:5187
```

Ouvrez ensuite [http://localhost:5187](http://localhost:5187). Gardez le terminal ouvert pendant l'utilisation ; arrêtez le serveur avec `Ctrl+C`.

## Interface Vue 3 (dossier `frontend/`)

L’interface publique et l’administration sont écrites en **Vue 3 + Vite** dans `frontend/`. Le backend C# est inchangé : Vite compile l’interface dans `wwwroot/` (`index.html` et `assets/`), qu’ASP.NET sert comme avant. Ces fichiers générés ne sont pas versionnés.

- `dotnet run` ou `dotnet build` compile l’interface automatiquement si ses sources ont changé (et lance `npm install` la première fois). Pour l’ignorer : `dotnet build -p:SkipFrontendBuild=true`.
- Pour travailler sur l’interface avec rechargement instantané, lancez le site ASP.NET puis, dans un second terminal :

```powershell
cd frontend
npm run dev
```

et ouvrez [http://localhost:5173](http://localhost:5173) : Vite relaie `/api`, `/uploads` et `/images` vers `http://localhost:5187`.

Organisation : `src/pages/` (pages publiques), `src/admin/` (onglets de l’administration), `src/components/` (éléments réutilisables), `src/composables/` (données, langue, formats), `src/styles/` (`base.css` reprend l’ancienne feuille de style, `motion.css` les animations, `sections.css` les nouvelles sections). Les animations respectent le réglage « réduire les animations » du visiteur.

### Connexion initiale locale

Ouvrez **Connexion administrateur** dans le pied de page, ou rendez-vous sur [http://localhost:5187/admin](http://localhost:5187/admin).

- Adresse locale de démonstration : `admin@redemptorismater.local`
- Mot de passe de démonstration (développement local uniquement) : `chorale-demo`

Si aucun compte n’existe dans SQL Server ni dans le fichier JSON importé, le premier compte est créé avec les identifiants locaux ci-dessus. En local, ces identifiants ne servent qu’à cette création initiale. Les mots de passe sont hachés ; les comptes suivants sont stockés dans SQL Server et se gèrent dans l'onglet **Admins**.

## Fonctionnalités d'administration

- **Événements** : publier, modifier ou supprimer un concert, y compris un concert passé pour ajouter ses souvenirs ; téléverser une affiche JPG, PNG ou WebP (12 Mo maximum) ; sélectionner le lieu dans les suggestions ou placer un repère sur la carte interactive ; ajouter un lien vers l'album photo après l'événement ; définir plusieurs catégories, prix, places et couleurs. Les concerts passés ne prennent pas de nouvelles réservations.
- **Détails des concerts** : chaque événement possède une page dédiée, un compte à rebours, le lieu et l’itinéraire, les tarifs et la réservation. Une musique facultative au format MP3, AAC, OGG/Opus, M4A, WAV, FLAC ou AIFF (15 Mo maximum) peut être téléversée ; les archives ZIP/RAR sont refusées. La lecture automatique est tentée, avec commandes de secours si le navigateur la bloque.
- **État des événements** : la billetterie ferme automatiquement deux heures après le début (la réservation est aussi refusée par le serveur). L’événement reste indiqué « En cours » pendant quatre heures, puis « déjà passé » ; le lien des souvenirs ouvre l’album s’il est disponible, sinon la page Souvenirs.
- **Accueil et navigation** : écran de bienvenue animé en fondu et montée, puis fondu croisé entre les pages. Les animations respectent le réglage de réduction des mouvements du visiteur.
- **Actualités** : publier, modifier et supprimer une nouvelle avec image.
- **Photos du chœur** : gérer les photos de l’accueil et de la page « À propos » ; les photos JPG, PNG ou WebP peuvent peser jusqu’à 12 Mo chacune, et l’accueil affiche un diaporama de quatre images maximum. Chaque actualité peut aussi contenir jusqu’à 10 photos de 12 Mo maximum ; sa première photo apparaît au-dessus du texte et, s’il y en a plusieurs, toutes sont reprises dans un diaporama sous le texte.
- **Billets** : tarifs affichés en USD et équivalent indicatif en CDF (1 USD = 2 400 CDF par défaut) ; consulter les billets et les réservations Mobile Money dans l’administration. Les billets payants et leurs QR codes ne sont émis qu’après confirmation du paiement ; les billets gratuits sont délivrés sans prestataire.
- **Dons** : proposer un don effectué ou un engagement ponctuel avec montant et date butoir ; les coordonnées du donateur, le moyen choisi et la référence du transfert sont conservés dans l’onglet **Dons** de l’administration. Les virements bancaires et Mobile Money directs sont affichés uniquement lorsqu’ils sont configurés. L’équipe vérifie le transfert puis peut marquer le don comme reçu.
- **Réservations en attente** : les places sont retenues pendant le paiement et ne sont pas libérées automatiquement. Après 15 minutes, un administrateur peut vérifier la transaction puis libérer les places ou, si le paiement est confirmé tardivement, émettre manuellement les billets.
- **Courriels** : confirmation envoyée après émission des billets et rappel environ six heures avant le concert. Les envois SMTP doivent être configurés ; sinon, les billets restent visibles après leur émission et l’interface indique que le courriel n’a pas été envoyé.
- **Compteurs** : billets émis, places retenues en attente, entrées validées, places restantes et paiements à vérifier, globalement et par événement.
- **Admins** : créer un compte séparé par organisateur et révoquer des comptes.
- **Identité** : installer ou remplacer le logo du chœur. Le monogramme provisoire est utilisé tant que le logo n'est pas configuré.
- **Infos pratiques** : modifier l’adresse du lieu et les horaires de répétition affichés dans « À propos » ; le lien vers Google Maps est généré à partir de l’adresse.

Les données existantes ne sont pas remplacées. Au premier lancement de cette version, les actualités et événements sans image reçoivent une illustration locale provisoire, les événements sans catégorie reçoivent une catégorie « Standard », et les QR codes déjà enregistrés sont conservés. Les images et adresses peuvent ensuite être complétées ou changées dans l'espace administrateur. Le fichier du logo actuel, s'il existe, est conservé.

La carte de sélection des lieux et la recherche d'adresse utilisent OpenStreetMap/Nominatim et nécessitent une connexion Internet. Les liens **Itinéraire Google Maps** sur la page des concerts et sur les billets ouvrent l'emplacement choisi dans Google Maps.

Le numéro de contact WhatsApp actuel est `+243 971 023 985`. Pour le changer, définir `CHOIR_WHATSAPP` dans le terminal avant de démarrer le site. Le taux CDF indicatif peut être modifié avec `CHOIR_CDF_PER_USD` :

```powershell
$env:CHOIR_WHATSAPP = "243971023985"
$env:CHOIR_CDF_PER_USD = "2400"
dotnet run --urls http://localhost:5187
```

## Mise en ligne

Configurer `ConnectionStrings__Choir`, `CHOIR_ADMIN_EMAIL`, `CHOIR_ADMIN_PASSWORD` (au moins 12 caractères) et `CHOIR_WHATSAPP` dans l’environnement du serveur, puis utiliser HTTPS. Remplacez la chaîne locale Windows par une chaîne adaptée au serveur SQL de l’hébergement et à son mode d’authentification ; ne mettez pas de mot de passe SQL dans le dépôt. Exemple de configuration initiale sous PowerShell :

Pour afficher les coordonnées de réception dans **Faire un don**, configurez également `CHOIR_DONATION_MOBILE_MONEY_DETAILS` (opérateur, numéro et titulaire) et/ou `CHOIR_DONATION_BANK_DETAILS` (banque, compte/IBAN et titulaire) dans l’environnement du serveur. Ces valeurs sont visibles publiquement sur la page des dons ; ne les configurez que si elles peuvent être partagées avec les donateurs. Les demandes et engagements sont conservés dans SQL Server et consultables dans l’administration ; aucun courriel de notification n’est envoyé pour les dons.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__Choir = "Server=VOTRE-SERVEUR;Database=ChoirRedemptorisMater;User Id=VOTRE-UTILISATEUR;Password=VOTRE-MOT-DE-PASSE;Encrypt=True;TrustServerCertificate=False"
$env:CHOIR_ADMIN_EMAIL = "votre-adresse@example.com"
$env:CHOIR_ADMIN_PASSWORD = "un-mot-de-passe-long-et-unique"
$env:CHOIR_WHATSAPP = "243971023985"
$env:CHOIR_CDF_PER_USD = "2400"
# Fournir ces valeurs depuis le gestionnaire de secrets de l’hébergeur, pas dans le code.
$env:CHOIR_SMTP_HOST = "smtp-relay.brevo.com"
$env:CHOIR_SMTP_PORT = "587"
$env:CHOIR_SMTP_USERNAME = "VOTRE-UTILISATEUR-SMTP"
$env:CHOIR_SMTP_PASSWORD = "VOTRE-MOT-DE-PASSE-SMTP"
$env:CHOIR_SMTP_FROM = "votre-adresse@example.com"
$env:CHOIR_SMTP_FROM_NAME = "Chœur Redemptoris Mater"
$env:CHOIR_SMTP_TLS = "true"
$env:CHOIR_RELWORX_API_KEY = "VOTRE-CLE-API"
$env:CHOIR_RELWORX_ACCOUNT_NO = "VOTRE-NUMERO-DE-COMPTE"
$env:CHOIR_RELWORX_WEBHOOK_KEY = "VOTRE-CLE-DE-SIGNATURE"
$env:CHOIR_RELWORX_WEBHOOK_URL = "https://votre-domaine/api/payments/relworx/webhook"
# Ou bien pawaPay (voir « Paiements par pawaPay ») :
$env:CHOIR_PAWAPAY_API_TOKEN = "VOTRE-JETON-PAWAPAY"
$env:CHOIR_PAWAPAY_ENVIRONMENT = "sandbox"   # « live » en production
dotnet run --urls http://localhost:5187
```

Le compte initial est créé uniquement si la table SQL `dbo.AdminUsers` et le fichier de comptes importé ne contiennent aucun administrateur. Les événements, actualités, billets, réservations et galeries sont persistés dans SQL Server (`dbo.ChoirState`) ; les comptes sont dans `dbo.AdminUsers`. La ligne de contenu est mise à jour dans une transaction sérialisable pour conserver le comportement atomique du magasin précédent. Sauvegardez régulièrement la base SQL et testez sa restauration. Conservez également `App_Data` pour les clés de protection des sessions et sauvegardez `wwwroot\uploads` pour les images.

## Paiements et limites

### Paiements par pawaPay (Airtel Money, Orange Money, M-Pesa)

Le site peut encaisser les billets par **pawaPay** (API v2, « deposits »). En RDC, pawaPay prend en charge Airtel Money (`AIRTEL_COD`), Orange Money (`ORANGE_COD`) et M-Pesa (`VODACOM_MPESA_COD`), en USD et en CDF. L’opérateur est déduit du numéro (+243 97/98/99 Airtel, 80/84/85/89 Orange, 81/82/83 Vodacom). Le client confirme le paiement avec son code PIN sur son téléphone.

| Réglage | Rôle |
|---|---|
| `CHOIR_PAWAPAY_API_TOKEN` | Jeton API créé dans le tableau de bord pawaPay (secret : jamais dans le dépôt ni dans le chat). |
| `CHOIR_PAWAPAY_ENVIRONMENT` | `sandbox` (par défaut, `https://api.sandbox.pawapay.io`) ou `live` (`https://api.pawapay.io`). Le jeton doit venir du même environnement. |
| `CHOIR_PAYMENT_PROVIDER` | Facultatif : `pawapay` ou `relworx`. Sans ce réglage, pawaPay est utilisé dès que son jeton est présent, sinon Relworx. |

Dans le tableau de bord pawaPay, configurez l’URL de rappel des dépôts : `https://votre-domaine/api/payments/pawapay/callback`. Le rappel n’est jamais cru tel quel : le serveur redemande le statut à pawaPay (`GET /v2/deposits/{depositId}`) et n’émet les billets que si le dépôt est `COMPLETED` avec le même montant, la même devise et la même référence que la réservation. Sans rappel (par exemple en local), le paiement aboutit quand même : pendant que le client attend, le serveur interroge pawaPay au plus une fois toutes les 5 secondes. Un paiement confirmé mais incohérent est placé « à vérifier » dans l’administration.

L’identifiant de dépôt est calculé à partir de la réservation : une demande renvoyée deux fois n’est pas facturée deux fois (pawaPay répond `DUPLICATE_IGNORED`). En mode `sandbox`, la fenêtre de réservation indique qu’aucun argent réel n’est débité ; utilisez les [numéros de test pawaPay](https://docs.pawapay.io/v2/docs/test_numbers).

Documentation officielle : [démarrer un dépôt](https://docs.pawapay.io/v2/api-reference/deposits/initiate-deposit), [statut d’un dépôt](https://docs.pawapay.io/v2/api-reference/deposits/check-deposit-status), [rappel](https://docs.pawapay.io/v2/api-reference/deposits/deposit-callback) et [opérateurs par pays](https://docs.pawapay.io/v2/docs/providers).

### Paiements par Relworx

Le paiement utilise l’API **Relworx**. Les paramètres `CHOIR_RELWORX_API_KEY`, `CHOIR_RELWORX_ACCOUNT_NO`, `CHOIR_RELWORX_WEBHOOK_KEY` et `CHOIR_RELWORX_WEBHOOK_URL` sont des secrets et ne doivent jamais être ajoutés au dépôt ni partagés dans le chat. La clé API et le numéro de compte se trouvent dans le portail Relworx ; la clé de signature est celle du webhook du compte marchand.

Documentation officielle : [authentification et clés API](https://payments.relworx.com/docs/authentication), [demande de paiement Mobile Money](https://payments.relworx.com/docs/mobile_money/request_payment), [webhooks](https://payments.relworx.com/docs/webhooks) et [validation des signatures](https://payments.relworx.com/docs/webhooks/authenticate_webhook_requests).

Configurez dans le tableau de bord Relworx l’URL HTTPS publique exacte contenue dans `CHOIR_RELWORX_WEBHOOK_URL`, par exemple `https://votre-domaine/api/payments/relworx/webhook`. Cette URL doit correspondre caractère par caractère à celle utilisée pour vérifier la signature. L’application valide l’en-tête `Relworx-Signature` avec la clé du webhook et accepte les notifications `success` ou `failed`. La signature Relworx protège le statut et les deux références ; le billet est délivré uniquement pour un statut signé `success`, une référence client correspondant à la réservation et une référence interne conforme à celle retournée par l’API. Les webhooks dupliqués ne créent pas de billets en double.

La documentation Relworx liste la RDC en USD et CDF et annonce Airtel Money, Orange Money, Vodacom/M-Pesa et Africell. Cependant, la page spécifique de l’endpoint de demande de paiement ne mentionne pas encore explicitement le support RDC dans la liste de devises. Confirmez auprès de Relworx que votre compte marchand et l’endpoint acceptent bien les collectes Mobile Money RDC en USD avant d’activer ce parcours. Les catégories tarifaires du site sont actuellement en USD.

Après 15 minutes, une réservation payante en attente doit être vérifiée par un administrateur avant toute libération manuelle. Un paiement confirmé après libération est signalé pour vérification ; après contrôle dans le tableau de bord Relworx, l’administrateur peut émettre les billets manuellement. Aucun délai automatique ne libère les places.

Avant une mise en production, effectuez des paiements de faible montant avec le compte marchand et les opérateurs concernés, confirmez les frais, limites et délais de reversement avec Relworx, puis configurez les secrets sur l’hébergeur HTTPS. L’hébergement doit conserver de façon persistante sa base SQL Server et `wwwroot\uploads`.

Le rappel est envoyé une fois par réservation dans les six heures avant l’événement, si celui-ci n’a pas commencé ; si le site est arrêté à ce moment-là, l’envoi aura lieu à son prochain démarrage tant que l’événement n’est pas terminé. L’appareil qui scanne les billets doit accéder au site en HTTPS ou sur `localhost` et autoriser la caméra. Le décodeur de secours utilise jsQR depuis jsDelivr ; la saisie manuelle du code reste disponible si la bibliothèque est inaccessible.
