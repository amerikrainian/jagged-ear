namespace JaggedEar.Core.Buffers
{
    /// <summary>The registered buffer keys, in cycling order: the focused control's own lines
    /// (<see cref="NodeLines"/>), then the log of the game's events, newest first.</summary>
    public static class BufferKeys
    {
        public const string Ui = "ui";
        public const string Events = "events";
    }
}
