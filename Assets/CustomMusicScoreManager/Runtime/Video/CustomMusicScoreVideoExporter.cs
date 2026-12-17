using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using AcbDecoder;
using Cysharp.Threading.Tasks;
using Sekai.Core.Live;
using Sekai.Live;
using Sekai.MusicScoreMaker.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace Sekai.CustomMusicScoreManager
{
	/// <summary>
	/// Records the real live auto play scene to MP4 and mixes the music, the live note SEs,
	/// and the ALL PERFECT SE into the audio track.
	/// </summary>
	public static class CustomMusicScoreVideoExporter
	{
		public const string FfmpegEnvironmentVariable = "FFMPEG_PATH";

		public const int VideoWidth = 1920;

		public const int VideoHeight = 1080;

		public const int Fps = 60;

		public const int JpegQuality = 85;

		private static CustomMusicScoreVideoJob _job;

		private static string _statusMessage;

		private static bool _statusConsumed = true;

		private static string _ffmpegPath;

		private static bool _ffmpegSearched;

		public static bool IsSupported
		{
			get
			{
#if UNITY_EDITOR || UNITY_STANDALONE
				return true;
#else
				return false;
#endif
			}
		}

		public static bool IsBusy => _job != null;

		public static bool IsCapturingLive => _job != null && _job.IsCapturingLive;

		public static bool BeginLive(CustomMusicScoreEntry entry, MusicScore score, string title)
		{
			if (!IsSupported)
			{
				PublishStatus(WordingManager.Get("WORD_CMS_STATUS_VIDEO_EXPORT_UNSUPPORTED"));
				return false;
			}
			if (entry == null || score == null)
			{
				return false;
			}
			if (_job != null)
			{
				PublishStatus(WordingManager.Get("WORD_CMS_STATUS_VIDEO_EXPORT_BUSY"));
				return false;
			}
			if (!TryFindFfmpeg(out _))
			{
				PublishStatus(WordingManager.Get("WORD_CMS_STATUS_FFMPEG_NOT_FOUND"));
				return false;
			}

			SoundManager soundManager = SoundManager.Instance;
			if (soundManager == null || !soundManager.TryGetExternalAudioWavData(entry.AudioCueName, out byte[] musicWavData))
			{
				PublishStatus(WordingManager.Get("WORD_CMS_STATUS_VIDEO_AUDIO_FAILED"));
				return false;
			}

			List<byte[]>[] seBundles = LoadSeBundleCache();
			if (seBundles == null || seBundles.Length == 0)
			{
				PublishStatus(WordingManager.Get("WORD_CMS_STATUS_VIDEO_AUDIO_FAILED"));
				return false;
			}

			string outputPath = BuildOutputPath(title, entry.Manifest != null ? entry.Manifest.id : null);
			GameObject gameObject = new GameObject("CustomMusicScoreVideoExport");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			CustomMusicScoreVideoJob job = gameObject.AddComponent<CustomMusicScoreVideoJob>();
			try
			{
				float chartOffsetSeconds = entry.Manifest != null ? Mathf.Max(0f, entry.Manifest.fillerSec) : 0f;
				double expectedDurationSeconds = EstimateDuration(score, chartOffsetSeconds);
				job.InitializeLive(musicWavData, seBundles, outputPath, expectedDurationSeconds);
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not start the custom chart video export: " + exception.Message);
				UnityEngine.Object.Destroy(gameObject);
				PublishStatus(string.Format(
					CultureInfo.InvariantCulture,
					WordingManager.Get("WORD_CMS_STATUS_VIDEO_EXPORT_FAILED"),
					exception.Message));
				return false;
			}

			_job = job;
			PublishStatus(WordingManager.Get("WORD_CMS_STATUS_VIDEO_PREPARING"));
			return true;
		}

		public static void Cancel()
		{
			_job?.RequestCancel();
		}

		internal static void NotifyLiveMusicStart(BaseLiveController controller)
		{
			_job?.OnLiveMusicStart(controller);
		}

		internal static void NotifyLiveExit()
		{
			_job?.OnLiveExit();
		}

		public static void NotifyStartFailed(string message)
		{
			_job?.FailBeforeStart(message);
		}

		public static bool TryConsumeStatus(out string message)
		{
			if (_statusConsumed || string.IsNullOrEmpty(_statusMessage))
			{
				message = null;
				return false;
			}

			message = _statusMessage;
			_statusConsumed = true;
			return true;
		}

		internal static void PublishStatus(string message)
		{
			_statusMessage = message;
			_statusConsumed = false;
		}

		internal static void OnJobFinished(CustomMusicScoreVideoJob job)
		{
			if (ReferenceEquals(_job, job))
			{
				_job = null;
			}
		}

		private static List<byte[]>[] LoadSeBundleCache()
		{
			SoundManager soundManager = SoundManager.Instance;
			if (soundManager == null)
			{
				return null;
			}

			string tapSeBundle = "live/tap_se/" + LiveConfig.NoteSeName;
			string[] bundleNames =
			{
				tapSeBundle,
				"live/tap_se/custom01",
				"live/tap_se/custom02",
				"live/sound/live_se/default"
			};
			List<List<byte[]>> bundles = new List<List<byte[]>>();
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string bundleName in bundleNames)
			{
				if (!seen.Add(bundleName))
				{
					continue;
				}
				bundles.Add(soundManager.GetAcbDataForBundle(bundleName));
			}
			return bundles.ToArray();
		}

		private static double EstimateDuration(MusicScore score, float chartOffsetSeconds)
		{
			float lastNote = 0f;
			if (score?.NoteArray != null)
			{
				foreach (NoteBase note in score.NoteArray)
				{
					if (note == null)
					{
						continue;
					}
					lastNote = Mathf.Max(lastNote, note.MusicScoreInfo.time);
					if (note.NoteList == null)
					{
						continue;
					}
					for (int i = 1; i < note.NoteList.Count; i++)
					{
						NoteBase child = note.NoteList[i];
						if (child != null)
						{
							lastNote = Mathf.Max(lastNote, child.MusicScoreInfo.time);
						}
					}
				}
			}

			return Math.Max(10.0, Mathf.Max(0f, chartOffsetSeconds) + lastNote + 8.0);
		}

		private static string BuildOutputPath(string title, string id)
		{
			string root = null;
			try
			{
				string videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
				root = !string.IsNullOrEmpty(videos)
					? Path.Combine(videos, "Custom SEKAI")
					: Path.Combine(Application.persistentDataPath, "Custom SEKAI Exports");
				Directory.CreateDirectory(root);
			}
			catch (Exception)
			{
				root = Path.Combine(Application.persistentDataPath, "Custom SEKAI Exports");
				Directory.CreateDirectory(root);
			}

			string name = string.IsNullOrWhiteSpace(title) ? "custom_chart" : title.Trim();
			foreach (char invalid in Path.GetInvalidFileNameChars())
			{
				name = name.Replace(invalid, '_');
			}
			if (name.Length > 80)
			{
				name = name.Substring(0, 80);
			}
			if (string.IsNullOrWhiteSpace(name))
			{
				name = "custom_chart";
			}

			string suffix = string.IsNullOrWhiteSpace(id) ? string.Empty : "_" + id.Trim();
			string basePath = Path.Combine(root, name + suffix);
			string path = basePath + ".mp4";
			int index = 1;
			while (File.Exists(path))
			{
				path = basePath + " (" + index.ToString(CultureInfo.InvariantCulture) + ").mp4";
				index++;
			}
			return path;
		}

		public static bool TryFindFfmpeg(out string ffmpegPath)
		{
			if (_ffmpegSearched)
			{
				ffmpegPath = _ffmpegPath;
				return !string.IsNullOrEmpty(ffmpegPath);
			}

			_ffmpegSearched = true;
			ffmpegPath = null;
#if UNITY_EDITOR || UNITY_STANDALONE
			string exeName = Application.platform == RuntimePlatform.WindowsEditor
				|| Application.platform == RuntimePlatform.WindowsPlayer
				? "ffmpeg.exe"
				: "ffmpeg";
			List<string> candidates = new List<string>();

			string environmentPath = Environment.GetEnvironmentVariable(FfmpegEnvironmentVariable);
			environmentPath = string.IsNullOrWhiteSpace(environmentPath) ? null : environmentPath.Trim().Trim('"');
			if (!string.IsNullOrWhiteSpace(environmentPath))
			{
				if (Directory.Exists(environmentPath))
				{
					candidates.Add(Path.Combine(environmentPath, exeName));
					candidates.Add(Path.Combine(environmentPath, "bin", exeName));
				}
				else
				{
					candidates.Add(environmentPath);
				}
			}

			string baseDirectory = Path.GetDirectoryName(Application.dataPath);
			if (!string.IsNullOrEmpty(baseDirectory))
			{
				candidates.Add(Path.Combine(baseDirectory, exeName));
			}
			if (!string.IsNullOrEmpty(Application.streamingAssetsPath))
			{
				candidates.Add(Path.Combine(Application.streamingAssetsPath, exeName));
				candidates.Add(Path.Combine(Application.streamingAssetsPath, "ffmpeg", exeName));
			}
			candidates.Add(Path.Combine(Application.persistentDataPath, exeName));
			candidates.Add(Path.Combine(Directory.GetCurrentDirectory(), exeName));
			string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			if (!string.IsNullOrEmpty(localAppData))
			{
				candidates.Add(Path.Combine(localAppData, "Microsoft", "WinGet", "Links", exeName));
				string wingetPackages = Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");
				try
				{
					if (Directory.Exists(wingetPackages))
					{
						foreach (string packageDirectory in Directory.GetDirectories(wingetPackages, "Gyan.FFmpeg*"))
						{
							foreach (string candidate in Directory.GetFiles(packageDirectory, exeName, SearchOption.AllDirectories))
							{
								candidates.Add(candidate);
							}
						}
					}
				}
				catch (Exception)
				{
					// The WinGet folders are only a fallback.
				}
			}

			string pathVariable = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
			foreach (string directory in pathVariable.Split(Path.PathSeparator))
			{
				if (!string.IsNullOrWhiteSpace(directory))
				{
					candidates.Add(Path.Combine(directory.Trim(), exeName));
				}
			}

			foreach (string candidate in candidates)
			{
				if (string.IsNullOrEmpty(candidate) || !File.Exists(candidate))
				{
					continue;
				}
				if (VerifyFfmpeg(candidate))
				{
					_ffmpegPath = candidate;
					ffmpegPath = candidate;
					return true;
				}
			}

			if (VerifyFfmpeg(exeName))
			{
				_ffmpegPath = exeName;
				ffmpegPath = exeName;
				return true;
			}
#endif
			return false;
		}

		private static bool VerifyFfmpeg(string fileName)
		{
			return TryRunProcess(fileName, "-version", null, TimeSpan.FromSeconds(10), out _);
		}

		internal static bool TryRunProcess(string fileName, string arguments, string workingDirectory, TimeSpan timeout, out string error)
		{
			error = null;
#if UNITY_EDITOR || UNITY_STANDALONE
			try
			{
				ProcessStartInfo startInfo = new ProcessStartInfo
				{
					FileName = fileName,
					Arguments = arguments,
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					StandardOutputEncoding = Encoding.UTF8,
					StandardErrorEncoding = Encoding.UTF8
				};
				if (!string.IsNullOrEmpty(workingDirectory))
				{
					startInfo.WorkingDirectory = workingDirectory;
				}

				using (Process process = new Process { StartInfo = startInfo })
				{
					StringBuilder standardError = new StringBuilder();
					process.ErrorDataReceived += (sender, eventArgs) =>
					{
						if (eventArgs.Data != null)
						{
							lock (standardError)
							{
								standardError.AppendLine(eventArgs.Data);
							}
						}
					};
					process.OutputDataReceived += (sender, eventArgs) => { };
					if (!process.Start())
					{
						error = "Could not start " + fileName;
						return false;
					}

					process.BeginErrorReadLine();
					process.BeginOutputReadLine();
					if (!process.WaitForExit((int)timeout.TotalMilliseconds))
					{
						try
						{
							process.Kill();
						}
						catch
						{
							// The process may already be gone.
						}
						error = fileName + " timed out.";
						return false;
					}

					process.WaitForExit();
					if (process.ExitCode != 0)
					{
						lock (standardError)
						{
							error = standardError.ToString();
						}
						if (string.IsNullOrEmpty(error))
						{
							error = fileName + " exited with code " + process.ExitCode;
						}
						return false;
					}
					return true;
				}
			}
			catch (Exception exception)
			{
				error = exception.Message;
				return false;
			}
#else
			return false;
#endif
		}
	}

	internal sealed class CustomMusicScoreVideoJob : MonoBehaviour
	{
		private const float StartTimeoutSeconds = 90f;

		// Sample a little faster than the output rate when the display allows it, so the writer
		// always finds a frame that is close to each 1/60 s slot instead of holding one.
		private const double MinimumFrameInterval = 1.0 / (CustomMusicScoreVideoExporter.Fps + 12.0);

		private const int MaxReadbacksInFlight = 3;

		private const int MaxQueuedFrames = 5;

		private static readonly HashSet<string> RecordedCueNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			LiveSoundDefine.SE_LIVE_PERFECT,
			LiveSoundDefine.SE_LIVE_CRITICAL,
			LiveSoundDefine.SE_LIVE_LONG,
			LiveSoundDefine.SE_LIVE_LONG_CRITICAL,
			LiveSoundDefine.SE_LIVE_FLICK,
			LiveSoundDefine.SE_LIVE_FLICK_CRITICAL,
			LiveSoundDefine.SE_LIVE_CONNECT,
			LiveSoundDefine.SE_LIVE_CONNECT_CRITICAL,
			LiveSoundDefine.SE_LIVE_FRICTION,
			LiveSoundDefine.SE_LIVE_FRICTION_CRITICAL,
			LiveSoundDefine.SE_LIVE_ALL_PERFECT
		};

		// These cues are held while a long note is active and stopped at its tail.
		private static readonly HashSet<string> HeldCueNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			LiveSoundDefine.SE_LIVE_LONG,
			LiveSoundDefine.SE_LIVE_LONG_CRITICAL
		};

		private CustomMusicScoreVideoFrameWriter _frameWriter;

		private int _capturedFrameCount;

		private int _readbacksInFlight;

		private readonly List<CustomMusicScoreVideoSeEvent> _seEvents = new List<CustomMusicScoreVideoSeEvent>();

		// Long note SEs play until the note tail. The playback id links the start event
		// to the stop request that the live scene sends at that tail.
		private readonly Dictionary<uint, CustomMusicScoreVideoSeEvent> _activeHeldSePlaybacks = new Dictionary<uint, CustomMusicScoreVideoSeEvent>();

		private byte[] _musicWavData;

		private List<byte[]>[] _seBundles;

		private string _outputPath;

		private string _tempDirectory;

		private string _frameDirectory;

		private double _expectedDurationSeconds;

		private RenderTexture _liveTexture;

		private Texture2D _frameTexture;

		private Camera _liveCamera;

		private RenderTexture _cameraOriginalTarget;

		private BaseLiveController _liveController;

		private Coroutine _captureCoroutine;

		private bool _musicStarted;

		private bool _finished;

		private bool _cleaned;

		private bool _cancelRequested;

		private bool _subscribedToSe;

		private double _lastCapturedTime = -1.0;

		private float _createdRealtime;

		private TextMeshProUGUI _statusText;

		private RectTransform _progressFill;

		private RawImage _previewImage;

		private Button _cancelButton;

		private Button _closeButton;

		private Button _openFolderButton;

		private TMP_FontAsset _fontBold;

		private TMP_FontAsset _fontNormal;

		public bool IsCapturingLive => _musicStarted && !_finished && !_cancelRequested;

		public void InitializeLive(byte[] musicWavData, List<byte[]>[] seBundles, string outputPath, double expectedDurationSeconds)
		{
			_musicWavData = musicWavData;
			_seBundles = seBundles;
			_outputPath = outputPath;
			_tempDirectory = Path.Combine(
				Application.temporaryCachePath,
				"CustomMusicScoreVideo",
				DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
			_frameDirectory = Path.Combine(_tempDirectory, "frames");
			Directory.CreateDirectory(_frameDirectory);

			_liveTexture = new RenderTexture(
				CustomMusicScoreVideoExporter.VideoWidth,
				CustomMusicScoreVideoExporter.VideoHeight,
				24,
				RenderTextureFormat.ARGB32)
			{
				name = "CustomMusicScoreLivePreview",
				useMipMap = false,
				antiAliasing = 1
			};
			_liveTexture.Create();
			RenderTexture previous = RenderTexture.active;
			RenderTexture.active = _liveTexture;
			try
			{
				GL.Clear(true, true, Color.black);
			}
			finally
			{
				RenderTexture.active = previous;
			}

			_expectedDurationSeconds = expectedDurationSeconds;
			_frameWriter = new CustomMusicScoreVideoFrameWriter(
				_frameDirectory,
				CustomMusicScoreVideoExporter.Fps,
				CustomMusicScoreVideoExporter.VideoWidth,
				CustomMusicScoreVideoExporter.VideoHeight,
				CustomMusicScoreVideoExporter.JpegQuality);
			_fontBold = LoadFont("font/FOT-RodinNTLGPro-EB SDF_Base", "font/FOT-RodinNTLGPro-EB SDF_Dynamic");
			_fontNormal = LoadFont("font/FOT-RodinNTLGPro-DB SDF_Base", "font/FOT-RodinNTLGPro-DB SDF_Dynamic");
			BuildModal();
			SoundManager.IngameSePlaybackStarted += OnIngameSePlaybackStarted;
			SoundManager.IngameSePlaybackStopped += OnIngameSePlaybackStopped;
			_subscribedToSe = true;
			_createdRealtime = Time.realtimeSinceStartup;
			SetStatus(L("WORD_CMS_STATUS_VIDEO_PREPARING", "Preparing video export..."));
		}

		public void OnLiveMusicStart(BaseLiveController controller)
		{
			if (_finished)
			{
				controller?.Exit();
				return;
			}
			if (_cancelRequested)
			{
				controller?.Exit();
				return;
			}
			if (_musicStarted)
			{
				return;
			}
			if (controller == null)
			{
				FailBeforeStart(L("WORD_CMS_STATUS_VIDEO_LIVE_START_FAILED", "Live auto play did not start."));
				return;
			}

			Camera camera = controller.BaseCamera;
			if (camera == null)
			{
				FailBeforeStart(L("WORD_CMS_STATUS_VIDEO_LIVE_START_FAILED", "Live auto play did not start."));
				controller.Exit();
				return;
			}

			_liveController = controller;
			_liveCamera = camera;
			_cameraOriginalTarget = camera.targetTexture;
			camera.targetTexture = _liveTexture;
			_musicStarted = true;
			if (_cancelButton != null)
			{
				_cancelButton.interactable = true;
			}
			SetProgress(0.05f);
			SetStatus(string.Format(
				CultureInfo.InvariantCulture,
				L("WORD_CMS_VIDEO_EXPORT_RENDERING_FORMAT", "Recording live auto play... {0}%"),
				0));
			_captureCoroutine = StartCoroutine(CaptureLoop());
		}

		public void OnLiveExit()
		{
			if (_finished)
			{
				return;
			}

			StopCaptureLoop();
			RestoreCamera();
			_liveController = null;
			_musicStarted = false;

			if (_cancelRequested)
			{
				CleanupCanceled();
				return;
			}
			if (_frameWriter == null || _frameWriter.CapturedCount < 2)
			{
				FailAndStop(L("WORD_CMS_STATUS_VIDEO_NO_FRAMES", "No video frames were recorded."));
				return;
			}

			_finished = true;
			FinalizeAsync().Forget();
		}

		public void FailBeforeStart(string message)
		{
			if (_finished)
			{
				return;
			}
			_finished = true;
			StopCaptureLoop();
			RestoreCamera();
			ShowFailure(message);
			PublishStatus(message);
			UnsubscribeFromSe();
			CleanupTemporaryFiles();
		}

		private void FailAndStop(string message)
		{
			if (_cleaned)
			{
				return;
			}
			_finished = true;
			_musicStarted = false;
			_liveController = null;
			StopCaptureLoop();
			RestoreCamera();
			ShowFailure(message);
			PublishStatus(message);
			UnsubscribeFromSe();
			CleanupTemporaryFiles();
			CustomMusicScoreVideoExporter.OnJobFinished(this);
		}

		private void Update()
		{
			if (_musicStarted && !_finished && !_cancelRequested && _liveController == null)
			{
				OnLiveExit();
				return;
			}
			if (_finished || _cancelRequested || _musicStarted)
			{
				return;
			}
			if (Time.realtimeSinceStartup - _createdRealtime < StartTimeoutSeconds)
			{
				return;
			}

			FailBeforeStart(L("WORD_CMS_STATUS_VIDEO_LIVE_START_FAILED", "Live auto play did not start."));
			_liveController?.Exit();
		}

		private double GetLiveTimeSeconds()
		{
			double audioTime = SoundManager.Instance.GetAudioSyncedUnityTimer() / 1000.0;
			double controllerTime = _liveController != null ? _liveController.CurrentMusicTimeSeconds : 0.0;
			return Math.Max(audioTime, controllerTime);
		}

		private void OnIngameSePlaybackStarted(string cueName, uint playbackId)
		{
			if (!_musicStarted || _finished || _cancelRequested || _liveController == null)
			{
				return;
			}
			if (string.IsNullOrEmpty(cueName) || !RecordedCueNames.Contains(cueName))
			{
				return;
			}

			double time = GetLiveTimeSeconds();
			if (time < 0.0)
			{
				return;
			}
			CustomMusicScoreVideoSeEvent soundEffect = new CustomMusicScoreVideoSeEvent(cueName, time);
			_seEvents.Add(soundEffect);
			if (playbackId != 0 && HeldCueNames.Contains(cueName))
			{
				_activeHeldSePlaybacks[playbackId] = soundEffect;
			}
		}

		private void OnIngameSePlaybackStopped(string cueName, uint playbackId)
		{
			if (_cancelRequested)
			{
				return;
			}
			if (!_activeHeldSePlaybacks.TryGetValue(playbackId, out CustomMusicScoreVideoSeEvent soundEffect))
			{
				return;
			}
			_activeHeldSePlaybacks.Remove(playbackId);

			// Cut the held SE where the live scene released the long note.
			double time = GetLiveTimeSeconds();
			soundEffect.EndMusicTime = Math.Max(soundEffect.MusicTime, time);
		}

		private IEnumerator CaptureLoop()
		{
			while (!_finished && !_cancelRequested)
			{
				yield return new WaitForEndOfFrame();
				if (_finished || _cancelRequested || _liveController == null)
				{
					yield break;
				}

				if (_frameWriter == null || _frameWriter.HasError)
				{
					BaseLiveController failedController = _liveController;
					FailAndStop(L("WORD_CMS_STATUS_VIDEO_NO_FRAMES", "No video frames were recorded."));
					failedController?.Exit();
					yield break;
				}

				double time = GetLiveTimeSeconds();
				if (time <= 0.0)
				{
					continue;
				}
				if (_lastCapturedTime >= 0.0 && time - _lastCapturedTime < MinimumFrameInterval)
				{
					continue;
				}

				if (!CaptureLiveFrame(time))
				{
					BaseLiveController failedController = _liveController;
					FailAndStop(L("WORD_CMS_STATUS_VIDEO_NO_FRAMES", "No video frames were recorded."));
					failedController?.Exit();
					yield break;
				}

				_lastCapturedTime = time;
				_capturedFrameCount++;
				float progress = Mathf.Clamp01((float)(time / _expectedDurationSeconds));
				SetProgress(0.05f + progress * 0.90f);
				if ((_capturedFrameCount % 3) == 0)
				{
					SetStatus(string.Format(
						CultureInfo.InvariantCulture,
						L("WORD_CMS_VIDEO_EXPORT_RENDERING_FORMAT", "Recording live auto play... {0}%"),
						Mathf.RoundToInt(progress * 100f)));
				}
			}
		}

		// Hands the finished frame to the background writer, which puts every frame on an exact
		// 1/60 s timeline. The readback and the JPEG encode stay off the main thread, so the live
		// scene keeps rendering at full speed while it is recorded.
		private bool CaptureLiveFrame(double time)
		{
			if (SystemInfo.supportsAsyncGPUReadback)
			{
				if (_frameWriter.QueueLength >= MaxQueuedFrames || _readbacksInFlight >= MaxReadbacksInFlight)
				{
					return true;
				}

				_readbacksInFlight++;
				UnityEngine.Rendering.AsyncGPUReadback.Request(
					_liveTexture,
					0,
					TextureFormat.RGBA32,
					request => OnReadbackCompleted(request, time));
				return true;
			}

			return CaptureLiveFrameSynchronously(time);
		}

		private void OnReadbackCompleted(UnityEngine.Rendering.AsyncGPUReadbackRequest request, double time)
		{
			_readbacksInFlight = Mathf.Max(0, _readbacksInFlight - 1);
			if (_finished || _cancelRequested || _frameWriter == null)
			{
				return;
			}
			if (request.hasError)
			{
				Debug.LogWarning("Custom chart live frame readback failed.");
				return;
			}

			byte[] buffer = _frameWriter.RentRawBuffer(
				CustomMusicScoreVideoExporter.VideoWidth * CustomMusicScoreVideoExporter.VideoHeight * 4);
			request.GetData<byte>().CopyTo(buffer);
			_frameWriter.EnqueueRawFrame(time, buffer);
		}

		private bool CaptureLiveFrameSynchronously(double time)
		{
			try
			{
				if (_frameTexture == null)
				{
					_frameTexture = new Texture2D(
						CustomMusicScoreVideoExporter.VideoWidth,
						CustomMusicScoreVideoExporter.VideoHeight,
						TextureFormat.RGB24,
						false)
					{
						name = "CustomMusicScoreLiveFrame"
					};
				}

				RenderTexture previous = RenderTexture.active;
				RenderTexture.active = _liveTexture;
				try
				{
					_frameTexture.ReadPixels(
						new Rect(0f, 0f, _liveTexture.width, _liveTexture.height),
						0,
						0,
						false);
					_frameTexture.Apply(false, false);
				}
				finally
				{
					RenderTexture.active = previous;
				}

				byte[] jpeg = _frameTexture.EncodeToJPG(CustomMusicScoreVideoExporter.JpegQuality);
				if (jpeg == null || jpeg.Length == 0)
				{
					return false;
				}

				_frameWriter.EnqueueJpegFrame(time, jpeg);
				return true;
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Custom chart live frame capture failed: " + exception.Message);
				return false;
			}
		}

		private void StopCaptureLoop()
		{
			if (_captureCoroutine != null)
			{
				StopCoroutine(_captureCoroutine);
				_captureCoroutine = null;
			}
		}

		private void RestoreCamera()
		{
			if (_liveCamera == null)
			{
				return;
			}
			try
			{
				_liveCamera.targetTexture = _cameraOriginalTarget;
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not restore the live camera after export: " + exception.Message);
			}
			_liveCamera = null;
			_cameraOriginalTarget = null;
		}

		private void UnsubscribeFromSe()
		{
			if (!_subscribedToSe)
			{
				return;
			}
			SoundManager.IngameSePlaybackStarted -= OnIngameSePlaybackStarted;
			SoundManager.IngameSePlaybackStopped -= OnIngameSePlaybackStopped;
			_activeHeldSePlaybacks.Clear();
			_subscribedToSe = false;
		}

		public void RequestCancel()
		{
			if (_finished)
			{
				return;
			}

			_cancelRequested = true;
			StopCaptureLoop();
			RestoreCamera();
			CleanupCanceled();
			BaseLiveController controller = _liveController;
			_liveController = null;
			controller?.Exit();
		}

		private void CleanupCanceled()
		{
			_finished = true;
			SetProgress(0f);
			SetStatus(L("WORD_CMS_STATUS_VIDEO_CANCELED", "Export cancelled."));
			PublishStatus(L("WORD_CMS_STATUS_VIDEO_CANCELED", "Export cancelled."));
			if (_cancelButton != null)
			{
				_cancelButton.gameObject.SetActive(false);
			}
			if (_closeButton != null)
			{
				_closeButton.gameObject.SetActive(true);
			}
			if (_openFolderButton != null)
			{
				_openFolderButton.gameObject.SetActive(false);
			}
			UnsubscribeFromSe();
			CleanupTemporaryFiles();
			CustomMusicScoreVideoExporter.OnJobFinished(this);
		}

		private async UniTaskVoid FinalizeAsync()
		{
			if (_cancelButton != null)
			{
				_cancelButton.gameObject.SetActive(false);
			}

			CustomMusicScoreVideoFrameWriter writer = _frameWriter;
			try
			{
				if (writer == null)
				{
					FailAndStop(L("WORD_CMS_STATUS_VIDEO_NO_FRAMES", "No video frames were recorded."));
					return;
				}
				if (!CustomMusicScoreVideoExporter.TryFindFfmpeg(out string ffmpegPath))
				{
					FailAndStop(L("WORD_CMS_STATUS_FFMPEG_NOT_FOUND", "ffmpeg not found."));
					return;
				}

				string audioPath = Path.Combine(_tempDirectory, "audio.wav");
				SetProgress(0.94f);
				SetStatus(L("WORD_CMS_STATUS_VIDEO_ENCODING", "Encoding MP4 with ffmpeg..."));

				// Wait until every frame of the fixed frame rate sequence is written.
				int frameCount = 0;
				double firstFrameOffset = 0.0;
				string writerError = null;
				await UniTask.RunOnThreadPool(() =>
				{
					writer.Complete();
					frameCount = writer.FrameCount;
					firstFrameOffset = writer.FirstFrameTime;
					writerError = writer.Error;
				});
				if (!string.IsNullOrEmpty(writerError))
				{
					FailAndStop(string.Format(
						CultureInfo.InvariantCulture,
						L("WORD_CMS_STATUS_VIDEO_EXPORT_FAILED", "MP4 export failed: {0}"),
						writerError));
					return;
				}
				if (frameCount < 2)
				{
					FailAndStop(L("WORD_CMS_STATUS_VIDEO_NO_FRAMES", "No video frames were recorded."));
					return;
				}

				ApplicationLocalSettings localSettings = ApplicationLocalSettings.LoadFromStorage();
				ApplicationLocalSettings.VolumeSettings liveVolume = localSettings.LiveVolume ?? localSettings.SetupLiveVolume();
				List<CustomMusicScoreVideoSeEvent> events = new List<CustomMusicScoreVideoSeEvent>(_seEvents);
				double videoDurationSeconds = frameCount / (double)CustomMusicScoreVideoExporter.Fps;
				bool audioReady = await UniTask.RunOnThreadPool(() => CustomMusicScoreVideoAudioMixer.Build(
					audioPath,
					_musicWavData,
					_seBundles,
					events,
					firstFrameOffset,
					videoDurationSeconds,
					Mathf.Clamp01(liveVolume.Bgm),
					Mathf.Clamp01(liveVolume.Se)));
				if (!audioReady)
				{
					string message = L("WORD_CMS_STATUS_VIDEO_AUDIO_FAILED", "Could not mix the music and sound effects.");
					FailAndStop(message);
					return;
				}

				SetProgress(0.98f);
				bool encoded = await EncodeAsync(ffmpegPath, audioPath);
				if (!encoded || !File.Exists(_outputPath))
				{
					string message = string.Format(
						CultureInfo.InvariantCulture,
						L("WORD_CMS_STATUS_VIDEO_EXPORT_FAILED", "MP4 export failed: {0}"),
						Path.GetFileName(_outputPath));
					FailAndStop(message);
					return;
				}

				SetProgress(1f);
				string saved = string.Format(
					CultureInfo.InvariantCulture,
					L("WORD_CMS_STATUS_VIDEO_EXPORTED_FORMAT", "Exported MP4: {0}"),
					_outputPath);
				ShowSuccess(saved);
				PublishStatus(saved);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				string message = string.Format(
					CultureInfo.InvariantCulture,
					L("WORD_CMS_STATUS_VIDEO_EXPORT_FAILED", "MP4 export failed: {0}"),
					exception.Message);
				FailAndStop(message);
			}
			finally
			{
				UnsubscribeFromSe();
				CleanupTemporaryFiles();
				CustomMusicScoreVideoExporter.OnJobFinished(this);
			}
		}

		private async UniTask<bool> EncodeAsync(string ffmpegPath, string audioPath)
		{
			// The frame directory holds one JPEG per 1/60 s of music time, so the image sequence
			// input gives a constant 60 fps video without any duplicate or dropped frame.
			string arguments = string.Format(
				CultureInfo.InvariantCulture,
				"-y -hide_banner -loglevel error -framerate {0} -start_number 0 -i \"{1}\" -i \"{2}\" -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart -shortest -r {0} \"{3}\"",
				CustomMusicScoreVideoExporter.Fps,
				Path.GetFileName(_frameDirectory) + "/frame_%06d.jpg",
				Path.GetFileName(audioPath),
				_outputPath);

			string processError = string.Empty;
			bool success = await UniTask.RunOnThreadPool(() => CustomMusicScoreVideoExporter.TryRunProcess(
				ffmpegPath,
				arguments,
				_tempDirectory,
				TimeSpan.FromMinutes(30),
				out processError));
			if (!success)
			{
				Debug.LogWarning("ffmpeg video encoding failed: " + processError);
			}
			return success;
		}

		private void BuildModal()
		{
			GameObject canvasObject = new GameObject("ExportModal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
			canvasObject.transform.SetParent(transform, false);
			Canvas modalCanvas = canvasObject.GetComponent<Canvas>();
			modalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
			modalCanvas.sortingOrder = 30000;
			CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
			scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			scaler.referenceResolution = new Vector2(1920f, 1080f);
			scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			scaler.matchWidthOrHeight = 0.5f;
			RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
			canvasRect.anchorMin = Vector2.zero;
			canvasRect.anchorMax = Vector2.one;
			canvasRect.offsetMin = Vector2.zero;
			canvasRect.offsetMax = Vector2.zero;

			Image overlay = CreateImage("Overlay", canvasRect, new Vector2(1920f, 1080f), Vector2.zero, new Color32(0, 0, 0, 255));
			overlay.raycastTarget = true;
			overlay.rectTransform.anchorMin = Vector2.zero;
			overlay.rectTransform.anchorMax = Vector2.one;
			overlay.rectTransform.offsetMin = Vector2.zero;
			overlay.rectTransform.offsetMax = Vector2.zero;
			RectTransform panel = CreateImage("Panel", canvasRect, new Vector2(1400f, 900f), Vector2.zero, new Color32(27, 31, 39, 255)).rectTransform;
			CreateImage("PanelTop", panel, new Vector2(1400f, 4f), new Vector2(0f, 448f), new Color32(255, 120, 180, 160));

			TextMeshProUGUI titleText = CreateText("ModalTitle", panel, L("WORD_CMS_DIALOG_EXPORT_MP4", "Export Auto Play MP4"), 38f, _fontBold, TextAlignmentOptions.Left, new Color32(255, 255, 255, 255));
			SetRect(titleText.rectTransform, new Vector2(1240f, 52f), new Vector2(0f, 390f), new Vector2(0.5f, 0.5f));

			GameObject previewObject = new GameObject("PreviewImage", typeof(RectTransform), typeof(RawImage));
			previewObject.transform.SetParent(panel, false);
			RectTransform previewRect = previewObject.GetComponent<RectTransform>();
			SetRect(previewRect, new Vector2(1180f, 663.75f), new Vector2(0f, 40f), new Vector2(0.5f, 0.5f));
			_previewImage = previewObject.GetComponent<RawImage>();
			_previewImage.texture = _liveTexture;
			_previewImage.color = Color.white;
			_previewImage.raycastTarget = false;

			Image progressBack = CreateImage("ModalProgressBack", panel, new Vector2(1180f, 14f), new Vector2(0f, -330f), new Color32(255, 255, 255, 38));
			RectTransform fill = CreateImage("ModalProgressFill", progressBack.rectTransform, new Vector2(0f, 14f), new Vector2(0f, 0f), new Color32(255, 120, 180, 255)).rectTransform;
			fill.anchorMin = new Vector2(0f, 0.5f);
			fill.anchorMax = new Vector2(0f, 0.5f);
			fill.pivot = new Vector2(0f, 0.5f);
			_progressFill = fill;

			_statusText = CreateText("ModalStatus", panel, L("WORD_CMS_STATUS_VIDEO_PREPARING", "Preparing video export..."), 22f, _fontNormal, TextAlignmentOptions.Left, new Color32(206, 212, 224, 255));
			SetRect(_statusText.rectTransform, new Vector2(1180f, 58f), new Vector2(0f, -376f), new Vector2(0.5f, 0.5f));
			_statusText.enableWordWrapping = true;
			_statusText.overflowMode = TextOverflowModes.Ellipsis;

			_cancelButton = CreateModalButton(panel, "Cancel", L("WORD_CMS_CANCEL", "Cancel"), new Vector2(160f, 52f), new Vector2(360f, -410f), new Color32(110, 49, 57, 255), RequestCancel);
			_cancelButton.interactable = false;
			_openFolderButton = CreateModalButton(panel, "OpenFolder", L("WORD_CMS_OPEN_FOLDER", "Open Folder"), new Vector2(220f, 52f), new Vector2(220f, -410f), new Color32(45, 88, 112, 255), OpenOutputFolder);
			_closeButton = CreateModalButton(panel, "Close", L("WORD_CMS_CLOSE", "Close"), new Vector2(160f, 52f), new Vector2(360f, -410f), new Color32(52, 61, 72, 255), CloseModal);
			_openFolderButton.gameObject.SetActive(false);
			_closeButton.gameObject.SetActive(false);

			SetLayerRecursively(canvasObject, 5);
			SetProgress(0f);
		}

		private static TMP_FontAsset LoadFont(string basePath, string fallbackPath)
		{
			TMP_FontAsset font = Resources.Load<TMP_FontAsset>(basePath);
			if (font == null)
			{
				font = TMP_Settings.defaultFontAsset;
			}
			TMP_FontAsset fallback = Resources.Load<TMP_FontAsset>(fallbackPath);
			if (font != null && fallback != null)
			{
				if (font.fallbackFontAssetTable == null)
				{
					font.fallbackFontAssetTable = new List<TMP_FontAsset>();
				}
				if (!font.fallbackFontAssetTable.Contains(fallback))
				{
					font.fallbackFontAssetTable.Add(fallback);
				}
			}
			return font;
		}

		private static void SetLayerRecursively(GameObject gameObject, int layer)
		{
			gameObject.layer = layer;
			foreach (Transform child in gameObject.transform)
			{
				SetLayerRecursively(child.gameObject, layer);
			}
		}

		private static Image CreateImage(string name, Transform parent, Vector2 size, Vector2 position, Color color)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
			gameObject.transform.SetParent(parent, false);
			Image image = gameObject.GetComponent<Image>();
			image.color = color;
			image.raycastTarget = false;
			RectTransform rect = gameObject.GetComponent<RectTransform>();
			SetRect(rect, size, position, new Vector2(0.5f, 0.5f));
			return image;
		}

		private static TextMeshProUGUI CreateText(string name, Transform parent, string value, float fontSize, TMP_FontAsset font, TextAlignmentOptions alignment, Color color)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
			gameObject.transform.SetParent(parent, false);
			TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
			if (font != null)
			{
				text.font = font;
			}
			text.fontSize = fontSize;
			text.color = color;
			text.alignment = alignment;
			text.text = value;
			text.raycastTarget = false;
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			return text;
		}

		private static void SetRect(RectTransform rect, Vector2 size, Vector2 position, Vector2 anchor)
		{
			rect.anchorMin = anchor;
			rect.anchorMax = anchor;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.sizeDelta = size;
			rect.anchoredPosition = position;
		}

		private Button CreateModalButton(Transform parent, string name, string label, Vector2 size, Vector2 position, Color color, UnityEngine.Events.UnityAction onClick)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
			gameObject.transform.SetParent(parent, false);
			RectTransform rect = gameObject.GetComponent<RectTransform>();
			SetRect(rect, size, position, new Vector2(0.5f, 0.5f));
			Image image = gameObject.GetComponent<Image>();
			image.color = color;
			image.raycastTarget = true;
			int radius = Mathf.RoundToInt(Mathf.Clamp(size.y * 0.5f, 5f, 20f));
			image.sprite = ScreenLayerCustomMusicScoreManager.GetRoundedSprite(radius);
			image.type = Image.Type.Sliced;
			Button button = gameObject.GetComponent<Button>();
			button.targetGraphic = image;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
			colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
			colors.disabledColor = new Color(0.45f, 0.45f, 0.6f, 0.6f);
			button.colors = colors;
			button.onClick.AddListener(onClick);
			TextMeshProUGUI text = CreateText("Label", rect, label, 22f, _fontBold, TextAlignmentOptions.Center, Color.white);
			SetRect(text.rectTransform, size, Vector2.zero, new Vector2(0.5f, 0.5f));
			return button;
		}

		private void SetStatus(string message)
		{
			if (_statusText != null)
			{
				_statusText.text = message;
			}
		}

		private void SetProgress(float value)
		{
			if (_progressFill != null)
			{
				_progressFill.sizeDelta = new Vector2(1180f * Mathf.Clamp01(value), 14f);
			}
		}

		private void PublishStatus(string message)
		{
			CustomMusicScoreVideoExporter.PublishStatus(message);
		}

		private void ShowSuccess(string message)
		{
			SetProgress(1f);
			SetStatus(message);
			if (_cancelButton != null)
			{
				_cancelButton.gameObject.SetActive(false);
			}
			if (_closeButton != null)
			{
				_closeButton.gameObject.SetActive(true);
			}
			if (_openFolderButton != null)
			{
				_openFolderButton.gameObject.SetActive(true);
			}
		}

		private void ShowFailure(string message)
		{
			SetStatus(message);
			if (_cancelButton != null)
			{
				_cancelButton.gameObject.SetActive(false);
			}
			if (_closeButton != null)
			{
				_closeButton.gameObject.SetActive(true);
			}
			if (_openFolderButton != null)
			{
				_openFolderButton.gameObject.SetActive(false);
			}
		}

		private void OpenOutputFolder()
		{
#if UNITY_EDITOR || UNITY_STANDALONE
			try
			{
				if (Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer)
				{
					Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + _outputPath + "\"")
					{
						UseShellExecute = true
					});
				}
				else
				{
					Application.OpenURL("file://" + Path.GetDirectoryName(_outputPath));
				}
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not open the export folder: " + exception.Message);
			}
