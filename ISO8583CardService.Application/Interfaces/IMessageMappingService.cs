using ISO8583CardService.Application.DTOs;
using NetCore8583;

namespace ISO8583CardService.Application.Interfaces
{
	public interface IMessageMappingService
	{
		/// <summary>
		///	Maps a CardActivationRequestDto to an ISO8583 message suitable for card activation requests. This involves setting the appropriate message type and populating the necessary fields based on the DTO properties.
		/// </summary>
		/// <param name="activationRequestDto"></param>
		/// <returns>IsoMessage</returns>

		public IsoMessage MapDtoToCardActivationRequestIsoMessage(CardActivationRequestDto activationRequestDto);

		/// <summary>
		/// Transforms response bytes to ISO8583 message then Maps to a CardActivationResponseDto. This involves parsing the response bytes to extract relevant fields such as response code, authorization code, masked card number, and constructing a CardActivationResponseDto that encapsulates the outcome of the card activation request.
		/// </summary>
		/// <param name="responseBytes"></param>
		/// <returns>CardActivationResponse</returns>
		public CardActivationResponse MapIsoResponseBytesToCardActivationResponse(byte[] responseBytes);
	}
}
