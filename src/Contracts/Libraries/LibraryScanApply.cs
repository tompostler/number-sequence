namespace TcpWtf.NumberSequence.Contracts.Libraries
{
    /// <summary>
    /// The choices made in the reconcile view. Everything else applying a session does needs no choice: a matched copy
    /// recorded here is verified, and a matched copy that was missing is restored.
    /// </summary>
    public sealed class LibraryScanApply
    {
        /// <summary>
        /// Matched copies recorded somewhere else, to move to the session's location.
        /// </summary>
        public List<long> MoveCopyIds { get; set; } = [];

        /// <summary>
        /// Matched copies on loan, to return: it was on the shelf, so it's back.
        /// </summary>
        public List<long> ReturnCopyIds { get; set; } = [];

        /// <summary>
        /// The day <see cref="ReturnCopyIds"/> came back: the caller's today, since the server's UTC day is already tomorrow on a US evening.
        /// Null means the server's UTC day. A loan lent later than this is returned on its loan date instead.
        /// </summary>
        public DateOnly? ReturnedDate { get; set; }

        /// <summary>
        /// Copies from <see cref="LibraryScanReconcile.NotScanned"/>, to mark missing.
        /// </summary>
        public List<long> MissingCopyIds { get; set; } = [];
    }
}
