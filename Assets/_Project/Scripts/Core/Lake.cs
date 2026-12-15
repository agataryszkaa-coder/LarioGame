namespace CleanWaters.Core
{
    /// <summary>
    /// Fixed facts about the lake that many scripts share.
    /// </summary>
    public static class Lake
    {
        /// <summary>
        /// Height of the water surface in world space. Blades and floating trash use this
        /// fixed number, never the wavy visual water, so "in the water" never flickers (GDD, Paddle point 2).
        /// </summary>
        public const float WaterHeight = 0f;
    }
}
