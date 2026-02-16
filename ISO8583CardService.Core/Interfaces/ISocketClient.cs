namespace ISO8583CardService.Core.Interfaces
{
	public interface ISocketClient : IDisposable
	{
		/// <summary>
		/// Sends ISO8583 message and receives response
		/// </summary>
		Task<byte[]> SendAndReceiveAsync(byte[] messageBytes, CancellationToken cancellationToken = default);

		/// <summary>
		/// Checks if connection is alive
		/// </summary>
		Task<bool> IsConnectedAsync();

		/// <summary>
		/// Reconnects to the server
		/// </summary>
		Task ReconnectAsync();
	}
}
