using System;

namespace RMuseum.Models.GanjoorIntegration.ViewModels
{
    /// <summary>
    /// Read-only administrative snapshot of a PDF-to-Ganjoor link.
    /// No user identity, credentials or other navigation data is returned.
    /// </summary>
    public sealed class NaskbanAuditLinkViewModel
    {
        public Guid Id { get; set; }
        public int BookId { get; set; }
        public int PoemId { get; set; }
        public string PoemTitle { get; set; }
        public string PoemUrl { get; set; }
        public int PageNumber { get; set; }
        public ReviewResult ReviewResult { get; set; }
        public bool Synchronized { get; set; }
        public bool SuggestedByMachine { get; set; }
        public bool IsTextOriginalSource { get; set; }
    }
}
