using System.Net;

public sealed class ReminderService(
    ChoirStore store,
    SmtpEmailSender emailSender,
    ILogger<ReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!emailSender.IsConfigured)
            logger.LogWarning("Les rappels e-mail sont désactivés : configurez CHOIR_SMTP_HOST et CHOIR_SMTP_FROM.");

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (!stoppingToken.IsCancellationRequested)
        {
            if (emailSender.IsConfigured)
                await SendDueRemindersAsync(stoppingToken);
            await timer.WaitForNextTickAsync(stoppingToken);
        }
    }

    private async Task SendDueRemindersAsync(CancellationToken cancellationToken)
    {
        var content = await store.ReadAsync();
        var now = DateTimeOffset.UtcNow;
        var eventById = content.Events.ToDictionary(item => item.Id);
        var dueReservations = content.Tickets
            .Where(ticket => ticket.ReminderSentAt is null &&
                eventById.TryGetValue(ticket.EventId, out var concert) &&
                concert.Date > now && concert.Date <= now.AddHours(6))
            .GroupBy(ticket => ticket.ReservationId)
            .Where(group => !string.IsNullOrWhiteSpace(group.Key))
            .ToArray();

        foreach (var reservation in dueReservations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tickets = reservation.ToArray();
            if (tickets.Length == 0 || !eventById.TryGetValue(tickets[0].EventId, out var concert))
                continue;

            try
            {
                var html = BuildReminderHtml(concert, tickets);
                await emailSender.SendAsync(tickets[0].Email, $"Rappel : votre concert « {concert.Title} » approche", html, cancellationToken);
                var sentAt = DateTimeOffset.UtcNow;
                await store.UpdateAsync(contentToUpdate =>
                {
                    foreach (var ticket in contentToUpdate.Tickets.Where(item =>
                                 item.ReservationId == reservation.Key && item.ReminderSentAt is null))
                        ticket.ReminderSentAt = sentAt;
                    return true;
                });
                logger.LogInformation("Rappel envoyé pour la réservation {ReservationId} de l’événement {EventId}.",
                    reservation.Key, concert.Id);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Échec de l’envoi du rappel pour la réservation {ReservationId}.", reservation.Key);
            }
        }
    }

    private static string BuildReminderHtml(ConcertEvent concert, IReadOnlyCollection<Ticket> tickets)
    {
        var date = WebUtility.HtmlEncode(concert.Date.ToString(
            "dddd d MMMM 'à' HH'h'mm", System.Globalization.CultureInfo.GetCultureInfo("fr-FR")));
        var title = WebUtility.HtmlEncode(concert.Title);
        var venue = WebUtility.HtmlEncode(concert.Venue);
        var address = WebUtility.HtmlEncode(concert.Address);
        var codes = string.Join("", tickets.Select(ticket =>
            $"<li>{WebUtility.HtmlEncode(ticket.CategoryName)} — code <strong>{WebUtility.HtmlEncode(ticket.Code)}</strong></li>"));
        var maps = concert.Latitude is not null && concert.Longitude is not null
            ? $"<p><a href=\"https://www.google.com/maps/dir/?api=1&amp;destination={concert.Latitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}%2C{concert.Longitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}\">Ouvrir l’itinéraire</a></p>"
            : string.Empty;
        var whatsapp = Environment.GetEnvironmentVariable("CHOIR_WHATSAPP") ?? "243971023985";
        return $"<h2>À tout à l’heure !</h2><p>Le concert approche : nous vous attendons pour <strong>{title}</strong>, le {date}.</p>" +
               $"<p>Lieu : {venue}<br />{address}</p>{maps}<p>Vos billets :</p><ul>{codes}</ul>" +
               $"<p>Présentez le QR code enregistré lors de votre réservation à l’entrée. Besoin d’aide ? WhatsApp : +{WebUtility.HtmlEncode(whatsapp)}.</p>";
    }
}
