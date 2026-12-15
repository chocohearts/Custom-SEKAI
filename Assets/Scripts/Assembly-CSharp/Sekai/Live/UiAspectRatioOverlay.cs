using Sekai.CustomMusicScoreManager;
using UnityEngine;
using UnityEngine.UI;

namespace Sekai.Live
{
	/// <summary>
	/// Draws the black bars outside the selected aspect ratio viewport. It lives across scenes,
	/// so live gameplay and the live transition stay inside the same viewport as the menus.
	/// </summary>
	public sealed class UiAspectRatioOverlay : MonoBehaviour
	{
		private static UiAspectRatioOverlay instance;

		private Canvas overlayCanvas;
		private RectTransform barLeft;
		private RectTransform barRight;
		private RectTransform barBottom;
		private RectTransform barTop;
		private int lastScreenWidth = -1;
		private int lastScreenHeight = -1;
		private bool lastExportBusy;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Bootstrap()
		{
			EnsureExists();
		}

		public static void EnsureExists()
		{
			if (!Application.isPlaying || instance != null)
			{
				return;
			}

			GameObject root = new GameObject("UiAspectRatioOverlay");
			DontDestroyOnLoad(root);
			instance = root.AddComponent<UiAspectRatioOverlay>();
			instance.Initialize();
		}

		public static void Refresh()
		{
			if (instance != null)
			{
				instance.ApplyViewport();
			}
		}

		private void Initialize()
		{
			GameObject canvasObject = new GameObject("Bars", typeof(RectTransform), typeof(Canvas));
			canvasObject.transform.SetParent(transform, false);
			overlayCanvas = canvasObject.GetComponent<Canvas>();
			overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
			overlayCanvas.sortingOrder = short.MaxValue;
			barLeft = CreateBar("LeftBar");
			barRight = CreateBar("RightBar");
			barBottom = CreateBar("BottomBar");
			barTop = CreateBar("TopBar");
			ApplyViewport();
		}

		private void OnDestroy()
		{
			if (instance == this)
			{
				instance = null;
			}
		}

		private void Update()
		{
			bool exportBusy = CustomMusicScoreVideoExporter.IsBusy;
			if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight || exportBusy != lastExportBusy)
			{
				ApplyViewport();
			}
		}

		private void ApplyViewport()
		{
			if (overlayCanvas == null)
			{
				return;
			}

			lastScreenWidth = Screen.width;
			lastScreenHeight = Screen.height;
			lastExportBusy = CustomMusicScoreVideoExporter.IsBusy;
			Rect viewport = ScreenConfig.GetUiAspectRatioViewport();
			bool showBars = viewport.xMin > 0.0001f
				|| viewport.xMax < 0.9999f
				|| viewport.yMin > 0.0001f
				|| viewport.yMax < 0.9999f;
			overlayCanvas.enabled = showBars;
			if (!showBars)
			{
				return;
			}

			SetBarRect(barLeft, new Vector2(0f, 0f), new Vector2(viewport.xMin, 1f));
			SetBarRect(barRight, new Vector2(viewport.xMax, 0f), new Vector2(1f, 1f));
			SetBarRect(barBottom, new Vector2(0f, 0f), new Vector2(1f, viewport.yMin));
			SetBarRect(barTop, new Vector2(0f, viewport.yMax), new Vector2(1f, 1f));
		}

		private RectTransform CreateBar(string barName)
		{
			GameObject barObject = new GameObject(barName, typeof(RectTransform), typeof(Image));
			RectTransform rect = (RectTransform)barObject.transform;
			rect.SetParent(overlayCanvas.transform, false);
			Image image = barObject.GetComponent<Image>();
			image.color = Color.black;
			image.raycastTarget = false;
			return rect;
		}

		private static void SetBarRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
		{
			if (rect == null)
			{
				return;
			}

			rect.anchorMin = anchorMin;
			rect.anchorMax = anchorMax;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}
	}
}
