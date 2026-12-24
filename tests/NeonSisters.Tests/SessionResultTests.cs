using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class SessionResultTests
{
    [Fact]
    public void AllNumbersComeFromTheFight()
    {
        var battle = new Battle(SisterId.Oda, 1);
        battle.Score.AwardCombo(100);
        battle.Score.AwardCombo(200);
        battle.Score.AwardCombo(300);
        battle.Score.CountKill();
        battle.Score.CountKill();
        battle.Score.LoseCombo();
        Assert.Equal(new SessionResult(SisterId.Oda, SessionOutcome.Running, 600, 3, 2, 0, 0), SessionResult.Of(battle));
    }
}
