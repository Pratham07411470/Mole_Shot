using MoleShot.Config;

namespace MoleShot.Mole
{
    /// <summary>
    /// Fast mole variant. Overrides visibility duration, rise speed, and score
    /// value via the Template Method pattern — lifecycle logic is inherited
    /// unchanged from <see cref="MoleController"/>.
    ///
    /// Fast moles are visually distinguishable (different material on prefab)
    /// and have a shorter visibility window, rewarding more alert players.
    /// </summary>
    public class FastMoleController : MoleController
    {
        protected override float VisibilityDuration => config.FastVisibilityDuration;
        protected override float RiseSpeed          => config.FastRiseSpeed;
        protected override int   ScoreValue         => config.FastScoreValue;
    }
}
