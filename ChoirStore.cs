using System.Text.Json;
using System.Data;
using Microsoft.Data.SqlClient;

public sealed class ChoirStore
{
    private readonly string _connectionString;
    private readonly string _legacyFilePath;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public ChoirStore(string connectionString, string legacyFilePath)
    {
        _connectionString = connectionString;
        _legacyFilePath = legacyFilePath;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                IF OBJECT_ID(N'dbo.ChoirState', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.ChoirState
                    (
                        StateId int NOT NULL CONSTRAINT PK_ChoirState PRIMARY KEY
                            CONSTRAINT CK_ChoirState_Singleton CHECK (StateId = 1),
                        Payload nvarchar(max) NOT NULL
                            CONSTRAINT CK_ChoirState_ValidJson CHECK (ISJSON(Payload) = 1),
                        UpdatedAt datetimeoffset(7) NOT NULL
                    );
                END;
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            await using var existsCommand = new SqlCommand(
                "SELECT COUNT_BIG(*) FROM dbo.ChoirState WITH (UPDLOCK, HOLDLOCK) WHERE StateId = 1;",
                connection, transaction);
            if ((long)(await existsCommand.ExecuteScalarAsync(cancellationToken) ?? 0L) == 0)
            {
                var content = File.Exists(_legacyFilePath)
                    ? JsonSerializer.Deserialize<ChoirContent>(
                        await File.ReadAllTextAsync(_legacyFilePath, cancellationToken), _jsonOptions)
                        ?? throw new InvalidDataException("Le fichier de contenu JSON existant est invalide.")
                    : CreateSeedContent();
                NormalizeContent(content);
                await using var insertCommand = new SqlCommand(
                    "INSERT INTO dbo.ChoirState (StateId, Payload, UpdatedAt) VALUES (1, @Payload, @UpdatedAt);",
                    connection, transaction);
                insertCommand.Parameters.Add("@Payload", SqlDbType.NVarChar, -1).Value =
                    JsonSerializer.Serialize(content, _jsonOptions);
                insertCommand.Parameters.Add("@UpdatedAt", SqlDbType.DateTimeOffset).Value = DateTimeOffset.UtcNow;
                await insertCommand.ExecuteNonQueryAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<ChoirContent> ReadAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT Payload FROM dbo.ChoirState WHERE StateId = 1;", connection);
        var payload = (string?)await command.ExecuteScalarAsync()
            ?? throw new InvalidDataException("La base SQL Server ne contient pas l'état du site.");
        var content = JsonSerializer.Deserialize<ChoirContent>(payload, _jsonOptions)
            ?? throw new InvalidDataException("L'état du site dans SQL Server est invalide.");
        NormalizeContent(content);
        return content;
    }

    public async Task<T> UpdateAsync<T>(Func<ChoirContent, T> update)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable);
        try
        {
            await using var readCommand = new SqlCommand(
                "SELECT Payload FROM dbo.ChoirState WITH (UPDLOCK, HOLDLOCK) WHERE StateId = 1;",
                connection, transaction);
            var payload = (string?)await readCommand.ExecuteScalarAsync()
                ?? throw new InvalidDataException("La base SQL Server ne contient pas l'état du site.");
            var content = JsonSerializer.Deserialize<ChoirContent>(payload, _jsonOptions)
                ?? throw new InvalidDataException("L'état du site dans SQL Server est invalide.");
            NormalizeContent(content);
            var result = update(content);
            await using var writeCommand = new SqlCommand(
                "UPDATE dbo.ChoirState SET Payload = @Payload, UpdatedAt = @UpdatedAt WHERE StateId = 1;",
                connection, transaction);
            writeCommand.Parameters.Add("@Payload", SqlDbType.NVarChar, -1).Value =
                JsonSerializer.Serialize(content, _jsonOptions);
            writeCommand.Parameters.Add("@UpdatedAt", SqlDbType.DateTimeOffset).Value = DateTimeOffset.UtcNow;
            if (await writeCommand.ExecuteNonQueryAsync() != 1)
                throw new InvalidDataException("La mise à jour de l'état du site SQL Server a échoué.");
            await transaction.CommitAsync();
            return result;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static void NormalizeContent(ChoirContent content)
    {
        content.News ??= [];
        content.Events ??= [];
        content.ChoirPhotos ??= [];
        content.Tickets ??= [];
        content.PaymentReservations ??= [];
        content.Donations ??= [];
        content.PracticeLocation ??= string.Empty;
        content.RehearsalSchedule ??= string.Empty;
        content.SocialLinks ??= new ChoirSocialLinks();
        content.SocialLinks.Facebook ??= string.Empty;
        content.SocialLinks.Instagram ??= string.Empty;
        content.SocialLinks.YouTube ??= string.Empty;
        content.SocialLinks.TikTok ??= string.Empty;
        foreach (var news in content.News)
        {
            news.ImageUrls ??= [];
            if (string.IsNullOrWhiteSpace(news.ImageUrl))
                news.ImageUrl = "/images/news-placeholder.svg";
        }
        foreach (var concert in content.Events)
        {
            concert.Categories ??= [];
            if (string.IsNullOrWhiteSpace(concert.ImageUrl))
                concert.ImageUrl = "/images/event-placeholder.svg";
            if (concert.Categories.Count == 0)
            {
                concert.Categories.Add(new TicketCategory
                {
                    Name = "Standard",
                    Price = concert.Price,
                    Capacity = concert.Capacity,
                    Color = "#782b40"
                });
            }
        }
        foreach (var ticket in content.Tickets)
        {
            if (string.IsNullOrWhiteSpace(ticket.ReservationId))
                ticket.ReservationId = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(ticket.CategoryId) &&
                content.Events.FirstOrDefault(item => item.Id == ticket.EventId)?.Categories.FirstOrDefault() is { } category)
            {
                ticket.CategoryId = category.Id;
                ticket.CategoryName = category.Name;
                ticket.Price = category.Price;
                ticket.Color = category.Color;
            }
            if (string.IsNullOrWhiteSpace(ticket.ImageUrl) &&
                content.Events.FirstOrDefault(item => item.Id == ticket.EventId) is { } ticketEvent)
                ticket.ImageUrl = ticketEvent.ImageUrl;
        }
    }

    private static ChoirContent CreateSeedContent()
    {
        var now = DateTimeOffset.UtcNow;
        return new ChoirContent
        {
            News =
            [
                new NewsItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = "La magie de Noël en musique",
                    Body = "Les voix du chœur préparent un programme lumineux pour célébrer les fêtes. Nous avons hâte de vous retrouver au prochain concert !",
                    ImageUrl = "/images/news-placeholder.svg",
                    PublishedAt = now.AddDays(-2)
                },
                new NewsItem
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = "Les répétitions ont repris",
                    Body = "Petits et grands chanteurs se retrouvent chaque semaine pour partager leur passion et préparer de nouveaux chants.",
                    ImageUrl = "/images/news-placeholder.svg",
                    PublishedAt = now.AddDays(-12)
                }
            ],
            Events =
            [
                new ConcertEvent
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = "Concert de l'Avent",
                    Description = "Un moment musical et chaleureux pour entrer dans la joie de Noël. Ouverture des portes 30 minutes avant le concert.",
                    Date = new DateTimeOffset(2026, 12, 12, 17, 0, 0, TimeSpan.FromHours(1)),
                    Venue = "Église Notre-Dame",
                    Address = "Rue de la Cathédrale 1, 1000 Bruxelles, Belgique",
                    ImageUrl = "/images/event-placeholder.svg",
                    Price = 8,
                    Capacity = 120,
                    Categories =
                    [
                        new TicketCategory { Name = "Adulte", Price = 12, Capacity = 70, Color = "#782b40" },
                        new TicketCategory { Name = "Enfant", Price = 6, Capacity = 35, Color = "#c29a55" },
                        new TicketCategory { Name = "Soutien", Price = 20, Capacity = 15, Color = "#314d40" }
                    ]
                },
                new ConcertEvent
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Title = "Concert de rentrée",
                    Description = "Un beau moment musical partagé avec le public. L'album photo pourra être ajouté ici dès qu'il sera prêt.",
                    Date = new DateTimeOffset(2026, 9, 20, 15, 0, 0, TimeSpan.FromHours(2)),
                    Venue = "Salle paroissiale",
                    Address = "Place Sainte-Catherine 1, 1000 Bruxelles, Belgique",
                    ImageUrl = "/images/event-placeholder.svg",
                    Price = 0,
                    Capacity = 100,
                    Categories =
                    [
                        new TicketCategory { Name = "Entrée libre", Price = 0, Capacity = 100, Color = "#782b40" }
                    ]
                }
            ]
        };
    }
}
