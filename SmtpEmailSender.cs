using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

public sealed class SmtpEmailSender(IConfiguration configuration)
{
    private readonly string _host = configuration["CHOIR_SMTP_HOST"] ?? string.Empty;
    private readonly int _port = configuration.GetValue("CHOIR_SMTP_PORT", 587);
    private readonly string _username = configuration["CHOIR_SMTP_USERNAME"] ?? string.Empty;
    private readonly string _password = configuration["CHOIR_SMTP_PASSWORD"] ?? string.Empty;
    private readonly string _from = configuration["CHOIR_SMTP_FROM"] ?? string.Empty;
    private readonly string _fromName = configuration["CHOIR_SMTP_FROM_NAME"] ?? "Chœur Redemptoris Mater";
    private readonly bool _useTls = configuration.GetValue("CHOIR_SMTP_TLS", true);

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_host) &&
        _port is > 0 and <= 65535 &&
        System.Net.Mail.MailAddress.TryCreate(_from, out _) &&
        (string.IsNullOrWhiteSpace(_username) == string.IsNullOrWhiteSpace(_password));

    public async Task SendAsync(string recipient, string subject, string html, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            throw new InvalidOperationException("La configuration SMTP est incomplète.");
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_fromName, _from));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

        using var client = new SmtpClient();
        var socketOptions = !_useTls
            ? SecureSocketOptions.None
            : _port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(_host, _port, socketOptions, cancellationToken);
        if (!string.IsNullOrWhiteSpace(_username))
            await client.AuthenticateAsync(_username, _password, cancellationToken);
        await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
