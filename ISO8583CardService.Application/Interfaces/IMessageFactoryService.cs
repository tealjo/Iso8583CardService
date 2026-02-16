using NetCore8583;

namespace ISO8583CardService.Application.Interfaces
{
	public interface IMessageFactoryService
	{
		MessageFactory<IsoMessage> Factory { get; }
		int NextTrace();
		int LastTrace { get; }
	}
}