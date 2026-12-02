using Mesen.Interop;
using Mesen.Utilities;
using System;

namespace Mesen.Config
{
	public static class KeyPresets
	{
		public static void ApplyWasdLayout(KeyMapping m, ControllerType type)
		{
			m.ClearKeys(type);

			m.A = InputApi.GetKeyCode("K");
			m.B = InputApi.GetKeyCode("J");
			m.Up = InputApi.GetKeyCode("W");
			m.Down = InputApi.GetKeyCode("S");
			m.Left = InputApi.GetKeyCode("A");
			m.Right = InputApi.GetKeyCode("D");

			if(type == ControllerType.SnesController || type == ControllerType.SnesRumbleController || type == ControllerType.SnesBlueRetroController || type == ControllerType.SnesNttDataKeypad) {
				m.X = InputApi.GetKeyCode(";");
				m.Y = InputApi.GetKeyCode("M");
				m.L = InputApi.GetKeyCode("U");
				m.R = InputApi.GetKeyCode("I");
				m.Select = InputApi.GetKeyCode("O");
				m.Start = InputApi.GetKeyCode("L");
			} else {
				m.TurboA = InputApi.GetKeyCode(";");
				m.TurboB = InputApi.GetKeyCode("M");
				m.Select = InputApi.GetKeyCode("U");
				m.Start = InputApi.GetKeyCode("I");
			}
		}

		public static void ApplyArrowLayout(KeyMapping m, ControllerType type)
		{
			m.ClearKeys(type);

			m.A = InputApi.GetKeyCode("S");
			m.B = InputApi.GetKeyCode("A");
			m.Up = InputApi.GetKeyCode("Up Arrow");
			m.Down = InputApi.GetKeyCode("Down Arrow");
			m.Left = InputApi.GetKeyCode("Left Arrow");
			m.Right = InputApi.GetKeyCode("Right Arrow");

			if(type == ControllerType.SnesController || type == ControllerType.SnesRumbleController || type == ControllerType.SnesBlueRetroController || type == ControllerType.SnesNttDataKeypad) {
				m.X = InputApi.GetKeyCode("X");
				m.Y = InputApi.GetKeyCode("Z");
				m.L = InputApi.GetKeyCode("Q");
				m.R = InputApi.GetKeyCode("W");
				m.Select = InputApi.GetKeyCode("E");
				m.Start = InputApi.GetKeyCode("D");
			} else {
				m.TurboA = InputApi.GetKeyCode("X");
				m.TurboB = InputApi.GetKeyCode("Z");
				m.Select = InputApi.GetKeyCode("Q");
				m.Start = InputApi.GetKeyCode("W");
			}
		}

		public static void ApplyXboxLayout(KeyMapping m, int player, ControllerType type, bool altLayout = false)
		{
			m.ClearKeys(type);

			string prefix = "Pad" + (player + 1).ToString() + " ";
			m.A = InputApi.GetKeyCode(prefix + (altLayout ? "A" : "B"));
			m.B = InputApi.GetKeyCode(prefix + (altLayout ? "X" : "A"));
			m.Select = InputApi.GetKeyCode(prefix + "Back");
			m.Start = InputApi.GetKeyCode(prefix + "Start");
			m.Up = InputApi.GetKeyCode(prefix + "Up");
			m.Down = InputApi.GetKeyCode(prefix + "Down");
			m.Left = InputApi.GetKeyCode(prefix + "Left");
			m.Right = InputApi.GetKeyCode(prefix + "Right");

			if(type == ControllerType.SnesController || type == ControllerType.SnesRumbleController || type == ControllerType.SnesBlueRetroController || type == ControllerType.SnesNttDataKeypad) {
				m.X = InputApi.GetKeyCode(prefix + "Y");
				m.Y = InputApi.GetKeyCode(prefix + "X");
				m.L = InputApi.GetKeyCode(prefix + "L1");
				m.R = InputApi.GetKeyCode(prefix + "R1");
			} else {
				m.TurboA = InputApi.GetKeyCode(prefix + (altLayout ? "B" : "Y"));
				m.TurboB = InputApi.GetKeyCode(prefix + (altLayout ? "Y" : "X"));
			}
		}

		public static void ApplyPs4Layout(KeyMapping m, int player, ControllerType type, bool altLayout = false)
		{
			m.ClearKeys(type);

			string prefix = "Joy" + (player + 1).ToString() + " ";
			m.A = InputApi.GetKeyCode(prefix + (altLayout ? "But2" : "But3"));
			m.B = InputApi.GetKeyCode(prefix + (altLayout ? "But1" : "But2"));
			m.Select = InputApi.GetKeyCode(prefix + "But9");
			m.Start = InputApi.GetKeyCode(prefix + "But10");
			m.Up = InputApi.GetKeyCode(prefix + "DPad Up");
			m.Down = InputApi.GetKeyCode(prefix + "DPad Down");
			m.Left = InputApi.GetKeyCode(prefix + "DPad Left");
			m.Right = InputApi.GetKeyCode(prefix + "DPad Right");
			if(type == ControllerType.SnesController || type == ControllerType.SnesRumbleController || type == ControllerType.SnesBlueRetroController || type == ControllerType.SnesNttDataKeypad) {
				m.X = InputApi.GetKeyCode(prefix + "But4");
				m.Y = InputApi.GetKeyCode(prefix + "But1");
				m.L = InputApi.GetKeyCode(prefix + "But5");
				m.R = InputApi.GetKeyCode(prefix + "But6");
			} else {
				m.TurboA = InputApi.GetKeyCode(prefix + (altLayout ? "But3" : "But4"));
				m.TurboB = InputApi.GetKeyCode(prefix + (altLayout ? "But4" : "But1"));
			}
		}
	}
}
