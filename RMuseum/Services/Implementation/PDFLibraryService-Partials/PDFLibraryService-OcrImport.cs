using Microsoft.EntityFrameworkCore;
using RMuseum.Models.Artifact;
using RMuseum.Models.PDFLibrary;
using RMuseum.Models.PDFLibrary.ViewModels;
using RSecurityBackend.Models.Generic;
using System;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace RMuseum.Services.Implementation
{
    public partial class PDFLibraryService
    {
        /// <summary>
        /// Preserve the first unrevised OCR and rebuild the aggregate text
        /// once, even for a partially imported book. No schema changes.
        /// </summary>
        public async Task<RServiceResult<PDFOcrImportResult>> ImportPDFPageOcrAsync(
            int bookId, PDFOcrImportViewModel model)
        {
            try
            {
                ValidateOcrImport(bookId, model);
                var strategy = _context.Database.CreateExecutionStrategy();

                var result = await strategy.ExecuteAsync(async () =>
                {
                    await using var transaction =
                        await _context.Database.BeginTransactionAsync(
                            IsolationLevel.Serializable);
                    try
                    {
                        var book = await _context.PDFBooks
                            .SingleOrDefaultAsync(b => b.Id == bookId);

                        if (book == null || book.Status != PublishStatus.Published ||
                            book.PageCount != model.ExpectedPageCount ||
                            !string.Equals(book.ExternalPDFFileUrl,
                                model.ExpectedPdfUrl, StringComparison.Ordinal))
                        {
                            throw new InvalidOperationException(
                                "The target PDF changed after preview.");
                        }

                        var pages = await _context.PDFPages
                            .Where(p => p.PDFBookId == bookId)
                            .OrderBy(p => p.PageNumber)
                            .ToListAsync();

                        if (pages.Count != model.ExpectedPageCount ||
                            pages.Where((p, index) => p.PageNumber != index + 1).Any())
                        {
                            throw new InvalidOperationException(
                                "The target does not have the expected consecutive pages.");
                        }

                        var byId = pages.ToDictionary(p => p.Id);
                        int imported = 0;
                        int unchanged = 0;
                        var now = DateTime.Now;

                        // If a commit succeeded but the response was lost,
                        // replaying an identical request is harmless.
                        foreach (var item in model.Pages)
                        {
                            if (!byId.TryGetValue(item.Id, out var page) ||
                                page.PageNumber != item.PageNumber)
                            {
                                throw new InvalidOperationException(
                                    $"Page {item.PageNumber}: identity mismatch.");
                            }

                            if (page.OCRed && page.AIRevised &&
                                string.Equals(page.PageText, item.PageText,
                                    StringComparison.Ordinal))
                            {
                                unchanged++;
                                continue;
                            }

                            if (page.OCRed != item.ExpectedOCRed ||
                                page.AIRevised != item.ExpectedAIRevised ||
                                !string.Equals(OcrImportTextHash(page.PageText),
                                    item.ExpectedTextHash,
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidOperationException(
                                    $"Page {item.PageNumber}: changed after preview.");
                            }

                            if (page.AIRevised && !model.AllowOverwriteAIRevised)
                                throw new InvalidOperationException(
                                    $"Page {item.PageNumber}: already AI-revised.");

                            if (!page.AIRevised &&
                                !string.IsNullOrEmpty(page.PageText) &&
                                !await _context.PDFPageUnrevisedTexts
                                    .AnyAsync(t => t.PageId == page.Id))
                            {
                                _context.PDFPageUnrevisedTexts.Add(
                                    new PDFPageUnrevisedText
                                    {
                                        PageId = page.Id,
                                        PageText = page.PageText
                                    });
                            }

                            if (!page.OCRed)
                                page.OCRTime = now;

                            page.OCRed = true;
                            page.AIRevised = true;
                            page.PageText = item.PageText;
                            page.LastModified = now;
                            imported++;
                        }

                        var text = new StringBuilder();
                        foreach (var page in pages)
                        {
                            if (!string.IsNullOrEmpty(page.PageText))
                                text.AppendLine(page.PageText);
                        }

                        int ocred = pages.Count(p => p.OCRed);
                        int revised = pages.Count(p => p.AIRevised);
                        if (!book.OCRed && ocred == pages.Count)
                            book.OCRTime = now;

                        string combined = text.ToString();
                        bool allOCRed = ocred == pages.Count;
                        bool allRevised = revised == pages.Count;

                        if (imported > 0 || book.OCRed != allOCRed ||
                            book.AIRevised != allRevised ||
                            !string.Equals(book.BookText, combined,
                                StringComparison.Ordinal))
                        {
                            book.LastModified = now;
                        }

                        book.OCRed = allOCRed;
                        book.AIRevised = allRevised;
                        book.BookText = combined;

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        return new PDFOcrImportResult
                        {
                            BookId = bookId,
                            Imported = imported,
                            Unchanged = unchanged,
                            OCRedPages = ocred,
                            AIRevisedPages = revised,
                            PageCount = pages.Count
                        };
                    }
                    finally
                    {
                        _context.ChangeTracker.Clear();
                    }
                });

                return new RServiceResult<PDFOcrImportResult>(result);
            }
            catch (Exception ex)
            {
                return new RServiceResult<PDFOcrImportResult>(null, ex.Message);
            }
        }

        private static void ValidateOcrImport(
            int bookId, PDFOcrImportViewModel model)
        {
            if (bookId <= 0 || model == null ||
                model.ExpectedPageCount < 1 ||
                string.IsNullOrWhiteSpace(model.ExpectedPdfUrl) ||
                model.Pages == null || model.Pages.Count == 0 ||
                model.Pages.Count > model.ExpectedPageCount)
            {
                throw new ArgumentException("Invalid OCR import request.");
            }

            if (model.Pages.Any(p => p == null || p.Id <= 0 ||
                p.PageNumber <= 0 || p.PageNumber > model.ExpectedPageCount ||
                string.IsNullOrWhiteSpace(p.ExpectedTextHash) ||
                string.IsNullOrWhiteSpace(p.PageText)))
            {
                throw new ArgumentException("Invalid or empty OCR import page.");
            }

            if (model.Pages.Select(p => p.Id).Distinct().Count() != model.Pages.Count ||
                model.Pages.Select(p => p.PageNumber).Distinct().Count() != model.Pages.Count)
            {
                throw new ArgumentException("Duplicate OCR import pages.");
            }
        }

        private static string OcrImportTextHash(string text)
        {
            if (text == null)
                return "null";

            return Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }
    }
}
