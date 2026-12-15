using Sekai.CustomMusicScoreManager;
using UnityEngine;

namespace Sekai.Live
{
	public enum MVQualityType
	{
		Low = 0,
		Middle = 1,
		High = 2
	}

	public static class ScreenConfig
	{
		public enum ResolutionQuality
		{
			High = 0,
			Middle = 1,
			Low = 2,
			Default = 3
		}

		public struct ScreenSize
		{
			public int width;
			public int height;

			public ScreenSize(int width, int height)
			{
				this.width = width;
				this.height = height;
			}
		}

		public struct UiAspectRatioPreset
		{
			public string id;
			public float aspect;

			public UiAspectRatioPreset(string id, float aspect)
			{
				this.id = id;
				this.aspect = aspect;
			}
		}

		public const string UiAspectRatioDevice = "device";

		public static event System.Action OnUiAspectRatioChanged;

		public static readonly UiAspectRatioPreset[] UiAspectRatioPresets = new UiAspectRatioPreset[]
		{
			new UiAspectRatioPreset(UiAspectRatioDevice, 0f),
			new UiAspectRatioPreset("16:9", 16f / 9f),
			new UiAspectRatioPreset("16:10", 16f / 10f),
			new UiAspectRatioPreset("3:2", 3f / 2f),
			new UiAspectRatioPreset("4:3", 4f / 3f),
			new UiAspectRatioPreset("1:1", 1f),
			new UiAspectRatioPreset("21:9", 21f / 9f),
			new UiAspectRatioPreset("32:9", 32f / 9f)
		};

		public static readonly int MinHeight = 640;
		public static readonly int MaxHeight = 1080;
		public static readonly int MinHeightForIngame3DMV = 560;
		public static readonly int MaxHeightForIngame3DMV = 1080;
		private static readonly float TargetLowDpi = 350f;
		private static readonly float TargetHighDpi = 500f;
		private static readonly float TargetLowRenderingScaleForIngame3DMV = 0.6f;
		private static readonly float TargetHighRenderingScaleForIngame3DMV = 0.8f;
		private static readonly float VirtualLiveDefaultTargetDpi = 350f;
		private static readonly float StreamingLiveHighDpi = 500f;
		private static readonly float StreamingLiveDefaultDpi = 320f;
		private static readonly float StreamingLiveLowDpi = 250f;
		public static readonly ScreenSize DefaultSize = new ScreenSize(Screen.width, Screen.height);
		public static readonly float Aspect = DefaultSize.height > 0 ? (float)DefaultSize.width / DefaultSize.height : 16f / 9f;
		public static readonly ScreenSize LowDPISize = CalculateDpiSize(TargetLowDpi, MinHeight, MaxHeight, true);
		public static readonly ScreenSize HighDPISize = CalculateDpiSize(TargetHighDpi, MinHeight, MaxHeight, false);
		public static readonly ScreenSize LowDPISizeForIngame3DMV = CalculateScaleSize(TargetLowRenderingScaleForIngame3DMV, MinHeightForIngame3DMV, MaxHeightForIngame3DMV, true);
		public static readonly ScreenSize HighDPISizeForIngame3DMV = CalculateScaleSize(TargetHighRenderingScaleForIngame3DMV, MinHeightForIngame3DMV, MaxHeightForIngame3DMV, false);
		public static readonly ScreenSize VirtualLiveDefaultDPISize = CalculateDpiSize(VirtualLiveDefaultTargetDpi, MinHeight, MaxHeight, true);
		public static readonly ScreenSize StreamingLiveHighDPISize = CalculateDpiSize(StreamingLiveHighDpi, MinHeight, MaxHeight, true);
		public static readonly ScreenSize StreamingLiveDefaultDPISize = CalculateDpiSize(StreamingLiveDefaultDpi, MinHeight, MaxHeight, true);
		public static readonly ScreenSize StreamingLiveLowDPISize = CalculateDpiSize(StreamingLiveLowDpi, MinHeight, MaxHeight, true);

		private static ScreenSize standaloneRestoreSize = DefaultSize;

		private static int standaloneAspectBaseHeight;

		public static ResolutionQuality CurrentResolutionQuality { get; private set; } = ResolutionQuality.Default;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void InitializeStandaloneResolution()
		{
			CaptureStandaloneRestoreSize();
			standaloneAspectBaseHeight = standaloneRestoreSize.height;
			ApplyStoredStandaloneFullscreenSetting();
			if (ShouldRestoreStandaloneDefaultResolution())
			{
				RestoreStandaloneResolution();
			}
			ApplyStoredUiAspectRatio();
		}

