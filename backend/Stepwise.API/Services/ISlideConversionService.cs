namespace Stepwise.API.Services;

public record SlideConversionResult(int SlideCount, float AspectRatio, Dictionary<int, string>? SpeakerNotes);

public interface ISlideConversionService
{
    /// <summary>
    /// Converts a PPTX file to PNG images.
    /// </summary>
    /// <param name="pptxStream">Stream containing the PPTX file</param>
    /// <param name="outputDirectory">Directory to save the PNG images</param>
    /// <returns>Conversion result containing slide count and aspect ratio</returns>
    Task<SlideConversionResult> ConvertPptxToImagesAsync(Stream pptxStream, string outputDirectory);
}
