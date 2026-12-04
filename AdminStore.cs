using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

public sealed class AdminStore
{
    private readonly string _connectionString;
    private readonly string _legacyFilePath;
    private readonly PasswordHasher<AdminUser> _passwordHasher = new();
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public AdminStore(string connectionString, string legacyFilePath)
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
                IF OBJECT_ID(N'dbo.AdminUsers', N'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.AdminUsers
                    (
                        Id nvarchar(32) NOT NULL CONSTRAINT PK_AdminUsers PRIMARY KEY,
                        Name nvarchar(100) NOT NULL,
                        Email nvarchar(254) COLLATE Latin1_General_100_CI_AS NOT NULL,
                        PasswordHash nvarchar(512) NOT NULL,
                        CreatedAt datetimeoffset(7) NOT NULL
                    );
                    CREATE UNIQUE INDEX UX_AdminUsers_Email ON dbo.AdminUsers (Email);
                END;
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        if (!File.Exists(_legacyFilePath))
            return;

        var users = JsonSerializer.Deserialize<List<AdminUser>>(
            await File.ReadAllTextAsync(_legacyFilePath, cancellationToken), _jsonOptions)
            ?? throw new InvalidDataException("Le fichier des comptes administrateur est invalide.");
        if (users.Count == 0)
            return;

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            await using var countCommand = new SqlCommand(
                "SELECT COUNT_BIG(*) FROM dbo.AdminUsers WITH (TABLOCKX, HOLDLOCK);",
                connection, transaction);
            if ((long)(await countCommand.ExecuteScalarAsync(cancellationToken) ?? 0L) == 0)
            {
                foreach (var user in users)
                    await InsertUserAsync(connection, transaction, user, cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task EnsureInitialAdminAsync(string email, string password)
    {
        if (!IsValidEmail(email) || password.Length < 12)
            throw new InvalidOperationException("Configurez CHOIR_ADMIN_EMAIL et un CHOIR_ADMIN_PASSWORD d'au moins 12 caractères.");

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await using var countCommand = new SqlCommand(
                "SELECT COUNT_BIG(*) FROM dbo.AdminUsers WITH (TABLOCKX, HOLDLOCK);",
                connection, transaction);
            if ((long)(await countCommand.ExecuteScalarAsync() ?? 0L) > 0)
            {
                await transaction.CommitAsync();
                return;
            }

            var admin = new AdminUser { Name = "Administrateur principal", Email = email.Trim() };
            admin.PasswordHash = _passwordHasher.HashPassword(admin, password);
            await InsertUserAsync(connection, transaction, admin, CancellationToken.None);
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<AdminUser?> VerifyCredentialsAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return null;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT Id, Name, Email, PasswordHash, CreatedAt FROM dbo.AdminUsers WHERE Email = @Email;",
            connection);
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email.Trim();
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        var user = ReadUser(reader);
        return _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed
            ? null
            : new AdminUser { Id = user.Id, Name = user.Name, Email = user.Email };
    }

    public async Task<IReadOnlyList<AdminUser>> GetUsersAsync()
    {
        var users = new List<AdminUser>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT Id, Name, Email, CreatedAt FROM dbo.AdminUsers ORDER BY CreatedAt;",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            users.Add(new AdminUser
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                CreatedAt = reader.GetDateTimeOffset(3)
            });
        }
        return users;
    }

    public async Task<(AdminUser? User, string? Error)> AddAsync(string name, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
            return (null, "Indiquez un nom (100 caractères maximum).");
        if (!IsValidEmail(email))
            return (null, "Indiquez une adresse e-mail valide.");
        if (string.IsNullOrEmpty(password) || password.Length < 12 || password.Length > 256)
            return (null, "Le mot de passe doit comporter entre 12 et 256 caractères.");

        var user = new AdminUser { Name = name.Trim(), Email = email.Trim() };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await InsertUserAsync(connection, transaction, user, CancellationToken.None);
            await transaction.CommitAsync();
            return (new AdminUser { Id = user.Id, Name = user.Name, Email = user.Email, CreatedAt = user.CreatedAt }, null);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            await transaction.RollbackAsync();
            return (null, "Un compte utilise déjà cette adresse e-mail.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Removed, string? Error)> RemoveAsync(string id, string currentAdminId)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            await using var countCommand = new SqlCommand(
                "SELECT COUNT_BIG(*) FROM dbo.AdminUsers WITH (TABLOCKX, HOLDLOCK);",
                connection, transaction);
            var count = (long)(await countCommand.ExecuteScalarAsync() ?? 0L);
            if (id == currentAdminId)
            {
                await transaction.CommitAsync();
                return (false, "Vous ne pouvez pas supprimer votre propre compte.");
            }
            if (count <= 1)
            {
                await transaction.CommitAsync();
                return (false, "Au moins un compte administrateur doit être conservé.");
            }

            await using var deleteCommand = new SqlCommand(
                "DELETE FROM dbo.AdminUsers WHERE Id = @Id;",
                connection, transaction);
            deleteCommand.Parameters.Add("@Id", SqlDbType.NVarChar, 32).Value = id;
            var removed = await deleteCommand.ExecuteNonQueryAsync() > 0;
            await transaction.CommitAsync();
            return (removed, null);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static async Task InsertUserAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        AdminUser user,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(
            """
            INSERT INTO dbo.AdminUsers (Id, Name, Email, PasswordHash, CreatedAt)
            VALUES (@Id, @Name, @Email, @PasswordHash, @CreatedAt);
            """,
            connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.NVarChar, 32).Value = user.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = user.Name;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = user.Email;
        command.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 512).Value = user.PasswordHash;
        command.Parameters.Add("@CreatedAt", SqlDbType.DateTimeOffset).Value = user.CreatedAt;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static AdminUser ReadUser(SqlDataReader reader) => new()
    {
        Id = reader.GetString(0),
        Name = reader.GetString(1),
        Email = reader.GetString(2),
        PasswordHash = reader.GetString(3),
        CreatedAt = reader.GetDateTimeOffset(4)
    };

    private static bool IsValidEmail(string email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 254 &&
        System.Net.Mail.MailAddress.TryCreate(email, out var address) &&
        string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
}
