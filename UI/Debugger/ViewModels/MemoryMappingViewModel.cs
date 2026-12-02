using Avalonia.Controls;
using Avalonia.Media;
using Mesen.Debugger.Controls;
using Mesen.Interop;
using Mesen.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;

namespace Mesen.Debugger.ViewModels
{
	public partial class MemoryMappingViewModel : ViewModelBase
	{
		[ObservableProperty] public partial List<MemoryMappingBlock> CpuMappings { get; private set; } = new();
		[ObservableProperty] public partial List<MemoryMappingBlock>? PpuMappings { get; private set; } = null;
		public MemoryType CpuMemType { get; }
		public MemoryType PpuMemType { get; }

		[Obsolete("For designer only")]
		public MemoryMappingViewModel() : this(CpuType.Nes) { }

		public MemoryMappingViewModel(CpuType cpuType)
		{
			CpuMemType = cpuType.ToMemoryType();
			PpuMemType = cpuType.GetVramMemoryType();

			if(Design.IsDesignMode) {
				return;
			}

			Refresh();
		}

		public void Refresh()
		{
			try {
				NesCartridgeState state = DebugApi.GetConsoleState<NesState>(ConsoleType.Nes).Cartridge;
				CpuMappings = UpdateMappings(CpuMappings, GetNesCpuMappings(state));
				PpuMappings = UpdateMappings(PpuMappings, GetNesPpuMappings(state));
			} catch { }
		}

		private List<MemoryMappingBlock> UpdateMappings(List<MemoryMappingBlock>? oldMappings, List<MemoryMappingBlock> newMappings)
		{
			//Only update the mappings if the new mappings are not the same as the old ones (for performance)
			if(oldMappings?.Count != newMappings.Count) {
				return newMappings;
			}

			for(int i = 0; i < oldMappings.Count; i++) {
				if(oldMappings[i] != newMappings[i]) {
					return newMappings;
				}
			}

			return oldMappings;
		}

		private List<MemoryMappingBlock> GetNesCpuMappings(NesCartridgeState state)
		{
			Dictionary<NesPrgMemoryType, Color> mainColors = new() {
				{ NesPrgMemoryType.WorkRam, Color.FromRgb(0xCD, 0xDC, 0xFA) },
				{ NesPrgMemoryType.SaveRam, Color.FromRgb(0xFA, 0xDC, 0xCD) },
				{ NesPrgMemoryType.PrgRom, Color.FromRgb(0xC4, 0xE7, 0xD4) },
				{ NesPrgMemoryType.MapperRam, Color.FromRgb(0xFF, 0xEB, 0x6F) }
			};

			Dictionary<NesPrgMemoryType, Color> altColors = new() {
				{ NesPrgMemoryType.WorkRam, Color.FromRgb(0xBD, 0xCC, 0xEA) },
				{ NesPrgMemoryType.SaveRam, Color.FromRgb(0xEA, 0xCC, 0xBD) },
				{ NesPrgMemoryType.PrgRom, Color.FromRgb(0xA4, 0xD7, 0xB4) },
				{ NesPrgMemoryType.MapperRam, Color.FromRgb(0xEF, 0xDB, 0x5F) }
			};

			Dictionary<NesPrgMemoryType, string> blockNames = new() {
				{ NesPrgMemoryType.WorkRam, "WRAM" },
				{ NesPrgMemoryType.SaveRam, "SRAM" },
				{ NesPrgMemoryType.MapperRam, "EXRAM" },
				{ NesPrgMemoryType.PrgRom, "" }
			};

			Dictionary<NesMemoryAccessType, string> accessNotes = new() {
				{ NesMemoryAccessType.Unspecified, "OB" },
				{ NesMemoryAccessType.NoAccess, "OB" },
				{ NesMemoryAccessType.Read, "R" },
				{ NesMemoryAccessType.Write, "W" },
				{ NesMemoryAccessType.ReadWrite, "RW" },
			};

			List<MemoryMappingBlock> mappings = new();

			mappings.Add(new MemoryMappingBlock() { Name = "Internal RAM", Length = 0x2000, Color = Color.FromRgb(222, 222, 222) });
			mappings.Add(new MemoryMappingBlock() { Name = "Registers", Length = 0x2020, Color = Color.FromRgb(222, 222, 222) });

			NesPrgMemoryType? memoryType = null;
			NesMemoryAccessType accessType = NesMemoryAccessType.Unspecified;
			int currentSize = -0x20;

			void addBlock(int i)
			{
				int startIndex = i - (currentSize / 0x100);

				if(memoryType.HasValue) {
					Color color = mainColors[memoryType.Value];

					if(mappings[^1].Color == color) {
						//Use alternative color if the previous color is identical
						color = altColors[memoryType.Value];
					}

					int page = memoryType.Value switch {
						NesPrgMemoryType.WorkRam => (int)(state.PrgMemoryOffset[startIndex] / state.WorkRamPageSize),
						NesPrgMemoryType.SaveRam => (int)(state.PrgMemoryOffset[startIndex] / state.SaveRamPageSize),
						NesPrgMemoryType.PrgRom => (int)(state.PrgMemoryOffset[startIndex] / state.PrgPageSize),
						_ => -1
					};

					mappings.Add(new MemoryMappingBlock() { Length = currentSize, Name = blockNames[memoryType.Value], Page = page, Note = accessNotes[accessType], Color = color });
				} else {
					mappings.Add(new MemoryMappingBlock() { Length = currentSize, Name = "N/A", Note = accessNotes[accessType], Color = Color.FromRgb(222, 222, 222) });
				}
				currentSize = 0;
			}

			for(int i = 0x40; i < 0x100; i++) {
				if(state.PrgMemoryAccess[i] != NesMemoryAccessType.NoAccess) {
					bool forceNewBlock = (
						(memoryType == NesPrgMemoryType.PrgRom && state.PrgMemoryOffset[i] % state.PrgPageSize == 0) ||
						(memoryType == NesPrgMemoryType.WorkRam && state.PrgMemoryOffset[i] % state.WorkRamPageSize == 0) ||
						(memoryType == NesPrgMemoryType.SaveRam && state.PrgMemoryOffset[i] % state.SaveRamPageSize == 0)
					);

					if(forceNewBlock || memoryType != state.PrgMemoryType[i] || state.PrgMemoryOffset[i] - state.PrgMemoryOffset[i - 1] != 0x100) {
						addBlock(i);
					}

					memoryType = state.PrgMemoryType[i];
					accessType = state.PrgMemoryAccess[i];
				} else {
					if(memoryType != null) {
						addBlock(i);
					}
					memoryType = null;
					accessType = NesMemoryAccessType.Unspecified;
				}
				currentSize += 0x100;
			}
			addBlock(0x100);

			return mappings;
		}

