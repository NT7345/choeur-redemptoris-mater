using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading.RateLimiting;
using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

var builder = WebApplication.CreateBuilder(args);
var contentDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
var initialAdminEmail = builder.Configuration["CHOIR_ADMIN_EMAIL"]
    ?? (builder.Environment.IsDevelopment() ? "admin@redemptorismater.local" : string.Empty);
var initialAdminPassword = builder.Configuration["CHOIR_ADMIN_PASSWORD"]
    ?? (builder.Environment.IsDevelopment() ? "chorale-demo" : string.Empty);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(contentDirectory, "keys")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "RedemptorisMater.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("admin-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("public-donations", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddSingleton(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Choir")
        ?? throw new InvalidOperationException("Configurez la chaîne ConnectionStrings:Choir pour SQL Server Express.");
    var legacyFile = Path.Combine(provider.GetRequiredService<IWebHostEnvironment>().ContentRootPath,
        "App_Data", "content.json");
    return new ChoirStore(connectionString, legacyFile);
});
builder.Services.AddSingleton(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("Choir")
        ?? throw new InvalidOperationException("Configurez la chaîne ConnectionStrings:Choir pour SQL Server Express.");
    var legacyFile = Path.Combine(provider.GetRequiredService<IWebHostEnvironment>().ContentRootPath,
        "App_Data", "admins.json");
    return new AdminStore(connectionString, legacyFile);
});
builder.Services.AddSingleton<SmtpEmailSender>();
builder.Services.AddHttpClient<RelworxPaymentService>();
builder.Services.AddHttpClient<PawapayPaymentService>(client => client.Timeout = TimeSpan.FromSeconds(25));
builder.Services.AddTransient<PaymentGateway>();
builder.Services.AddHostedService<ReminderService>();

var app = builder.Build();
await app.Services.GetRequiredService<ChoirStore>().InitializeAsync();
var adminStore = app.Services.GetRequiredService<AdminStore>();
await adminStore.InitializeAsync();
await adminStore.EnsureInitialAdminAsync(initialAdminEmail, initialAdminPassword);

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/api/content", async (ChoirStore store, IConfiguration configuration, PaymentGateway paymentService) =>
{
    var content = await store.ReadAsync();
    return Results.Ok(new
    {
        choirName = "Chœur des petits chanteurs Redemptoris Mater",
        logoUrl = content.LogoUrl,
        practiceLocation = content.PracticeLocation,
        rehearsalSchedule = content.RehearsalSchedule,
        socialLinks = content.SocialLinks,
        whatsapp = Regex.Replace(configuration["CHOIR_WHATSAPP"] ?? "243971023985", @"\D", ""),
        currency = new
        {
            code = "USD",
            symbol = "$",
            cdfPerUsd = decimal.TryParse(configuration["CHOIR_CDF_PER_USD"], CultureInfo.InvariantCulture, out var rate) && rate > 0
                ? rate
                : 2400m
        },
        developmentMode = app.Environment.IsDevelopment(),
        paymentsEnabled = paymentService.IsConfigured,
        paymentProvider = paymentService.IsConfigured ? paymentService.Provider : null,
        paymentSandbox = paymentService.Provider == "pawapay" && paymentService.Pawapay.IsSandbox,
        donationPaymentDetails = new
        {
            mobileMoney = configuration["CHOIR_DONATION_MOBILE_MONEY_DETAILS"]?.Trim() ?? string.Empty,
            bankTransfer = configuration["CHOIR_DONATION_BANK_DETAILS"]?.Trim() ?? string.Empty
        },
        news = content.News.OrderByDescending(item => item.PublishedAt).Select(item => new
        {
            item.Id,
            item.Title,
            item.Body,
            item.ImageUrl,
            ImageUrls = item.ImageUrls.Count > 0 ? item.ImageUrls : [item.ImageUrl],
            item.PublishedAt
        }).ToArray(),
        choirPhotos = content.ChoirPhotos.OrderByDescending(photo => photo.AddedAt).ToArray(),
        events = content.Events.OrderBy(item => item.Date).Select(concert => new
        {
            concert.Id,
            concert.Title,
            concert.Description,
            concert.Date,
            concert.Venue,
            concert.Address,
            concert.Latitude,
            concert.Longitude,
            concert.ImageUrl,
            concert.AudioUrl,
            concert.Price,
            concert.Capacity,
            concert.GalleryUrl,
            concert.IsPinned,
            Categories = concert.Categories.Select(category =>
            {
                var sold = content.Tickets.Count(ticket =>
                    ticket.EventId == concert.Id && ticket.CategoryId == category.Id);
                var held = content.PaymentReservations
                    .Where(reservation => reservation.EventId == concert.Id &&
                        reservation.CategoryId == category.Id && HoldsSeats(reservation))
                    .Sum(reservation => reservation.Quantity);
                return new
                {
                    category.Id,
                    category.Name,
                    category.Price,
                    category.Color,
                    category.Capacity,
                    Remaining = Math.Max(0, category.Capacity - sold - held)
                };
            }).ToArray()
        }).ToArray()
    });
});

app.MapPost("/api/admin/login", async (LoginInput input, HttpContext context, AdminStore admins) =>
{
    if (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrEmpty(input.Password))
        return Results.Unauthorized();
    var user = await admins.VerifyCredentialsAsync(input.Email, input.Password);
    if (user is null)
        return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id),
        new Claim(ClaimTypes.Name, user.Name),
        new Claim(ClaimTypes.Email, user.Email)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = true, AllowRefresh = true });
    return Results.Ok(new { user.Id, user.Name, user.Email });
}).AllowAnonymous().RequireRateLimiting("admin-login");

app.MapPost("/api/admin/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
}).AllowAnonymous();

var admin = app.MapGroup("/api/admin").RequireAuthorization();

admin.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
{
    id = user.FindFirstValue(ClaimTypes.NameIdentifier),
    name = user.Identity?.Name,
    email = user.FindFirstValue(ClaimTypes.Email)
}));

admin.MapGet("/accounts", async (AdminStore admins) =>
{
    var users = await admins.GetUsersAsync();
    return Results.Ok(users.Select(user => new { user.Id, user.Name, user.Email, user.CreatedAt }));
});

admin.MapPost("/accounts", async (CreateAdminInput input, AdminStore admins) =>
{
    var result = await admins.AddAsync(input.Name, input.Email, input.Password);
    return result.Error is not null
        ? Results.BadRequest(new { message = result.Error })
        : Results.Ok(new { result.User!.Id, result.User.Name, result.User.Email, result.User.CreatedAt });
});

admin.MapDelete("/accounts/{id}", async (string id, ClaimsPrincipal user, AdminStore admins) =>
{
    var currentId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    var result = await admins.RemoveAsync(id, currentId);
    if (result.Error is not null)
        return Results.BadRequest(new { message = result.Error });
    return result.Removed ? Results.NoContent() : Results.NotFound();
});

