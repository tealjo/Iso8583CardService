using ISO8583CardService.Application.DTOs;
using ISO8583CardService.Application.Interfaces;
using NetCore8583;
using NetCore8583.Util;

namespace ISO8583CardService.Application.Services
{
	public class MessageMappingService(IMessageFactoryService messageFactory) : IMessageMappingService
	{
		public IsoMessage MapDtoToCardActivationRequestIsoMessage(CardActivationRequestDto activationRequestDto)
		{
			//var messageFactory = MessageFactoryServiceDep.Instance;
			IsoMessage activationRequestMessage = messageFactory.Factory.NewMessage(0x0100);

			activationRequestMessage.SetValue(2, activationRequestDto.CardNumber, IsoType.LLVAR, 0);  // PAN
			activationRequestMessage.SetValue(3, "980000", IsoType.NUMERIC, 6);           // Processing code        // STAN (will be auto-generated if using trace generator)
			activationRequestMessage.SetValue(41, activationRequestDto.TerminalId, IsoType.ALPHA, 8);          // Terminal ID
			activationRequestMessage.SetValue(48, $"ACTIVATION_REQUEST|CUSTOMER_ID:{activationRequestDto.CustomerId}|CHANNEL:{activationRequestDto.Channel}", IsoType.LLLVAR, 0);
			//Type = "0200", // Example message type for card activation //Fields = new Dictionary<int, string> //{ //	{ 2, activationRequestDto.CardNumber }, // PAN //	{ 3, "000000" }, // Processing code (example) //	{ 4, "000000000000" }, // Amount (example) //	{ 7, DateTime.UtcNow.ToString("MMddHHmmss") }, // Transmission date & time //	{ 11, new Random().Next(100000, 999999).ToString() }, // STAN (example) //	{ 12, DateTime.UtcNow.ToString("HHmmss") }, // Local transaction time //	{ 13, DateTime.UtcNow.ToString("MMdd") }, // Local transaction date //	{ 22, "051" }, // POS entry mode (example) //	{ 25, "00" }, // POS condition code (example) //	{ 35, $"{activationRequestDto.CardNumber}={activationRequestDto.ExpiryDate}" }, // Track 2 data //	{ 41, activationRequestDto.TerminalId ?? "TERMID12345678" }, // Terminal ID //	{ 42, activationRequestDto.CustomerId }, // Card acceptor ID code //	{ 49, "840" } // Currency code (USD example) //}

			return activationRequestMessage;
		}

		public CardActivationResponse MapIsoResponseBytesToCardActivationResponse(byte[] responseBytes)
		{
			var factory = messageFactory.Factory;
			IsoMessage isoMessage = factory.ParseMessage(responseBytes.ToInt8(), factory.GetIsoHeader(0x0110).Length);
			string[] parts = isoMessage.GetField(48).ToString().Split('|');
			var AdditionalData = parts.Select(p => p.Split()).ToDictionary(split => split[0],split => split[1]);

			return new ()
			{
				ResponseCode = isoMessage.GetField(39).ToString(), // Assuming field 39 contains the response code
				AuthorizationCode = isoMessage.GetField(38)?.ToString(), // Assuming field 38 contains the authorization code
				MaskedCardNumber = isoMessage.GetField(2).ToString(), // Assuming field 2 contains the masked card number
				Message = isoMessage.GetField(39).ToString() == "00" ? "Card activated successfully" : "Card activation failed", // Simple message based on response code
				Success = isoMessage.GetField(39).ToString() == "00", // Assuming "00" means success
				AdditionalData=AdditionalData
			};
		}
	}
}
