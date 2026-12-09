using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;

using Game.Contracts;
using Game.Persistence;
using Game.Services;

using Microsoft.Extensions.Configuration;

namespace Game.Server
{
    public sealed class HostSettings : IDisposable
    {
        private const string DatabaseConnectionVariable = "TORRES_DB_CONNECTION";
        private const string SigningKeyVariable = "TORRES_SESSION_KEY";
        private const string SmtpUserVariable = "TORRES_SMTP_USER";
        private const string SmtpPasswordVariable = "TORRES_SMTP_PASSWORD";
        private const string ServerCertificatePathVariable = "TORRES_SERVER_CERTIFICATE_PATH";
        private const string ServerCertificatePasswordVariable = "TORRES_SERVER_CERTIFICATE_PASSWORD";
        private const string MissingCertificateMessage = "The environment variable TORRES_SERVER_CERTIFICATE_PATH does not name an existing .pfx file.";

        private HostSettings(IConfiguration configuration)
        {
            Database = DatabaseSettings.FromConnectionString(Environment.GetEnvironmentVariable(DatabaseConnectionVariable), DatabaseCommandSettings.Read(configuration).CommandTimeoutSeconds);
            SessionSigningKey = SessionSettings.DecodeSigningKey(Environment.GetEnvironmentVariable(SigningKeyVariable));
            Server = ServerSettings.Read(configuration);
            Session = SessionSettings.Read(configuration);
            KeepAlive = KeepAliveSettings.Read(configuration);
            History = HistorySettings.Read(configuration);
            Avatar = AvatarSettings.Read(configuration);
            Email = EmailSettings.Read(configuration);
            EmailSender = Email.CreateSender(Environment.GetEnvironmentVariable(SmtpUserVariable), Environment.GetEnvironmentVariable(SmtpPasswordVariable));
            StartingFlowerCells = MatchBoardSettings.ReadFromConfiguration(configuration).BuildStartingCells();
            ServerCertificate = LoadServerCertificate(Environment.GetEnvironmentVariable(ServerCertificatePathVariable), Environment.GetEnvironmentVariable(ServerCertificatePasswordVariable));
        }

        public DatabaseSettings Database { get; }

        public byte[] SessionSigningKey { get; }

        public ServerSettings Server { get; }

        public SessionSettings Session { get; }

        public KeepAliveSettings KeepAlive { get; }

        public HistorySettings History { get; }

        public AvatarSettings Avatar { get; }

        public EmailSettings Email { get; }

        public EmailSender EmailSender { get; }

        public IReadOnlyList<MatchCell> StartingFlowerCells { get; }

        public X509Certificate2 ServerCertificate { get; }

        public static HostSettings Read(IConfiguration configuration)
        {
            var hostSettings = new HostSettings(configuration);

            return hostSettings;
        }

        public void Dispose()
        {
            ServerCertificate.Dispose();
        }

        private static X509Certificate2 LoadServerCertificate(string? certificatePath, string? certificatePassword)
        {
            if (string.IsNullOrWhiteSpace(certificatePath) || !File.Exists(certificatePath))
            {
                throw new InvalidOperationException(MissingCertificateMessage);
            }

            X509Certificate2 serverCertificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, certificatePassword);

            return serverCertificate;
        }
    }
}
