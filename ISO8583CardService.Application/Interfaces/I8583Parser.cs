using NetCore8583;

namespace ISO8583CardService.Application.Interfaces
{
	public interface I8583Parser
	{
		IsoMessage Parse(byte[] messageBytes);
		byte[] Serialize(IsoMessage message);
	}
}