admin.MapPost("/images", async (HttpRequest request, IWebHostEnvironment environment) =>
{
    var form = await request.ReadFormAsync();
    var image = form.Files.GetFile("image");
    if (image is null || image.Length is <= 0 or > 12_000_000)
        return Results.BadRequest(new { message = "Choisissez une image de 12 Mo maximum." });

    var header = new byte[12];
    await using var input = image.OpenReadStream();
    var read = await input.ReadAsync(header);
    var (extension, contentType) = DetectImage(header.AsSpan(0, read));
    if (extension is null)
        return Results.BadRequest(new { message = "Formats acceptés : PNG, JPG et WebP." });

    var uploadDirectory = Path.Combine(environment.WebRootPath, "uploads");
    Directory.CreateDirectory(uploadDirectory);
    var fileName = $"{Guid.NewGuid():N}{extension}";
    var filePath = Path.Combine(uploadDirectory, fileName);
    await using (var output = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
    {
        await output.WriteAsync(header.AsMemory(0, read));
        await input.CopyToAsync(output);
    }

    return Results.Ok(new { imageUrl = $"/uploads/{fileName}", contentType });
}).WithMetadata(new RequestSizeLimitAttribute(12_500_000));

admin.MapPost("/branding", async (BrandingInput input, ChoirStore store) =>
{
    if (!string.IsNullOrWhiteSpace(input.LogoUrl) && !IsValidImageUrl(input.LogoUrl))
        return Results.BadRequest(new { message = "Téléversez un logo au format PNG, JPG ou WebP." });
    await store.UpdateAsync(content => content.LogoUrl = input.LogoUrl?.Trim() ?? string.Empty);
    return Results.NoContent();
});

admin.MapPost("/choir-info", async (ChoirInfoInput input, ChoirStore store) =>
{
    var practiceLocation = input.PracticeLocation?.Trim() ?? string.Empty;
    var rehearsalSchedule = input.RehearsalSchedule?.Trim() ?? string.Empty;
    var socialLinks = input.SocialLinks;
    if (practiceLocation.Length > 500)
        return Results.BadRequest(new { message = "Le lieu ne peut pas dépasser 500 caractères." });
    if (rehearsalSchedule.Length > 2000)
        return Results.BadRequest(new { message = "Le programme de répétition ne peut pas dépasser 2 000 caractères." });
    if (socialLinks is not null &&
        new[] { socialLinks.Facebook, socialLinks.Instagram, socialLinks.YouTube, socialLinks.TikTok }
            .Any(url => !string.IsNullOrWhiteSpace(url) && (url.Length > 500 || !IsValidWebUrl(url))))
        return Results.BadRequest(new { message = "Chaque lien de réseau social doit être une adresse HTTP ou HTTPS valide (500 caractères maximum)." });

    await store.UpdateAsync(content =>
    {
        content.PracticeLocation = practiceLocation;
        content.RehearsalSchedule = rehearsalSchedule;
        if (socialLinks is not null)
        {
            content.SocialLinks = new ChoirSocialLinks
            {
                Facebook = socialLinks.Facebook?.Trim() ?? string.Empty,
                Instagram = socialLinks.Instagram?.Trim() ?? string.Empty,
                YouTube = socialLinks.YouTube?.Trim() ?? string.Empty,
                TikTok = socialLinks.TikTok?.Trim() ?? string.Empty
            };
        }
        return true;
    });
    return Results.NoContent();
});

admin.MapPost("/choir-photos", async (ChoirPhotoInput input, ChoirStore store) =>
{
    if (!IsValidImageUrl(input.ImageUrl))
        return Results.BadRequest(new { message = "Téléversez une photo JPG, PNG ou WebP valide." });
    var photo = await store.UpdateAsync(content =>
    {
        var added = new ChoirPhoto { ImageUrl = input.ImageUrl.Trim() };
        content.ChoirPhotos.Add(added);
        return added;
    });
    return Results.Ok(photo);
});

admin.MapDelete("/choir-photos/{id}", async (string id, ChoirStore store) =>
{
    var removed = await store.UpdateAsync(content => content.ChoirPhotos.RemoveAll(photo => photo.Id == id));
    return removed == 0 ? Results.NotFound() : Results.NoContent();
});

app.MapPost("/api/donations", async (DonationInput input, ChoirStore store, IConfiguration configuration) =>
{
    var type = input.Type?.Trim().ToLowerInvariant();
    if (type is not ("gift" or "pledge"))
        return Results.BadRequest(new { message = "Choisissez un type de don valide." });
    if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 100)
        return Results.BadRequest(new { message = "Indiquez un nom valide (100 caractères maximum)." });
    if (!IsValidEmail(input.Email))
        return Results.BadRequest(new { message = "Indiquez une adresse e-mail valide." });
    if (string.IsNullOrWhiteSpace(input.PhoneNumber) || input.PhoneNumber.Trim().Length > 40 ||
        !Regex.IsMatch(input.PhoneNumber.Trim(), @"^[+0-9\s().-]{7,40}$"))
        return Results.BadRequest(new { message = "Indiquez un numéro de téléphone valide." });
    if (input.Amount is <= 0 or > 10000000m)
        return Results.BadRequest(new { message = "Indiquez un montant supérieur à zéro et inférieur ou égal à 10 000 000 USD." });

    DateOnly? dueDate = null;
    var paymentMethod = string.Empty;
    var transferReference = input.TransferReference?.Trim() ?? string.Empty;
    if (type == "pledge")
    {
        if (!DateOnly.TryParseExact(input.DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsedDueDate) || parsedDueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return Results.BadRequest(new { message = "Choisissez une date butoir valide, aujourd'hui ou ultérieure." });
        dueDate = parsedDueDate;
    }
    else
    {
        paymentMethod = input.PaymentMethod?.Trim().ToLowerInvariant() ?? string.Empty;
        var details = paymentMethod switch
        {
            "mobile-money" => configuration["CHOIR_DONATION_MOBILE_MONEY_DETAILS"],
            "bank-transfer" => configuration["CHOIR_DONATION_BANK_DETAILS"],
            _ => null
        };
        if (string.IsNullOrWhiteSpace(details))
            return Results.BadRequest(new { message = "Ce moyen de paiement n'est pas encore configuré. Contactez le chœur pour obtenir ses coordonnées." });
        if (transferReference.Length > 120)
            return Results.BadRequest(new { message = "La référence du transfert ne peut pas dépasser 120 caractères." });
    }

    var donation = new DonationRecord
    {
        Type = type,
        Name = input.Name.Trim(),
        Email = input.Email.Trim(),
        PhoneNumber = input.PhoneNumber.Trim(),
        Amount = input.Amount,
        DueDate = dueDate,
        PaymentMethod = paymentMethod,
        TransferReference = transferReference,
        Status = type == "pledge" ? "pledged" : "pending",
        CreatedAt = DateTimeOffset.UtcNow
    };
    await store.UpdateAsync(content =>
    {
        content.Donations.Add(donation);
        return true;
    });
    return Results.Accepted(value: new
    {
        donation.Id,
        donation.Type,
        donation.Status,
        message = type == "pledge"
            ? "Votre engagement de don a bien été enregistré."
            : "Votre déclaration de don a bien été envoyée. Le chœur vérifiera le transfert."
    });
}).RequireRateLimiting("public-donations").WithMetadata(new RequestSizeLimitAttribute(16_384));

app.MapPost("/api/tickets", async (TicketRequest request, ChoirStore store, SmtpEmailSender emailSender,
    PaymentGateway paymentService, ILogger<Program> logger, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 100)
        return Results.BadRequest(new { message = "Indiquez un nom valide (100 caractères maximum)." });
    if (!IsValidEmail(request.Email))
        return Results.BadRequest(new { message = "Indiquez une adresse e-mail valide." });
    if (request.Quantity is < 1 or > 8)
        return Results.BadRequest(new { message = "Vous pouvez réserver de 1 à 8 billets." });
    var phoneNumber = NormalizePhoneNumber(request.PhoneNumber);
    if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && phoneNumber is null)
        return Results.BadRequest(new { message = "Indiquez un numéro Mobile Money RDC valide au format +243 suivi de 9 chiffres." });
    var paymentProvider = paymentService.Provider;
    if (paymentProvider == "pawapay" && phoneNumber is not null && PawapayPaymentService.ProviderFor(phoneNumber) is null)
        return Results.BadRequest(new { message = "Ce numéro n'est pas pris en charge. Utilisez un numéro Airtel Money, Orange Money ou M-Pesa." });

    var reservationId = Guid.NewGuid().ToString("N");
    var accessToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    var accessTokenHash = HashPaymentAccessToken(accessToken);
    var result = await store.UpdateAsync(content =>
    {
        var concert = content.Events.FirstOrDefault(item => item.Id == request.EventId);
        if (concert is null || DateTimeOffset.UtcNow >= concert.Date.AddHours(2))
            return (Error: "La billetterie de ce concert est fermée.", ErrorStatus: 409,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);
        var category = concert.Categories.FirstOrDefault(item => item.Id == request.CategoryId);
        if (category is null)
            return (Error: "Choisissez une catégorie de billet valide.", ErrorStatus: 400,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);

        if (category.Price > 0 && phoneNumber is null)
            return (Error: "Indiquez le numéro Mobile Money RDC sur lequel recevoir la demande de paiement.", ErrorStatus: 400,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);
        if (category.Price > 0 && (category.Price * request.Quantity < 1m ||
            category.Price * request.Quantity > 2500m))
            return (Error: "Le paiement Mobile Money doit être compris entre 1 et 2 500 USD par demande.", ErrorStatus: 400,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);
        if (category.Price > 0 && !paymentService.IsConfigured)
            return (Error: paymentService.ConfigurationError, ErrorStatus: 503,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);

        var sold = content.Tickets.Count(ticket => ticket.EventId == concert.Id && ticket.CategoryId == category.Id);
        var held = content.PaymentReservations
            .Where(item => item.EventId == concert.Id && item.CategoryId == category.Id && HoldsSeats(item))
            .Sum(item => item.Quantity);
        if (sold + held + request.Quantity > category.Capacity)
            return (Error: "Il ne reste pas assez de places dans cette catégorie.", ErrorStatus: 409,
                Reservation: (PaymentReservation?)null, Tickets: Array.Empty<Ticket>(), Event: (ConcertEvent?)null);

        if (category.Price == 0)
        {
            var freeTickets = CreateTickets(concert, category, request, reservationId);
            content.Tickets.AddRange(freeTickets);
            return (Error: (string?)null, ErrorStatus: 200, Reservation: (PaymentReservation?)null,
                Tickets: freeTickets, Event: concert);
        }

        var reservation = new PaymentReservation
        {
            Id = reservationId,
            AccessTokenHash = accessTokenHash,
            EventId = concert.Id,
            CategoryId = category.Id,
            CategoryName = category.Name,
            CategoryColor = category.Color,
            EventTitle = concert.Title,
            EventVenue = concert.Venue,
            EventAddress = concert.Address,
            EventImageUrl = concert.ImageUrl,
            EventDate = concert.Date,
            EventLatitude = concert.Latitude,
            EventLongitude = concert.Longitude,
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            PhoneNumber = phoneNumber!,
            PaymentProvider = paymentProvider,
            Quantity = request.Quantity,
            Amount = category.Price * request.Quantity,
            Status = "pending",
            CreatedAt = DateTimeOffset.UtcNow,
            ReviewAfter = DateTimeOffset.UtcNow.AddMinutes(15)
        };
        content.PaymentReservations.Add(reservation);
        return (Error: (string?)null, ErrorStatus: 202, Reservation: reservation,
            Tickets: Array.Empty<Ticket>(), Event: concert);
    });

    if (result.Error is not null)
        return Results.Json(new { message = result.Error }, statusCode: result.ErrorStatus);

    if (result.Reservation is not null)
    {
        try
        {
            var paymentReference = await paymentService.StartAsync(result.Reservation, cancellationToken);
            await store.UpdateAsync(content =>
            {
                var stored = content.PaymentReservations.FirstOrDefault(item => item.Id == reservationId);
                if (stored is not null && stored.Status == "pending")
                    stored.InvoiceId = paymentReference;
                return true;
            });
            return Results.Accepted($"/api/payments/{reservationId}", new
            {
                status = "pending",
                reservationId,
                accessToken,
                amount = result.Reservation.Amount,
                currency = result.Reservation.Currency,
                reviewAfter = result.Reservation.ReviewAfter
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de création du paiement {Provider} pour la réservation {ReservationId}.",
                paymentService.DisplayName, reservationId);
            await store.UpdateAsync(content =>
            {
                var stored = content.PaymentReservations.FirstOrDefault(item => item.Id == reservationId);
                if (stored is not null && stored.Status == "pending")
                {
                    stored.Status = "failed";
                    stored.FailureReason = exception is PawapayPaymentException
                        ? exception.Message
                        : "La demande de paiement n'a pas pu être créée.";
                }
                return true;
            });
            var message = exception is RelworxPaymentException or PawapayPaymentException or InvalidOperationException
                ? exception.Message
                : "Le service de paiement est momentanément indisponible. Réessayez plus tard.";
            var statusCode = exception is RelworxPaymentException or PawapayPaymentException
                ? StatusCodes.Status502BadGateway
                : StatusCodes.Status503ServiceUnavailable;
            return Results.Json(new { message }, statusCode: statusCode);
        }
    }

    var emailSent = await SendTicketConfirmationAsync(result.Tickets, result.Event!, emailSender,
        app.Configuration, store, logger, paid: false, cancellationToken: CancellationToken.None);
    return Results.Ok(new
    {
        status = "complete",
        tickets = BuildTicketResponses(result.Tickets, result.Event!),
        emailSent,
        paid = false
    });
});

