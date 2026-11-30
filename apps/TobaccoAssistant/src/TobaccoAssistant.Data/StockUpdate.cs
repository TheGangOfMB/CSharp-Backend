namespace TobaccoAssistant.Data;

/// <summary>Изменение ассортимента одной позиции (null — поле не трогать).</summary>
public sealed record StockUpdate(string Id, bool? InStock, int? Quantity, decimal? PurchasePrice, decimal? RetailPrice, string? Barcodes = null);
