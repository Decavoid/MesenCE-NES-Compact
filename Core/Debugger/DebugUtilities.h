#pragma once
#include "pch.h"
#include "Debugger/DebugTypes.h"
#include "Shared/MemoryType.h"
#include "Utilities/HexUtilities.h"

class DebugUtilities
{
public:
	static constexpr MemoryType GetCpuMemoryType(CpuType type)
	{
		return type == CpuType::Nes ? MemoryType::NesMemory : MemoryType::None;
	}

	static constexpr bool IsRelativeMemory(MemoryType type)
	{
		return type == MemoryType::NesMemory || type == MemoryType::NesPpuMemory;
	}

	static constexpr bool IsNesMemory(MemoryType type)
	{
		return IsRelativeMemory(type) || (type >= MemoryType::NesPrgRom && type <= MemoryType::NesChrRom);
	}

	static constexpr bool IsPpuMemory(MemoryType type)
	{
		switch(type) {
			case MemoryType::NesChrRam:
			case MemoryType::NesChrRom:
			case MemoryType::NesSpriteRam:
			case MemoryType::NesPaletteRam:
			case MemoryType::NesNametableRam:
			case MemoryType::NesSecondarySpriteRam:
			case MemoryType::NesPpuMemory:
				return true;
			default:
				return false;
		}
	}

	static constexpr bool IsCartRom(MemoryType type)
	{
		return type == MemoryType::NesPrgRom || type == MemoryType::NesChrRom;
	}

	static constexpr bool IsVolatileRam(MemoryType type)
	{
		return IsNesMemory(type) && !IsCartRom(type) && type != MemoryType::NesSaveRam;
	}

	static constexpr CpuType GetLastCpuType()
	{
		return (CpuType)(CpuTypeUtilities::GetCpuTypeCount() - 1);
	}

	static string AddressToHex(CpuType cpuType, int32_t address)
	{
		return HexUtilities::ToHex((uint16_t)address);
	}

	static constexpr int GetMemoryTypeCount()
	{
		return (int)MemoryType::None + 1;
	}
};
