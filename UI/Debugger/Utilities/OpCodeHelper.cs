using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Mesen.Debugger.Controls;
using Mesen.Interop;
using Mesen.Localization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mesen.Debugger.Utilities;

public static class OpCodeHelper
{
	private static Dictionary<CpuType, CpuDocumentationData> _data = new();

	static OpCodeHelper()
	{
		InitDocumentation(CpuType.Nes, ReadDocumentationFile("NesDocumentation.json"));
	}

	public static DynamicTooltip? GetTooltip(CodeSegmentInfo seg)
	{
		if(!_data.TryGetValue(seg.Data.CpuType, out CpuDocumentationData? doc)) {
			return null;
		}

		doc.OpDesc.TryGetValue(seg.Text.ToLower(), out OpCodeDesc? desc);

		if(desc == null) {
			return null;
		}

		if(seg.Data.ByteCode.Length <= 0) {
			return null;
		}

		byte opcode = seg.Data.ByteCode[0];

		StackPanel panel = new StackPanel() { MaxWidth = 250, HorizontalAlignment = HorizontalAlignment.Left };
		panel.Children.Add(new TextBlock() { Text = desc.Name, FontSize = 14, Margin = new(0, 2), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.Bold });
		panel.Children.Add(new TextBlock() { Text = desc.Description, Margin = new(0, 3, 0, 5), TextWrapping = TextWrapping.Wrap });

		TooltipEntries items = new();
		items.AddCustomEntry("OP", panel);
		if(!string.IsNullOrEmpty(seg.Data.ByteCodeStr)) {
			items.AddEntry("Byte Code", seg.Data.ByteCodeStr);
		}
		if(doc.OpMode != null) {
			items.AddEntry("Mode", doc.OpMode[opcode]);
		}
		if(doc.OpCycleCount != null) {
			items.AddEntry("Cycle Count", doc.OpCycleCount[opcode]);
		}
		if(desc.Flags != null) {
			items.AddEntry("Affected Flags", string.Join(", ", desc.Flags));
		}

		return new DynamicTooltip() { Items = items };
	}

	private static void InitDocumentation(CpuType cpuType, DocFileFormat? doc)
	{
		if(doc == null) {
			return;
		}

		Dictionary<string, OpCodeDesc> desc = new();
		foreach(OpCodeDesc op in doc.Instructions) {
			desc[op.Op] = op;
		}

		Dictionary<int, string> mode = new();
		Dictionary<int, string> cycleCount = new();
		for(int i = 0; i < 256; i++) {
			if(doc.AddressingModes != null) {
				mode[i] = ResourceHelper.GetEnumText(doc.AddressingModes[i]);
			}

			if(doc.MinCycles != null) {
				string cycles = doc.MinCycles[i].ToString();
				if(doc.MinCycles[i] < doc.MaxCycles?[i]) {
					cycles += "-" + doc.MaxCycles[i];
				}
				cycleCount[i] = cycles;
			}
		}

		_data[cpuType] = new CpuDocumentationData(desc, doc.AddressingModes != null ? mode : null, doc.MinCycles != null ? cycleCount : null);
	}

	private static DocFileFormat? ReadDocumentationFile(string filename)
	{
		using StreamReader reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Mesen.Debugger.Documentation." + filename)!);
		return (DocFileFormat?)JsonSerializer.Deserialize(reader.ReadToEnd(), typeof(DocFileFormat), MesenCamelCaseSerializerContext.Default);
	}

	private class CpuDocumentationData
	{
		public Dictionary<string, OpCodeDesc> OpDesc { get; }
		public Dictionary<int, string>? OpMode { get; }
		public Dictionary<int, string>? OpCycleCount { get; }

		public CpuDocumentationData(Dictionary<string, OpCodeDesc> opDesc, Dictionary<int, string>? opMode, Dictionary<int, string>? opCycleCount)
		{
			OpDesc = opDesc;
			OpMode = opMode;
			OpCycleCount = opCycleCount;
		}
	}
}

public enum AddrMode
{
	//6502
	None, Acc, Imp, Imm, Rel,
	Zero, Abs, ZeroX, ZeroY,
	Ind, IndX, IndY, AbsX, AbsY,

	//65816
	AbsLng, AbsIdxXInd, AbsIdxX,
	AbsIdxY, AbsLngIdxX, AbsIndLng,
	AbsInd,
	BlkMov,
	Dir, DirIdxX, DirInd,
	DirIndLng, DirIndIdxY, DirIdxIndX,
	DirIdxY, DirIndLngIdxY,
	Imm8, Imm16, ImmX, ImmM,
	RelLng,
	Stk, StkRel, StkRelIndIdxY,

	//PCE
	AbsXInd,
	Block,
	ImZero, ImZeroX, ImAbs, ImAbsX,
	ZInd, ZeroRel,
}

public enum CpuFlag
{
	Carry,
	Decimal,
	Interrupt,
	Negative,
	Overflow,
	Zero,
	Memory,
	Index,
	Emulation,
	HalfCarry,
	DirectPage,
	Sign,
	OverflowParity,
	F3,
	F5
}

public class DocFileFormat
{
	public OpCodeDesc[] Instructions { get; set; } = Array.Empty<OpCodeDesc>();
	public AddrMode[]? AddressingModes { get; set; } = null;
	public int[]? MinCycles { get; set; }
	public int[]? MaxCycles { get; set; }
}

public class OpCodeDesc
{
	public string Op { get; set; } = "";
	public string Name { get; set; } = "";
	public string Description { get; set; } = "";
	public CpuFlag[]? Flags { get; set; }

}
