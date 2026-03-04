namespace MoleShot.Mole
{
    /// <summary>
    /// Contract implemented by any mole that can be hit by the ball.
    /// The ball's <c>OnTriggerEnter</c> uses this interface so it never
    /// needs a direct reference to <see cref="MoleController"/>.
    /// </summary>
    public interface IMoleHittable
    {
        /// <summary>
        /// Attempts to register a hit on this mole.
        /// </summary>
        /// <returns>
        /// <c>true</c> if the hit was valid (mole was in Visible state);
        /// <c>false</c> if the mole was hidden or already hit.
        /// </returns>
        bool TryRegisterHit();
    }
}
