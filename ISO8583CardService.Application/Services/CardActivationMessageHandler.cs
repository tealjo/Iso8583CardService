using ISO8583CardService.Application.Interfaces;
using ISO8583CardService.Core.Interfaces;
using NetCore8583;
using NetCore8583.Util;
using System.Security.Cryptography;
using System.Text.Json;

namespace ISO8583CardService.Application.Services
{
	public class CardActivationMessageHandler(IMessageFactoryService messageFactory) : IInboundMessageHandler
	{
		public Task<byte[]> HandleAsync(byte[] request, CancellationToken cancellationToken = default)
		{
			//string fullMessage = System.Text.Encoding.ASCII.GetString(request);
			string messageType = System.Text.Encoding.ASCII.GetString(request)[..4];
			if (messageType == "0100")
			{
				return HandleCardActivationRequestAsync(request, cancellationToken);
			}
			else if (messageType == "0200")
			{
				return HandleCardPinChangeRequestAsync(request, cancellationToken);
			}
			else
			{
				// Unsupported message type - return an error response
				IsoMessage errorResponse = messageFactory.Factory.NewMessage(0x0110);
				errorResponse.SetValue(39, "05", IsoType.ALPHA, 2); // Response code for "Do not honor"
				return Task.FromResult(errorResponse.WriteData().ToUint8());
			}
		}

		private Task<byte[]> HandleCardActivationRequestAsync(byte[] request, CancellationToken cancellationToken = default)
		{
			try
			{
				IsoMessage isoMessage = messageFactory.Factory.ParseMessage(request.ToInt8(), messageFactory.Factory.GetIsoHeader(0x0100).Length);
				// Get relevant fields from the message
				bool verified = VerifyCardActivationRequest(isoMessage);
				if (!verified)
				{
					// If verification fails, return a response with an appropriate error code
					IsoMessage errorResponse = messageFactory.Factory.NewMessage(0x0110);
					errorResponse.SetValue(39, "14", IsoType.ALPHA, 2); // Response code for invalid card number
					return Task.FromResult(errorResponse.WriteData().ToUint8());
				}

				// simulate processing and create a response message
				IsoMessage responseMessage = messageFactory.Factory.NewMessage(0x0110);
				responseMessage.SetValue(2, MaskCardNumber(isoMessage.GetField(2).ToString()), IsoType.LLVAR, 0); // Echo back the card number (or masked version)
				responseMessage.SetValue(3, isoMessage.GetField(3).ToString(), IsoType.NUMERIC, 6); // Echo back the processing code
				responseMessage.SetValue(38, "123456", IsoType.ALPHA, 6); // Authorization code (example)
				responseMessage.SetValue(39, "00", IsoType.ALPHA, 2); // Response code (00 for success)
				responseMessage.SetValue(41, isoMessage.GetField(41).ToString(), IsoType.ALPHA, 8); // Echo back the terminal ID
				responseMessage.SetValue(48, $"ACTIVATION_RESPONSE|CUSTOMER_ID:{isoMessage.GetField(48).ToString().Split('|')[1].Split(':')[1]}|CHANNEL:{isoMessage.GetField(48).ToString().Split('|')[2].Split(':')[1]}", IsoType.LLLVAR, 0);

				return Task.FromResult(responseMessage.WriteData().ToUint8());
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error handling card activation message: {ex.Message}");
				IsoMessage errorResponse = messageFactory.Factory.NewMessage(0x0110);
				errorResponse.SetValue(39, "96", IsoType.ALPHA, 2); // Response code for system malfunction
				return Task.FromResult(errorResponse.WriteData().ToUint8());
			}
		}

		private Task<byte[]> HandleCardPinChangeRequestAsync(byte[] request, CancellationToken cancellationToken = default)
		{
			try {
				var messageLength = messageFactory.Factory.GetIsoHeader(0x0200).Length;
				var isoMessage = messageFactory.Factory.ParseMessage(request.ToInt8(), 0); // messageLength);
				Console.WriteLine($"ISO Message to print {isoMessage.GetField(52)}");
				string encryptedPinBlock = isoMessage.GetField(52).ToString(); // Assuming field 52 contains the encrypted PIN block
				string pan = isoMessage.GetField(2).ToString();
				var zpk = Convert.FromHexString("0123456789ABCDEFFEDCBA9876543210");
				var decryptedPinBlock = DecryptPinBlock(encryptedPinBlock, zpk);
				string pin = ExtractPin(decryptedPinBlock, pan);
				var responseMessage = messageFactory.Factory.NewMessage(0x0210);
				responseMessage.SetValue(39, "00", IsoType.ALPHA, 2); // Response code for success
				responseMessage.SetValue(48, $"PIN_CHANGE_SUCCESS|PAN:{MaskCardNumber(pan)}", IsoType.LLLVAR, 0);
				return Task.FromResult(responseMessage.WriteData().ToUint8());
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error handling card PIN change message: {ex.Message}");
				IsoMessage errorResponse = messageFactory.Factory.NewMessage(0x0210);
				errorResponse.SetValue(39, "96", IsoType.ALPHA, 2);
				return Task.FromResult(errorResponse.WriteData().ToUint8());
			}
		}

		private static bool validatePin(string pin)
		{
			if (pin.Length == 4)
				return false;
			return pin.All(char.IsDigit); // PIN must be numeric
		}

		private static byte[] DecryptPinBlock(string encryptedPinBlock, byte[] zpk)
		{
			using var tdes = TripleDES.Create();
			tdes.Key = zpk;
			tdes.Mode = CipherMode.ECB;
			tdes.Padding = PaddingMode.None;

			var decryptor = tdes.CreateDecryptor();
			return decryptor.TransformFinalBlock(Convert.FromHexString(encryptedPinBlock), 0, encryptedPinBlock.Length / 2);
		}

		private static string ExtractPin(byte[] decryptedPinBlock, string pan)
		{
			string pinBlockHex = Convert.ToHexString(decryptedPinBlock);

			string pan12 = pan.Substring(pan.Length - 13, 12);
			string panBlock = "0000" + pan12;

			var xorResult = XorHex(pinBlockHex, panBlock);

			int pinLength = int.Parse(xorResult.Substring(1, 1));
			return xorResult.Substring(2, pinLength);
		}

		private static string XorHex(string hex1, string hex2)
		{
			byte[] bytes1 = Convert.FromHexString(hex1);
			byte[] bytes2 = Convert.FromHexString(hex2);
			byte[] result = new byte[bytes1.Length];
			for (int i = 0; i < bytes1.Length; i++)
			{
				result[i] = (byte)(bytes1[i] ^ bytes2[i]);
			}
			return Convert.ToHexString(result);
		}

		private static bool VerifyCardActivationRequest(IsoMessage message)
		{
			if (!message.HasField(2) || !message.HasField(3) || !message.HasField(41))
				return false; // Missing required fields
			string cardNumber = message.GetField(2).ToString();
			string processingCode = message.GetField(3).ToString();
			string terminalId = message.GetField(41).ToString();
			if (string.IsNullOrWhiteSpace(cardNumber) || string.IsNullOrWhiteSpace(processingCode) || string.IsNullOrWhiteSpace(terminalId))
				return false; // Invalid field values
			return true; // All checks passed
		}

		private static string MaskCardNumber(string cardNumber)
		{
			if (cardNumber.Length <= 4)
				return cardNumber;
			string masked = string.Concat(new string('*', cardNumber.Length - 4), cardNumber.AsSpan(cardNumber.Length - 4));

			return masked;
		}
	}
}
