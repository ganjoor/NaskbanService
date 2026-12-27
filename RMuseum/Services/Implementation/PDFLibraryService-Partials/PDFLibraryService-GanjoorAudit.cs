using Microsoft.EntityFrameworkCore;
using RMuseum.Models.GanjoorIntegration.ViewModels;
using RSecurityBackend.Models.Generic;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace RMuseum.Services.Implementation
{
    public partial class PDFLibraryService
    {
        /// <summary>
        /// All link states for one book, including awaiting and rejected links.
        /// This method deliberately does not modify sync flags or page tags.
        /// </summary>
        public async Task<RServiceResult<NaskbanAuditLinkViewModel[]>>
            GetBookGanjoorAuditLinksAsync(int bookId)
        {
            try
            {
                if (bookId <= 0 ||
                    !await _context.PDFBooks.AsNoTracking().AnyAsync(b => b.Id == bookId))
                {
                    return new RServiceResult<NaskbanAuditLinkViewModel[]>(
                        null, "کتاب نسکبان پیدا نشد.");
                }

                var links = await _context.PDFGanjoorLinks.AsNoTracking()
                    .Where(l => l.PDFBookId == bookId)
                    .OrderBy(l => l.GanjoorPostId)
                    .ThenBy(l => l.PageNumber)
                    .ThenBy(l => l.Id)
                    .Select(l => new NaskbanAuditLinkViewModel
                    {
                        Id = l.Id,
                        BookId = l.PDFBookId,
                        PoemId = l.GanjoorPostId,
                        PoemTitle = l.GanjoorTitle,
                        PoemUrl = l.GanjoorUrl,
                        PageNumber = l.PageNumber,
                        ReviewResult = l.ReviewResult,
                        Synchronized = l.Synchronized,
                        SuggestedByMachine = l.SuggestedByMachine,
                        IsTextOriginalSource = l.IsTextOriginalSource
                    })
                    .ToArrayAsync();

                return new RServiceResult<NaskbanAuditLinkViewModel[]>(links);
            }
            catch (Exception ex)
            {
                return new RServiceResult<NaskbanAuditLinkViewModel[]>(null, ex.Message);
            }
        }
    }
}
