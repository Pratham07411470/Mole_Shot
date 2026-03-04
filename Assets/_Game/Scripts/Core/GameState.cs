namespace MoleShot.Core
{
    /// <summary>
    /// Represents the high-level state of a game session.
    /// </summary>
    public enum GameState
    {
        /// <summary>Pre-game — title screen or waiting for first interaction.</summary>
        Idle,

        /// <summary>Active session — input accepted, moles spawning, timer running.</summary>
        Playing,

        /// <summary>Session ended — score displayed, awaiting restart.</summary>
        GameOver
    }
}
