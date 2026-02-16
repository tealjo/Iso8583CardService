namespace ISO8583CardService.Core.Models.Domain
{
	/// <summary>
	/// Activation result model
	/// </summary>
	public class ActivationResult
	{
		public bool Success { get; set; }
		public string ResponseCode { get; set; } = string.Empty;
		public string Message { get; set; } = string.Empty;
		public string TransactionId { get; set; } = string.Empty;
		public string? AuthorizationCode { get; set; }
		public DateTime Timestamp { get; set; }
		public Dictionary<string, string>? AdditionalData { get; set; }
	}
}