app.MapGet("/api/payments/{id}", async (string id, [FromHeader(Name = "X-Payment-Token")] string? accessToken,
    HttpContext context, ChoirStore store, PaymentGateway paymentService, SmtpEmailSender emailSender,
    ILogger<Program> logger) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (string.IsNullOrWhiteSpace(accessToken))
        return Results.Unauthorized();
    var content = await store.ReadAsync();
    var reservation = content.PaymentReservations.FirstOrDefault(item => item.Id == id);
    if (reservation is null || !FixedTimeHashEquals(reservation.AccessTokenHash, HashPaymentAccessToken(accessToken)))
        return Results.NotFound();

    // Pendant que le client attend, le serveur demande lui-même le statut à pawaPay (au plus une fois toutes les 5 s).
    // Le paiement aboutit ainsi même si le rappel de pawaPay n'arrive pas.
    if (reservation.Status == "pending" && reservation.PaymentProvider == "pawapay" &&
        PawapayRefreshAllowed(reservation.Id))
    {
        await RefreshPawapayPaymentAsync(reservation, paymentService.Pawapay, store, emailSender, logger);
        content = await store.ReadAsync();
        reservation = content.PaymentReservations.First(item => item.Id == id);
    }

    var tickets = content.Tickets.Where(ticket => ticket.ReservationId == id).ToArray();
    return Results.Ok(new
    {
        status = reservation.Status,
        reservation.FailureReason,
        requiresAdminReview = reservation.Status == "pending" && DateTimeOffset.UtcNow >= reservation.ReviewAfter,
        emailSent = tickets.Length > 0 && tickets.All(ticket => ticket.ConfirmationSentAt is not null),
        reservation.Amount,
        reservation.Currency,
        tickets = reservation.Status == "complete"
            ? BuildTicketResponses(tickets, null, reservation)
            : Array.Empty<object>()
    });
});

