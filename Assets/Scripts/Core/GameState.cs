namespace SlimeBreaker
{
    public enum GameState
    {
        Boot,
        Menu,
        Playing,
        BossIntro,
        /// <summary>Talking to a townsperson: the world goes on, the hero listens.</summary>
        Dialogue,
        LevelUp,
        Paused,
        Victory,
        Defeat,
        /// <summary>All lives gone: waiting for New Game / Continue (watch an ad).</summary>
        OutOfLives
    }
}
