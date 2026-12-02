using System;
using System.Collections.Generic;

namespace Mesen.Interop;

public static class FirmwareTypeExtensions
{
	public static FirmwareFiles GetFirmwareInfo(this FirmwareType type)
	{
		switch(type) {
			case FirmwareType.FDS:
				return new("disksys.rom", "FdsBios.bin") {
					new(0x2000,
						"99C18490ED9002D9C6D999B9D8D15BE5C051BDFA7CC7E73318053C9A994B0178",
						"A0A9D57CBACE21BF9C85C2B85E86656317F0768D7772ACC90C7411AB1DBFF2BF"
					)
				};

			case FirmwareType.StudyBox: return new("StudyBox.bin") { new(0x40000, "365F84C86F7F7C3AAA2042D78494D41448E998EC5A89AC1B5FECB452951D514C") };

			case FirmwareType.Ymf288AdpcmRom: return new("ymf288_adpcm_rom.bin") { new(0x2000, "53AFD0FA9C62EDA3E2BE939E23F3ADF48A2AF8AD37BB1640261726C5D5ADEBA8") };
		}

		throw new Exception("Unsupported firmware type");
	}
}

public class FirmwareFiles : List<FirmwareFileInfo>
{
	public string[] Names;

	public FirmwareFiles(string filename) : this(new string[] { filename })
	{
	}

	public FirmwareFiles(params string[] filename)
	{
		Names = filename;
	}
}

public record FirmwareFileInfo
{
	public int Size;
	public string[] Hashes;

	public FirmwareFileInfo(int size, params string[] hashes)
	{
		Size = size;
		Hashes = hashes;
	}
}
