using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
using FieldEventManagementSystem.Notification.Mail;
using FieldEventManagementSystem.Options;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class NotifyDispatchersHandler(Repository repository, Mail mail, Frontend frontend, ILogger<NotifyDispatchersHandler> logger) : IHandleMessages<NotifyDispatchersCommand>
    {
        public async Task Handle(NotifyDispatchersCommand message, IMessageHandlerContext context)
        {
            if (!mail.IsEnabled)
            {
                logger.LogWarning(
                    "Event {EventId}: mail notifications are disabled ({Reason}). Dispatchers will not be emailed.",
                    message.EventId,
                    mail.DisabledReason);
                return;
            }

            var dispatchers = await repository.ListActiveDispatchersAsync(context.CancellationToken);
            var recipients = dispatchers
                .Where(item => !string.IsNullOrWhiteSpace(item.Email) && item.Email.Contains('@'))
                .ToList();

            if (recipients.Count == 0)
            {
                logger.LogWarning("Event {EventId}: no active dispatchers with an email address.", message.EventId);
                return;
            }

            logger.LogInformation(
                "Event {EventId}: notifying {Count} dispatcher(s) by mail.",
                message.EventId,
                recipients.Count);

            var subject = string.IsNullOrWhiteSpace(message.Title)
                ? "אירוע חדש במערכת"
                : $"אירוע חדש במערכת — {message.Title}";
            var body = $"""
                התקבל אירוע חדש במערכת.

                מזהה: {message.EventId}
                כותרת: {message.Title}
                תיאור: {message.Description}
                כתובת: {message.Address}
                קואורדינטות: {message.X}, {message.Y}
                זמן (UTC): {message.CreatedAt:u}
                {ManagerLink(message.EventId)}
                """.TrimEnd();

            foreach (var dispatcher in recipients)
            {
                logger.LogInformation(
                    "Event {EventId}: queueing mail to dispatcher {Name} <{Email}>",
                    message.EventId,
                    dispatcher.Name,
                    dispatcher.Email);
                await context.SendLocal(new SendMailCommand
                {
                    To = dispatcher.Email.Trim(),
                    Subject = subject,
                    Body = body
                });
            }
        }

        private string ManagerLink(Guid eventId)
        {
            var url = frontend.EventUrl(eventId, Frontend.ManagerRole);
            return url is null
                ? string.Empty
                : $"""

                לפתיחה ישירה במערכת:
                {url}
                """;
        }
    }
}
