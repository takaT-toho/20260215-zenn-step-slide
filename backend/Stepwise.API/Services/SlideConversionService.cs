using System.Buffers.Binary;
using System.Diagnostics;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;

namespace Stepwise.API.Services;

public class SlideConversionService : ISlideConversionService
{
    private readonly ILogger<SlideConversionService> _logger;

    public SlideConversionService(ILogger<SlideConversionService> logger)
    {
        _logger = logger;
    }

    public async Task<SlideConversionResult> ConvertPptxToImagesAsync(Stream pptxStream, string outputDirectory)
    {
        // Ensure output directory exists
        Directory.CreateDirectory(outputDirectory);

        // Create temp directory for processing
        var tempDir = Path.Combine(Path.GetTempPath(), $"stepwise_convert_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Save PPTX to temp file
            var pptxPath = Path.Combine(tempDir, "presentation.pptx");
            await using (var fileStream = File.Create(pptxPath))
            {
                await pptxStream.CopyToAsync(fileStream);
            }

            _logger.LogInformation("Saved PPTX to {Path}", pptxPath);

            // Extract speaker notes before conversion
            var speakerNotes = ExtractSpeakerNotes(pptxPath);

            // Convert PPTX to PDF using LibreOffice
            var pdfPath = Path.Combine(tempDir, "presentation.pdf");
            await RunLibreOfficeConvertAsync(pptxPath, tempDir, "pdf");

            // Check if PDF was created
            var generatedPdf = Directory.GetFiles(tempDir, "*.pdf").FirstOrDefault();
            if (generatedPdf == null)
            {
                throw new InvalidOperationException("Failed to convert PPTX to PDF");
            }

            _logger.LogInformation("Converted PPTX to PDF: {Path}", generatedPdf);

            // Convert PDF to PNG using pdftocairo
            await RunPdfToPngAsync(generatedPdf, tempDir);

            // Get generated PNG files and rename them
            var pngFiles = Directory.GetFiles(tempDir, "*.png")
                .OrderBy(f => f)
                .ToList();

            if (pngFiles.Count == 0)
            {
                throw new InvalidOperationException("Failed to convert PDF to PNG images");
            }

            _logger.LogInformation("Generated {Count} PNG files", pngFiles.Count);

            // Move and rename PNG files to output directory
            for (int i = 0; i < pngFiles.Count; i++)
            {
                var destPath = Path.Combine(outputDirectory, $"slide_{i + 1:D3}.png");
                File.Move(pngFiles[i], destPath, overwrite: true);
            }

            // Detect aspect ratio from first slide
            var firstSlidePath = Path.Combine(outputDirectory, "slide_001.png");
            var aspectRatio = await GetPngAspectRatioAsync(firstSlidePath);
            _logger.LogInformation("Detected slide aspect ratio: {AspectRatio}", aspectRatio);

            return new SlideConversionResult(pngFiles.Count, aspectRatio, speakerNotes);
        }
        finally
        {
            // Cleanup temp directory
            try
            {
                Directory.Delete(tempDir, recursive: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cleanup temp directory: {Path}", tempDir);
            }
        }
    }

    private async Task RunLibreOfficeConvertAsync(string inputPath, string outputDir, string format)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "soffice",
            Arguments = $"--headless --convert-to {format} --outdir \"{outputDir}\" \"{inputPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        _logger.LogInformation("Running: {Command} {Args}", psi.FileName, psi.Arguments);

        using var process = Process.Start(psi);
        if (process == null)
        {
            throw new InvalidOperationException("Failed to start LibreOffice process");
        }

        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            _logger.LogError("LibreOffice conversion failed: {StdErr}", stderr);
            throw new InvalidOperationException($"LibreOffice conversion failed: {stderr}");
        }