app.MapPost("/api/payments/relworx/webhook", async (HttpRequest request, RelworxPaymentService paymentService,
    ChoirStore store, SmtpEmailSender emailSender, ILogger<Program> logger) =>
{
    var rawBody = await new StreamReader(request.Body).ReadToEndAsync(request.HttpContext.RequestAborted);
    if (!paymentService.IsValidWebhookSignature(
            request.Headers["Relworx-Signature"].FirstOrDefault(), rawBody, DateTimeOffset.UtcNow))
        return Results.Unauthorized();

    var webhook = System.Text.Json.JsonSerializer.Deserialize<RelworxWebhook>(rawBody,
        new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
    if (webhook is null || string.IsNullOrWhiteSpace(webhook.CustomerReference) ||
        string.IsNullOrWhiteSpace(webhook.InternalReference) || string.IsNullOrWhiteSpace(webhook.Status))
        return Results.BadRequest(new { message = "Les références ou le statut du webhook Relworx sont absents." });

    var reservation = (await store.ReadAsync()).PaymentReservations
        .FirstOrDefault(item => item.Id == webhook.CustomerReference);
    if (reservation is null)
        return Results.NotFound();
    if (!string.IsNullOrWhiteSpace(reservation.InvoiceId) &&
        !string.Equals(reservation.InvoiceId, webhook.InternalReference, StringComparison.Ordinal))
    {
        logger.LogWarning("Relworx internal reference mismatch for reservation {ReservationId}.", reservation.Id);
        return Results.Conflict();
    }

    var completed = string.Equals(webhook.Status, "success", StringComparison.OrdinalIgnoreCase);
    var failed = string.Equals(webhook.Status, "failed", StringComparison.OrdinalIgnoreCase);
    var completion = await SettlePaymentAsync(reservation.Id, webhook.InternalReference,
        completed ? PaymentSettlement.Paid : failed ? PaymentSettlement.Failed : PaymentSettlement.Unknown,
        "Le paiement a été refusé ou annulé.", store, emailSender, logger);
    if (completion.Status == "missing")
        return Results.NotFound();
    return Results.Ok(new { received = true });
}).WithMetadata(new RequestSizeLimitAttribute(32_768));

// Rappel (callback) de pawaPay. Son contenu n'est jamais cru : seul l'identifiant du dépôt sert à retrouver la
// réservation, puis le statut est redemandé à pawaPay. À configurer dans le tableau de bord pawaPay :
// https://votre-domaine/api/payments/pawapay/callback
app.MapPost("/api/payments/pawapay/callback", async (HttpRequest request, PaymentGateway paymentService,
    ChoirStore store, SmtpEmailSender emailSender, ILogger<Program> logger) =>
{
    PawapayCallback? callback;
    try
    {
        callback = await request.ReadFromJsonAsync<PawapayCallback>(request.HttpContext.RequestAborted);
    }
    catch (System.Text.Json.JsonException)
    {
        return Results.BadRequest();
    }
    if (string.IsNullOrWhiteSpace(callback?.DepositId) || callback.DepositId.Length != 36)
        return Results.BadRequest();

    var reservation = (await store.ReadAsync()).PaymentReservations.FirstOrDefault(item =>
        item.PaymentProvider == "pawapay" && item.InvoiceId == callback.DepositId);
    if (reservation is null)
    {
        logger.LogWarning("pawaPay callback for unknown deposit {DepositId}.", callback.DepositId);
        return Results.Ok(new { received = true });
    }
    if (reservation.Status == "pending")
        await RefreshPawapayPaymentAsync(reservation, paymentService.Pawapay, store, emailSender, logger);
    return Results.Ok(new { received = true });
}).WithMetadata(new RequestSizeLimitAttribute(32_768));

// Demande le statut à pawaPay et applique le résultat à la réservation.
async Task RefreshPawapayPaymentAsync(PaymentReservation reservation, PawapayPaymentService pawapay,
    ChoirStore store, SmtpEmailSender emailSender, ILogger<Program> logger)
{
    if (!pawapay.IsConfigured)
        return;
    PawapayDepositCheck check;
    try
    {
        check = await pawapay.CheckDepositAsync(reservation, CancellationToken.None);
    }
    catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException)
    {
        logger.LogWarning(exception, "pawaPay status check failed for reservation {ReservationId}.", reservation.Id);
        return;
    }

    switch (check.Outcome)
    {
        case PawapayOutcome.Completed:
            await SettlePaymentAsync(reservation.Id, check.DepositId, PaymentSettlement.Paid, null,
                store, emailSender, logger);
            break;
        case PawapayOutcome.Failed:
            await SettlePaymentAsync(reservation.Id, check.DepositId, PaymentSettlement.Failed,
                check.FailureReason, store, emailSender, logger);
            break;
        case PawapayOutcome.Mismatch:
            await store.UpdateAsync(content =>
            {
                var stored = content.PaymentReservations.FirstOrDefault(item => item.Id == reservation.Id);
                if (stored is { Status: "pending" })
                {
                    stored.Status = "paid_needs_review";
                    stored.FailureReason = check.FailureReason ?? "Paiement à vérifier dans le tableau de bord pawaPay.";
                }
                return true;
            });
            break;
    }
}

// Applique un paiement confirmé ou refusé à une réservation (commun à Relworx et pawaPay).
// Un paiement déjà traité n'émet jamais de billets en double.
async Task<PaymentCompletion> SettlePaymentAsync(string reservationId, string paymentReference,
    PaymentSettlement settlement, string? failureReason, ChoirStore store, SmtpEmailSender emailSender,
    ILogger<Program> logger)
{
    var completed = settlement == PaymentSettlement.Paid;
    var completion = await store.UpdateAsync(content =>
    {
        var stored = content.PaymentReservations.FirstOrDefault(item => item.Id == reservationId);
        if (stored is null)
            return new PaymentCompletion("missing", null, [], null);
        if (!string.IsNullOrWhiteSpace(paymentReference))
            stored.InvoiceId = paymentReference;
        if (stored.Status == "complete")
            return new PaymentCompletion("complete", stored, content.Tickets.Where(ticket => ticket.ReservationId == stored.Id).ToArray(),
                content.Events.FirstOrDefault(item => item.Id == stored.EventId), AlreadyProcessed: true);
        if (!completed)
        {
            if (stored.Status == "pending" && settlement == PaymentSettlement.Failed)
            {
                stored.Status = "failed";
                stored.FailureReason = failureReason ?? "Le paiement a été refusé ou annulé.";
            }
            return new PaymentCompletion(stored.Status, stored, [], content.Events.FirstOrDefault(item => item.Id == stored.EventId));
        }

        if (stored.Status != "pending")
        {
            stored.Status = "paid_needs_review";
            stored.FailureReason = "Un paiement a été confirmé après la libération de la réservation.";
            return new PaymentCompletion(stored.Status, stored, [], content.Events.FirstOrDefault(item => item.Id == stored.EventId));
        }

        var eventInfo = content.Events.FirstOrDefault(item => item.Id == stored.EventId);
        var category = eventInfo?.Categories.FirstOrDefault(item => item.Id == stored.CategoryId);
        var alreadySold = content.Tickets.Count(ticket => ticket.EventId == stored.EventId &&
            ticket.CategoryId == stored.CategoryId);
        var otherHolds = content.PaymentReservations.Where(item => item.Id != stored.Id &&
                item.EventId == stored.EventId && item.CategoryId == stored.CategoryId && HoldsSeats(item))
            .Sum(item => item.Quantity);
        if (eventInfo is null || category is null || alreadySold + otherHolds + stored.Quantity > category.Capacity)
        {
            stored.Status = "paid_needs_review";
            stored.FailureReason = "Le paiement est confirmé, mais les places doivent être vérifiées par l'administration.";
            return new PaymentCompletion(stored.Status, stored, [], eventInfo);
        }

        var (fulfilledEvent, newTickets) = CreateReservationTickets(stored, eventInfo, category);
        content.Tickets.AddRange(newTickets);
        stored.Status = "complete";
        stored.PaidAt = DateTimeOffset.UtcNow;
        return new PaymentCompletion(stored.Status, stored, newTickets, fulfilledEvent, AlreadyProcessed: false);
    });

    if (completion.Status == "complete" && completion.Tickets.Length > 0 && !completion.AlreadyProcessed)
    {
        await SendTicketConfirmationAsync(completion.Tickets, completion.Event!, emailSender,
        app.Configuration, store, logger, paid: true, cancellationToken: CancellationToken.None);
    }
    return completion;
}

