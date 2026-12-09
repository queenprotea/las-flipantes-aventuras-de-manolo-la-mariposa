using System.Runtime.Serialization;

namespace Game.Contracts
{
    /// <summary>
    /// Carries the outcome of opening a game session and, when it succeeds, the player's identity, room, seat in a match and how often the client must keep the session alive.
    /// </summary>
    [DataContract]
    public sealed class OpenSessionResult
    {
        [DataMember]
        public OpenSessionStatus Status { get; set; }

        [DataMember]
        public SessionIdentity? Identity { get; set; }

        [DataMember]
        public Room? CurrentRoom { get; set; }

        [DataMember]
        public MatchSeating? CurrentMatch { get; set; }

        [DataMember]
        public int KeepAlivePeriodSeconds { get; set; }
    }
}
