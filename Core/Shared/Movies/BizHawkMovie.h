#pragma once
#include "pch.h"
#include "Shared/Movies/MesenMovie.h"

class BizHawkMovie : public MesenMovie
{
private:
	bool ApplySettings(istream& settingsData) override;

public:
	using MesenMovie::MesenMovie;

	bool Play(VirtualFile& file) override;
	vector<uint8_t> LoadBattery(string extension) override;
};