admin.MapPost("/events", async (EventInput input, ChoirStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 120 ||
        string.IsNullOrWhiteSpace(input.Description) || input.Description.Length > 1000)
        return Results.BadRequest(new { message = "Le titre et la description sont obligatoires (120 caractères maximum pour le titre, 1 000 pour la description)." });
    if (string.IsNullOrWhiteSpace(input.Venue) || input.Venue.Length > 200)
        return Results.BadRequest(new { message = "Indiquez le nom du lieu (200 caractères maximum)." });
    if (string.IsNullOrWhiteSpace(input.Address) || input.Address.Length > 300)
        return Results.BadRequest(new { message = "Indiquez une adresse de lieu valide (300 caractères maximum)." });
    if (!IsValidImageUrl(input.ImageUrl))
        return Results.BadRequest(new { message = "Ajoutez une affiche JPG, PNG ou WebP valide (12 Mo maximum)." });
    if (!IsValidWebUrl(input.GalleryUrl))
        return Results.BadRequest(new { message = "Le lien de la galerie doit être une adresse HTTP ou HTTPS valide." });
    if (!AreOptionalCoordinatesValid(input.Latitude, input.Longitude))
        return Results.BadRequest(new { message = "Les coordonnées de la carte sont incomplètes ou invalides. Saisissez les deux coordonnées ou laissez la carte vide." });
    if (input.Price < 0 || input.Price > 100000 ||
        input.Capacity is < 1 or > 10000)
        return Results.BadRequest(new { message = "Vérifiez le prix et la capacité totale des billets." });
    if (input.Categories is not { Count: > 0 and <= 20 } || input.Categories.Any(category => category is null))
        return Results.BadRequest(new { message = "Ajoutez entre 1 et 20 catégories de billets." });
    if (input.Categories.Any(category =>
            string.IsNullOrWhiteSpace(category.Name) || category.Name.Length > 60 ||
            category.Price < 0 || category.Price > 100000 ||
            category.Capacity < 0 || category.Capacity > 10000 ||
            string.IsNullOrWhiteSpace(category.Color) || !Regex.IsMatch(category.Color, "^#[0-9a-fA-F]{6}$")))
        return Results.BadRequest(new { message = "Vérifiez le nom, le prix, le nombre de places et la couleur de chaque catégorie." });
    if (input.Categories.Sum(category => category.Capacity) is < 1 or > 10000)
        return Results.BadRequest(new { message = "La capacité totale des catégories doit être comprise entre 1 et 10 000 places." });
    if (!IsValidAudioUrl(input.AudioUrl))
        return Results.BadRequest(new { message = "Le fichier audio doit être téléversé sur le site dans un format pris en charge." });
    if (input.Categories.Where(category => !string.IsNullOrWhiteSpace(category.Id))
            .Select(category => category.Id).Distinct(StringComparer.Ordinal).Count() !=
        input.Categories.Count(category => !string.IsNullOrWhiteSpace(category.Id)))
        return Results.BadRequest(new { message = "Chaque catégorie doit avoir un identifiant unique." });

    var result = await store.UpdateAsync(content =>
    {
        var existing = string.IsNullOrWhiteSpace(input.Id) ? null : content.Events.FirstOrDefault(item => item.Id == input.Id);
        if (!string.IsNullOrWhiteSpace(input.Id) && existing is null)
            return (Concert: (ConcertEvent?)null, Error: "Ce concert n'existe plus.", NotFound: true);
        if (existing is not null && input.Categories!.Any(category =>
                existing.Categories.Any(previous => previous.Id == category.Id) &&
                category.Capacity < content.Tickets.Count(ticket =>
                    ticket.EventId == existing.Id && ticket.CategoryId == category.Id) +
                content.PaymentReservations.Where(reservation =>
                    reservation.EventId == existing.Id && reservation.CategoryId == category.Id && HoldsSeats(reservation))
                    .Sum(reservation => reservation.Quantity)) ||
            existing is not null && content.PaymentReservations.Where(reservation =>
                    reservation.EventId == existing.Id && HoldsSeats(reservation))
                .Any(reservation => !input.Categories!.Any(category =>
                    category.Id == reservation.CategoryId && category.Price == reservation.Amount / reservation.Quantity)))
            return (Concert: (ConcertEvent?)null, Error: "Une catégorie ou un tarif ne peut pas être modifié tant qu'il y a des billets ou paiements en attente.", NotFound: false);

        existing ??= new ConcertEvent { Id = Guid.NewGuid().ToString("N") };
        existing.Title = input.Title.Trim();
        existing.Description = input.Description.Trim();
        existing.Date = input.Date;
        existing.Venue = input.Venue.Trim();
        existing.Address = input.Address.Trim();
        existing.Latitude = input.Latitude;
        existing.Longitude = input.Longitude;
        existing.ImageUrl = input.ImageUrl!.Trim();
        existing.AudioUrl = input.AudioUrl?.Trim() ?? string.Empty;
        existing.GalleryUrl = input.GalleryUrl?.Trim() ?? string.Empty;
        existing.Categories = input.Categories!.Select(category => new TicketCategory
        {
            Id = string.IsNullOrWhiteSpace(category.Id) ? Guid.NewGuid().ToString("N") : category.Id,
            Name = category.Name.Trim(),
            Price = category.Price,
            Capacity = category.Capacity,
            Color = category.Color
        }).ToList();
        existing.Capacity = existing.Categories.Sum(category => category.Capacity);
        existing.Price = existing.Categories.Min(category => category.Price);
        existing.IsPinned = input.IsPinned;
        // Un seul événement épinglé à la fois : épingler celui-ci désépingle les autres.
        if (input.IsPinned)
            foreach (var other in content.Events.Where(item => item.Id != existing.Id))
                other.IsPinned = false;
        if (!content.Events.Any(item => item.Id == existing.Id))
            content.Events.Add(existing);
        return (Concert: (ConcertEvent?)existing, Error: (string?)null, NotFound: false);
    });

    admin.MapPost("/audio", async (HttpRequest request, IWebHostEnvironment environment) =>
    {
        var form = await request.ReadFormAsync();
        var audio = form.Files.GetFile("audio");
        if (audio is null || audio.Length is <= 0 or > 15_000_000)
            return Results.BadRequest(new { message = "Choisissez un fichier audio valide de 15 Mo maximum." });

        await using var input = audio.OpenReadStream();
        var header = new byte[12];
        var read = await input.ReadAsync(header);
        var extension = DetectAudioExtension(header.AsSpan(0, read), audio.FileName);
        if (extension is null)
            return Results.BadRequest(new { message = "Formats audio acceptés : MP3, AAC, OGG/Opus, M4A, WAV, FLAC et AIFF. Les archives ZIP/RAR ne sont pas acceptées." });

        var uploadDirectory = Path.Combine(environment.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadDirectory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using (var output = new FileStream(Path.Combine(uploadDirectory, fileName), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await output.WriteAsync(header.AsMemory(0, read));
            await input.CopyToAsync(output);
        }
        return Results.Ok(new { audioUrl = $"/uploads/{fileName}" });
    }).WithMetadata(new RequestSizeLimitAttribute(15_500_000));

    if (result.Error is not null)
        return result.NotFound
            ? Results.NotFound(new { message = result.Error })
            : Results.BadRequest(new { message = result.Error });
    return Results.Ok(result.Concert);
});

admin.MapDelete("/events/{id}", async (string id, ChoirStore store) =>
{
    var result = await store.UpdateAsync(content =>
    {
        var concert = content.Events.FirstOrDefault(item => item.Id == id);
        if (concert is null)
            return (Removed: false, HasPendingPayments: false);
        var hasPendingPayments = content.PaymentReservations.Any(reservation =>
            reservation.EventId == id && HoldsSeats(reservation));
        if (hasPendingPayments)
            return (Removed: false, HasPendingPayments: true);
        content.Events.Remove(concert);
        return (Removed: true, HasPendingPayments: false);
    });
    if (result.HasPendingPayments)
        return Results.Conflict(new { message = "Résolvez ou libérez les paiements en attente avant de supprimer cet événement." });
    return result.Removed ? Results.NoContent() : Results.NotFound();
});

admin.MapPost("/news", async (NewsInput input, ChoirStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 120 ||
        string.IsNullOrWhiteSpace(input.Body) || input.Body.Length > 1500 ||
        (input.ImageUrls is { Length: > 10 } ||
         input.ImageUrls is { Length: > 0 } && input.ImageUrls.Any(imageUrl => !IsValidImageUrl(imageUrl)) ||
         input.ImageUrls is not { Length: > 0 } && !IsValidImageUrl(input.ImageUrl)))
        return Results.BadRequest(new { message = "Le titre, le texte et l'image de l'actualité sont obligatoires." });

    var result = await store.UpdateAsync(content =>
    {
        var existing = string.IsNullOrWhiteSpace(input.Id) ? null : content.News.FirstOrDefault(item => item.Id == input.Id);
        if (!string.IsNullOrWhiteSpace(input.Id) && existing is null)
            return (News: (NewsItem?)null, NotFound: true);
        existing ??= new NewsItem { Id = Guid.NewGuid().ToString("N"), PublishedAt = DateTimeOffset.UtcNow };
        existing.Title = input.Title.Trim();
        existing.Body = input.Body.Trim();
        existing.ImageUrls = input.ImageUrls is { Length: > 0 }
            ? input.ImageUrls.Select(imageUrl => imageUrl.Trim()).ToList()
            : [input.ImageUrl!.Trim()];
        existing.ImageUrl = existing.ImageUrls[0];
        if (!content.News.Any(item => item.Id == existing.Id))
            content.News.Add(existing);
        return (News: (NewsItem?)existing, NotFound: false);
    });
    return result.NotFound
        ? Results.NotFound(new { message = "Cette actualité n'existe plus." })
        : Results.Ok(result.News);
});

