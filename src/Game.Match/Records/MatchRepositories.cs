using Game.Persistence;

namespace Game.Match
{
    public sealed record MatchRepositories(IMatchRecordRepository MatchRecordRepository, IMatchParticipantRepository MatchParticipantRepository, IMatchStateRepository MatchStateRepository);
}
