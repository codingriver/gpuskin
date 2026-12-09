namespace CodingRiver.GpuSkin.Tests
{
    public static class PlaybackFrameProbe
    {
        public static bool Advanced(GpuSkinPlayer player, BakedClip clip)
        {
            double time = player.PlaybackTime;
            return time * player.data.fps >= 1 &&
                   player.CurrentFrame == clip.FrameAt(time, player.data.fps);
        }
    }
}