admin.MapDelete("/news/{id}", async (string id, ChoirStore store) =>
{
    var removed = await store.UpdateAsync(content => content.News.RemoveAll(item => item.Id == id));
    return removed == 0 ? Results.NotFound() : Results.NoContent();
});

admin.MapGet("/tickets", async (ChoirStore store) =>
{
    var content = await store.ReadAsync();
    var concerts = content.Events.ToDictionary(item => item.Id, item => item.Title);
    return Results.Ok(content.Tickets
        .OrderByDescending(ticket => ticket.CreatedAt)
        .Select(ticket => new
        {
            ticket.Code,
            ticket.Name,
            ticket.Email,
            ticket.CategoryName,
            ticket.Price,
            ticket.IsUsed,
            ticket.CreatedAt,
            ticket.ReminderSentAt,
            eventId = ticket.EventId,
            categoryId = ticket.CategoryId,
            eventTitle = concerts.GetValueOrDefault(ticket.EventId, "Concert supprimé")
        }));
});

admin.MapGet("/payment-reservations", async (ChoirStore store) =>
{
    var content = await store.ReadAsync();
    return Results.Ok(content.PaymentReservations
        .Where(reservation => reservation.Status is "pending" or "paid_needs_review")
        .OrderBy(reservation => reservation.ReviewAfter)
        .Select(reservation => new
        {
            reservation.Id,
            reservation.EventId,
            reservation.EventTitle,
            reservation.CategoryName,
            reservation.Name,
            reservation.Email,
            reservation.PhoneNumber,
            reservation.Quantity,
            reservation.Amount,
            reservation.Currency,
            reservation.Status,
            reservation.CreatedAt,
            reservation.ReviewAfter,
            reservation.PaidAt,
            reservation.FailureReason,
            reservation.PaymentProvider,
            reservation.InvoiceId
        }));
});

admin.MapGet("/donations", async (ChoirStore store) =>
{
    var content = await store.ReadAsync();
    return Results.Ok(content.Donations.OrderByDescending(donation => donation.CreatedAt));
});

admin.MapPost("/donations/{id}/received", async (string id, ChoirStore store) =>
{
    var result = await store.UpdateAsync(content =>
    {
        var donation = content.Donations.FirstOrDefault(item => item.Id == id);
        if (donation is null)
            return "missing";
        if (donation.Status == "received")
            return "already_received";
        donation.Status = "received";
        donation.ReceivedAt = DateTimeOffset.UtcNow;
        return "received";
    });
    return result switch
    {
        "received" or "already_received" => Results.Ok(new { status = result }),
        _ => Results.NotFound()
    };
});

admin.MapPost("/payment-reservations/{id}/release", async (string id, ChoirStore store) =>
{
    var result = await store.UpdateAsync(content =>
    {
        var reservation = content.PaymentReservations.FirstOrDefault(item => item.Id == id);
        if (reservation is null)
            return "missing";
        if (reservation.Status != "pending")
            return "not_pending";
        if (DateTimeOffset.UtcNow < reservation.ReviewAfter)
            return "too_early";
        reservation.Status = "released";
        reservation.ReleasedAt = DateTimeOffset.UtcNow;
        reservation.FailureReason = "Places libérées manuellement par l'administration après vérification.";
        return "released";
    });
    return result switch
    {
        "released" => Results.Ok(new { status = result }),
        "not_pending" => Results.Conflict(new { message = "Seule une réservation en attente peut être libérée." }),
        "too_early" => Results.Conflict(new { message = "Attendez la fin du délai de 15 minutes et vérifiez la transaction avant de libérer les places." }),
        _ => Results.NotFound()
    };
});

admin.MapPost("/payment-reservations/{id}/issue", async (string id, ChoirStore store,
    SmtpEmailSender emailSender, ILogger<Program> logger) =>
{
    var result = await store.UpdateAsync(content =>
    {
        var reservation = content.PaymentReservations.FirstOrDefault(item => item.Id == id);
        if (reservation is null)
            return new PaymentCompletion("missing", null, [], null);
        if (reservation.Status != "paid_needs_review")
            return new PaymentCompletion("not_review", reservation, [], null);
        var eventInfo = content.Events.FirstOrDefault(item => item.Id == reservation.EventId);
        var category = eventInfo?.Categories.FirstOrDefault(item => item.Id == reservation.CategoryId);
        var alreadySold = content.Tickets.Count(ticket => ticket.EventId == reservation.EventId &&
            ticket.CategoryId == reservation.CategoryId);
        var otherHolds = content.PaymentReservations.Where(item => item.Id != reservation.Id &&
                item.EventId == reservation.EventId && item.CategoryId == reservation.CategoryId && HoldsSeats(item))
            .Sum(item => item.Quantity);
        if (eventInfo is null || category is null || alreadySold + otherHolds + reservation.Quantity > category.Capacity)
            return new PaymentCompletion("no_capacity", reservation, [], eventInfo);
        var (ticketEvent, tickets) = CreateReservationTickets(reservation, eventInfo, category);
        content.Tickets.AddRange(tickets);
        reservation.Status = "complete";
        reservation.PaidAt ??= DateTimeOffset.UtcNow;
        reservation.FailureReason = string.Empty;
        return new PaymentCompletion("complete", reservation, tickets, ticketEvent);
    });

    if (result.Status == "missing")
        return Results.NotFound();
    if (result.Status == "not_review")
        return Results.Conflict(new { message = "Cette réservation n'est pas en état de vérification manuelle." });
    if (result.Status == "no_capacity")
        return Results.Conflict(new { message = "Aucune place disponible : contactez le client pour résoudre le paiement." });

    await SendTicketConfirmationAsync(result.Tickets, result.Event!, emailSender,
        app.Configuration, store, logger, paid: true, cancellationToken: CancellationToken.None);
    return Results.Ok(new { status = result.Status, ticketCount = result.Tickets.Length });
});

