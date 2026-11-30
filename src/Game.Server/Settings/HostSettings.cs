using System;
using System.Collections.Generic;

using Game.Contracts;
using Game.Persistence;
using Game.Services;

using Microsoft.Extensions.Configuration;

namespace Game.Server
{
    public sealed class HostSettings
    {
        private const string DatabaseConnectionVariable = "TORRES_DB_CONNECTION";
        private const string SigningKeyVariable = "TORRES_SESSION_KEY";
        private const string SmtpUserVariable = "TORRES_SMTP_USER";
        private const string SmtpPasswordVariable = "TORRES_SMTP_PASSWORD";

        private HostSettings(IConfiguration configuration)
        {
            Database = DatabaseSettings.FromConnectionString(Environment.GetEnvironmentVariable(DatabaseConnectionVariable));
            SessionSigningKey = SessionSettings.DecodeSigningKey(Environment.GetEnvironmentVariable(SigningKeyVariable));
            Server = ServerSettings.Read(configuration);
            Session = SessionSettings.Read(configuration);
            History = HistorySettings.Read(configuration);
            Avatar = AvatarSettings.Read(configuration);
            Email = EmailSettings.Read(configuration);
            EmailSender = Email.CreateSender(Environment.GetEnvironmentVariable(SmtpUserVariable), Environment.GetEnvironmentVariable(SmtpPasswordVariable));
            StartingFlowerCells = MatchBoardSettings.ReadFromConfiguration(configuration).ToStartingCells();
        }

        public DatabaseSettings Database { get; }

        public byte[] SessionSigningKey { get; }

        public ServerSettings Server { get; }

        public SessionSettings Session { get; }

        public HistorySettings History { get; }

        public AvatarSettings Avatar { get; }

        public EmailSettings Email { get; }

        public EmailSender EmailSender { get; }

        public IReadOnlyList<MatchCell> StartingFlowerCells { get; }

        public static HostSettings Read(IConfiguration configuration)
        {
            var hostSettings = new HostSettings(configuration);

            return hostSettings;
        }
    }
}
