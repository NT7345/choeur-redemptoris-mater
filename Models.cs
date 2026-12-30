public sealed class ChoirContent
{
    public List<NewsItem> News { get; set; } = [];
    public List<ConcertEvent> Events { get; set; } = [];
    public List<ChoirPhoto> ChoirPhotos { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
    public List<PaymentReservation> PaymentReservations { get; set; } = [];
    public List<DonationRecord> Donations { get; set; } = [];
    public string LogoUrl { get; set; } = string.Empty;
    public string PracticeLocation { get; set; } = "Goma, Paroisse Bienheureuse Anuarite, Lycée Sainte Ursule";
    public string RehearsalSchedule { get; set; } = "Mercredi 15H-17H\nSamedi 15H-17H30";
    public ChoirSocialLinks? SocialLinks { get; set; }
}

public sealed class ChoirSocialLinks
{
    public string Facebook { get; set; } = "https://www.facebook.com/";
    public string Instagram { get; set; } = "https://www.instagram.com/";
    public string YouTube { get; set; } = "https://www.youtube.com/";
    public string TikTok { get; set; } = "https://www.tiktok.com/";
}

public sealed class NewsItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public List<string> ImageUrls { get; set; } = [];
    public DateTimeOffset PublishedAt { get; set; }
}

public sealed class ChoirPhoto
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ImageUrl { get; set; } = string.Empty;
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ConcertEvent
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset Date { get; set; }
    public string Venue { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string AudioUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Capacity { get; set; } = 100;
    public string GalleryUrl { get; set; } = string.Empty;
    // Événement mis en avant par une bannière sur tout le site (un seul à la fois).
    public bool IsPinned { get; set; }
    public List<TicketCategory> Categories { get; set; } = [];
}

public sealed class TicketCategory
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Capacity { get; set; }
    public string Color { get; set; } = "#782b40";
}

public sealed class Ticket
{
    public string Code { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Color { get; set; } = "#782b40";
    public string ImageUrl { get; set; } = string.Empty;
    public string ReservationId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ConfirmationSentAt { get; set; }
    public DateTimeOffset? ReminderSentAt { get; set; }
    public DateTimeOffset? ScannedAt { get; set; }
    public bool IsUsed { get; set; }
}

public sealed class PaymentReservation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AccessTokenHash { get; set; } = string.Empty;
    public string EventId { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = "#782b40";
    public string EventTitle { get; set; } = string.Empty;
    public string EventVenue { get; set; } = string.Empty;
    public string EventAddress { get; set; } = string.Empty;
    public string? EventImageUrl { get; set; }
    public DateTimeOffset EventDate { get; set; }
    public double? EventLatitude { get; set; }
    public double? EventLongitude { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "pending";
    public string InvoiceId { get; set; } = string.Empty;
    // Service qui encaisse ce paiement : "relworx" (réservations plus anciennes) ou "pawapay".
    public string PaymentProvider { get; set; } = "relworx";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ReviewAfter { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public string FailureReason { get; set; } = string.Empty;
}

public sealed class DonationRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateOnly? DueDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string TransferReference { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReceivedAt { get; set; }
}

public sealed record TicketRequest(string EventId, string CategoryId, string Name, string Email, string? PhoneNumber, int Quantity);
public sealed record ScanRequest(string Code);
public sealed record DonationInput(
    string Type,
    string Name,
    string Email,
    string PhoneNumber,
    decimal Amount,
    string? DueDate,
    string? PaymentMethod,
    string? TransferReference);
public sealed record NewsInput(string? Id, string Title, string Body, string? ImageUrl, string[]? ImageUrls);
public sealed record ChoirPhotoInput(string ImageUrl);
public sealed record EventInput(
    string? Id,
    string Title,
    string Description,
    DateTimeOffset Date,
    string Venue,
    string Address,
    double? Latitude,
    double? Longitude,
    string? ImageUrl,
    string? AudioUrl,
    decimal Price,
    int Capacity,
    string? GalleryUrl,
    List<TicketCategory>? Categories,
    bool IsPinned = false);
public sealed record LoginInput(string Email, string Password);
public sealed record CreateAdminInput(string Name, string Email, string Password);
public sealed record BrandingInput(string? LogoUrl);
public sealed record ChoirInfoInput(
    string? PracticeLocation,
    string? RehearsalSchedule,
    ChoirSocialLinks? SocialLinks);
public sealed record CurrencyInput(string Code, string Symbol, decimal CdfPerUsd);

public sealed class AdminUser
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