admin.MapGet("/ticket-summary", async (ChoirStore store) =>
{
    var content = await store.ReadAsync();
    var categoryCounts = content.Tickets
        .GroupBy(ticket => (ticket.EventId, ticket.CategoryId))
        .ToDictionary(group => group.Key, group => group.Count());
    var eventCounts = content.Tickets
        .GroupBy(ticket => ticket.EventId)
        .ToDictionary(group => group.Key, group => group.Count());
    var usedCounts = content.Tickets
        .Where(ticket => ticket.IsUsed)
        .GroupBy(ticket => ticket.EventId)
        .ToDictionary(group => group.Key, group => group.Count());
    var categoryHolds = content.PaymentReservations.Where(HoldsSeats)
        .GroupBy(reservation => (reservation.EventId, reservation.CategoryId))
        .ToDictionary(group => group.Key, group => group.Sum(reservation => reservation.Quantity));
    var eventHolds = content.PaymentReservations.Where(HoldsSeats)
        .GroupBy(reservation => reservation.EventId)
        .ToDictionary(group => group.Key, group => group.Sum(reservation => reservation.Quantity));
    return Results.Ok(new
    {
        reserved = content.Tickets.Count,
        pending = content.PaymentReservations.Where(reservation => reservation.Status == "pending")
            .Sum(reservation => reservation.Quantity),
        needsReview = content.PaymentReservations.Count(reservation => reservation.Status == "paid_needs_review"),
        used = content.Tickets.Count(ticket => ticket.IsUsed),
        remaining = content.Events.Sum(concert =>
            concert.Categories.Sum(category => Math.Max(0, category.Capacity -
                categoryCounts.GetValueOrDefault((concert.Id, category.Id)) -
                categoryHolds.GetValueOrDefault((concert.Id, category.Id))))),
        revenue = content.Tickets.Sum(ticket => ticket.Price),
        events = content.Events.Select(concert => new
        {
            concert.Id,
            concert.Title,
            reserved = eventCounts.GetValueOrDefault(concert.Id) + eventHolds.GetValueOrDefault(concert.Id),
            used = usedCounts.GetValueOrDefault(concert.Id),
            pending = eventHolds.GetValueOrDefault(concert.Id),
            remaining = concert.Categories.Sum(category => Math.Max(0, category.Capacity -
                categoryCounts.GetValueOrDefault((concert.Id, category.Id)) -
                categoryHolds.GetValueOrDefault((concert.Id, category.Id)))),
            categories = concert.Categories.Select(category => new
            {
                category.Name,
                category.Color,
                reserved = categoryCounts.GetValueOrDefault((concert.Id, category.Id)) +
                    categoryHolds.GetValueOrDefault((concert.Id, category.Id)),
                pending = categoryHolds.GetValueOrDefault((concert.Id, category.Id)),
                remaining = Math.Max(0, category.Capacity -
                    categoryCounts.GetValueOrDefault((concert.Id, category.Id)) -
                    categoryHolds.GetValueOrDefault((concert.Id, category.Id)))
            })
        })
    });
});

admin.MapPost("/scan", async (ScanRequest request, ChoirStore store) =>
{
    if (string.IsNullOrWhiteSpace(request.Code))
        return Results.BadRequest(new { message = "Le QR code est vide." });

    var result = await store.UpdateAsync(content =>
    {
        var ticket = content.Tickets.FirstOrDefault(item => item.Code == request.Code.Trim());
        if (ticket is null)
            return (Status: "not_found", Message: "Billet introuvable.");
        if (ticket.IsUsed)
            return (Status: "already_used", Message: $"Erreur : le billet de {ticket.Name} a déjà été utilisé.");
        ticket.IsUsed = true;
        ticket.ScannedAt = DateTimeOffset.UtcNow;
        var title = content.Events.FirstOrDefault(item => item.Id == ticket.EventId)?.Title ?? "notre concert";
        return (Status: "valid", Message: $"Bienvenue {ticket.Name} ! Votre entrée pour « {title} » est validée.");
    });

    return result.Status switch
    {
        "valid" => Results.Ok(new { status = result.Status, message = result.Message }),
        "already_used" => Results.Conflict(new { status = result.Status, message = result.Message }),
        _ => Results.NotFound(new { status = result.Status, message = result.Message })
    };
});

app.MapFallbackToFile("index.html");
app.Run();

static bool IsValidEmail(string email) =>
    !string.IsNullOrWhiteSpace(email) && email.Length <= 254 &&
    System.Net.Mail.MailAddress.TryCreate(email, out var address) &&
    string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);

static bool IsValidImageUrl(string? value) =>
    !string.IsNullOrWhiteSpace(value) && value.Length <= 300 && (
        Regex.IsMatch(value, "^/uploads/[a-fA-F0-9]{32}\\.(png|jpe?g|webp)$", RegexOptions.IgnoreCase) ||
        value is "/images/news-placeholder.svg" or "/images/event-placeholder.svg" ||
        IsValidWebUrl(value));

static bool IsValidAudioUrl(string? value) =>
    string.IsNullOrWhiteSpace(value) || value.Length <= 300 &&
    Regex.IsMatch(value, "^/uploads/[a-fA-F0-9]{32}\\.(mp3|aac|ogg|oga|opus|m4a|wav|wave|flac|aiff|aif|aifc)$", RegexOptions.IgnoreCase);

static bool IsValidWebUrl(string? value) =>
    string.IsNullOrWhiteSpace(value) ||
    Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

static bool IsValidCoordinates(double? latitude, double? longitude) =>
    latitude.HasValue && longitude.HasValue &&
    double.IsFinite(latitude.Value) && double.IsFinite(longitude.Value) &&
    latitude.Value is >= -90 and <= 90 && longitude.Value is >= -180 and <= 180;

static bool AreOptionalCoordinatesValid(double? latitude, double? longitude) =>
    !latitude.HasValue && !longitude.HasValue ||
    IsValidCoordinates(latitude, longitude);

