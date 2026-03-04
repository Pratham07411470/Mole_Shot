namespace MoleShot.Mole
{
    /// <summary>
    /// Represents a mole's position within its pop-up lifecycle.
    /// </summary>
    public enum MoleState
    {
        /// <summary>Below ground; not visible and not hittable.</summary>
        Hidden,

        /// <summary>Animating upward; not yet fully visible, not hittable.</summary>
        Rising,

        /// <summary>Fully above ground; hittable. This is the only state where a hit registers.</summary>
        Visible,

        /// <summary>Animating back down; no longer hittable.</summary>
        Descending
    }
}
