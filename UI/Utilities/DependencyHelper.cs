using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Mesen.Utilities;

class DependencyHelper
{
	public static void ExtractNativeDependencies(string dest)
	{
		using(Stream? depStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mesen.Dependencies.zip")) {
			if(depStream == null) {
				throw new Exception("Missing dependencies.zip");
			}

#if DEBUG
			try {
				//In builds done via VS (without the "OptimizeUi" flag), the core is not embedded in the .exe (to improve build performance)
				//Copy it directly from the bin folder to the home folder
				string[] extensions = new string[] { ".dll", ".so", "dylib" };
				foreach(string ext in extensions) {
					string src = Path.Join(Program.OriginalFolder, "MesenCore" + ext);
					if(File.Exists(src)) {
						File.Copy(src, Path.Join(dest, "MesenCore" + ext), true);
					}
				}
			} catch { }
#endif

			using ZipArchive zip = new(depStream);
			foreach(ZipArchiveEntry entry in zip.Entries) {
				try {
					if(entry.FullName.StartsWith("Internal")) {
						continue;
					}

					string path = Path.Combine(dest, entry.FullName);
					entry.ExternalAttributes = 0;
					if(File.Exists(path)) {
						if(Path.GetExtension(path)?.ToLower() == ".bin") {
							//Don't overwrite BS-X bin files if they already exist on the disk
							continue;
						}

						FileInfo fileInfo = new(path);
						if(fileInfo.LastWriteTime != entry.LastWriteTime || fileInfo.Length != ExpandedLength(entry)) {
							ExtractEntry(entry, path);
						}
					} else {
						string? folderName = Path.GetDirectoryName(path);
						if(folderName != null && !Directory.Exists(folderName)) {
							//Create any missing directory (e.g Satellaview)
							Directory.CreateDirectory(folderName);
						}
						ExtractEntry(entry, path);
					}
				} catch {

				}
			}
		}
	}

	private static bool IsBrotli(ZipArchiveEntry entry) => entry.Comment.StartsWith("br:", StringComparison.Ordinal);

	private static long ExpandedLength(ZipArchiveEntry entry) => IsBrotli(entry)
		? long.Parse(entry.Comment.AsSpan(3), System.Globalization.CultureInfo.InvariantCulture)
		: entry.Length;

	private static Stream OpenEntry(ZipArchiveEntry entry) => IsBrotli(entry)
		? new BrotliStream(entry.Open(), CompressionMode.Decompress)
		: entry.Open();

	private static void ExtractEntry(ZipArchiveEntry entry, string path)
	{
		if(!IsBrotli(entry)) {
			entry.ExtractToFile(path, true);
			return;
		}

		string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try {
			using(Stream input = OpenEntry(entry))
			using(FileStream output = new(temporaryPath, FileMode.CreateNew)) {
				input.CopyTo(output);
			}
			File.SetLastWriteTimeUtc(temporaryPath, entry.LastWriteTime.UtcDateTime);
			File.Move(temporaryPath, path, true);
		} finally {
			File.Delete(temporaryPath);
		}
	}

	public static string? GetFileContent(string filename)
	{
		using Stream? depStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mesen.Dependencies.zip");
		if(depStream != null) {
			using ZipArchive zip = new(depStream);
			foreach(ZipArchiveEntry entry in zip.Entries) {
				if(entry.Name == filename) {
					using Stream entryStream = OpenEntry(entry);
					using StreamReader reader = new StreamReader(entryStream);
					return reader.ReadToEnd();
				}
			}
		}
		return null;
	}
}
