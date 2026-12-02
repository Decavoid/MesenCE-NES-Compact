using System;

namespace Mesen.Interop
{
	public static class ConsoleTypeExtensions
	{
		public static CpuType GetMainCpuType(this ConsoleType type)
		{
			return type switch {
				ConsoleType.Nes => CpuType.Nes,
				_ => throw new Exception("Invalid type")
			};
		}

		public static bool SupportsCheats(this ConsoleType type)
		{
			return type == ConsoleType.Nes;
		}
	}
}
