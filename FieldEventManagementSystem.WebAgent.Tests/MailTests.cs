using FieldEventManagementSystem.Notification.Mail;
using FieldEventManagementSystem.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class MailTests
    {
        [Fact]
        public void Missing_credentials_disable_mail()
        {
            var mail = new Mail { Host = "smtp.gmail.com", Port = 587 };

            Assert.False(mail.IsEnabled);
            Assert.Contains("Mail:Host, Mail:UserName and Mail:Password", mail.DisabledReason);
        }

        [Fact]
        public void Invalid_port_disables_mail()
        {
            var mail = new Mail
            {
                Host = "smtp.gmail.com",
                Port = 0,
                UserName = "notifier@test.com",
                Password = "secret"
            };

            Assert.False(mail.IsEnabled);
            Assert.Contains("Mail:Port", mail.DisabledReason);
        }

        [Fact]
        public void Complete_settings_enable_mail()
        {
            var mail = new Mail
            {
                Host = "smtp.gmail.com",
                Port = 587,
                UserName = "notifier@test.com",
                Password = "secret"
            };

            Assert.True(mail.IsEnabled);
            Assert.Null(mail.DisabledReason);
        }

        [Fact]
        public void AddMailNotification_does_not_throw_when_mail_is_missing()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
            var services = new ServiceCollection();
            services.AddLogging();

            services.AddMailNotification(configuration);

            using var provider = services.BuildServiceProvider();
            var mail = provider.GetRequiredService<Mail>();
            Assert.False(mail.IsEnabled);
            Assert.IsType<DisabledMailSender>(provider.GetRequiredService<IMailSender>());
        }

        [Fact]
        public void AddMailNotification_registers_smtp_sender_when_configured()
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mail:Host"] = "smtp.gmail.com",
                ["Mail:Port"] = "587",
                ["Mail:UserName"] = "notifier@test.com",
                ["Mail:Password"] = "secret"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();

            services.AddMailNotification(configuration);

            using var provider = services.BuildServiceProvider();
            Assert.True(provider.GetRequiredService<Mail>().IsEnabled);
            Assert.IsType<MailSender>(provider.GetRequiredService<IMailSender>());
        }
    }
}
