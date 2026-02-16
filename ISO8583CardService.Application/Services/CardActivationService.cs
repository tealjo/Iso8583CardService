using ISO8583CardService.Application.DTOs;
using ISO8583CardService.Application.Interfaces;
using ISO8583CardService.Core.Interfaces;

namespace ISO8583CardService.Application.Services
{
	public class CardActivationService
		(ISocketClient socketServer, I8583Parser parser, IMessageMappingService messageMappingService)
		: ICardActivationService
	{
		public async Task<CardActivationResponse> ActivateCard(CardActivationRequestDto activationRequestDto, CancellationToken cancellationToken)
		{
			try {
				var message = messageMappingService.MapDtoToCardActivationRequestIsoMessage(activationRequestDto);
				using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				cts.CancelAfter(TimeSpan.FromSeconds(60));

				byte[] responseBytes = await socketServer.SendAndReceiveAsync(parser.Serialize(message), cts.Token);

				return messageMappingService.MapIsoResponseBytesToCardActivationResponse(responseBytes);//	new CardActivationResponse() //{ //	ResponseCode = parsedResponse.GetField(39).ToString(), // Assuming field 39 contains the response code //	AuthorizationCode = parsedResponse.GetField(38)?.ToString(), // Assuming field 38 contains the authorization code //	MaskedCardNumber = parsedResponse.GetField(2).ToString(), // Assuming field 2 contains the masked card number //	Message = parsedResponse.GetField(39).ToString() == "00" ? "Card activated successfully" : "Card activation failed", // Simple message based on response code //	Success = parsedResponse.GetField(39).ToString() == "00", // Assuming "00" means success //};
			}
			catch (OperationCanceledException ex)
			{
				Console.WriteLine($"Card activation timed out: {ex.Message}");
				throw;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error during card activation: {ex.Message}");
				return new ()
				{
					Success = false,
					ResponseCode = "XX",
					Message = $"Card activation failed due to an error: {ex.Message}", 
					TransactionId = Guid.NewGuid().ToString(), // Generate a unique transaction ID for tracking
					Timestamp = DateTime.UtcNow
				};
			}
		}
	}
}