		private List<MemoryMappingBlock> GetNesPpuMappings(NesCartridgeState state)
		{
			List<MemoryMappingBlock> mappings = new();

			Dictionary<NesChrMemoryType, Color> mainColors = new() {
				{ NesChrMemoryType.NametableRam, Color.FromRgb(0xF4, 0xC7, 0xD4) },
				{ NesChrMemoryType.ChrRom, Color.FromRgb(0xC4, 0xE7, 0xD4) },
				{ NesChrMemoryType.ChrRam, Color.FromRgb(0xC4, 0xE0, 0xF4) },
				{ NesChrMemoryType.MapperRam, Color.FromRgb(0xFF, 0xEB, 0x6F) }
			};

			Dictionary<NesChrMemoryType, Color> altColors = new() {
				{ NesChrMemoryType.NametableRam, Color.FromRgb(0xD4, 0xA7, 0xB4) },
				{ NesChrMemoryType.ChrRom, Color.FromRgb(0xA4, 0xD7, 0xB4) },
				{ NesChrMemoryType.ChrRam, Color.FromRgb(0xB4, 0xD0, 0xE4) },
				{ NesChrMemoryType.MapperRam, Color.FromRgb(0xEF, 0xDB, 0x5F) }
			};

			Dictionary<NesMemoryAccessType, string> accessNotes = new() {
				{ NesMemoryAccessType.Unspecified, "OB" },
				{ NesMemoryAccessType.NoAccess, "OB" },
				{ NesMemoryAccessType.Read, "R" },
				{ NesMemoryAccessType.Write, "W" },
				{ NesMemoryAccessType.ReadWrite, "RW" },
			};

			NesChrMemoryType? memoryType = null;
			NesMemoryAccessType accessType = NesMemoryAccessType.Unspecified;
			int currentSize = 0;

			void addBlock(int i)
			{
				int startIndex = i - (currentSize / 0x100);

				if(memoryType.HasValue) {
					Color color = mainColors[memoryType.Value];

					if(mappings[^1].Color == color) {
						//Use alternative color if the previous color is identical
						color = altColors[memoryType.Value];
					}

					int page = memoryType.Value switch {
						NesChrMemoryType.NametableRam => (int)(state.ChrMemoryOffset[startIndex] / 0x400),
						NesChrMemoryType.ChrRom => (int)(state.ChrMemoryOffset[startIndex] / state.ChrPageSize),
						NesChrMemoryType.ChrRam => (int)(state.ChrMemoryOffset[startIndex] / state.ChrRamPageSize),
						_ => -1
					};

					string name = "";
					if(memoryType == NesChrMemoryType.NametableRam) {
						name = "NT" + page.ToString();
						page = -1;
					} else if(memoryType == NesChrMemoryType.MapperRam) {
						name = "EXRAM";
					}

					mappings.Add(new MemoryMappingBlock() { Length = currentSize, Name = name, Page = page, Note = accessNotes[accessType], Color = color });
				} else {
					mappings.Add(new MemoryMappingBlock() { Length = currentSize, Name = "N/A", Note = accessNotes[accessType], Color = Color.FromRgb(222, 222, 222) });
				}
				currentSize = 0;
			}

			for(int i = 0x00; i < 0x30; i++) {
				if(state.ChrMemoryAccess[i] != NesMemoryAccessType.NoAccess) {
					bool forceNewBlock = (
						(memoryType == NesChrMemoryType.NametableRam && state.ChrMemoryOffset[i] % 0x400 == 0) ||
						(memoryType == NesChrMemoryType.ChrRom && state.ChrMemoryOffset[i] % state.ChrPageSize == 0) ||
						(memoryType == NesChrMemoryType.ChrRam && state.ChrMemoryOffset[i] % state.ChrRamPageSize == 0)
					);

					if(forceNewBlock || memoryType != state.ChrMemoryType[i] || state.ChrMemoryOffset[i] - state.ChrMemoryOffset[i - 1] != 0x100) {
						addBlock(i);
					}

					memoryType = state.ChrMemoryType[i];
					accessType = state.ChrMemoryAccess[i];
				} else {
					if(memoryType != null) {
						addBlock(i);
					}
					memoryType = null;
					accessType = NesMemoryAccessType.Unspecified;
				}
				currentSize += 0x100;
			}
			addBlock(0x30);

			return mappings;
		}
	}
}