#endif
		}

		private void CloseModal()
		{
			Cleanup();
			UnityEngine.Object.Destroy(gameObject);
		}

		private void Cleanup()
		{
			if (_cleaned)
			{
				return;
			}
			_cleaned = true;
			_finished = true;
			_liveController = null;
			StopCaptureLoop();
			RestoreCamera();
			UnsubscribeFromSe();
			CleanupTemporaryFiles();
			if (_liveTexture != null)
			{
				_liveTexture.Release();
				UnityEngine.Object.Destroy(_liveTexture);
				_liveTexture = null;
			}
			if (_frameTexture != null)
			{
				UnityEngine.Object.Destroy(_frameTexture);
				_frameTexture = null;
			}
			CustomMusicScoreVideoExporter.OnJobFinished(this);
		}

		private void CleanupTemporaryFiles()
		{
			try
			{
				_frameWriter?.Abort();
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not stop the video frame writer: " + exception.Message);
			}
			try
			{
				if (Directory.Exists(_tempDirectory))
				{
					Directory.Delete(_tempDirectory, true);
				}
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not delete the video export temporary files: " + exception.Message);
			}
		}

		private void OnDestroy()
		{
			Cleanup();
		}

		private static string L(string key, string fallback)
		{
			string value = WordingManager.Get(key);
			return string.IsNullOrEmpty(value) || string.Equals(value, key, StringComparison.Ordinal) ? fallback : value;
		}
	}

	/// <summary>
	/// Turns the captured live frames into one JPEG per 1/60 s of music time.
	/// The encode runs on its own thread, and the frame timeline is rebuilt on a fixed grid so
	/// the captured frames can never drift away from the audio track.
	/// </summary>
	internal sealed class CustomMusicScoreVideoFrameWriter
	{
		private sealed class QueuedFrame
		{
			public double Time;

			public byte[] Data;

			public bool IsJpeg;
		}

		private readonly object _gate = new object();

		private readonly Queue<QueuedFrame> _queue = new Queue<QueuedFrame>();

		private readonly Stack<byte[]> _rawBuffers = new Stack<byte[]>();

		private readonly string _directory;

		private readonly int _fps;

		private readonly int _width;

		private readonly int _height;

		private readonly int _jpegQuality;

		private readonly Thread _thread;

		private bool _closing;

		private bool _aborted;

		private bool _stopped;

		private int _capturedCount;

		private int _slotCount;

		private int _pendingStartSlot;

		private double _origin = double.NaN;

		private double _pendingTime;

		private byte[] _pendingJpeg;

		private string _error;

		public CustomMusicScoreVideoFrameWriter(string directory, int fps, int width, int height, int jpegQuality)
		{
			_directory = directory;
			_fps = Math.Max(1, fps);
			_width = Math.Max(1, width);
			_height = Math.Max(1, height);
			_jpegQuality = Mathf.Clamp(jpegQuality, 1, 100);
			_thread = new Thread(Run)
			{
				IsBackground = true,
				Name = "CustomMusicScoreVideoEncoder"
			};
			_thread.Start();
		}

		public int QueueLength
		{
			get
			{
				lock (_gate)
				{
					return _queue.Count;
				}
			}
		}

		public bool HasError
		{
			get
			{
				lock (_gate)
				{
					return _error != null;
				}
			}
		}

		public string Error
		{
			get
			{
				lock (_gate)
				{
					return _error;
				}
			}
		}

		public int CapturedCount
		{
			get
			{
				lock (_gate)
				{
					return _capturedCount;
				}
			}
		}

		/// <summary>Number of frames on the fixed frame rate timeline. Valid after Complete.</summary>
		public int FrameCount
		{
			get
			{
				lock (_gate)
				{
					return _slotCount;
				}
			}
		}

		/// <summary>Music time of the first written frame. Valid after Complete.</summary>
		public double FirstFrameTime
		{
			get
			{
				lock (_gate)
				{
					return double.IsNaN(_origin) ? 0.0 : _origin;
				}
			}
		}

		public byte[] RentRawBuffer(int length)
		{
			lock (_gate)
			{
				while (_rawBuffers.Count > 0)
				{
					byte[] buffer = _rawBuffers.Pop();
					if (buffer.Length == length)
					{
						return buffer;
					}
				}
			}

			return new byte[length];
		}

		public void EnqueueRawFrame(double time, byte[] rgba)
		{
			Enqueue(new QueuedFrame { Time = time, Data = rgba, IsJpeg = false });
		}

		public void EnqueueJpegFrame(double time, byte[] jpeg)
		{
			Enqueue(new QueuedFrame { Time = time, Data = jpeg, IsJpeg = true });
		}

		/// <summary>Writes the last held frame and waits until every frame file is on disk.</summary>
		public void Complete()
		{
			Stop(false);
		}

		/// <summary>Drops the queued frames and waits for the writer to stop.</summary>
		public void Abort()
		{
			Stop(true);
		}

		private void Stop(bool abort)
		{
			lock (_gate)
			{
				if (_stopped)
				{
					return;
				}

				_aborted = abort;
				_closing = true;
				if (abort)
				{
					_queue.Clear();
				}
				Monitor.PulseAll(_gate);
			}

			try
			{
				_thread.Join(TimeSpan.FromSeconds(abort ? 5.0 : 900.0));
			}
			catch (Exception exception)
			{
				Debug.LogWarning("Could not stop the video frame writer: " + exception.Message);
			}

			lock (_gate)
			{
				_stopped = true;
			}
		}

		private void Enqueue(QueuedFrame frame)
		{
			lock (_gate)
			{
				if (_closing)
				{
					ReturnRawBuffer(frame.Data, !frame.IsJpeg);
					return;
				}

				_queue.Enqueue(frame);
				Monitor.PulseAll(_gate);
			}
		}

		private void Run()
		{
			while (true)
			{
				QueuedFrame frame;
				lock (_gate)
				{
					while (_queue.Count == 0 && !_closing)
					{
						Monitor.Wait(_gate);
					}

					if (_queue.Count == 0)
					{
						break;
					}

					frame = _queue.Dequeue();
				}

				try
				{
					Process(frame);
				}
				catch (Exception exception)
				{
					SetError(exception.Message);
				}
			}

			try
			{
				bool aborted;
				lock (_gate)
				{
					aborted = _aborted;
				}
				if (!aborted)
				{
					FlushLastFrame();
				}
			}
			catch (Exception exception)
			{
				SetError(exception.Message);
			}
		}

		private void Process(QueuedFrame frame)
		{
			byte[] jpeg;
			if (frame.IsJpeg)
			{
				jpeg = frame.Data;
			}
			else
			{
				try
				{
					jpeg = ImageConversion.EncodeArrayToJPG(
						frame.Data,
						UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB,
						(uint)_width,
						(uint)_height,
						0,
						_jpegQuality);
				}
				finally
				{
					lock (_gate)
					{
						ReturnRawBuffer(frame.Data, true);
					}
				}
			}

			if (jpeg == null || jpeg.Length == 0)
			{
				throw new InvalidOperationException("Could not encode a captured frame.");
			}

			lock (_gate)
			{
				_capturedCount++;
			}
			HoldFrame(frame.Time, jpeg);
		}

		private void HoldFrame(double time, byte[] jpeg)
		{
			if (double.IsNaN(_origin))
			{
				_origin = time;
			}

			if (_pendingJpeg == null)
			{
				_pendingStartSlot = 0;
				_pendingTime = time;
				_pendingJpeg = jpeg;
				return;
			}

			// The frame keeps its slot until the middle between it and the next captured frame.
			// A slot then takes the frame that is nearest in time instead of always the older
			// one, so a jitter of a few milliseconds in the capture clock does not add a
			// duplicated frame.
			double boundary = (_pendingTime + time) * 0.5;
			int endSlot = SlotIndex(boundary);
			WriteSlotRange(_pendingStartSlot, endSlot, _pendingJpeg);
			_pendingStartSlot = Math.Max(endSlot, _slotCount);

			_pendingTime = time;
			_pendingJpeg = jpeg;
		}

		private void FlushLastFrame()
		{
			if (_pendingJpeg == null)
			{
				return;
			}

			WriteSlotRange(_pendingStartSlot, SlotIndex(_pendingTime + 0.5 / _fps), _pendingJpeg);
			_pendingJpeg = null;
		}

		// Writes one frame into every 1/fps slot of the range. One frame per slot gives a
		// constant frame rate video, so the encoder never has to duplicate or drop a frame and
		// the video keeps the exact length of the music.
		private void WriteSlotRange(int start, int end, byte[] jpeg)
		{
			start = Math.Max(start, _slotCount);
			for (int slot = start; slot < end; slot++)
			{
				File.WriteAllBytes(Path.Combine(_directory, SlotFileName(slot)), jpeg);
			}

			if (end > _slotCount)
			{
				lock (_gate)
				{
					_slotCount = end;
				}
			}
		}

		private int SlotIndex(double time)
		{
			double step = 1.0 / _fps;
			int index = (int)Math.Ceiling((time - _origin) / step - 1e-6);
			return Math.Max(0, index);
		}

		private static string SlotFileName(int slot)
		{
			return "frame_" + slot.ToString("D6", CultureInfo.InvariantCulture) + ".jpg";
		}

		private void SetError(string message)
		{
			lock (_gate)
			{
				if (_error == null)
				{
					_error = message;
				}
			}
		}

		private void ReturnRawBuffer(byte[] buffer, bool pooled)
		{
			if (!pooled || buffer == null || _rawBuffers.Count >= 8)
			{
				return;
			}

			_rawBuffers.Push(buffer);
		}
	}

	internal sealed class CustomMusicScoreVideoSeEvent
	{
		public CustomMusicScoreVideoSeEvent(string cueName, double musicTime)
		{
			CueName = cueName;
			MusicTime = musicTime;
		}

		public string CueName { get; }

		public double MusicTime { get; }

		// Long note SEs are held until the note tail, so the mix must cut them there.
		public double EndMusicTime { get; set; } = double.PositiveInfinity;
	}

	internal static class CustomMusicScoreVideoAudioMixer
	{
		private const int OutputSampleRate = 48000;

		// Export-only pitch tuning for the trace note SEs, in cents (100 cents = one semitone).
		// The game is not affected.
		// TraceSePitchOffsetCents is added to the pitch from the sound bank.
		// TraceCriticalSeTotalPitchCents replaces the bank pitch of the critical trace; use -1 for the bank pitch.
		private const int TraceSePitchOffsetCents = -300;

		private const int TraceCriticalSeTotalPitchCents = 400;

		private const int OutputChannels = 2;

		private const int OutputBytesPerSample = 2;

		// Short fade at a forced SE end, so a cut long note SE does not click.
		private const int HeldSeFadeFrames = 480;

		public static bool Build(
			string outputPath,
			byte[] musicWavData,
			List<byte[]>[] seBundles,
			List<CustomMusicScoreVideoSeEvent> soundEffects,
			double firstFrameOffsetSeconds,
			double videoDurationSeconds,
			float musicVolume,
			float seVolume)
		{
			if (string.IsNullOrEmpty(outputPath) || videoDurationSeconds <= 0.0)
			{
				return false;
			}

			int totalSampleFrames = Math.Max(1, (int)Math.Ceiling(videoDurationSeconds * OutputSampleRate));
			float[] mix = new float[totalSampleFrames * OutputChannels];

			if (musicWavData != null
				&& TryReadPcm16Wav(musicWavData, out float[] musicSamples, out int musicChannels, out int musicSampleRate, out int musicFrameCount)
				&& musicFrameCount > 0)
			{
				for (int i = 0; i < totalSampleFrames; i++)
				{
					double sourceTime = i / (double)OutputSampleRate + firstFrameOffsetSeconds;
					if (sourceTime < 0.0)
					{
						continue;
					}
					double sourcePosition = sourceTime * musicSampleRate;
					if (sourcePosition >= musicFrameCount - 1)
					{
						break;
					}

					int sourceFrame = (int)sourcePosition;
					float fraction = (float)(sourcePosition - sourceFrame);
					if (musicChannels <= 1)
					{
						float sample = ReadSample(musicSamples, sourceFrame, musicChannels, 0);
						float next = ReadSample(musicSamples, sourceFrame + 1, musicChannels, 0);
						float value = Mathf.Lerp(sample, next, fraction) * musicVolume;
						mix[i * 2] += value;
						mix[i * 2 + 1] += value;
					}
					else
					{
						for (int channel = 0; channel < OutputChannels; channel++)
						{
							int sourceChannel = Mathf.Min(channel, musicChannels - 1);
							float sample = ReadSample(musicSamples, sourceFrame, musicChannels, sourceChannel);
							float next = ReadSample(musicSamples, sourceFrame + 1, musicChannels, sourceChannel);
							mix[i * 2 + channel] += Mathf.Lerp(sample, next, fraction) * musicVolume;
						}
					}
				}
			}

			if (soundEffects != null && soundEffects.Count > 0 && seBundles != null)
			{
				Dictionary<string, List<CueWaveform>> cueCache = new Dictionary<string, List<CueWaveform>>(StringComparer.Ordinal);
				foreach (CustomMusicScoreVideoSeEvent soundEffect in soundEffects)
				{
					if (soundEffect == null || string.IsNullOrEmpty(soundEffect.CueName))
					{
						continue;
					}
					if (!cueCache.TryGetValue(soundEffect.CueName, out List<CueWaveform> cueWaveforms))
					{
						cueWaveforms = ResolveCue(soundEffect.CueName, seBundles);
						cueCache[soundEffect.CueName] = cueWaveforms;
					}
					if (cueWaveforms == null || cueWaveforms.Count == 0)
					{
						continue;
					}

					int startFrame = (int)Math.Round((soundEffect.MusicTime - firstFrameOffsetSeconds) * OutputSampleRate);
					if (startFrame >= totalSampleFrames)
					{
						continue;
					}

					foreach (CueWaveform cueWaveform in cueWaveforms)
					{
						AudioData audio = cueWaveform.Audio;
						float volume = seVolume * cueWaveform.VolumeScale;
						if (audio == null || audio.Channels <= 0 || audio.SampleRate <= 0 || audio.SampleCount <= 0)
						{
							continue;
						}

						// CRI adds the cue, track and waveform pitches, in cents. The trace
						// note SEs rely on this, so play them at the same rate as the game.
						int pitchCents = (int)cueWaveform.PitchCents;
						if (IsCriticalTraceSeCue(soundEffect.CueName) && TraceCriticalSeTotalPitchCents >= 0)
						{
							pitchCents = TraceCriticalSeTotalPitchCents;
						}
						else if (IsTraceSeCue(soundEffect.CueName))
						{
							pitchCents += TraceSePitchOffsetCents;
						}
						double pitchRatio = Math.Pow(2.0, pitchCents / 1200.0);
						if (double.IsNaN(pitchRatio) || double.IsInfinity(pitchRatio) || pitchRatio <= 0.0)
						{
							pitchRatio = 1.0;
						}
						pitchRatio = Math.Max(0.25, Math.Min(pitchRatio, 4.0));
						double step = audio.SampleRate / (double)OutputSampleRate * pitchRatio;
						int endFrame = Math.Min(totalSampleFrames, startFrame + (int)Math.Ceiling(audio.SampleCount / step) + 2);
						int endLimitFrame = int.MaxValue;
						int fadeFrames = 0;
						if (!double.IsInfinity(soundEffect.EndMusicTime))
						{
							// The live scene stopped this held SE at the long note tail. End the
							// audio there instead of playing the full decoded wave.
							endLimitFrame = Math.Max(0, (int)Math.Round((soundEffect.EndMusicTime - firstFrameOffsetSeconds) * OutputSampleRate));
							endFrame = Math.Min(endFrame, endLimitFrame);
							fadeFrames = Math.Min(HeldSeFadeFrames, Math.Max(0, endLimitFrame - Math.Max(0, startFrame)));
						}
						for (int outputFrame = Math.Max(0, startFrame); outputFrame < endFrame; outputFrame++)
						{
							double sourcePosition = (outputFrame - startFrame) * step;
							int sourceFrame = (int)sourcePosition;
							if (sourceFrame >= audio.SampleCount)
							{
								break;
							}
							float fraction = (float)(sourcePosition - sourceFrame);
							float gain = 1f;
							if (fadeFrames > 0 && outputFrame > endLimitFrame - fadeFrames)
							{
								gain = Mathf.Clamp01((endLimitFrame - outputFrame) / (float)fadeFrames);
							}

							if (audio.Channels <= 1)
							{
								float sample = ReadSample(audio.Samples, sourceFrame, 1, 0);
								float next = ReadSample(audio.Samples, sourceFrame + 1, 1, 0);
								float value = Mathf.Lerp(sample, next, fraction) * volume * gain;
								mix[outputFrame * 2] += value;
								mix[outputFrame * 2 + 1] += value;
							}
							else
							{
								for (int channel = 0; channel < OutputChannels; channel++)
								{
									int sourceChannel = Mathf.Min(channel, audio.Channels - 1);
									float sample = ReadSample(audio.Samples, sourceFrame, audio.Channels, sourceChannel);
									float next = ReadSample(audio.Samples, sourceFrame + 1, audio.Channels, sourceChannel);
									mix[outputFrame * 2 + channel] += Mathf.Lerp(sample, next, fraction) * volume * gain;
								}
							}
						}
					}
				}
			}

			WriteWav(outputPath, mix);
			return File.Exists(outputPath);

			static float ReadSample(float[] samples, int frame, int channels, int channel)
			{
				if (samples == null || channels <= 0)
				{
					return 0f;
				}
				long index = (long)frame * channels + channel;
				return index >= 0 && index < samples.Length ? samples[index] : 0f;
			}
		}

		private static List<CueWaveform> ResolveCue(string cueName, List<byte[]>[] seBundles)
		{
			for (int bundleIndex = 0; bundleIndex < seBundles.Length; bundleIndex++)
			{
				List<byte[]> bundle = seBundles[bundleIndex];
				if (bundle == null)
				{
					continue;
				}
				for (int fileIndex = 0; fileIndex < bundle.Count; fileIndex++)
				{
					AcbFile acb;
					try
					{
						acb = AcbFile.Load(bundle[fileIndex]);
					}
					catch (Exception exception)
					{
						Debug.LogWarning("Could not read a live SE bank for the video export: " + exception.Message);
						continue;
					}

					if (!acb.CueWaveforms.TryGetValue(cueName, out IReadOnlyList<AcbCueWaveform> waveforms))
					{
						continue;
					}

					List<CueWaveform> result = new List<CueWaveform>();
					for (int waveformIndex = 0; waveformIndex < waveforms.Count; waveformIndex++)
					{
						AcbCueWaveform waveform = waveforms[waveformIndex];
						AcbEntry entry = null;
						for (int entryIndex = 0; entryIndex < acb.Entries.Count; entryIndex++)
						{
							if (acb.Entries[entryIndex].WaveId == waveform.WaveId)
							{
								entry = acb.Entries[entryIndex];
								break;
							}
						}
						if (entry == null)
						{
							continue;
						}

						try
						{
							AudioData audio = acb.Decode(entry);
							if (audio != null && audio.SampleCount > 0)
							{
								result.Add(new CueWaveform(audio, waveform.VolumeScale, waveform.PitchCents));
							}
						}
						catch (Exception exception)
						{
							Debug.LogWarning("Could not decode live SE '" + cueName + "' for the video export: " + exception.Message);
						}
					}
					if (result.Count > 0)
					{
						return result;
					}
				}
			}
			return null;
		}

		private static bool IsTraceSeCue(string cueName)
		{
			return string.Equals(cueName, LiveSoundDefine.SE_LIVE_TRACE, StringComparison.Ordinal)
				|| IsCriticalTraceSeCue(cueName);
		}

		private static bool IsCriticalTraceSeCue(string cueName)
		{
			return string.Equals(cueName, LiveSoundDefine.SE_LIVE_FRICTION_CRITICAL, StringComparison.Ordinal);
		}

		private static bool TryReadPcm16Wav(byte[] data, out float[] samples, out int channels, out int sampleRate, out int frameCount)
		{
			samples = null;
			channels = 0;
			sampleRate = 0;
			frameCount = 0;
			if (data == null || data.Length < 44)
			{
				return false;
			}

			try
			{
				int offset = 12;
				int audioFormat = 0;
				int bitsPerSample = 0;
				int dataOffset = -1;
				int dataSize = 0;
				while (offset + 8 <= data.Length)
				{
					string chunkId = Encoding.ASCII.GetString(data, offset, 4);
					int chunkSize = BitConverter.ToInt32(data, offset + 4);
					int chunkDataOffset = offset + 8;
					if (chunkSize < 0 || chunkDataOffset + chunkSize > data.Length)
					{
						break;
					}

					if (chunkId == "fmt " && chunkSize >= 16)
					{
						audioFormat = BitConverter.ToInt16(data, chunkDataOffset);
						channels = BitConverter.ToInt16(data, chunkDataOffset + 2);
						sampleRate = BitConverter.ToInt32(data, chunkDataOffset + 4);
						bitsPerSample = BitConverter.ToInt16(data, chunkDataOffset + 14);
					}
					else if (chunkId == "data")
					{
						dataOffset = chunkDataOffset;
						dataSize = chunkSize;
					}
					offset = chunkDataOffset + chunkSize + (chunkSize & 1);
				}

				if (audioFormat != 1 || bitsPerSample != 16 || channels <= 0 || sampleRate <= 0 || dataOffset < 0 || dataSize <= 0)
				{
					return false;
				}

				frameCount = dataSize / (channels * OutputBytesPerSample);
				if (frameCount <= 0)
				{
					return false;
				}
				samples = new float[(long)frameCount * channels];
				for (int i = 0; i < samples.Length; i++)
				{
					short pcm = BitConverter.ToInt16(data, dataOffset + i * 2);
					samples[i] = pcm / 32768f;
				}
				return true;
			}
			catch
			{
				samples = null;
				channels = 0;
				sampleRate = 0;
				frameCount = 0;
				return false;
			}
		}

		private static void WriteWav(string path, float[] mix)
		{
			int dataSize = mix.Length * OutputBytesPerSample;
			using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
			using (BinaryWriter writer = new BinaryWriter(stream, Encoding.ASCII))
			{
				writer.Write(Encoding.ASCII.GetBytes("RIFF"));
				writer.Write(36 + dataSize);
				writer.Write(Encoding.ASCII.GetBytes("WAVE"));
				writer.Write(Encoding.ASCII.GetBytes("fmt "));
				writer.Write(16);
				writer.Write((short)1);
				writer.Write((short)OutputChannels);
				writer.Write(OutputSampleRate);
				writer.Write(OutputSampleRate * OutputChannels * OutputBytesPerSample);
				writer.Write((short)(OutputChannels * OutputBytesPerSample));
				writer.Write((short)16);
				writer.Write(Encoding.ASCII.GetBytes("data"));
				writer.Write(dataSize);

				for (int i = 0; i < mix.Length; i++)
				{
					float value = Mathf.Clamp(mix[i], -1f, 1f);
					short pcm = value < 0f ? (short)(value * 32768f) : (short)(value * 32767f);
					writer.Write(pcm);
				}
			}
		}

		private sealed class CueWaveform
		{
			public CueWaveform(AudioData audio, float volumeScale, float pitchCents)
			{
				Audio = audio;
				VolumeScale = volumeScale;
				PitchCents = pitchCents;
			}

			public AudioData Audio { get; }

			public float VolumeScale { get; }

			public float PitchCents { get; }
		}
	}
}
