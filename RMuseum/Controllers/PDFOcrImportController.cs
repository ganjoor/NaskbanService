using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMuseum.Models.Auth.Memory;
using RMuseum.Models.PDFLibrary.ViewModels;
using RMuseum.Services;
using RSecurityBackend.Models.Auth.Memory;
using System.Threading.Tasks;

namespace RMuseum.Controllers
{
    [Produces("application/json")]
    [Route("api/pdf")]
    public sealed class PDFOcrImportController : Controller
    {
        private readonly IPDFLibraryService _service;

        public PDFOcrImportController(IPDFLibraryService service)
        {
            _service = service;
        }

        /// <summary>
        /// Atomically import verified OCR into one book. This endpoint
        /// is separate from the existing Tesseract/AI revision queue.
        /// </summary>
        [HttpPut("{bookId:int}/ocr/import")]
        [Authorize(Policy = RMuseumSecurableItem.PDFLibraryEntityShortName
            + ":" + SecurableItem.ModifyOperationShortName)]
        public async Task<IActionResult> ImportAsync(
            int bookId, [FromBody] PDFOcrImportViewModel model)
        {
            if (model == null || !ModelState.IsValid)
                return BadRequest("Invalid OCR import request.");

            var result = await _service.ImportPDFPageOcrAsync(bookId, model);

            if (!string.IsNullOrEmpty(result.ExceptionString))
                return BadRequest(result.ExceptionString);

            return Ok(result.Result);
        }
    }
}
