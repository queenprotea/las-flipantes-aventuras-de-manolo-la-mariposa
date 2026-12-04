using System;

namespace Game.Persistence.Tests
{
    internal static class SampleRecords
    {
        internal const int AnaId = 10;
        internal const int BetoId = 20;
        internal const int DaniId = 30;
        internal const int UnknownId = 99;
        internal const string AnaUsername = "ana_garcia";
        internal const string BetoUsername = "beto_ruiz";
        internal const string DaniUsername = "dani_lopez";
        internal const string AnaEmail = "ana@torres.mx";
        internal const string BetoEmail = "beto@torres.mx";
        internal const string DaniEmail = "dani@torres.mx";
        internal const string PasswordHash = "$2a$11$hash.de.prueba";
        internal const int FirstRoomId = 1;
        internal const int SecondRoomId = 2;
        internal const string FirstRoomCode = "K7Q2";
        internal const short TwoPlayers = 2;
        internal const short FirstSeat = 1;
        internal const short SecondSeat = 2;

        internal static DateTime FirstMoment { get; } = new DateTime(2026, 11, 20, 18, 0, 0, DateTimeKind.Utc);

        internal static DateTime SecondMoment { get; } = new DateTime(2026, 11, 21, 18, 0, 0, DateTimeKind.Utc);

        internal static Player CreateAna()
        {
            Player ana = CreatePlayer(AnaId, AnaUsername, AnaEmail);

            return ana;
        }

        internal static Player CreateBeto()
        {
            Player beto = CreatePlayer(BetoId, BetoUsername, BetoEmail);

            return beto;
        }

        internal static Player CreateDani()
        {
            Player dani = CreatePlayer(DaniId, DaniUsername, DaniEmail);

            return dani;
        }

        private static Player CreatePlayer(int playerId, string username, string email)
        {
            var player = new Player { PlayerId = playerId, Username = username, Email = email, PasswordHash = PasswordHash };

            return player;
        }
    }
}
