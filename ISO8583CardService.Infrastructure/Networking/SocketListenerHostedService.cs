using ISO8583CardService.Core.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Sockets;

namespace ISO8583CardService.Infrastructure.Networking
{
	public class SocketListenerHostedService(ILogger<SocketListenerHostedService> logger, IInboundMessageHandler handler) : BackgroundService
	{
		private readonly int _port = 5001;
		private TcpListener? _listener;

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			IPAddress ip = GetAddress();
			_listener = new TcpListener(ip, _port);
			_listener.Start();
			logger.LogCritical("Socket listener started on {IP}:{Port}", ip, _port);

			try
			{
				while (!stoppingToken.IsCancellationRequested)
				{
					// Accept a client (cancellable)
					TcpClient client = await _listener.AcceptTcpClientAsync(stoppingToken).ConfigureAwait(false);
					_ = Task.Run(() => HandleClientAsync(client, stoppingToken), stoppingToken);
				}
			}
			catch (OperationCanceledException) { /* shutdown requested */ }
			catch (Exception ex)
			{
				logger.LogError(ex, "Listener loop failed");
			}
			finally
			{
				try { _listener.Stop(); } catch { }
			}
		}

		private async Task HandleClientAsync(TcpClient client, CancellationToken cancellationToken)
		{
			var remote = client.Client.RemoteEndPoint;
			logger.LogInformation("Client connected: {Remote}", remote);
			using var stream = client.GetStream();
			try
			{
				while (!cancellationToken.IsCancellationRequested && client.Connected)
				{
					// Read 2‑byte big-endian length prefix
					byte[] lenBuf = new byte[2];
					int got = await stream.ReadAsync(lenBuf.AsMemory(0, 2), cancellationToken).ConfigureAwait(false);
					if (got == 0) break; // remote closed
					if (got < 2)
					{
						logger.LogWarning("Incomplete length prefix from {Remote}", remote);
						break;
					}

					ushort length = (ushort)((lenBuf[0] << 8) | lenBuf[1]);
					if (length == 0)
					{
						// Empty payload - process if required or skip
						var emptyResponse = await handler.HandleAsync(Array.Empty<byte>(), cancellationToken).ConfigureAwait(false);
						await SendResponseAsync(stream, emptyResponse, cancellationToken).ConfigureAwait(false);
						continue;
					}

					byte[] buffer = new byte[length];
					int total = 0;
					while (total < length)
					{
						int read = await stream.ReadAsync(buffer.AsMemory(total, length - total), cancellationToken).ConfigureAwait(false);
						if (read == 0) throw new IOException("Connection closed while reading payload");
						total += read;
					}

					// Process message (call into your app logic here)
					byte[] response = await handler.HandleAsync(buffer, cancellationToken).ConfigureAwait(false);

					// Send framed response
					await SendResponseAsync(stream, response, cancellationToken).ConfigureAwait(false);
				}
			}
			catch (OperationCanceledException) { /* shutting down */ }
			catch (Exception ex)
			{
				logger.LogError(ex, "Error handling client {Remote}", remote);
			}
			finally
			{
				try { client.Close(); } catch { }
				logger.LogInformation("Client disconnected: {Remote}", remote);
			}
		}

		private static async Task SendResponseAsync(NetworkStream stream, byte[] response, CancellationToken cancellationToken)
		{
			ushort len = (ushort)response.Length;
			byte[] prefix = [(byte)(len >> 8), (byte)(len & 0xFF)];
			await stream.WriteAsync(prefix.AsMemory(0, 2), cancellationToken).ConfigureAwait(false);
			if (response.Length > 0)
				await stream.WriteAsync(response.AsMemory(0, response.Length), cancellationToken).ConfigureAwait(false);
			await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
		}

		private static IPAddress GetAddress()
		{
			var hostname = Dns.GetHostName();
			var host = Dns.GetHostEntry(hostname);
			var ip = host.AddressList.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
				?? host.AddressList.FirstOrDefault();
			return ip ?? IPAddress.Loopback;
		}
	}
}