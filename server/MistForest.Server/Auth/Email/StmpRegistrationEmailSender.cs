using System;
using System.Threading;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MistForest.Core.Protocol.Wire.Auth;
using Serilog;

namespace MistForest.Server.Auth.Email
{
    public sealed class MailOptions
    {
        public string Host { get; set; } = "";
        public int Port { get; set; }
        public string User { get; set; } = "";
        public string Password { get; set; } = "";
        public string FromAddress { get; set; } = "";
        public string FromName { get; set; } = "";

        public MailOptions() { }

        private MailOptions(
            string host,
            string user,
            string password,
            string fromAddress,
            string fromName
        )
        {
            Host = host;
            User = user;
            Password = password;
            FromAddress = fromAddress;
            FromName = fromName;
        }

        public static MailOptions New(
            string host,
            int port,
            string user,
            string password,
            string fromAddress,
            string fromName
        )
        {
            return new(host, user, password, fromAddress, fromName) { Port = port };
        }
    }

    public sealed class StmpRegistrationEmailSender : IRegistrationEmailSender
    {
        private MailOptions _mail { get; set; }

        private StmpRegistrationEmailSender(MailOptions mailOptions)
        {
            _mail = mailOptions;
        }

        public static StmpRegistrationEmailSender New(MailOptions mailOptions)
        {
            return new(mailOptions);
        }

        public async Task<bool> SendCodeAsync(
            string emailKey,
            string code,
            TimeSpan expiredTime,
            Language language,
            CancellationToken cancellationToken
        )
        {
            EmailI18n emailI18n = language switch
            {
                Language.Chinese => EmailI18n.Chinese,
                Language.English => EmailI18n.English,
                _ => throw new NotImplementedException(),
            };
            var from = new MailboxAddress(_mail.FromName, _mail.FromAddress);
            var to = MailboxAddress.Parse(emailKey);
            bool needsSmtpUtf8 = from.IsInternational || to.IsInternational;
            from.Address = from.GetAddress(!needsSmtpUtf8);
            to.Address = to.GetAddress(!needsSmtpUtf8);

            var message = new MimeMessage();
            message.From.Add(from);
            message.To.Add(to);
            message.Subject = emailI18n.RegistrationCode;
            message.Body = new TextPart("plain")
            {
                Text = emailI18n.RegistrationBody(code, expiredTime),
            };

            using var client = new SmtpClient();
            SecureSocketOptions security =
                _mail.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            string stage = "connect";
            try
            {
                await client.ConnectAsync(_mail.Host, _mail.Port, security, cancellationToken);
                stage = "authenticate";
                await client.AuthenticateAsync(_mail.User, _mail.Password, cancellationToken);
                if (needsSmtpUtf8 && !client.Capabilities.Contains(SmtpCapability.UTF8))
                {
                    Log.Warning("Registration SMTP server does not support SMTPUTF8");
                    return false;
                }

                stage = "send";
                var format = FormatOptions.Default.Clone();
                format.International = needsSmtpUtf8;
                await client.SendAsync(format, new SendRequest(message), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (exception is SmtpCommandException smtp)
                {
                    Log.Warning(
                        "Registration SMTP {Stage} failed on {Host}:{Port}: {ExceptionType}, status {StatusCode}, error {ErrorCode}",
                        stage,
                        _mail.Host,
                        _mail.Port,
                        exception.GetType().Name,
                        (int)smtp.StatusCode,
                        smtp.ErrorCode
                    );
                }
                else
                {
                    Log.Warning(
                        "Registration SMTP {Stage} failed on {Host}:{Port}: {ExceptionType}, inner {InnerType}",
                        stage,
                        _mail.Host,
                        _mail.Port,
                        exception.GetType().Name,
                        exception.InnerException?.GetType().Name
                    );
                }
                throw;
            }

            Log.Information("Registration email accepted by SMTP server {Host}:{Port}", _mail.Host, _mail.Port);
            try
            {
                await client.DisconnectAsync(true, cancellationToken);
            }
            catch (Exception exception)
            {
                Log.Warning(
                    "Registration SMTP disconnect failed after acceptance: {ExceptionType}",
                    exception.GetType().Name
                );
            }
            return true;
        }
    }
}
