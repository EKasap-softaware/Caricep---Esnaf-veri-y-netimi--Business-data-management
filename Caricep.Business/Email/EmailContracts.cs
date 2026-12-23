namespace ksp1.Services.Email
{
    public sealed class EmailMessage
    {
        public required string To { get; init; }
        public required string Subject { get; init; }
        public required string Body { get; init; }
    }

    public sealed class EmailSendResult
    {
        public bool SentToInbox { get; init; }
        public string? PreviewUrl { get; init; }
    }

    public interface IEmailSender
    {
        Task<EmailSendResult> SendAsync(EmailMessage message, string? previewUrl, CancellationToken cancellationToken = default);
    }
}
