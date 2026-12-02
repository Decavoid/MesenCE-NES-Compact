using Avalonia.Platform;
using Avalonia.Threading;
using Mesen.Interop;
using Mesen.Utilities;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace Mesen.Config
{
	class FileAssociationHelper
	{
		// Extensions previously associated with the multi-system release.
		private static readonly string[] LegacyExtensions = [
			"sfc", "smc", "swc", "fig", "bs", "spc", "gb", "gbx", "gbc", "gbs", "gba",
			"pce", "sgx", "hes", "sms", "gg", "sg", "col", "ws", "wsc", "pc2"
		];

		static private string CreateMimeType(string mimeType, string extension, string description, List<string> mimeTypes, bool addType)
		{
			string baseFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "mime", "packages");
			if(!Directory.Exists(baseFolder)) {
				Directory.CreateDirectory(baseFolder);
			}
			string filename = Path.Combine(baseFolder, mimeType + ".xml");

			if(addType) {
				FileHelper.WriteAllText(filename,
					"<?xml version=\"1.0\" encoding=\"utf-8\"?>" + Environment.NewLine +
					"<mime-info xmlns=\"http://www.freedesktop.org/standards/shared-mime-info\">" + Environment.NewLine +
					"\t<mime-type type=\"application/" + mimeType + "\">" + Environment.NewLine +
					"\t\t<glob-deleteall/>" + Environment.NewLine +
					"\t\t<glob pattern=\"*." + extension + "\"/>" + Environment.NewLine +
					"\t\t<comment>" + description + "</comment>" + Environment.NewLine +
					"\t\t<icon>MesenIcon</icon>" + Environment.NewLine +
					"\t</mime-type>" + Environment.NewLine +
					"</mime-info>" + Environment.NewLine);

				mimeTypes.Add(mimeType);
			} else if(File.Exists(filename)) {
				try {
					File.Delete(filename);
				} catch { }
			}
			return mimeType;
		}

		static public void UpdateLinuxFileAssociations()
		{
			PreferencesConfig cfg = ConfigManager.Config.Preferences;

			string baseFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
			string desktopFolder = Path.Combine(baseFolder, "applications");
			string mimeFolder = Path.Combine(baseFolder, "mime");
			string iconFolder = Path.Combine(baseFolder, "icons");
			if(!Directory.Exists(mimeFolder)) {
				Directory.CreateDirectory(mimeFolder);
			}
			if(!Directory.Exists(iconFolder)) {
				Directory.CreateDirectory(iconFolder);
			}
			if(!Directory.Exists(desktopFolder)) {
				Directory.CreateDirectory(desktopFolder);
			}

			List<string> mimeTypes = new List<string>();

			CreateMimeType("x-mesen-nes", "nes", "NES ROM", mimeTypes, cfg.AssociateNesRomFiles);
			CreateMimeType("x-mesen-fds", "fds", "FDS ROM", mimeTypes, cfg.AssociateNesRomFiles);
			CreateMimeType("x-mesen-qd", "qd", "FDS ROM (QD format)", mimeTypes, cfg.AssociateNesRomFiles);
			CreateMimeType("x-mesen-studybox", "studybox", "Studybox ROM (Famicom)", mimeTypes, cfg.AssociateNesRomFiles);
			CreateMimeType("x-mesen-unf", "unf", "NES ROM", mimeTypes, cfg.AssociateNesRomFiles);
			CreateMimeType("x-mesen-unif", "unif", "NES ROM", mimeTypes, cfg.AssociateNesRomFiles);

			CreateMimeType("x-mesen-nsf", "nsf", "Nintendo Sound File", mimeTypes, cfg.AssociateNesMusicFiles);
			CreateMimeType("x-mesen-nsfe", "nsfe", "Nintendo Sound File (extended)", mimeTypes, cfg.AssociateNesMusicFiles);

			//Icon used for shortcuts
			using(FileStream file = File.Open(Path.Combine(iconFolder, "MesenIcon.png"), FileMode.OpenOrCreate, FileAccess.Write)) {
				AssetLoader.Open(new Uri("avares://Mesen/Assets/MesenIcon.png")).CopyTo(file);
			}

			string desktopFile = Path.Combine(desktopFolder, "mesen.desktop");
			if(!File.Exists(desktopFile)) {
				CreateLinuxShortcutFile(desktopFile, mimeTypes);
			} else {
				if(File.ReadLines(desktopFile).Contains("Exec=" + Environment.ProcessPath + " %f")) {
					foreach(string ext in LegacyExtensions) {
						File.Delete(Path.Combine(mimeFolder, "packages", $"x-mesen-{ext}.xml"));
					}
				}
				UpdateLinuxShortcutFileMimeTypes(desktopFile, mimeTypes);
			}

			//Update databases
			try {
				Process.Start("update-mime-database", mimeFolder).WaitForExit();
				Process.Start("update-desktop-database", desktopFolder);
			} catch {
				try {
					EmuApi.WriteLogEntry("An error occurred while updating file associations");
				} catch { }
			}
		}

		private static void UpdateLinuxShortcutFileMimeTypes(string desktopFile, List<string> mimeTypes)
		{
			string? content = FileHelper.ReadAllText(desktopFile);

			if(content != null) {
				List<string> lines = new List<string>(content.Split(Environment.NewLine));
				bool replaced = false;
				for(int i = 0; i < lines.Count; i++) {
					if(lines[i].Trim().StartsWith("MimeType=")) {
						lines[i] = "MimeType=" + string.Join(";", mimeTypes.Select(type => "application/" + type));
						replaced = true;
					}
				}

				if(!replaced) {
					lines.Add("MimeType=" + string.Join(";", mimeTypes.Select(type => "application/" + type)));
				}

				FileHelper.WriteAllText(desktopFile, string.Join(Environment.NewLine, lines), new UTF8Encoding(false));
			}
		}

		static public void CreateLinuxShortcutFile(string filename, List<string>? mimeTypes = null)
		{
			ProcessModule? mainModule = Process.GetCurrentProcess().MainModule;
			if(mainModule == null) {
				return;
			}

			string content =
				"[Desktop Entry]" + Environment.NewLine +
				"Type=Application" + Environment.NewLine +
				"Name=Mesen" + Environment.NewLine +
				"Comment=Emulator" + Environment.NewLine +
				"Keywords=game;emulator;emu" + Environment.NewLine +
				"Categories=GNOME;GTK;Game;Emulator;" + Environment.NewLine +
				"Exec=" + mainModule.FileName + " %f" + Environment.NewLine +
				"NoDisplay=false" + Environment.NewLine +
				"StartupNotify=true" + Environment.NewLine +
				"Icon=MesenIcon" + Environment.NewLine;

			if(mimeTypes != null) {
				content += "MimeType=" + string.Join(";", mimeTypes.Select(type => "application/" + type)) + Environment.NewLine;
			}

			FileHelper.WriteAllText(filename, content, new UTF8Encoding(false));
		}

		static public void UpdateFileAssociations()
		{
			try {
				if(OperatingSystem.IsWindows()) {
					FileAssociationHelper.UpdateWindowsFileAssociations();
				} else if(OperatingSystem.IsLinux()) {
					FileAssociationHelper.UpdateLinuxFileAssociations();
				}
			} catch(Exception ex) {
				Dispatcher.UIThread.Post(() => {
					MesenMsgBox.ShowException(ex);
				});
			}
		}

		static public void UpdateWindowsFileAssociations()
		{
			if(!OperatingSystem.IsWindows() || Environment.ProcessPath is not string exePath) {
				return;
			}

			const string classes = @"HKEY_CURRENT_USER\Software\Classes\";
			const string openCommand = @"\shell\open\command";
			const string progId = "Mesen.Nes";
			bool ownsLegacyHandler = string.Equals(
				Registry.GetValue(classes + "Mesen" + openCommand, null, null) as string,
				exePath + " \"%1\"",
				StringComparison.OrdinalIgnoreCase
			);

			void SetAssociation(string extension, bool associate)
			{
				string key = classes + "." + extension;
				if(associate) {
					Registry.SetValue(key, null, progId);
				} else if(Registry.GetValue(key, null, null) is string current && (current == progId || (ownsLegacyHandler && current == "Mesen"))) {
					Registry.SetValue(key, null, "");
				}
			}

			PreferencesConfig cfg = ConfigManager.Config.Preferences;
			if(cfg.AssociateNesRomFiles || cfg.AssociateNesMusicFiles) {
				Registry.SetValue(classes + progId + openCommand, null, "\"" + exePath + "\" \"%1\"");
			}
			foreach(string ext in new[] { "nes", "fds", "qd", "unf", "unif", "studybox" }) {
				SetAssociation(ext, cfg.AssociateNesRomFiles);
			}
			SetAssociation("nsf", cfg.AssociateNesMusicFiles);
			SetAssociation("nsfe", cfg.AssociateNesMusicFiles);
			if(ownsLegacyHandler) {
				foreach(string ext in LegacyExtensions) {
					SetAssociation(ext, false);
				}
			}
		}
	}
}