static (string? Extension, string ContentType) DetectImage(ReadOnlySpan<byte> header)
{
    if (header.Length >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        return (".png", "image/png");
    if (header.Length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff)
        return (".jpg", "image/jpeg");
    if (header.Length >= 12 &&
        header[..4].SequenceEqual("RIFF"u8) &&
        header[8..12].SequenceEqual("WEBP"u8))
        return (".webp", "image/webp");
    return (null, string.Empty);
}

static string? DetectAudioExtension(ReadOnlySpan<byte> header, string fileName)
{
    var extension = Path.GetExtension(fileName).ToLowerInvariant();
    return extension switch
    {
        ".mp3" when header.StartsWith("ID3"u8) ||
                    header.Length >= 2 && header[0] == 0xff && (header[1] & 0xe0) == 0xe0 => ".mp3",
        ".aac" when header.Length >= 2 && header[0] == 0xff && (header[1] & 0xf6) == 0xf0 => ".aac",
        ".ogg" or ".oga" or ".opus" when header.StartsWith("OggS"u8) => extension,
        ".m4a" when header.Length >= 8 && header[4..8].SequenceEqual("ftyp"u8) => ".m4a",
        ".wav" or ".wave" when header.Length >= 12 &&
                               header[..4].SequenceEqual("RIFF"u8) &&
                               header[8..12].SequenceEqual("WAVE"u8) => extension,
        ".flac" when header.StartsWith("fLaC"u8) => ".flac",
        ".aiff" or ".aif" or ".aifc" when header.Length >= 12 &&
                                           header[..4].SequenceEqual("FORM"u8) &&
                                           (header[8..12].SequenceEqual("AIFF"u8) ||
                                            header[8..12].SequenceEqual("AIFC"u8)) => extension,
        _ => null
    };
}

static string CreateQrData(string code)
{
    using var generator = new QRCodeGenerator();
    using var qrData = generator.CreateQrCode(code, QRCodeGenerator.ECCLevel.Q);
    var png = new PngByteQRCode(qrData);
    return $"data:image/png;base64,{Convert.ToBase64String(png.GetGraphic(8))}";
}

static Ticket[] CreateTickets(
    ConcertEvent concert,
    TicketCategory category,
    TicketRequest request,
    string reservationId) =>
    Enumerable.Range(0, request.Quantity).Select(_ => new Ticket
    {
        Code = $"RM-{Guid.NewGuid():N}",
        ReservationId = reservationId,
        EventId = concert.Id,
        CategoryId = category.Id,
        CategoryName = category.Name,
        Price = category.Price,
        Color = category.Color,
        ImageUrl = concert.ImageUrl,
        Name = request.Name.Trim(),
        Email = request.Email.Trim(),
        CreatedAt = DateTimeOffset.UtcNow
    }).ToArray();

static (ConcertEvent Event, Ticket[] Tickets) CreateReservationTickets(
    PaymentReservation reservation,
    ConcertEvent currentEvent,
    TicketCategory currentCategory)
{
    var concert = new ConcertEvent
    {
        Id = currentEvent.Id,
        Title = reservation.EventTitle,
        Date = reservation.EventDate,
        Venue = reservation.EventVenue,
        Address = reservation.EventAddress,
        Latitude = reservation.EventLatitude,
        Longitude = reservation.EventLongitude,
        ImageUrl = reservation.EventImageUrl ?? currentEvent.ImageUrl
    };
    var category = new TicketCategory
    {
        Id = currentCategory.Id,
        Name = reservation.CategoryName,
        Price = reservation.Amount / reservation.Quantity,
        Capacity = currentCategory.Capacity,
        Color = reservation.CategoryColor
    };
    var request = new TicketRequest(reservation.EventId, reservation.CategoryId, reservation.Name,
        reservation.Email, reservation.PhoneNumber, reservation.Quantity);
    return (concert, CreateTickets(concert, category, request, reservation.Id));
}

static object[] BuildTicketResponses(
    Ticket[] tickets,
    ConcertEvent? concert,
    PaymentReservation? reservation = null) =>
    tickets.Select(ticket => (object)new
    {
        code = ticket.Code,
        eventTitle = concert?.Title ?? reservation?.EventTitle ?? "Concert",
        eventDate = concert?.Date ?? reservation?.EventDate,
        eventVenue = concert?.Venue ?? reservation?.EventVenue ?? string.Empty,
        eventAddress = concert?.Address ?? reservation?.EventAddress ?? string.Empty,
        eventLatitude = concert?.Latitude ?? reservation?.EventLatitude,
        eventLongitude = concert?.Longitude ?? reservation?.EventLongitude,
        categoryName = ticket.CategoryName,
        price = ticket.Price,
        color = ticket.Color,
        imageUrl = ticket.ImageUrl,
        qrData = CreateQrData(ticket.Code)
    }).ToArray();

static async Task<bool> SendTicketConfirmationAsync(
    Ticket[] tickets,
    ConcertEvent concert,
    SmtpEmailSender emailSender,
    IConfiguration configuration,
    ChoirStore store,
    ILogger<Program> logger,
    bool paid,
    CancellationToken cancellationToken)
{
    if (tickets.Length == 0)
        return false;
    if (!emailSender.IsConfigured)
    {
        logger.LogInformation("SMTP is not configured; ticket confirmation for {ReservationId} was not sent.",
            tickets[0].ReservationId);
        return false;
    }

    try
    {
        var codes = string.Join("", tickets.Select(ticket =>
            $"<li>{WebUtility.HtmlEncode(ticket.CategoryName)} — <strong>{WebUtility.HtmlEncode(ticket.Code)}</strong></li>"));
        var maps = concert.Latitude is not null && concert.Longitude is not null
            ? $"<p><a href=\"https://www.google.com/maps/dir/?api=1&amp;destination={concert.Latitude.Value.ToString(CultureInfo.InvariantCulture)}%2C{concert.Longitude.Value.ToString(CultureInfo.InvariantCulture)}\">Ouvrir l’itinéraire</a></p>"
            : string.Empty;
        var confirmation = paid ? "Votre paiement et votre réservation" : "Votre réservation gratuite";
        var verb = paid ? "sont confirmés." : "est confirmée.";
        var html = $"<h2>Bienvenue !</h2><p>{confirmation} pour <strong>{WebUtility.HtmlEncode(concert.Title)}</strong> {verb}</p>" +
                   $"<p>{WebUtility.HtmlEncode(concert.Date.ToString("dddd d MMMM 'à' HH'h'mm", CultureInfo.GetCultureInfo("fr-FR")))} · {WebUtility.HtmlEncode(concert.Venue)}<br />{WebUtility.HtmlEncode(concert.Address)}</p>" +
                   $"{maps}<p>Conservez vos codes de billet et présentez le QR code correspondant à l’entrée :</p><ul>{codes}</ul>" +
                   "<p>Un rappel vous sera envoyé environ six heures avant le concert. Contact WhatsApp : +" +
                   WebUtility.HtmlEncode(configuration["CHOIR_WHATSAPP"] ?? "243971023985") + ".</p>";
        await emailSender.SendAsync(tickets[0].Email, $"Billets confirmés : {concert.Title}", html, cancellationToken);
        var sentAt = DateTimeOffset.UtcNow;
        await store.UpdateAsync(content =>
        {
            foreach (var ticket in content.Tickets.Where(ticket => ticket.ReservationId == tickets[0].ReservationId))
                ticket.ConfirmationSentAt = sentAt;
            return true;
        });
        return true;
    }
    catch (Exception exception)
    {
        logger.LogError(exception, "Échec de l’envoi de la confirmation de réservation {ReservationId}.",
            tickets[0].ReservationId);
        return false;
    }
}

static string? NormalizePhoneNumber(string? phoneNumber)
{
    if (string.IsNullOrWhiteSpace(phoneNumber) ||
        !Regex.IsMatch(phoneNumber, @"^\+?[0-9\s().-]+$"))
        return null;
    var digits = Regex.Replace(phoneNumber, @"\D", "");
    if (digits.StartsWith("243", StringComparison.Ordinal))
        digits = digits[3..];
    else if (digits.StartsWith('0'))
        digits = digits[1..];
    return digits.Length == 9 ? $"+243{digits}" : null;
}

static string HashPaymentAccessToken(string token) =>
    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

static bool FixedTimeHashEquals(string expectedHash, string actualHash)
{
    var expected = Encoding.UTF8.GetBytes(expectedHash);
    var actual = Encoding.UTF8.GetBytes(actualHash);
    return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
}

// Limite les vérifications auprès de pawaPay à une toutes les 5 secondes par réservation.
static bool PawapayRefreshAllowed(string reservationId)
{
    var now = DateTimeOffset.UtcNow;
    var last = PawapayRefreshClock.LastChecks.GetOrAdd(reservationId, DateTimeOffset.MinValue);
    if (now - last < TimeSpan.FromSeconds(5))
        return false;
    return PawapayRefreshClock.LastChecks.TryUpdate(reservationId, now, last);
}

static bool HoldsSeats(PaymentReservation reservation) =>
    reservation.Status is "pending" or "paid_needs_review";

public sealed record PaymentCompletion(
    string Status,
    PaymentReservation? Reservation,
    Ticket[] Tickets,
    ConcertEvent? Event,
    bool AlreadyProcessed = false);

public enum PaymentSettlement { Paid, Failed, Unknown }

static class PawapayRefreshClock
{
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTimeOffset> LastChecks = new();
}
