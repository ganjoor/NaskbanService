using System;

namespace RMuseum.Models.GanjoorIntegration
{
    /// <summary>
    /// Compare-and-set request for an already approved, synchronized link.
    /// The caller previews both services before committing either.
    /// </summary>
    public sealed class NaskbanPageCorrectionRequest
    {
        public int BookId { get; set; }
        public int PoemId { get; set; }
        public Guid RemoteLinkId { get; set; }
        public int ExpectedPage { get; set; }
        public int TargetPage { get; set; }
        public bool ExpectedOriginalSource { get; set; }
        public bool ExpectedHumanReviewed { get; set; }
        public bool ExpectedSuggestedByMachine { get; set; }
        public bool AllowHumanReviewed { get; set; }
        public bool PreviewOnly { get; set; } = true;
        public int MatchPercent { get; set; }

        // A commit additionally compares the metadata observed by preview.
        public bool CheckMetadata { get; set; }
        public string ExpectedTitle { get; set; }
        public string ExpectedThumbnailUrl { get; set; }
        public string ExpectedTargetUrl { get; set; }
        public int? ExpectedMatchPercent { get; set; }
        public NaskbanCorrectionTagSnapshot[] ExpectedTags { get; set; }


        // Canonical target metadata returned by the Naskban preview.
        public string PageTitle { get; set; }
        public string ThumbnailUrl { get; set; }
    }

    /// <summary>
    /// Preview or commit receipt. Original fields are recorded in the client's
    /// recovery journal before any write. No authentication data is returned.
    /// </summary>
    public sealed class NaskbanPageCorrectionReceipt
    {
        public Guid LinkId { get; set; }
        public int BookId { get; set; }
        public int PoemId { get; set; }
        public int PreviousPage { get; set; }
        public int CurrentPage { get; set; }
        public int TargetPage { get; set; }
        public bool PreviewOnly { get; set; }
        public bool Changed { get; set; }
        public string PageTitle { get; set; }
        public string ThumbnailUrl { get; set; }
        public string PreviousTitle { get; set; }
        public string PreviousThumbnailUrl { get; set; }
        public string PreviousTargetUrl { get; set; }
        public int? PreviousMatchPercent { get; set; }
        public NaskbanCorrectionTagSnapshot[] Tags { get; set; }
    }

    public sealed class NaskbanCorrectionTagSnapshot
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Value { get; set; }
        public string ValueInEnglish { get; set; }
        public string ValueSupplement { get; set; }
        public int Order { get; set; }
    }
}
