using ISO8583CardService.Application.Interfaces;
using NetCore8583;
using NetCore8583.Util;

namespace ISO8583CardService.Infrastructure.Parsing
{
	public class ISO8583Parser(IMessageFactoryService messageFactory) : I8583Parser
		//:IMessageParser
	{
		//private MessageFactory<IsoMessage> _messageFactory;

		//public ISO8583Parser()
		//{
		//	//_messageFactory = new MessageFactory<IsoMessage>();
		//	//_messageFactory.SetConfigPath("ISO8583Config.xml");
		//	_messageFactory = MessageFactoryInstance.Instance;
		//}

		public IsoMessage Parse(byte[] messageBytes)
		{
			int mti = GetMTI(messageBytes);
			IsoMessage isoMessage = messageFactory.Factory.NewMessage(mti);
			return isoMessage;
		}

		public byte[] Serialize(IsoMessage message)
		{
			byte[] messageBytes = message.WriteData().ToUint8();
			return messageBytes;
		}

		private static int GetMTI(byte[] messageBytes)
		{
			if (messageBytes.Length < 4)
				throw new ArgumentException("Message is too short to contain a valid MTI.");
			string mtiString = System.Text.Encoding.ASCII.GetString(messageBytes, 0, 4);
			if (!int.TryParse(mtiString, out int mti))
				throw new FormatException("MTI is not a valid integer.");
			return mti;
		}
	}
}
