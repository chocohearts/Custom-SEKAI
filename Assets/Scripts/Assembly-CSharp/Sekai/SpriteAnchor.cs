using UnityEngine;
using Sekai.Core;
using Sekai.Live;

namespace Sekai
{
	[ExecuteInEditMode]
	public class SpriteAnchor : MonoBehaviour
	{
		public enum VerticalAnchor
		{
			Top = 0,
			Middle = 1,
			Bottom = 2
		}

		public enum HoraizontalAnchor
		{
			Left = 0,
			Center = 1,
			Right = 2
		}

		public const float SAFEAREA_WIDTH = 60f;

		// Original ClientConfig.Live.SpriteAnchorSizeOffset, clientConfig id=34 in 6.5.0.51.
		private const float SPRITE_ANCHOR_SIZE_OFFSET = -0.1f;

		[SerializeField]
		private VerticalAnchor verticalAnchor;

		[SerializeField]
		private HoraizontalAnchor horaizontalAnchor;

		private Camera cachedCamera;

		private void Start()
		{
			cachedCamera = CameraUtility.GetFrontCamera();
		}

		private void Update()
		{
			if (cachedCamera == null)
			{
				Start();
			}
			if (cachedCamera == null)
			{
				return;
			}

			float anchorSize = cachedCamera.orthographicSize + SPRITE_ANCHOR_SIZE_OFFSET;
			Rect safeArea = Screen.safeArea;
			Rect viewport = ScreenConfig.GetUiAspectRatioViewport();
			float viewportLeft = viewport.xMin * Screen.width;
			float viewportBottom = viewport.yMin * Screen.height;
			float viewportRight = viewport.xMax * Screen.width;
			float viewportTop = viewport.yMax * Screen.height;
			float safeLeft = Mathf.Max(safeArea.xMin, viewportLeft);
			float safeRight = Mathf.Min(safeArea.xMax, viewportRight);
			float safeBottom = Mathf.Max(safeArea.yMin, viewportBottom);
			float safeTop = Mathf.Min(safeArea.yMax, viewportTop);
			float safeWidth = safeRight > safeLeft ? safeRight - safeLeft : viewportRight - viewportLeft;
			float safeHeight = safeTop > safeBottom ? safeTop - safeBottom : viewportTop - viewportBottom;
			safeHeight = Mathf.Max(1f, safeHeight);
			if (safeArea.width < Screen.width || safeArea.height < Screen.height)
			{
				safeWidth -= SAFEAREA_WIDTH * 2f;
			}

			Vector3 localPosition = transform.localPosition;
			float y = 0f;
			if (verticalAnchor == VerticalAnchor.Top)
			{
				y = anchorSize;
			}
			else if (verticalAnchor == VerticalAnchor.Bottom)
			{
				y = -anchorSize;
			}

			float x = 0f;
			float aspect = safeWidth / safeHeight;
			if (horaizontalAnchor == HoraizontalAnchor.Left)
			{
				x = -anchorSize * aspect;
			}
			else if (horaizontalAnchor == HoraizontalAnchor.Right)
			{
				x = anchorSize * aspect;
			}
			transform.localPosition = new Vector3(x, y, localPosition.z);
		}

		public SpriteAnchor()
		{
		}
	}
}
