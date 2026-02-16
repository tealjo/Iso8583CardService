using ISO8583CardService.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Sockets;

namespace ISO8583CardService.Infrastructure.Networking
{
	public class SocketClient : ISocketClient
	{
		private readonly string _host;
		private readonly int _port;
		private TcpClient? _client;
		private NetworkStream? _networkStream;
		private readonly SemaphoreSlim _sendLock = new(1, 1);
		private bool _disposed;

		// IConfiguration is used to read environment/config values via config["..."]
		public SocketClient(IConfiguration config)
		{
			_host = config["Socket:Host"] ?? config["HOST"] ?? "127.0.0.1";
			if (!int.TryParse(config["Socket:Port"] ?? config["PORT"], out _port))
				_port = 5000;

			Console.WriteLine($"Initializing SocketClient targeting {_host}:{_port}");
		}

		public async Task<byte[]> SendAndReceiveAsync(byte[] messageBytes, CancellationToken cancellationToken = default)
		{
			ObjectDisposedException.ThrowIf(_disposed, nameof(SocketClient));
			await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);

			try
			{
				await EnsureConnectedAsync(cancellationToken).ConfigureAwait(false);

				if (_networkStream == null)
					throw new InvalidOperationException("Network stream is not initialized.");

				// Send message with 2-byte big-endian length prefix
				ushort length = (ushort)messageBytes.Length;
				byte[] lengthPrefix = new byte[] { (byte)(length >> 8), (byte)(length & 0xFF) };
				await _networkStream.WriteAsync(lengthPrefix.AsMemory(0, 2), cancellationToken).ConfigureAwait(false);
				if (messageBytes.Length > 0)
					await _networkStream.WriteAsync(messageBytes.AsMemory(0, messageBytes.Length), cancellationToken).ConfigureAwait(false);
				await _networkStream.FlushAsync(cancellationToken).ConfigureAwait(false);

				// Receive response (same framing: 2-byte length then payload)
				var response = await ReceiveMessageAsync(cancellationToken).ConfigureAwait(false);
				return response;
			}
			catch (Exception)
			{
				// On error, drop the client so next call will reconnect
				DisposeClient();
				throw;
			}
			finally
			{
				_sendLock.Release();
			}
		}

		public Task<bool> IsConnectedAsync()
		{
			bool connected = _client != null && _client.Connected;
			return Task.FromResult(connected);
		}

		public Task ReconnectAsync()
		{
			Console.WriteLine("Reconnecting client: closing current connection and will reconnect on next call...");
			DisposeClient();
			return Task.CompletedTask;
		}

		public void Dispose()
		{
			if (_disposed)
				return;
			DisposeClient();
			_sendLock.Dispose();
			_disposed = true;
			GC.SuppressFinalize(this);
		}

		private void DisposeClient()
		{
			try { _networkStream?.Dispose(); } catch { }
			_networkStream = null;
			try
			{
				_client?.Close();
				_client?.Dispose();
			}
			catch { }
			_client = null;
		}

		private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
		{
			if (_client != null && _client.Connected && _networkStream != null)
				return;

			DisposeClient();

			_client = new TcpClient();
			// Note: TcpClient.ConnectAsync does not accept a CancellationToken in every runtime.
			// We check cancellation before connecting and rely on caller to cancel the overall operation.
			cancellationToken.ThrowIfCancellationRequested();
			try
			{
				await _client.ConnectAsync(_host, _port).ConfigureAwait(false);
				_networkStream = _client.GetStream();
			}
			catch
			{
				DisposeClient();
				throw;
			}
		}

		private async Task<byte[]> ReceiveMessageAsync(CancellationToken cancellationToken)
		{
			if (_networkStream == null)
				throw new InvalidOperationException("Network stream is not initialized.");

			// Read 2-byte big-endian length
			byte[] lengthBuffer = new byte[2];
			int bytesRead = 0;
			while (bytesRead < 2)
			{
				int read = await _networkStream.ReadAsync(lengthBuffer.AsMemory(bytesRead, 2 - bytesRead), cancellationToken).ConfigureAwait(false);
				if (read == 0)
					throw new InvalidOperationException("Connection closed while reading length.");
				bytesRead += read;
			}

			ushort messageLength = (ushort)((lengthBuffer[0] << 8) | lengthBuffer[1]);

			if (messageLength == 0)
				return [];

			byte[] messageBuffer = new byte[messageLength];
			int totalRead = 0;
			while (totalRead < messageLength)
			{
				int read = await _networkStream.ReadAsync(messageBuffer.AsMemory(totalRead, messageLength - totalRead), cancellationToken).ConfigureAwait(false);
				if (read == 0)
					throw new InvalidOperationException("Connection closed unexpectedly.");
				totalRead += read;
			}
			return messageBuffer;
		}
	}
}