		public static int GetUiAspectRatioIndex(string id)
		{
			if (!string.IsNullOrEmpty(id))
			{
				for (int i = 0; i < UiAspectRatioPresets.Length; i++)
				{
					if (string.Equals(UiAspectRatioPresets[i].id, id, System.StringComparison.OrdinalIgnoreCase))
					{
						return i;
					}
				}
			}

			return 0;
		}

		public static string GetUiAspectRatioId(int index)
		{
			return UiAspectRatioPresets[Mathf.Clamp(index, 0, UiAspectRatioPresets.Length - 1)].id;
		}

		public static float GetUiAspectRatioAspect(string id)
		{
			return UiAspectRatioPresets[GetUiAspectRatioIndex(id)].aspect;
		}

		public static bool ShouldApplyUiAspectRatioViewport()
		{
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
			return true;
#else
			return false;
#endif
		}

		public static Rect GetUiAspectRatioViewport()
		{
			if (!Application.isPlaying || CustomMusicScoreVideoExporter.IsBusy || !ShouldApplyUiAspectRatioViewport() || Screen.width <= 0 || Screen.height <= 0)
			{
				return new Rect(0f, 0f, 1f, 1f);
			}

			float aspect = GetUiAspectRatioAspect(ApplicationLocalSettings.LoadFromStorage().UiAspectRatio);
			if (aspect <= 0f)
			{
				return new Rect(0f, 0f, 1f, 1f);
			}

			float width = Screen.width;
			float height = width / aspect;
			if (height > Screen.height)
			{
				height = Screen.height;
				width = height * aspect;
			}

			if (Mathf.Abs(width - Screen.width) < 0.5f && Mathf.Abs(height - Screen.height) < 0.5f)
			{
				return new Rect(0f, 0f, 1f, 1f);
			}

			return new Rect(
				(Screen.width - width) * 0.5f / Screen.width,
				(Screen.height - height) * 0.5f / Screen.height,
				width / Screen.width,
				height / Screen.height);
		}

		public static Vector2Int GetDisplayPixelSize()
		{
			if (CustomMusicScoreVideoExporter.IsBusy)
			{
				// The exporter records the live into a fixed 16:9 texture; keep the live layout in that shape.
				return new Vector2Int(CustomMusicScoreVideoExporter.VideoWidth, CustomMusicScoreVideoExporter.VideoHeight);
			}

			if (ScreenManager.ExistsInstance)
			{
				Camera uiCamera = ScreenManager.Instance.RenderCamera;
				if (uiCamera != null && uiCamera.targetTexture == null)
				{
					Rect pixelRect = uiCamera.pixelRect;
					if (pixelRect.width >= 1f && pixelRect.height >= 1f)
					{
						return new Vector2Int(Mathf.RoundToInt(pixelRect.width), Mathf.RoundToInt(pixelRect.height));
					}
				}
			}

			// Live scenes have no ScreenManager; use the selected aspect viewport size so the live layout matches the camera viewport.
			Rect viewport = GetUiAspectRatioViewport();
			if (viewport.width < 0.9999f || viewport.height < 0.9999f)
			{
				return new Vector2Int(
					Mathf.Max(1, Mathf.RoundToInt(Screen.width * viewport.width)),
					Mathf.Max(1, Mathf.RoundToInt(Screen.height * viewport.height)));
			}

			return new Vector2Int(Screen.width, Screen.height);
		}

		public static void SetUiAspectRatio(string id)
		{
			if (ShouldRestoreStandaloneDefaultResolution())
			{
				ApplyUiAspectRatio(id);
			}

			OnUiAspectRatioChanged?.Invoke();
		}

		private static void ApplyStoredUiAspectRatio()
		{
			if (!ShouldRestoreStandaloneDefaultResolution())
			{
				return;
			}

			ApplyUiAspectRatio(ApplicationLocalSettings.LoadFromStorage().UiAspectRatio);
		}

		private static void ApplyUiAspectRatio(string id)
		{
			// In fullscreen the monitor controls the aspect ratio.
			bool fullscreenEnabled = ApplicationLocalSettings.LoadFromStorage().FullscreenEnabled ?? Screen.fullScreen;
			if (fullscreenEnabled)
			{
				return;
			}

			float aspect = GetUiAspectRatioAspect(id);
			ScreenSize target;
			if (aspect <= 0f)
			{
				target = DefaultSize;
			}
			else
			{
				int height = standaloneAspectBaseHeight > 0 ? standaloneAspectBaseHeight : (Screen.height > 0 ? Screen.height : DefaultSize.height);
				int width = Mathf.Max(1, Mathf.RoundToInt(height * aspect));
				int maxWidth = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
				int maxHeight = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
				if (maxWidth > 0 && width > maxWidth)
				{
					width = maxWidth;
					height = Mathf.Max(1, Mathf.RoundToInt(width / aspect));
				}

				if (maxHeight > 0 && height > maxHeight)
				{
					height = maxHeight;
					width = Mathf.Max(1, Mathf.RoundToInt(height * aspect));
				}

				target = new ScreenSize(Mathf.Max(320, width), Mathf.Max(180, height));
			}

			standaloneRestoreSize = target;
			Screen.SetResolution(target.width, target.height, FullScreenMode.Windowed);
		}

