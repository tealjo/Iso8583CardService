using NetCore8583;
using Microsoft.Extensions.Hosting;
using System.Text;
using ISO8583CardService.Application.Interfaces;

namespace ISO8583CardService.Application.Services
{
	public class MessageFactoryService : IMessageFactoryService
	{
		private readonly MessageFactory<IsoMessage> _factory;
		private readonly SimpleTraceGenerator _traceGenerator = new();

		public MessageFactoryService(IHostEnvironment env)
		{
			string configPath = "../ISO8583CardService.Infrastructure/Parsing/" + "/ISO8583Config.xml"; // Path.Combine(/*env.ContentRootPath*/Directory.GetCurrentDirectory(), "../ISO8583CardService.Infrastructure/Parsing/", "ISO8583Config.xml");
			if (!File.Exists(configPath))
			{
				throw new FileNotFoundException($"Config file not found at {configPath}");
			}

			_factory = new MessageFactory<IsoMessage>
			{
				Encoding = Encoding.UTF8,
				TraceGenerator = _traceGenerator,
				AssignDate = true
			};
			configPath = @"../../../../ISO8583CardService.Infrastructure/Parsing/ISO8583Config.xml";
			_factory.SetConfigPath(configPath);
		}

		public MessageFactory<IsoMessage> Factory => _factory;

		public int NextTrace() => _traceGenerator.NextTrace();

		public int LastTrace => _traceGenerator.LastTrace;

		private class SimpleTraceGenerator : ITraceNumberGenerator
		{
			private int _current = 0;
			private readonly object _lock = new();

			public int NextTrace()
			{
				lock (_lock)
				{
					_current++;
					if (_current > 999999)
						_current = 1;
					return _current;
				}
			}

			public int LastTrace => _current;
		}
	}
}