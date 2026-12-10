using System.Runtime.Serialization;

namespace Game.Contracts
{
    /// <summary>
    /// Tells whether a game session was opened, or why the token was rejected; AccountNotFound means the token is valid but its account is no longer in the database.
    /// </summary>
    [DataContract]
    public enum OpenSessionStatus
    {
        [EnumMember]
        SessionOpened,

        [EnumMember]
        InvalidSessionToken,

        [EnumMember]
        SessionTokenExpired,

        [EnumMember]
        AccountNotFound,
    }
}
