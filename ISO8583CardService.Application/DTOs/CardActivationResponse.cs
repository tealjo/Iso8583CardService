namespace ISO8583CardService.Application.DTOs
{
	/// <summary>
	/// Card activation response DTO
	/// </summary>
	public class CardActivationResponse
	{
		/// <summary>
		/// Indicates if the activation was successful
		/// </summary>
		public bool Success { get; set; }

		/// <summary>
		/// ISO8583 response code (e.g., "00" for approved)
		/// </summary>
		public string ResponseCode { get; set; } = string.Empty;

		/// <summary>
		/// Human-readable response message
		/// </summary>
		public string Message { get; set; } = string.Empty;

		/// <summary>
		/// Unique transaction identifier
		/// </summary>
		public string TransactionId { get; set; } = string.Empty;

		/// <summary>
		/// Authorization code (if applicable)
		/// </summary>
		public string? AuthorizationCode { get; set; }

		/// <summary>
		/// Masked card number (e.g., "4532****9012")
		/// </summary>
		public string MaskedCardNumber { get; set; } = string.Empty;

		/// <summary>
		/// Timestamp of the activation
		/// </summary>
		public DateTime Timestamp { get; set; }

		/// <summary>
		/// Additional response data
		/// </summary>
		public Dictionary<string, string>? AdditionalData { get; set; }
	}
}