        _logger.LogInformation("LibreOffice output: {StdOut}", stdout);
    }

    private async Task RunPdfToPngAsync(string pdfPath, string outputDir)
    {
        // pdftocairo outputs files like: output-1.png, output-2.png, etc.
        var outputPrefix = Path.Combine(outputDir, "slide");
        var psi = new ProcessStartInfo
        {
            FileName = "pdftocairo",
            Arguments = $"-png -r 150 \"{pdfPath}\" \"{outputPrefix}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        _logger.LogInformation("Running: {Command} {Args}", psi.FileName, psi.Arguments);

        using var process = Process.Start(psi);
        if (process == null)
        {
            throw new InvalidOperationException("Failed to start pdftocairo process");
        }

        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            _logger.LogError("pdftocairo conversion failed: {StdErr}", stderr);
            throw new InvalidOperationException($"pdftocairo conversion failed: {stderr}");
        }

        _logger.LogInformation("pdftocairo output: {StdOut}", stdout);
    }

    private Dictionary<int, string>? ExtractSpeakerNotes(string pptxPath)
    {
        try
        {
            using var doc = PresentationDocument.Open(pptxPath, false);
            var presentationPart = doc.PresentationPart;
            if (presentationPart?.Presentation?.SlideIdList == null)
                return null;

            var notes = new Dictionary<int, string>();
            var slideIds = presentationPart.Presentation.SlideIdList.Elements<SlideId>().ToList();

            for (int i = 0; i < slideIds.Count; i++)
            {
                var slideId = slideIds[i];
                var slidePart = (SlidePart)presentationPart.GetPartById(slideId.RelationshipId!);
                var notesSlidePart = slidePart.NotesSlidePart;

                if (notesSlidePart?.NotesSlide?.CommonSlideData?.ShapeTree == null)
                    continue;

                var bodyShape = notesSlidePart.NotesSlide.CommonSlideData.ShapeTree
                    .Elements<Shape>()
                    .FirstOrDefault(s =>
                        s.NonVisualShapeProperties?.ApplicationNonVisualDrawingProperties?
                            .PlaceholderShape?.Type?.Value == PlaceholderValues.Body);

                if (bodyShape?.TextBody == null)
                    continue;

                var paragraphs = bodyShape.TextBody
                    .Elements<DocumentFormat.OpenXml.Drawing.Paragraph>()
                    .Select(p => p.InnerText)
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList();

                if (paragraphs.Count > 0)
                {
                    notes[i + 1] = string.Join("\n", paragraphs);
                }
            }

            if (notes.Count == 0)
                return null;

            _logger.LogInformation("Extracted speaker notes from {Count} slides", notes.Count);
            return notes;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to extract speaker notes from {Path}", pptxPath);
            return null;
        }
    }

    /// <summary>
    /// Reads PNG file header to extract width and height, returns aspect ratio (width/height).
    /// PNG IHDR chunk: 8-byte signature + 4-byte length + 4-byte "IHDR" + 4-byte width + 4-byte height
    /// </summary>
    private async Task<float> GetPngAspectRatioAsync(string pngPath)
    {
        try
        {
            var buffer = new byte[24];
            await using var fs = File.OpenRead(pngPath);
            var bytesRead = await fs.ReadAsync(buffer, 0, 24);

            if (bytesRead < 24)
            {
                _logger.LogWarning("PNG file too small to read header: {Path}", pngPath);
                return 16f / 9f; // Default to 16:9
            }

            // Validate PNG signature
            if (buffer[0] != 0x89 || buffer[1] != 0x50 || buffer[2] != 0x4E || buffer[3] != 0x47)
            {
                _logger.LogWarning("Invalid PNG signature: {Path}", pngPath);
                return 16f / 9f;
            }

            // Read width and height from IHDR chunk (big-endian)
            var width = BinaryPrimitives.ReadUInt32BigEndian(buffer.AsSpan(16, 4));
            var height = BinaryPrimitives.ReadUInt32BigEndian(buffer.AsSpan(20, 4));

            if (height == 0)
            {
                _logger.LogWarning("PNG height is zero: {Path}", pngPath);
                return 16f / 9f;
            }

            var aspectRatio = (float)width / height;
            _logger.LogInformation("PNG dimensions: {Width}x{Height}, aspect ratio: {AspectRatio}", width, height, aspectRatio);

            return aspectRatio;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read PNG dimensions: {Path}", pngPath);
            return 16f / 9f; // Default to 16:9
        }
    }
}
