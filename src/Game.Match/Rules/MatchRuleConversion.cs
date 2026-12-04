using System.Collections.Generic;
using System.Linq;

using Game.Domain;

namespace Game.Match
{
    internal static class MatchRuleConversion
    {
        internal static MatchRules CreateMatchRules(MatchRuleSet ruleSet)
        {
            List<RoundTurnPlan> roundTurnPlans = ruleSet.RoundRules.Select(CreateRoundTurnPlan).ToList();
            ActionPointCosts actionPointCosts = ruleSet.ActionPointCosts;
            var actionCosts = new ActionCosts(actionPointCosts.CaterpillarPlacement, actionPointCosts.Movement, actionPointCosts.LevelClimb, actionPointCosts.FlowerLevelAddition, actionPointCosts.CardDraw, actionPointCosts.CardPlay);
            var matchRules = new MatchRules(roundTurnPlans, actionCosts);

            return matchRules;
        }

        private static RoundTurnPlan CreateRoundTurnPlan(RoundRule roundRule)
        {
            var roundTurnPlan = new RoundTurnPlan(roundRule.BuildCountsByTurn);

            return roundTurnPlan;
        }
    }
}
