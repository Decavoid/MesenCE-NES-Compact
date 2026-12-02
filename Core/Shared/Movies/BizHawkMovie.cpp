#include "pch.h"
#include "Shared/Movies/BizHawkMovie.h"
#include "Shared/Emulator.h"
#include "Shared/NotificationManager.h"
#include "Shared/MessageManager.h"
#include "Utilities/StringUtilities.h"
#include "Utilities/VirtualFile.h"
#include "Utilities/ZipReader.h"

bool BizHawkMovie::Play(VirtualFile& file)
{
	_movieFile = file;

	std::stringstream ss;
	file.ReadFile(ss);

	_reader.reset(new ZipReader());
	_reader->LoadArchive(ss);

	stringstream inputData;
	if(!_reader->GetStream("Header.txt", _settingsData)) {
		MessageManager::Log("[Movie] File not found: Header.txt");
		return false;
	}

	string platform;
	string line;
	while(std::getline(_settingsData, line)) {
		line = StringUtilities::Trim(line);
		if(StringUtilities::StartsWith(line, "Platform ")) {
			platform = line.substr(9);
			break;
		}
	}

	if(platform != "NES") {
		MessageManager::DisplayMessage("Movies", "MovieIncorrectConsole", platform);
		return false;
	}

	if(!_reader->GetStream("Input Log.txt", inputData)) {
		MessageManager::Log("[Movie] File not found: Input Log.txt");
		return false;
	}

	while(std::getline(inputData, line)) {
		line = StringUtilities::Trim(line);

		if(line.substr(0, 1) == "|") {
			_inputData.push_back(StringUtilities::Split(line.substr(1), '|'));
		}
	}

	_deviceIndex = 0;

	auto emuLock = _emu->AcquireLock(false);

	_emu->GetBatteryManager()->SetBatteryProvider(shared_from_this());
	_emu->GetNotificationManager()->RegisterNotificationListener(shared_from_this());
	_emu->PowerCycle();
	_emu->GetBatteryManager()->SetBatteryProvider(nullptr);

	_playing = !_loadFailure;
	return _playing;
}

vector<uint8_t> BizHawkMovie::LoadBattery(string extension)
{
	vector<uint8_t> batteryData;
	_reader->ExtractFile("MovieSaveRam.bin", batteryData);
	return batteryData;
}

bool BizHawkMovie::ApplySettings(istream& settingsData)
{
	return true;
}
