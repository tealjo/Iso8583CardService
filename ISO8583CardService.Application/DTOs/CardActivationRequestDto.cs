using System.ComponentModel.DataAnnotations;

namespace ISO8583CardService.Application.DTOs
{
	/// <summary>
	/// Card activation request DTO
	/// </summary>
	public class CardActivationRequestDto
	{
		/// <summary>
		/// Primary Account Number (PAN)
		/// </summary>
		[Required(ErrorMessage = "Card number is required")]
		[StringLength(19, MinimumLength = 13, ErrorMessage = "Card number must be between 13 and 19 digits")]
		[RegularExpression(@"^\d+$", ErrorMessage = "Card number must contain only digits")]
		public string CardNumber { get; set; } = string.Empty;

		/// <summary>
		/// Card expiry date in MMYY format
		/// </summary>
		[Required(ErrorMessage = "Expiry date is required")]
		[RegularExpression(@"^(0[1-9]|1[0-2])\d{2}$", ErrorMessage = "Expiry date must be in MMYY format")]
		public string ExpiryDate { get; set; } = string.Empty;

		/// <summary>
		/// Card CVV/CVV2 (optional for activation)
		/// </summary>
		[StringLength(4, MinimumLength = 3, ErrorMessage = "CVV must be 3 or 4 digits")]
		[RegularExpression(@"^\d+$", ErrorMessage = "CVV must contain only digits")]
		public string? Cvv { get; set; }

		/// <summary>
		/// Customer ID associated with the card
		/// </summary>
		[Required(ErrorMessage = "Customer ID is required")]
		[StringLength(50, ErrorMessage = "Customer ID cannot exceed 50 characters")]
		public string CustomerId { get; set; } = string.Empty;

		/// <summary>
		/// Activation channel (MOBILE, WEB, BRANCH, ATM, etc.)
		/// </summary>
		[Required(ErrorMessage = "Channel is required")]
		[RegularExpression(@"^(MOBILE|WEB|BRANCH|ATM|IVR|AGENT)$",
			ErrorMessage = "Channel must be one of: MOBILE, WEB, BRANCH, ATM, IVR, AGENT")]
		public string Channel { get; set; } = string.Empty;

		/// <summary>
		/// Terminal ID (for channel context)
		/// </summary>
		[StringLength(16, ErrorMessage = "Terminal ID cannot exceed 16 characters")]
		public string? TerminalId { get; set; }

		/// <summary>
		/// Customer's mobile number for verification
		/// </summary>
		[Phone(ErrorMessage = "Invalid phone number format")]
		[StringLength(20, ErrorMessage = "Mobile number cannot exceed 20 characters")]
		public string? MobileNumber { get; set; }

		/// <summary>
		/// Additional metadata for the activation request
		/// </summary>
		public Dictionary<string, string>? Metadata { get; set; }

		/// <summary>
		/// Client request ID for idempotency
		/// </summary>
		[StringLength(50, ErrorMessage = "Request ID cannot exceed 50 characters")]
		public string? RequestId { get; set; }
	}
}
