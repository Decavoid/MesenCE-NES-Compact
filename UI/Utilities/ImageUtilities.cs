using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;
using System.IO;

namespace Mesen.Utilities
{
	public static class ImageUtilities
	{
		private static readonly Uri _assetRoot = new($"avares://{typeof(ImageUtilities).Assembly.GetName().Name}/");

		internal static Stream OpenAsset(string source) => AssetLoader.Open(new Uri(_assetRoot, source));

		public static Image FromAsset(string source)
		{
			return new Image() { Source = BitmapFromAsset(source) };
		}

		public static Bitmap BitmapFromAsset(string source)
		{
			using Stream asset = OpenAsset(source);
			return new Bitmap(asset);
		}
	}
}
