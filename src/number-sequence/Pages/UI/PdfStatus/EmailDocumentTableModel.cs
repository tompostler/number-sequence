namespace number_sequence.Pages.UI.PdfStatus
{
    /// <summary>
    /// One section's email documents, and which name columns it shows.
    /// Each section shows the name its recipient sees (see docs/pdf-status.md).
    /// </summary>
    public sealed record EmailDocumentTableModel(
        List<TcpWtf.NumberSequence.Contracts.PdfStatus.EmailDocument> Documents,
        bool ShowSubject,
        bool ShowFile);
}
