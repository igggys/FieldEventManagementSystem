namespace FieldEventManagementSystem.Notification.Mail
{
    using NServiceBus;
    using NServiceBus.Transport;

    public static class MailRecoverability
    {
        public static bool IsEnclosedType(ErrorContext context, Type messageType)
        {
            return context.Headers.TryGetValue(Headers.EnclosedMessageTypes, out var enclosed)
                && enclosed.Contains(messageType.FullName!, StringComparison.Ordinal);
        }

        public static bool IsMailMessage(ErrorContext context)
        {
            return IsEnclosedType(context, typeof(SendMailCommand));
        }

        public static RecoverabilityAction CreateAction(RecoverabilityConfig config, ErrorContext context, int retryCount, int retrySeconds)
        {
            if (context.DelayedDeliveriesPerformed < retryCount)
            {
                var delay = TimeSpan.FromSeconds(retrySeconds * (context.DelayedDeliveriesPerformed + 1));
                return RecoverabilityAction.DelayedRetry(delay);
            }

            return RecoverabilityAction.MoveToError(config.Failed.ErrorQueue);
        }
    }
}
