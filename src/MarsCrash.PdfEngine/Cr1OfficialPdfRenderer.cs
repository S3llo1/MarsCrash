using MarsCrash.Application.Abstractions;
using MarsCrash.Domain.CrashReports;
using MarsCrash.PdfEngine.PaperForm;

namespace MarsCrash.PdfEngine;

/// <summary>
/// The downloadable CR1: the printed A4 form (CR1 (1) 2020/8.3) reproduced page for page,
/// with the captured values written into its blocks. See <see cref="Cr1PaperForm"/>.
/// </summary>
public sealed class Cr1OfficialPdfRenderer : ICr1PdfRenderer
{
    public Task<byte[]> RenderCr1PdfAsync(
        CrashReport report,
        string provinceCode,
        string? stationName,
        byte[]? sketchImageBytes = null,
        bool isCertifiedCopy = false,
        byte[]? inspectedSignature = null,
        byte[]? completedSignature = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Cr1PaperForm.Render(report, provinceCode, sketchImageBytes, inspectedSignature, completedSignature, isCertifiedCopy));
    }
}
