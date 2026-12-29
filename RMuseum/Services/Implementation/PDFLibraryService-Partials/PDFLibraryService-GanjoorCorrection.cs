using DNTPersianUtils.Core;
using Microsoft.EntityFrameworkCore;
using RMuseum.Models.Artifact;
using RMuseum.Models.GanjoorIntegration;
using RMuseum.Models.PDFLibrary;
using RSecurityBackend.Models.Generic;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace RMuseum.Services.Implementation
{
    public partial class PDFLibraryService
    {
        public async Task<RServiceResult<NaskbanPageCorrectionReceipt>>
            CorrectNaskbanPageAsync(Guid linkId, NaskbanPageCorrectionRequest request)
        {
            if (request == null || linkId == Guid.Empty ||
                linkId != request.RemoteLinkId ||
                request.BookId <= 0 || request.PoemId <= 0 ||
                request.ExpectedPage <= 0 || request.TargetPage <= 0 ||
                (!request.PreviewOnly && !request.CheckMetadata))
                return CorrectionError("درخواست اصلاح نامعتبر است.");

            try
            {
                var strategy = _context.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(async () =>
                {
                    _context.ChangeTracker.Clear();
                    await using var tx = await _context.Database
                        .BeginTransactionAsync(IsolationLevel.Serializable);

                    var link = await _context.PDFGanjoorLinks
                        .SingleOrDefaultAsync(l => l.Id == linkId);
                    if (link == null || link.PDFBookId != request.BookId ||
                        link.GanjoorPostId != request.PoemId)
                        return CorrectionError("شناسه‌های ارتباط نسکبان مطابقت ندارند.");

                    if (link.ReviewResult != ReviewResult.Approved ||
                        !link.Synchronized ||
                        link.IsTextOriginalSource != request.ExpectedOriginalSource ||
                        link.SuggestedByMachine != request.ExpectedSuggestedByMachine ||
                        (!link.SuggestedByMachine && !request.AllowHumanReviewed))
                        return CorrectionError("وضعیت تأیید یا حفاظت ارتباط تغییر کرده است.");

                    if (link.PageNumber != request.ExpectedPage &&
                        link.PageNumber != request.TargetPage)
                        return CorrectionError("صفحهٔ فعلی پس از بازسنجی تغییر کرده است.");

                    if (!request.PreviewOnly && link.PageNumber != request.TargetPage &&
                        (link.PDFPageTitle != request.ExpectedTitle ||
                         link.ExternalThumbnailImageUrl != request.ExpectedThumbnailUrl))
                        return CorrectionError("مشخصات ارتباط پس از پیش‌بررسی تغییر کرده است.");

                    if (await _context.PDFGanjoorLinks.AnyAsync(l =>
                        l.Id != link.Id && l.PDFBookId == link.PDFBookId &&
                        l.GanjoorPostId == link.GanjoorPostId &&
                        l.ReviewResult != ReviewResult.Rejected))
                        return CorrectionError("ارتباط فعال دیگری برای این شعر وجود دارد.");

                    var book = await _context.PDFBooks.AsNoTracking()
                        .SingleOrDefaultAsync(b => b.Id == link.PDFBookId);
                    if (book == null || book.Status != PublishStatus.Published)
                        return CorrectionError("کتاب منتشرشدهٔ نسکبان پیدا نشد.");

                    var pages = await _context.PDFPages
                        .Include(p => p.Tags).ThenInclude(t => t.RTag)
                        .Where(p => p.PDFBookId == link.PDFBookId &&
                            (p.PageNumber == link.PageNumber ||
                             p.PageNumber == request.TargetPage ||
                             p.PageNumber == request.ExpectedPage))
                        .ToArrayAsync();
                    var oldPage = pages.SingleOrDefault(p => p.PageNumber == link.PageNumber);
                    var newPage = pages.SingleOrDefault(p => p.PageNumber == request.TargetPage);
                    if (oldPage == null || newPage == null)
                        return CorrectionError("صفحهٔ مبدا یا مقصد در کتاب وجود ندارد.");

                    string pageTitle = book.Title;
                    if (!string.IsNullOrEmpty(book.AuthorsLine))
                        pageTitle += $" - {book.AuthorsLine}";
                    pageTitle += $" - تصویر {request.TargetPage.ToString().ToPersianNumbers()}";

                    var receipt = new NaskbanPageCorrectionReceipt
                    {
                        LinkId = link.Id,
                        BookId = link.PDFBookId,
                        PoemId = link.GanjoorPostId,
                        PreviousPage = link.PageNumber,
                        CurrentPage = link.PageNumber,
                        TargetPage = request.TargetPage,
                        PreviewOnly = request.PreviewOnly,
                        PreviousTitle = link.PDFPageTitle,
                        PreviousThumbnailUrl = link.ExternalThumbnailImageUrl,
                        PreviousTargetUrl = $"https://naskban.ir/{link.PDFBookId}/{link.PageNumber}",
                        PageTitle = pageTitle,
                        ThumbnailUrl = newPage.ExtenalThumbnailImageUrl,
                        Tags = Array.Empty<NaskbanCorrectionTagSnapshot>()
                    };

                    // A retry after a committed transaction makes no edits.
                    if (oldPage.PageNumber == newPage.PageNumber)
                    {
                        if (request.ExpectedPage != request.TargetPage)
                        {
                            // A lost response must not be mistaken for success
                            // if the row moved but its public tags did not.
                            var previous = pages.SingleOrDefault(p =>
                                p.PageNumber == request.ExpectedPage);
                            var movedLink = FindCorrectionLinkTags(newPage, link.GanjoorUrl);
                            if (previous == null || movedLink.Length != 1)
                                return CorrectionError("برچسب مقصد برای کنترل اصلاح قبلی پیدا نشد.");

                            var movedToc = FindCorrectionTocTags(newPage, link, movedLink[0]);
                            if (movedToc.Length != 1 ||
                                FindCorrectionLinkTags(previous, link.GanjoorUrl).Length != 0 ||
                                FindCorrectionTocTags(previous, link, movedLink[0]).Length != 0)
                                return CorrectionError("برچسب‌های اصلاح قبلی نیاز به بررسی دارند.");

                            receipt.Tags = new[] { movedLink[0], movedToc[0] }
                                .Select(SnapshotCorrectionTag).ToArray();
                        }

                        await tx.CommitAsync();
                        return new RServiceResult<NaskbanPageCorrectionReceipt>(receipt);
                    }

                    // Approval also creates page-level Ganjoor Link and Title in
                    // TOC tags. Move the actual tags, not just the link row.
                    // A missing or ambiguous tag is never guessed or deleted.
                    var linkTags = FindCorrectionLinkTags(oldPage, link.GanjoorUrl);
                    if (linkTags.Length != 1)
                        return CorrectionError("برچسب ارتباط گنجور در صفحهٔ قبلی یکتا نیست.");

                    var tocTags = FindCorrectionTocTags(oldPage, link, linkTags[0]);
                    if (tocTags.Length != 1)
                        return CorrectionError("عنوان متناظر در فهرست مطالب صفحهٔ قبلی یکتا نیست.");

                    if (FindCorrectionLinkTags(newPage, link.GanjoorUrl).Length != 0 ||
                        FindCorrectionTocTags(newPage, link, linkTags[0]).Length != 0)
                        return CorrectionError("صفحهٔ مقصد از قبل برچسب متناظر دارد.");

                    var others = await _context.PDFGanjoorLinks.AsNoTracking()
                        .Where(l => l.Id != link.Id && l.PDFBookId == link.PDFBookId &&
                            l.PageNumber == link.PageNumber &&
                            l.ReviewResult == ReviewResult.Approved)
                        .ToArrayAsync();
                    if (others.Any(other =>
                        SameGanjoorCorrectionUrl(other.GanjoorUrl, link.GanjoorUrl) ||
                        MatchesCorrectionTitle(tocTags[0], other.GanjoorTitle)))
                        return CorrectionError("برچسب صفحه با ارتباط دیگری مشترک است.");

                    receipt.Tags = new[] { linkTags[0], tocTags[0] }
                        .Select(SnapshotCorrectionTag).ToArray();

                    if (!request.PreviewOnly)
                    {
                        if (!CorrectionTagsMatch(request.ExpectedTags, receipt.Tags))
                            return CorrectionError("برچسب‌ها پس از پیش‌بررسی تغییر کرده‌اند.");

                        // Same tag IDs and content, with only the TOC order
                        // adjusted to avoid colliding with existing entries.
                        newPage.Tags ??= new System.Collections.Generic.List<RTagValue>();
                        oldPage.Tags.Remove(linkTags[0]);
                        newPage.Tags.Add(linkTags[0]);
                        oldPage.Tags.Remove(tocTags[0]);
                        tocTags[0].Order = newPage.Tags
                            .Where(t => IsCorrectionTag(t, "Title in TOC"))
                            .Select(t => t.Order).DefaultIfEmpty(0).Max() + 1;
                        newPage.Tags.Add(tocTags[0]);

                        link.PageNumber = request.TargetPage;
                        link.PDFPageTitle = pageTitle;
                        link.ExternalThumbnailImageUrl = newPage.ExtenalThumbnailImageUrl;
                        oldPage.LastModified = newPage.LastModified = DateTime.Now;

                        // Link, tags and page metadata commit together.
                        await _context.SaveChangesAsync();
                        receipt.CurrentPage = request.TargetPage;
                        receipt.Changed = true;
                    }

                    await tx.CommitAsync();
                    return new RServiceResult<NaskbanPageCorrectionReceipt>(receipt);
                });
            }
            catch (Exception ex)
            {
                return CorrectionError(ex.Message);
            }
        }

        private static RServiceResult<NaskbanPageCorrectionReceipt>
            CorrectionError(string message)
        {
            return new RServiceResult<NaskbanPageCorrectionReceipt>(null, message);
        }

        private static bool IsCorrectionTag(RTagValue tag, string name)
        {
            return tag.RTag != null &&
                (tag.RTag.Name == name || tag.RTag.NameInEnglish == name);
        }

        private static string CorrectionGanjoorPath(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;
            if (url.StartsWith("/", StringComparison.Ordinal) &&
                !url.StartsWith("//", StringComparison.Ordinal))
                return url.TrimEnd('/');
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                (uri.Scheme == "http" || uri.Scheme == "https") &&
                (uri.Host == "ganjoor.net" || uri.Host == "www.ganjoor.net") &&
                string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment))
                return uri.AbsolutePath.TrimEnd('/');
            return null;
        }

        private static bool SameGanjoorCorrectionUrl(string left, string right)
        {
            string path = CorrectionGanjoorPath(left);
            return path != null && path == CorrectionGanjoorPath(right);
        }

        private static RTagValue[] FindCorrectionLinkTags(PDFPage page, string url)
        {
            return (page.Tags ?? Array.Empty<RTagValue>())
                .Where(t => IsCorrectionTag(t, "Ganjoor Link") &&
                    SameGanjoorCorrectionUrl(t.ValueSupplement, url)).ToArray();
        }

        private static bool MatchesCorrectionTitle(RTagValue tag, string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return false;
            return tag.Value == title || tag.ValueInEnglish == title ||
                (tag.Value?.StartsWith(title + ": ", StringComparison.Ordinal) == true);
        }

        private static RTagValue[] FindCorrectionTocTags(
            PDFPage page, PDFGanjoorLink link, RTagValue ganjoorTag)
        {
            return (page.Tags ?? Array.Empty<RTagValue>())
                .Where(t => IsCorrectionTag(t, "Title in TOC") &&
                    (MatchesCorrectionTitle(t, link.GanjoorTitle) ||
                     MatchesCorrectionTitle(t, ganjoorTag.Value) ||
                     MatchesCorrectionTitle(t, ganjoorTag.ValueInEnglish)))
                .ToArray();
        }

        private static bool CorrectionTagsMatch(
            NaskbanCorrectionTagSnapshot[] expected, NaskbanCorrectionTagSnapshot[] actual)
        {
            if (expected == null || expected.Length != actual.Length ||
                expected.Any(t => t == null))
                return false;

            return actual.All(a => expected.Count(e =>
                e.Id == a.Id && e.Name == a.Name && e.Value == a.Value &&
                e.ValueInEnglish == a.ValueInEnglish &&
                e.ValueSupplement == a.ValueSupplement && e.Order == a.Order) == 1);
        }

        private static NaskbanCorrectionTagSnapshot SnapshotCorrectionTag(RTagValue tag)
        {
            return new NaskbanCorrectionTagSnapshot
            {
                Id = tag.Id,
                Name = tag.RTag.NameInEnglish,
                Value = tag.Value,
                ValueInEnglish = tag.ValueInEnglish,
                ValueSupplement = tag.ValueSupplement,
                Order = tag.Order
            };
        }
    }
}
