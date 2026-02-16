using NetCore8583;
using System.Text;

namespace ISO8583CardService.Infrastructure.Parsing
{
	public class MessageFactoryInstance
	{
		private static MessageFactory<IsoMessage>? _instance;
		private static readonly object _lock = new();
		public static MessageFactory<IsoMessage> Instance
		{ get
			{
				if (_instance == null)
				{
					lock (_lock)
					{
						if (_instance == null)
						{
							string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ISO8583Config.xml");
							_instance = new MessageFactory<IsoMessage>() { Encoding = Encoding.UTF8, TraceGenerator = new SimpleTraceGenerator() };
							if (!File.Exists(configPath))
							{
								Console.WriteLine($"ERROR: Config file not found at {configPath}");
								Console.WriteLine("Make sure netcore8583_config.xml is in the same directory as the executable.");
								throw new FileNotFoundException($"Config file not found at {configPath}");
							}
							_instance.SetConfigPath(configPath);
							_instance.AssignDate = true;
						}
					}
				}
				return _instance;
			}
		}

		public class SimpleTraceGenerator : ITraceNumberGenerator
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
