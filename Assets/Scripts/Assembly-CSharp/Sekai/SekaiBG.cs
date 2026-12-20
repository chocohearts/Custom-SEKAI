using System;
using Sekai.UI;
using UnityEngine;

namespace Sekai
{
	public class SekaiBG : MonoBehaviour
	{
		public enum Status
		{
			None = 0,
			Showing = 1,
			Show = 2,
			Closing = 3
		}

		[SerializeField]
		private CustomRawImage background;

		[SerializeField]
		private ParticleSystem triParticle;

		private Action onFinishShow;

		private Action onShowUI;

		private Action onFinisHidden;

		private Status status;

		public bool IsActive => status != Status.None;

		public bool IsDuringTransition => status == Status.Showing || status == Status.Closing;

		public Status CurrentStatus => status;

		public void Initialize()
		{
			if (background != null)
			{
				float contentWidth = ScreenManager.Instance.ContentSize.x;
				float contentHeight = ScreenManager.Instance.ContentSize.y;
				Vector2 backgroundSize = background.rectTransform.sizeDelta;
				float scale = contentWidth / contentHeight > backgroundSize.x / backgroundSize.y
					? contentWidth / backgroundSize.x
					: 1f;
				background.transform.localScale = new Vector3(scale, scale, 1f);
			}

			gameObject.SetActive(false);
			status = Status.None;
		}

		public void Transition()
		{
		}

		public void Destroy()
		{
		}

		public void Show(Action onFinished, Action onShowUI)
		{
			status = Status.Showing;
			onFinishShow = onFinished;
			transform.localPosition = Vector3.zero;
			this.onShowUI = onShowUI;
			gameObject.SetActive(true);
			this.onShowUI?.Invoke();
			Action action = onFinishShow;
			status = Status.Show;
			action?.Invoke();
		}

		public void OnShowUI()
		{
			onShowUI?.Invoke();
		}

		public void OnFinishShow()
		{
			Action action = onFinishShow;
			status = Status.Show;
			action?.Invoke();
		}

		public void Hidden(Action onFinished)
		{
			status = Status.Closing;
			transform.localPosition = Vector3.zero;
			onFinisHidden = onFinished;
			onFinisHidden?.Invoke();
		}

		public void OnFinishHidden()
		{
			status = Status.None;
			gameObject.SetActive(false);
			onFinisHidden?.Invoke();
		}
	}
}
