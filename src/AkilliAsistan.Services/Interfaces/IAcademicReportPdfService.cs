namespace AkilliAsistan.Services.Interfaces;

/// <summary>
/// Öğrencinin akademik durum, devamsızlık riski, haftalık ders programı,
/// sınav ve ödev özetini profesyonel A4 PDF belgesi olarak dışa aktarır.
/// </summary>
public interface IAcademicReportPdfService
{
    Task<byte[]> GeneratePdfBytesAsync(int userId, DateTime localNow, CancellationToken cancellationToken = default);
    Task<string> ExportToFileAsync(int userId, DateTime localNow, string outputFilePath, CancellationToken cancellationToken = default);
}