		public static void CaptureStandaloneRestoreSize()
		{
			if (!ShouldRestoreStandaloneDefaultResolution())
			{
				return;
			}

			// OpenSekai: desktop players can resize the window before live; remember that size.
			standaloneRestoreSize = new ScreenSize(Screen.width, Screen.height);
		}

		public static void DownResolution(MVQualityType qualityType)
		{
			DownResolution(qualityType == MVQualityType.High ? ResolutionQuality.High : qualityType == MVQualityType.Middle ? ResolutionQuality.Middle : ResolutionQuality.Low);
		}

		public static void DownResolution(ResolutionQuality resolutionQuality)
		{
			CurrentResolutionQuality = resolutionQuality;
			var size = resolutionQuality == ResolutionQuality.Low ? LowDPISize :
				resolutionQuality == ResolutionQuality.Middle ? VirtualLiveDefaultDPISize :
				HighDPISize;
			if (ShouldApplyMobileResolution())
			{
				Screen.SetResolution(size.width, size.height, Screen.fullScreenMode);
			}
			else if (ShouldRestoreStandaloneDefaultResolution())
			{
				RestoreStandaloneResolution();
			}
		}

		public static void DownResolutionStreaming(ResolutionQuality resolutionQuality)
		{
			DownResolution(resolutionQuality);
		}

		public static void ResetResolution()
		{
			CurrentResolutionQuality = ResolutionQuality.Default;
			if (ShouldApplyMobileResolution())
			{
				Screen.SetResolution(DefaultSize.width, DefaultSize.height, Screen.fullScreenMode);
			}
			else if (ShouldRestoreStandaloneDefaultResolution())
			{
				RestoreStandaloneResolution();
			}
		}

		public static void SetStandaloneFullscreen(bool fullscreen)
		{
			if (!ShouldRestoreStandaloneDefaultResolution())
			{
				return;
			}

			if (fullscreen)
			{
				CaptureStandaloneRestoreSize();
				Screen.SetResolution(Screen.width, Screen.height, FullScreenMode.FullScreenWindow);
				return;
			}

			Screen.SetResolution(standaloneRestoreSize.width, standaloneRestoreSize.height, FullScreenMode.Windowed);
		}

		private static void ApplyStoredStandaloneFullscreenSetting()
		{
			if (!ShouldRestoreStandaloneDefaultResolution())
			{
				return;
			}

			bool? fullscreenEnabled = ApplicationLocalSettings.LoadFromStorage().FullscreenEnabled;
			if (fullscreenEnabled.HasValue)
			{
				SetStandaloneFullscreen(fullscreenEnabled.Value);
			}
		}

		private static void RestoreStandaloneResolution()
		{
			Screen.SetResolution(standaloneRestoreSize.width, standaloneRestoreSize.height, Screen.fullScreenMode);
		}

		private static ScreenSize CalculateDpiSize(float targetDpi, int minHeight, int maxHeight, bool clampMaxHeight)
		{
			float dpi = Screen.dpi;
			float scale = dpi > 0f ? targetDpi / dpi : float.PositiveInfinity;
			return CalculateScaleSize(scale, minHeight, maxHeight, clampMaxHeight);
		}

		private static ScreenSize CalculateScaleSize(float scale, int minHeight, int maxHeight, bool clampMaxHeight)
		{
			float height = Mathf.Max(DefaultSize.height, 1);
			float minScale = Mathf.Min(minHeight / height, 1f);
			float maxScale = clampMaxHeight ? Mathf.Min(maxHeight / height, 1f) : 1f;
			float clampedScale = Mathf.Clamp(scale, minScale, maxScale);
			return new ScreenSize((int)(DefaultSize.width * clampedScale), (int)(DefaultSize.height * clampedScale));
		}

		private static bool ShouldApplyMobileResolution()
		{
#if UNITY_ANDROID || UNITY_IOS
			return true;
#else
			return false;
#endif
		}

		private static bool ShouldRestoreStandaloneDefaultResolution()
		{
#if UNITY_STANDALONE && !UNITY_EDITOR
			return true;
#else
			return false;
#endif
		}
	}
}
