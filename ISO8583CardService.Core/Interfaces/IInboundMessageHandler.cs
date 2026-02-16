namespace ISO8583CardService.Core.Interfaces
{
	public interface IInboundMessageHandler
	{
		/// <summary>
		/// Process an inbound framed message (raw bytes) and return the response bytes.
		/// </summary>
		Task<byte[]> HandleAsync(byte[] request, CancellationToken cancellationToken = default);
	}
}