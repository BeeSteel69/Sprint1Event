using System.ComponentModel.DataAnnotations;

namespace Sprint1;
/// <summary>
/// Тайминги для фоновой службы обработки броней
/// </summary>
public class BookingProcessorOptions
{
    /// <summary>
    /// Имя секции из файла appsettings.json
    /// </summary>
    public const string SectionName = "BookingProcessor";

    /// <summary>
    /// Пауза между проверками статуов броней
    /// </summary>
    [Range(1, 3600)]
    public int PollingIntervalSeconds { get; set; } = 5;

    /// <summary>
    /// Имитация вызова внешней системы
    /// </summary>
    [Range(0, 3600)]
    public int ProcessingDelaySeconds { get; set; } = 2;
    /// <summary>
    /// Максимальный лимит параллелизма
    /// </summary>
    [Range(1, 100)]
    public int MaxDegreeOfParallelism { get; set; } = 10;
}