namespace WindowStrike.Gameplay
{
    // Pause and the boss timer are orthogonal to the outcome of the current life.
    public enum GameSessionState
    {
        WaitingForPlayer,
        Playing,
        Respawning,
        Defeat,
        Victory
    }
}
