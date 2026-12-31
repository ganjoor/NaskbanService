using System.Collections.Generic;

namespace RMuseum.Models.PDFLibrary.ViewModels
{
    /// <summary>
    /// Import previously generated page OCR from an external tool.
    /// Expected values bind the request to the previewed book and page state.
    /// </summary>
    public sealed class PDFOcrImportViewModel
    {
        public int ExpectedPageCount { get; set; }
        public string ExpectedPdfUrl { get; set; }
        public bool AllowOverwriteAIRevised { get; set; }
        public List<PDFOcrImportPage> Pages { get; set; }
    }

    public sealed class PDFOcrImportPage
    {
        public int Id { get; set; }
        public int PageNumber { get; set; }
        public string ExpectedTextHash { get; set; }
        public bool ExpectedOCRed { get; set; }
        public bool ExpectedAIRevised { get; set; }
        public string PageText { get; set; }
    }

    public sealed class PDFOcrImportResult
    {
        public int BookId { get; set; }
        public int Imported { get; set; }
        public int Unchanged { get; set; }
        public int OCRedPages { get; set; }
        public int AIRevisedPages { get; set; }
        public int PageCount { get; set; }
    }
}
