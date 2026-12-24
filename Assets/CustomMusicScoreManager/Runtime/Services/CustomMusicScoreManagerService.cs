using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Sekai.MusicScoreMaker.Common;
using Sekai.MusicScoreMaker.Ingame.Models;
using Sekai.MusicScoreMaker.Ingame.Utilities;
using Sekai.SUS;
using UnityEngine;
using UnityEngine.Networking;

namespace Sekai.CustomMusicScoreManager
{
	public static class CustomMusicScoreManagerService
	{
		private const string ExportDirectoryName = "Exports";

		private const int JacketTextureSize = 740;

		private static readonly HashSet<string> AudioExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".ogg",
			".mp3",
			".wav"
		};

		private static readonly HashSet<string> JacketExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".png",
			".jpg",
			".jpeg"
		};

		private static readonly HashSet<string> ScoreExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".json",
			".txt",
			".sus"
		};

		private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			".mp4"
		};

		public static IReadOnlyList<CustomMusicScoreManagerItem> LoadItems()
		{
			Directory.CreateDirectory(CustomMusicScoreStorage.RootDirectory);
			List<CustomMusicScoreManagerItem> items = new List<CustomMusicScoreManagerItem>();
			foreach (string directory in Directory.GetDirectories(CustomMusicScoreStorage.RootDirectory))
			{
				CustomMusicScoreEntry entry = CustomMusicScoreStorage.LoadEntry(directory);
				if (entry == null)
				{
					continue;
				}

				items.Add(CreateItem(entry));
			}

			return items
				.OrderByDescending(x => x.LastWriteTime)
				.ThenBy(x => x.Entry.Manifest.scoreTitle, StringComparer.OrdinalIgnoreCase)
				.ToArray();
		}

		public static CustomMusicScoreEntry CreateNewEntry()
		{
			Directory.CreateDirectory(CustomMusicScoreStorage.RootDirectory);
			CustomMusicScoreManifest manifest = new CustomMusicScoreManifest
			{
				id = CustomMusicScoreStorage.GenerateShortId(),
				title = WordingManager.Get("WORD_CMS_UNTITLED"),
				scoreTitle = WordingManager.Get("WORD_CMS_UNTITLED_SCORE"),
				userName = Environment.UserName,
				composer = string.Empty,
				lyricist = string.Empty,
				arranger = string.Empty,
				singer = string.Empty,
				collaborationLabel = string.Empty,
				audioFileName = "audio.ogg",
				jacketFileName = "jacket.png",
				scoreFileName = "score.json",
				videoFileName = string.Empty,
				fillerSec = 0f,
				secForMusicScoreMaker = 120,
				previewStartTimeSec = 0f,
				musicDifficultyType = "master",
				playLevel = 1
			};
			manifest.Normalize();

			string directory = GetUniqueDirectory(Path.Combine(CustomMusicScoreStorage.RootDirectory, CustomMusicScoreStorage.CreateFolderName(manifest)));
			Directory.CreateDirectory(directory);
			WriteManifest(directory, manifest);
			WriteDefaultScore(directory, manifest);
			return CustomMusicScoreStorage.LoadEntry(directory);
		}

		public static CustomMusicScoreEntry DuplicateEntry(CustomMusicScoreEntry source)
		{
			if (source == null || !Directory.Exists(source.RootDirectory))
			{
				return null;
			}

			CustomMusicScoreManifest manifest = CloneManifest(source.Manifest);
			manifest.id = CustomMusicScoreStorage.GenerateShortId();
			manifest.scoreTitle = string.IsNullOrWhiteSpace(manifest.scoreTitle)
				? WordingManager.Get("WORD_CMS_COPY_SUFFIX").Trim()
				: manifest.scoreTitle + WordingManager.Get("WORD_CMS_COPY_SUFFIX");
			manifest.Normalize();

			string destination = GetUniqueDirectory(Path.Combine(CustomMusicScoreStorage.RootDirectory, CustomMusicScoreStorage.CreateFolderName(manifest)));
			CopyDirectory(source.RootDirectory, destination);
			WriteManifest(destination, manifest);
			return CustomMusicScoreStorage.LoadEntry(destination);
		}

		public static void DeleteEntry(CustomMusicScoreEntry entry)
		{
			if (entry == null || string.IsNullOrEmpty(entry.RootDirectory) || !Directory.Exists(entry.RootDirectory))
			{
				return;
			}

			string root = Path.GetFullPath(CustomMusicScoreStorage.RootDirectory);
			string target = Path.GetFullPath(entry.RootDirectory);
			if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_REJECT_OUTSIDE_ROOT"));
			}

			Directory.Delete(target, true);
		}

		public static CustomMusicScoreEntry ImportFolder(string sourceDirectory)
		{
			if (string.IsNullOrEmpty(sourceDirectory) || !Directory.Exists(sourceDirectory))
			{
				return null;
			}

			CustomMusicScoreEntry source = CustomMusicScoreStorage.LoadEntry(sourceDirectory);
			if (source == null)
			{
				return null;
			}

			CustomMusicScoreManifest manifest = CloneManifest(source.Manifest);
			manifest.Normalize();
			string destination = GetUniqueDirectory(Path.Combine(CustomMusicScoreStorage.RootDirectory, CustomMusicScoreStorage.CreateFolderName(manifest)));
			CopyDirectory(source.RootDirectory, destination);
			WriteManifest(destination, manifest);
			return CustomMusicScoreStorage.LoadEntry(destination);
		}

		public static CustomMusicScoreEntry ImportZip(string zipPath)
		{
			if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath))
			{
				return null;
			}

			string tempRoot = CreateTemporaryPath("OpenSekaiCustomScore_");
			Directory.CreateDirectory(tempRoot);
			try
			{
				ZipFile.ExtractToDirectory(zipPath, tempRoot);
				string entryRoot = FindEntryRoot(tempRoot);
				return ImportFolder(entryRoot);
			}
			finally
			{
				if (Directory.Exists(tempRoot))
				{
					Directory.Delete(tempRoot, true);
				}
			}
		}

		public static string ExportZip(CustomMusicScoreEntry entry, string destinationPath = null)
		{
			if (entry == null || !Directory.Exists(entry.RootDirectory))
			{
				return null;
			}

			if (string.IsNullOrEmpty(destinationPath))
			{
				string exportDirectory = Path.Combine(CustomMusicScoreStorage.RootDirectory, ExportDirectoryName);
				Directory.CreateDirectory(exportDirectory);
				string safeTitle = SanitizeFileName(entry.Manifest.scoreTitle);
				if (string.IsNullOrEmpty(safeTitle))
				{
					safeTitle = WordingManager.Get("WORD_CMS_UNTITLED");
				}
				destinationPath = Path.Combine(exportDirectory, safeTitle + "_" + entry.Manifest.id + ".zip");
			}

			string directory = Path.GetDirectoryName(destinationPath);
			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}
			if (File.Exists(destinationPath))
			{
				File.Delete(destinationPath);
			}

			ZipFile.CreateFromDirectory(entry.RootDirectory, destinationPath, System.IO.Compression.CompressionLevel.Optimal, false);
			return destinationPath;
		}

		public static string ExportSus(CustomMusicScoreEntry entry, string destinationPath = null)
		{
			if (entry == null || !Directory.Exists(entry.RootDirectory))
			{
				return null;
			}

			MusicScoreMakerData data = entry.LoadScore();
			if (data == null)
			{
				return null;
			}

			string susText = SusExporter.Export(data);
			if (string.IsNullOrEmpty(destinationPath))
			{
				string exportDirectory = Path.Combine(CustomMusicScoreStorage.RootDirectory, ExportDirectoryName);
				Directory.CreateDirectory(exportDirectory);
				string safeTitle = SanitizeFileName(entry.Manifest.scoreTitle);
				if (string.IsNullOrEmpty(safeTitle))
				{
					safeTitle = WordingManager.Get("WORD_CMS_UNTITLED");
				}
				destinationPath = Path.Combine(exportDirectory, safeTitle + "_" + entry.Manifest.id + ".sus");
			}

			string directory = Path.GetDirectoryName(destinationPath);
			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}
			File.WriteAllText(destinationPath, susText, new UTF8Encoding(false));
			return destinationPath;
		}

		public static CustomMusicScoreEntry SaveManifest(CustomMusicScoreEntry entry, CustomMusicScoreManifest manifest)
		{
			if (entry == null || manifest == null)
			{
				return entry;
			}

			manifest.Normalize();
			string directory = ResolveManifestSaveDirectory(entry, manifest);
			WriteManifest(directory, manifest);
			return CustomMusicScoreStorage.LoadEntry(directory);
		}

		public static CustomMusicScoreEntry ReplaceAudioFile(CustomMusicScoreEntry entry, string sourcePath)
		{
			return ReplaceEntryFile(
				entry,
				sourcePath,
				"audio",
				AudioExtensions,
				manifest => manifest.audioFileName,
				(manifest, fileName) => manifest.audioFileName = fileName);
		}

		public static CustomMusicScoreEntry ReplaceJacketFile(CustomMusicScoreEntry entry, string sourcePath)
		{
			return ReplaceEntryFile(
				entry,
				sourcePath,
				"jacket",
				JacketExtensions,
				manifest => manifest.jacketFileName,
				(manifest, fileName) => manifest.jacketFileName = fileName,
				ResizeAndWriteJacketFile);
		}

		public static CustomMusicScoreEntry ReplaceScoreFile(CustomMusicScoreEntry entry, string sourcePath)
		{
			if (entry == null || string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
			{
				return entry;
			}

			string extension = Path.GetExtension(sourcePath);
			if (string.IsNullOrEmpty(extension) || !ScoreExtensions.Contains(extension))
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UNSUPPORTED_SCORE_EXTENSION"), extension));
			}

			Directory.CreateDirectory(entry.RootDirectory);
			CustomMusicScoreManifest manifest = CloneManifest(entry.Manifest);
			string destinationPath = Path.Combine(entry.RootDirectory, "score.json");
			string tempCopyPath = null;
			string readSourcePath = sourcePath;
			if (IsPathInsideDirectory(entry.RootDirectory, sourcePath))
			{
				tempCopyPath = CreateTemporaryPath("OpenSekaiCustomScoreFile_", extension);
				File.Copy(sourcePath, tempCopyPath, true);
				readSourcePath = tempCopyPath;
			}

			try
			{
				DeleteExistingScoreFiles(entry.RootDirectory, manifest.scoreFileName);
				if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
				{
					File.Copy(readSourcePath, destinationPath, true);
				}
				else
				{
					string susText = File.ReadAllText(readSourcePath);
					Converter converter = new Converter();
					// Original editor import calls SUS.Converter.Convert with isNeedCombo=false.
					// LongHoldCombo notes are generated later when MusicScoreMakerData is converted for live play.
					MusicScoreMakerData data = new MusicScoreMakerData(converter.Convert(susText, false, false));
					data.MusicId = entry.MusicId;
					data.InitializeIdCount();
					File.WriteAllText(destinationPath, DeepCopyHelper.ToJsonString(data));
				}

				manifest.scoreFileName = "score.json";
				manifest.Normalize();
				WriteManifest(entry.RootDirectory, manifest);
				return CustomMusicScoreStorage.LoadEntry(entry.RootDirectory);
			}
			finally
			{
				if (!string.IsNullOrEmpty(tempCopyPath) && File.Exists(tempCopyPath))
				{
					File.Delete(tempCopyPath);
				}
			}
		}

		public static CustomMusicScoreEntry ReplaceVideoFile(CustomMusicScoreEntry entry, string sourcePath)
		{
			return ReplaceEntryFile(
				entry,
				sourcePath,
				"video",
				VideoExtensions,
				manifest => manifest.videoFileName,
				(manifest, fileName) => manifest.videoFileName = fileName);
		}

		private static CustomMusicScoreManagerItem CreateItem(CustomMusicScoreEntry entry)
		{
			string manifestPath = entry.ManifestPath;
			string scorePath = entry.ScorePath;
			string audioPath = entry.AudioPath;
			string jacketPath = entry.JacketPath;
			DateTime lastWriteTime = Directory.GetLastWriteTime(entry.RootDirectory);
			if (File.Exists(manifestPath))
			{
				lastWriteTime = Max(lastWriteTime, File.GetLastWriteTime(manifestPath));
			}
			if (File.Exists(scorePath))
			{
				lastWriteTime = Max(lastWriteTime, File.GetLastWriteTime(scorePath));
			}
			if (File.Exists(entry.VideoPath))
			{
				lastWriteTime = Max(lastWriteTime, File.GetLastWriteTime(entry.VideoPath));
			}

			return new CustomMusicScoreManagerItem(
				entry,
				lastWriteTime,
				File.Exists(manifestPath),
				File.Exists(scorePath),
				File.Exists(audioPath),
				File.Exists(jacketPath));
		}

		private static void WriteDefaultScore(string directory, CustomMusicScoreManifest manifest)
		{
			MusicScoreMakerData data = new MusicScoreMakerData();
			data.MusicScoreEventDataList.Add(new MusicScoreEventData { id = 1, eventType = MusicScoreEventType.BPM, ticks = 0L, changeValue = 120f });
			data.MusicScoreEventDataList.Add(new MusicScoreEventData { id = 2, eventType = MusicScoreEventType.TimeSignature, ticks = 0L, changeValue = "4/4" });
			data.MusicScoreEventDataList.Add(new MusicScoreEventData { id = 3, eventType = MusicScoreEventType.HighSpeed, ticks = 0L, changeValue = 1f });
			data.MusicScoreEventDataList.Add(new MusicScoreEventData { id = 4, eventType = MusicScoreEventType.SeVolume, ticks = 0L, changeValue = 1f });
			data.InitializeIdCount();
			string path = Path.Combine(directory, manifest.scoreFileName);
			File.WriteAllText(path, Sekai.MusicScoreMaker.Ingame.Utilities.DeepCopyHelper.ToJsonString(data));
		}

		private static void WriteManifest(string directory, CustomMusicScoreManifest manifest)
		{
			Directory.CreateDirectory(directory);
			string json = JsonConvert.SerializeObject(manifest, Formatting.Indented);
			File.WriteAllText(Path.Combine(directory, CustomMusicScoreStorage.ManifestFileName), json);
		}

		private static string ResolveManifestSaveDirectory(CustomMusicScoreEntry entry, CustomMusicScoreManifest manifest)
		{
			string currentDirectory = Path.GetFullPath(entry.RootDirectory);
			if (!Directory.Exists(currentDirectory))
			{
				return currentDirectory;
			}

			string rootDirectory = Path.GetFullPath(CustomMusicScoreStorage.RootDirectory);
			string normalizedRoot = rootDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
			if (!currentDirectory.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
			{
				return currentDirectory;
			}

			string desiredDirectory = Path.GetFullPath(Path.Combine(rootDirectory, CustomMusicScoreStorage.CreateFolderName(manifest)));
			if (PathsEqual(currentDirectory, desiredDirectory))
			{
				return currentDirectory;
			}

			string destination = Directory.Exists(desiredDirectory) ? GetUniqueDirectory(desiredDirectory) : desiredDirectory;
			Directory.Move(currentDirectory, destination);
			return destination;
		}

		private static CustomMusicScoreEntry ReplaceEntryFile(
			CustomMusicScoreEntry entry,
			string sourcePath,
			string fixedBaseName,
			HashSet<string> allowedExtensions,
			Func<CustomMusicScoreManifest, string> getCurrentFileName,
			Action<CustomMusicScoreManifest, string> setFileName,
			Action<string, string, string> writeFile = null)
		{
			if (entry == null || string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
			{
				return entry;
			}

			string extension = ResolveSupportedExtension(sourcePath, allowedExtensions);
			if (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension))
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UNSUPPORTED_EXTENSION"), extension));
			}

			Directory.CreateDirectory(entry.RootDirectory);
			CustomMusicScoreManifest manifest = CloneManifest(entry.Manifest);
			string fileName = fixedBaseName + extension.ToLowerInvariant();
			string destinationPath = Path.Combine(entry.RootDirectory, fileName);
			string copySourcePath = sourcePath;
			string tempCopyPath = null;
			if (IsPathInsideDirectory(entry.RootDirectory, sourcePath))
			{
				tempCopyPath = CreateTemporaryPath("OpenSekaiCustomScoreFile_", extension);
				File.Copy(sourcePath, tempCopyPath, true);
				copySourcePath = tempCopyPath;
			}

			try
			{
				DeleteExistingEntrySlotFiles(entry.RootDirectory, fixedBaseName, allowedExtensions, getCurrentFileName?.Invoke(manifest));
				if (writeFile != null)
				{
					writeFile(copySourcePath, destinationPath, extension);
				}
				else
				{
					File.Copy(copySourcePath, destinationPath, true);
				}
				setFileName(manifest, Path.GetFileName(destinationPath));
				manifest.Normalize();
				WriteManifest(entry.RootDirectory, manifest);
				return CustomMusicScoreStorage.LoadEntry(entry.RootDirectory);
			}
			finally
			{
				if (!string.IsNullOrEmpty(tempCopyPath) && File.Exists(tempCopyPath))
				{
					File.Delete(tempCopyPath);
				}
			}
		}

		private static void ResizeAndWriteJacketFile(string sourcePath, string destinationPath, string extension)
		{
			byte[] sourceBytes = File.ReadAllBytes(sourcePath);
			Texture2D sourceTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			if (!sourceTexture.LoadImage(sourceBytes))
			{
				UnityEngine.Object.Destroy(sourceTexture);
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UNSUPPORTED_IMAGE_DATA"));
			}

			RenderTexture previous = RenderTexture.active;
			RenderTexture renderTexture = RenderTexture.GetTemporary(JacketTextureSize, JacketTextureSize, 0, RenderTextureFormat.ARGB32);
			Texture2D resizedTexture = new Texture2D(JacketTextureSize, JacketTextureSize, TextureFormat.RGBA32, false);
			try
			{
				Graphics.Blit(sourceTexture, renderTexture);
				RenderTexture.active = renderTexture;
				resizedTexture.ReadPixels(new Rect(0f, 0f, JacketTextureSize, JacketTextureSize), 0, 0);
				resizedTexture.Apply(false, false);

				byte[] resizedBytes = extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
					? resizedTexture.EncodeToPNG()
					: resizedTexture.EncodeToJPG(95);
				File.WriteAllBytes(destinationPath, resizedBytes);
			}
			finally
			{
				RenderTexture.active = previous;
				RenderTexture.ReleaseTemporary(renderTexture);
				UnityEngine.Object.Destroy(sourceTexture);
				UnityEngine.Object.Destroy(resizedTexture);
			}
		}

		private static string ResolveSupportedExtension(string path, HashSet<string> allowedExtensions)
		{
			string extension = Path.GetExtension(path);
			if (!string.IsNullOrEmpty(extension) && allowedExtensions.Contains(extension))
			{
				return extension;
			}

			string detectedExtension = DetectExtensionFromHeader(path);
			return !string.IsNullOrEmpty(detectedExtension) ? detectedExtension : extension;
		}

		private static string DetectExtensionFromHeader(string path)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return string.Empty;
			}

			byte[] header = new byte[12];
			int readCount;
			using (FileStream stream = File.OpenRead(path))
			{
				readCount = stream.Read(header, 0, header.Length);
			}

			if (readCount >= 8
				&& header[0] == 0x89
				&& header[1] == 0x50
				&& header[2] == 0x4E
				&& header[3] == 0x47
				&& header[4] == 0x0D
				&& header[5] == 0x0A
				&& header[6] == 0x1A
				&& header[7] == 0x0A)
			{
				return ".png";
			}

			if (readCount >= 2 && header[0] == 0xFF && header[1] == 0xD8)
			{
				return ".jpg";
			}

			if (readCount >= 4 && header[0] == 0x4F && header[1] == 0x67 && header[2] == 0x67 && header[3] == 0x53)
			{
				return ".ogg";
			}

			if (readCount >= 12
				&& header[0] == 0x52
				&& header[1] == 0x49
				&& header[2] == 0x46
				&& header[3] == 0x46
				&& header[8] == 0x57
				&& header[9] == 0x41
				&& header[10] == 0x56
				&& header[11] == 0x45)
			{
				return ".wav";
			}

			if (readCount >= 3 && header[0] == 0x49 && header[1] == 0x44 && header[2] == 0x33)
			{
				return ".mp3";
			}

			if (readCount >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0)
			{
				return ".mp3";
			}

			return string.Empty;
		}

		private static void DeleteExistingEntrySlotFiles(
			string rootDirectory,
			string fixedBaseName,
			HashSet<string> allowedExtensions,
			string currentFileName)
		{
			HashSet<string> deletePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			if (!string.IsNullOrWhiteSpace(currentFileName))
			{
				string fileName = Path.GetFileName(currentFileName);
				if (!string.IsNullOrEmpty(fileName))
				{
					string extension = Path.GetExtension(fileName);
					if (allowedExtensions.Contains(extension))
					{
						deletePaths.Add(Path.Combine(rootDirectory, fileName));
					}
				}
			}

			foreach (string extension in allowedExtensions)
			{
				deletePaths.Add(Path.Combine(rootDirectory, fixedBaseName + extension.ToLowerInvariant()));
			}

			foreach (string path in Directory.GetFiles(rootDirectory))
			{
				if (allowedExtensions.Contains(Path.GetExtension(path)))
				{
					deletePaths.Add(path);
				}
			}

			foreach (string path in deletePaths)
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
		}

		private static void DeleteExistingScoreFiles(string rootDirectory, string currentFileName)
		{
			HashSet<string> deletePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
			{
				Path.Combine(rootDirectory, "score.json"),
				Path.Combine(rootDirectory, "score.txt"),
				Path.Combine(rootDirectory, "score.sus")
			};

			if (!string.IsNullOrWhiteSpace(currentFileName))
			{
				string fileName = Path.GetFileName(currentFileName);
				if (!string.IsNullOrEmpty(fileName) && !string.Equals(fileName, CustomMusicScoreStorage.ManifestFileName, StringComparison.OrdinalIgnoreCase))
				{
					string extension = Path.GetExtension(fileName);
					if (ScoreExtensions.Contains(extension))
					{
						deletePaths.Add(Path.Combine(rootDirectory, fileName));
					}
				}
			}

			foreach (string path in Directory.GetFiles(rootDirectory, "score.*"))
			{
				if (ScoreExtensions.Contains(Path.GetExtension(path)))
				{
					deletePaths.Add(path);
				}
			}

			foreach (string path in deletePaths)
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
		}

		private static CustomMusicScoreManifest CloneManifest(CustomMusicScoreManifest source)
		{
			if (source == null)
			{
				return new CustomMusicScoreManifest();
			}

			return JsonConvert.DeserializeObject<CustomMusicScoreManifest>(
				JsonConvert.SerializeObject(source)) ?? new CustomMusicScoreManifest();
		}

		private static string FindEntryRoot(string root)
		{
			if (File.Exists(Path.Combine(root, CustomMusicScoreStorage.ManifestFileName)))
			{
				return root;
			}

			foreach (string directory in Directory.GetDirectories(root))
			{
				string result = FindEntryRoot(directory);
				if (!string.IsNullOrEmpty(result))
				{
					return result;
				}
			}
			return null;
		}

		private static void CopyDirectory(string source, string destination)
		{
			Directory.CreateDirectory(destination);
			foreach (string directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
			{
				Directory.CreateDirectory(Path.Combine(destination, GetRelativePath(source, directory)));
			}
			foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
			{
				File.Copy(file, Path.Combine(destination, GetRelativePath(source, file)), true);
			}
		}

		private static string GetRelativePath(string root, string path)
		{
			string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			string normalizedPath = Path.GetFullPath(path);
			if (normalizedPath.Length <= normalizedRoot.Length)
			{
				return string.Empty;
			}

			return normalizedPath.Substring(normalizedRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		}

		private static string GetUniqueDirectory(string directory)
		{
			if (!Directory.Exists(directory))
			{
				return directory;
			}

			for (int i = 2; i < 1000; i++)
			{
				string candidate = directory + "_" + i;
				if (!Directory.Exists(candidate))
				{
					return candidate;
				}
			}

			return directory + "_" + Guid.NewGuid().ToString("N");
		}

		private static bool PathsEqual(string left, string right)
		{
			string normalizedLeft = Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			string normalizedRight = Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			return string.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase);
		}

		private static bool IsPathInsideDirectory(string directory, string path)
		{
			string normalizedDirectory = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
			string normalizedPath = Path.GetFullPath(path);
			return normalizedPath.StartsWith(normalizedDirectory, StringComparison.OrdinalIgnoreCase);
		}

		private static string CreateTemporaryPath(string prefix, string extension = null)
		{
			string tempDirectory = Path.Combine(Application.temporaryCachePath, "CustomMusicScoreManager");
			Directory.CreateDirectory(tempDirectory);
			return Path.Combine(tempDirectory, prefix + Guid.NewGuid().ToString("N") + (extension ?? string.Empty));
		}

		private static string SanitizeFileName(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return string.Empty;
			}

			HashSet<char> invalidChars = new HashSet<char>(Path.GetInvalidFileNameChars());
			char[] chars = value.Trim().Select(c => invalidChars.Contains(c) || char.IsWhiteSpace(c) ? '_' : c).ToArray();
			return new string(chars).Trim('_');
		}

		private static DateTime Max(DateTime left, DateTime right)
		{
			return left >= right ? left : right;
		}
	}

	public sealed class SekaiBestCatalog
	{
		public SekaiBestMusic[] Musics { get; }

		public SekaiBestDifficulty[] Difficulties { get; }

		public SekaiBestVocal[] Vocals { get; }

		public SekaiBestAssetVariant[] Variants { get; }

		public SekaiBestCharacter[] GameCharacters { get; }

		public SekaiBestOutsideCharacter[] OutsideCharacters { get; }

		public bool HasMusicScoreMakerFlags { get; }

		public SekaiBestCatalog(SekaiBestMusic[] musics, SekaiBestDifficulty[] difficulties, SekaiBestVocal[] vocals, SekaiBestAssetVariant[] variants, SekaiBestCharacter[] gameCharacters, SekaiBestOutsideCharacter[] outsideCharacters)
		{
			Musics = musics ?? Array.Empty<SekaiBestMusic>();
			Difficulties = difficulties ?? Array.Empty<SekaiBestDifficulty>();
			Vocals = vocals ?? Array.Empty<SekaiBestVocal>();
			Variants = variants ?? Array.Empty<SekaiBestAssetVariant>();
			GameCharacters = gameCharacters ?? Array.Empty<SekaiBestCharacter>();
			OutsideCharacters = outsideCharacters ?? Array.Empty<SekaiBestOutsideCharacter>();
			HasMusicScoreMakerFlags = Musics.Any(x => x != null && (x.isAvailableForMusicScoreMaker || x.secForMusicScoreMaker > 0));
		}
	}

	[Serializable]
	public sealed class SekaiBestMusic
	{
		public int id;

		public string title;

		public string lyricist;

		public string composer;

		public string arranger;

		public string assetbundleName;

		public float fillerSec;

		public int secForMusicScoreMaker;

		public bool isAvailableForMusicScoreMaker;
	}

	[Serializable]
	public sealed class SekaiBestDifficulty
	{
		public int musicId;

		public string musicDifficulty;

		public int playLevel;

		public int totalNoteCount;
	}

	[Serializable]
	public sealed class SekaiBestVocal
	{
		public int id;

		public int musicId;

		public string musicVocalType;

		public string caption;

		public string assetbundleName;

		public SekaiBestVocalCharacter[] characters;
	}

	[Serializable]
	public sealed class SekaiBestVocalCharacter
	{
		public int id;

		public int musicVocalId;

		public string characterType;

		public int characterId;

		public int seq;
	}

	[Serializable]
	public sealed class SekaiBestCharacter
	{
		public int id;

		public string firstName;

		public string givenName;

		public string firstNameEnglish;

		public string givenNameEnglish;
	}

	[Serializable]
	public sealed class SekaiBestOutsideCharacter
	{
		public int id;

		public string name;
	}

	[Serializable]
	public sealed class SekaiBestAssetVariant
	{
		public int musicVocalId;

		public string musicAssetType;

		public string assetbundleName;
	}

	public static class SekaiBestService
	{
		public const string MasterHost = "https://metadata.pjsk.moe";

		public const string AssetHost = "https://storage.pjsk.moe";

		public static readonly string[] Servers = { "jp", "en", "cn", "tw", "kr" };

		private const int JsonTimeoutSeconds = 60;

		private const int HeadTimeoutSeconds = 20;

		private static readonly Dictionary<string, string> VideoUrlCache = new Dictionary<string, string>(StringComparer.Ordinal);

		private static readonly Dictionary<string, SekaiBestCatalog> Catalogs = new Dictionary<string, SekaiBestCatalog>(StringComparer.Ordinal);

		public static string NormalizeServer(string server)
		{
			string normalized = (server ?? string.Empty).Trim().ToLowerInvariant();
			return Array.IndexOf(Servers, normalized) >= 0 ? normalized : "jp";
		}

		public static string BuildMasterBaseUrl(string server)
		{
			return MasterHost + "/" + NormalizeServer(server) + "/master";
		}

		public static string BuildAssetBaseUrl(string server)
		{
			return AssetHost + "/sekai-" + NormalizeServer(server) + "-assets";
		}

		public static SekaiBestCatalog GetCachedCatalog(string server)
		{
			Catalogs.TryGetValue(NormalizeServer(server), out SekaiBestCatalog catalog);
			return catalog;
		}

		public static void ClearCache()
		{
			Catalogs.Clear();
			VideoUrlCache.Clear();
		}

		public static async UniTask<SekaiBestCatalog> LoadCatalogAsync(string server, bool forceReload, CancellationToken token)
		{
			string normalizedServer = NormalizeServer(server);
			if (!forceReload && Catalogs.TryGetValue(normalizedServer, out SekaiBestCatalog cached) && cached != null)
			{
				return cached;
			}

			string masterBaseUrl = BuildMasterBaseUrl(normalizedServer);
			SekaiBestMusic[] musics = await GetJsonAsync<SekaiBestMusic[]>(masterBaseUrl + "/musics.json", token);
			SekaiBestDifficulty[] difficulties = await GetJsonAsync<SekaiBestDifficulty[]>(masterBaseUrl + "/musicDifficulties.json", token);
			SekaiBestVocal[] vocals = await GetJsonAsync<SekaiBestVocal[]>(masterBaseUrl + "/musicVocals.json", token);
			SekaiBestAssetVariant[] variants = await GetJsonAsync<SekaiBestAssetVariant[]>(masterBaseUrl + "/musicAssetVariants.json", token);
			SekaiBestCharacter[] gameCharacters = await GetOptionalJsonAsync<SekaiBestCharacter[]>(masterBaseUrl + "/gameCharacters.json", token);
			SekaiBestOutsideCharacter[] outsideCharacters = await GetOptionalJsonAsync<SekaiBestOutsideCharacter[]>(masterBaseUrl + "/outsideCharacters.json", token);
			SekaiBestCatalog catalog = new SekaiBestCatalog(musics, difficulties, vocals, variants, gameCharacters, outsideCharacters);
			Catalogs[normalizedServer] = catalog;
			return catalog;
		}

		public static bool IsMusicPlayable(SekaiBestCatalog catalog, SekaiBestMusic music)
		{
			if (music == null)
			{
				return false;
			}
			if (catalog != null && !catalog.HasMusicScoreMakerFlags)
			{
				return true;
			}
			return music.isAvailableForMusicScoreMaker || music.secForMusicScoreMaker > 0;
		}

		public static string BuildChartUrl(string server, int musicId, string difficulty)
		{
			string id = musicId.ToString("D4", CultureInfo.InvariantCulture);
			string normalizedDifficulty = string.IsNullOrWhiteSpace(difficulty) ? "master" : difficulty.ToLowerInvariant();
			return BuildAssetBaseUrl(server) + "/music/music_score/" + id + "_01/" + normalizedDifficulty + ".txt";
		}

		public static string BuildAudioUrl(string server, SekaiBestVocal vocal)
		{
			if (vocal == null || string.IsNullOrEmpty(vocal.assetbundleName))
			{
				return string.Empty;
			}

			return BuildAssetBaseUrl(server) + "/music/long/" + vocal.assetbundleName + "/" + vocal.assetbundleName + ".mp3";
		}

		public static string BuildJacketUrl(string server, SekaiBestMusic music)
		{
			if (music == null || string.IsNullOrEmpty(music.assetbundleName))
			{
				return string.Empty;
			}

			return BuildAssetBaseUrl(server) + "/music/jacket/" + music.assetbundleName + "/" + music.assetbundleName + ".png";
		}

		public static async UniTask<string> FindVideoUrlAsync(string server, SekaiBestCatalog catalog, int musicId, int musicVocalId, CancellationToken token)
		{
			string normalizedServer = NormalizeServer(server);
			string cacheKey = normalizedServer + ":" + musicId.ToString(CultureInfo.InvariantCulture) + ":" + musicVocalId.ToString(CultureInfo.InvariantCulture);
			if (VideoUrlCache.TryGetValue(cacheKey, out string cachedUrl))
			{
				return string.IsNullOrEmpty(cachedUrl) ? null : cachedUrl;
			}

			string assetBaseUrl = BuildAssetBaseUrl(normalizedServer);
			HashSet<string> candidates = new HashSet<string>(StringComparer.Ordinal);
			SekaiBestAssetVariant variant = catalog?.Variants?.FirstOrDefault(x => x != null && x.musicVocalId == musicVocalId && string.Equals(x.musicAssetType, "mv", StringComparison.Ordinal));
			if (variant != null && !string.IsNullOrEmpty(variant.assetbundleName))
			{
				candidates.Add(assetBaseUrl + "/live/2dmode/sekai_mv/" + variant.assetbundleName + "/" + variant.assetbundleName + ".mp4");
			}

			string id = musicId.ToString("D4", CultureInfo.InvariantCulture);
			candidates.Add(assetBaseUrl + "/live/2dmode/sekai_mv/" + id + "/" + id + ".mp4");
			candidates.Add(assetBaseUrl + "/live/2dmode/original_mv/" + id + "/" + id + ".mp4");

			foreach (string url in candidates)
			{
				if (await ExistsAsync(url, token))
				{
					VideoUrlCache[cacheKey] = url;
					return url;
				}
			}

			VideoUrlCache[cacheKey] = string.Empty;
			return null;
		}

		public static async UniTask<CustomMusicScoreEntry> ImportFromSekaiBestAsync(
			string server,
			SekaiBestMusic music,
			SekaiBestDifficulty difficulty,
			SekaiBestVocal vocal,
			bool includeVideo,
			Action<string> progress,
			CancellationToken token)
		{
			if (music == null)
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_SELECT_SONG_FIRST"));
			}
			if (vocal == null || string.IsNullOrEmpty(vocal.assetbundleName))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_NO_VOCAL"));
			}

			string normalizedServer = NormalizeServer(server);
			string difficultyType = string.IsNullOrWhiteSpace(difficulty?.musicDifficulty) ? "master" : difficulty.musicDifficulty;
			string chartUrl = BuildChartUrl(normalizedServer, music.id, difficultyType);
			string audioUrl = BuildAudioUrl(normalizedServer, vocal);
			string jacketUrl = BuildJacketUrl(normalizedServer, music);

			progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_CHECKING_SCORE"));
			if (!await ExistsAsync(chartUrl, token))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_NO_OFFICIAL_SCORE"));
			}

			progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_CHECKING_AUDIO"));
			if (!await ExistsAsync(audioUrl, token))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_NO_VOCAL"));
			}

			SekaiBestCatalog catalog = GetCachedCatalog(normalizedServer);
			string singerName = BuildSingerName(normalizedServer, catalog, vocal);
			string videoUrl = includeVideo ? await FindVideoUrlAsync(normalizedServer, catalog, music.id, vocal.id, token) : null;
			string chartTemp = CreateTempPath(".sus");
			string audioTemp = CreateTempPath(".mp3");
			string jacketTemp = CreateTempPath(".png");
			string videoTemp = CreateTempPath(".mp4");
			CustomMusicScoreEntry entry = null;
			try
			{
				progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_CREATING_ENTRY"));
				entry = CustomMusicScoreManagerService.CreateNewEntry();
				if (entry == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_CREATE_FAILED"));
				}

				CustomMusicScoreManifest manifest = entry.Manifest;
				manifest.title = music.title;
				manifest.scoreTitle = music.title;
				manifest.userName = "Project Sekai";
				manifest.composer = music.composer ?? string.Empty;
				manifest.lyricist = music.lyricist ?? string.Empty;
				manifest.arranger = music.arranger ?? string.Empty;
				manifest.singer = singerName;
				manifest.description = string.Format(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DESCRIPTION"), music.id);
				manifest.collaborationLabel = string.Empty;
				manifest.musicDifficultyType = difficultyType;
				manifest.playLevel = difficulty?.playLevel ?? 0;
				manifest.fillerSec = MaxFloat(0f, music.fillerSec);
				manifest.secForMusicScoreMaker = Math.Max(0, music.secForMusicScoreMaker);
				manifest.previewStartTimeSec = 0f;
				manifest.Normalize();
				entry = CustomMusicScoreManagerService.SaveManifest(entry, manifest) ?? entry;

				progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DOWNLOADING_SCORE"));
				await DownloadFileAsync(chartUrl, chartTemp, token);
				entry = CustomMusicScoreManagerService.ReplaceScoreFile(entry, chartTemp);
				if (entry == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_SCORE_CONVERT_FAILED"));
				}

				progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DOWNLOADING_AUDIO"));
				await DownloadFileAsync(audioUrl, audioTemp, token);
				entry = CustomMusicScoreManagerService.ReplaceAudioFile(entry, audioTemp);
				if (entry == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_AUDIO_IMPORT_FAILED"));
				}

				if (!string.IsNullOrEmpty(jacketUrl) && await ExistsAsync(jacketUrl, token))
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DOWNLOADING_JACKET"));
					await DownloadFileAsync(jacketUrl, jacketTemp, token);
					entry = CustomMusicScoreManagerService.ReplaceJacketFile(entry, jacketTemp) ?? entry;
				}
				else
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_NO_JACKET"));
				}

				if (!string.IsNullOrEmpty(videoUrl))
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DOWNLOADING_VIDEO"));
					await DownloadFileAsync(videoUrl, videoTemp, token);
					entry = CustomMusicScoreManagerService.ReplaceVideoFile(entry, videoTemp) ?? entry;
				}
				else if (includeVideo)
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_NO_VIDEO"));
				}

				progress?.Invoke(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_COMPLETED"));
				return entry;
			}
			catch
			{
				if (entry != null)
				{
					try
					{
						CustomMusicScoreManagerService.DeleteEntry(entry);
					}
					catch
					{
					}
				}
				throw;
			}
			finally
			{
				DeleteTempFile(chartTemp);
				DeleteTempFile(audioTemp);
				DeleteTempFile(jacketTemp);
				DeleteTempFile(videoTemp);
			}
		}

		public static string BuildSingerName(string server, SekaiBestCatalog catalog, SekaiBestVocal vocal)
		{
			if (vocal == null)
			{
				return string.Empty;
			}

			List<string> names = new List<string>();
			SekaiBestVocalCharacter[] characters = vocal.characters ?? Array.Empty<SekaiBestVocalCharacter>();
			foreach (SekaiBestVocalCharacter character in characters.Where(x => x != null).OrderBy(x => x.seq))
			{
				string name = null;
				if (string.Equals(character.characterType, "outside_character", StringComparison.Ordinal))
				{
					SekaiBestOutsideCharacter outside = catalog?.OutsideCharacters?.FirstOrDefault(x => x != null && x.id == character.characterId);
					name = outside?.name;
				}
				else
				{
					SekaiBestCharacter gameCharacter = catalog?.GameCharacters?.FirstOrDefault(x => x != null && x.id == character.characterId);
					name = GetGameCharacterName(server, gameCharacter);
				}

				if (!string.IsNullOrWhiteSpace(name) && !names.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
				{
					names.Add(name.Trim());
				}
			}

			if (names.Count == 0)
			{
				return string.IsNullOrWhiteSpace(vocal.caption) ? vocal.musicVocalType : vocal.caption;
			}

			return string.Join(", ", names);
		}

		private static string GetGameCharacterName(string server, SekaiBestCharacter character)
		{
			if (character == null)
			{
				return null;
			}

			string firstName = character.firstName;
			string givenName = character.givenName;
			if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(givenName))
			{
				firstName = character.firstNameEnglish;
				givenName = character.givenNameEnglish;
			}
			firstName = (firstName ?? string.Empty).Trim();
			givenName = (givenName ?? string.Empty).Trim();
			if (string.IsNullOrEmpty(firstName))
			{
				return givenName;
			}
			if (string.IsNullOrEmpty(givenName))
			{
				return firstName;
			}
			return string.Equals(NormalizeServer(server), "en", StringComparison.Ordinal)
				? firstName + " " + givenName
				: firstName + givenName;
		}

		private static async UniTask<T> GetOptionalJsonAsync<T>(string url, CancellationToken token) where T : class
		{
			try
			{
				return await GetJsonAsync<T>(url, token);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch
			{
				return null;
			}
		}

		private static async UniTask<T> GetJsonAsync<T>(string url, CancellationToken token)
		{
			using UnityWebRequest request = UnityWebRequest.Get(url);
			request.timeout = JsonTimeoutSeconds;
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			await UniTask.WaitUntil(() => operation.isDone, cancellationToken: token);
			token.ThrowIfCancellationRequested();
			if (request.result != UnityWebRequest.Result.Success)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_LOAD_DATA_FAILED_FORMAT"), request.responseCode));
			}

			try
			{
				return JsonConvert.DeserializeObject<T>(request.downloadHandler.text);
			}
			catch (Exception exception)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_PARSE_FAILED_FORMAT"), exception.Message), exception);
			}
		}

		private static async UniTask<bool> ExistsAsync(string url, CancellationToken token)
		{
			if (string.IsNullOrEmpty(url))
			{
				return false;
			}

			using UnityWebRequest request = UnityWebRequest.Head(url);
			request.timeout = HeadTimeoutSeconds;
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			await UniTask.WaitUntil(() => operation.isDone, cancellationToken: token);
			token.ThrowIfCancellationRequested();
			return request.result == UnityWebRequest.Result.Success && request.responseCode >= 200 && request.responseCode < 300;
		}

		private static async UniTask DownloadFileAsync(string url, string path, CancellationToken token)
		{
			string directory = Path.GetDirectoryName(path);
			if (!string.IsNullOrEmpty(directory))
			{
				Directory.CreateDirectory(directory);
			}
			if (File.Exists(path))
			{
				File.Delete(path);
			}

			using UnityWebRequest request = UnityWebRequest.Get(url);
			request.timeout = 0;
			request.downloadHandler = new DownloadHandlerFile(path);
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			await UniTask.WaitUntil(() => operation.isDone, cancellationToken: token);
			token.ThrowIfCancellationRequested();
			if (request.result != UnityWebRequest.Result.Success)
			{
				DeleteTempFile(path);
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_SEKAI_BEST_STATUS_DOWNLOAD_FAILED_FORMAT"), request.responseCode) + ": " + url);
			}
		}

		private static string CreateTempPath(string extension)
		{
			string directory = Path.Combine(Application.temporaryCachePath, "SekaiBest");
			Directory.CreateDirectory(directory);
			return Path.Combine(directory, Guid.NewGuid().ToString("N") + extension);
		}

		private static void DeleteTempFile(string path)
		{
			try
			{
				if (!string.IsNullOrEmpty(path) && File.Exists(path))
				{
					File.Delete(path);
				}
			}
			catch
			{
			}
		}

		private static float MaxFloat(float left, float right)
		{
			return left >= right ? left : right;
		}
	}
}
