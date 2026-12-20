using System;
using CP;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Sekai.UI;
using UnityEngine;

namespace Sekai
{
	public class ScreenLayerLiveLoading : ScreenLayerLiveLoadingBase
	{
		public enum Status
		{
			None = 0,
			Downloading = 1,
			Success = 2,
			Error = 3
		}

		public enum Mode
		{
			Download = 0,
			OnlyTransition = 1
		}

		[SerializeField]
		private CustomImage progressBar;

		[SerializeField]
		private LoadingIndicatorAnimation gaugeAnimation;

		[SerializeField]
		private CustomImage whiteOutImage;

		private float currentProgress;

		public Action OnFinished;

		private Mode mode;

		private Status status;

		public Action OnProgress;

		public Action OnFinishedDownloadError { get; set; }

		protected override void OnBoot(BootArgBase bootArg)
		{
			mode = Mode.Download;
			ScreenBootDone();
		}

		public void SetupMode(Mode mode)
		{
			this.mode = mode;
		}

		protected override void OnInitComponent()
		{
			status = Status.None;
			base.OnInitComponent();
			UpdateProgress(0f);
			whiteOutImage.Alpha = 1f;
			background.gameObject.SetActive(false);
			Canvas gaugeCanvas = gaugeAnimation.GetComponent<Canvas>();
			if (gaugeCanvas != null)
			{
				gaugeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
			}

			switch (mode)
			{
			case Mode.Download:
				StartDownload();
				break;
			case Mode.OnlyTransition:
				Finish().Forget();
				break;
			}
		}

		protected override void OnFinishStartAnimation()
		{
			background.gameObject.SetActive(true);
			DOVirtual.DelayedCall(0.2f, () => whiteOutImage.DOFade(0f, 0.8f));
		}

		private void UpdateProgress(float progress)
		{
			progress = Mathf.Clamp01(progress);
			currentProgress = progress;
			if (progressBar != null)
			{
				progressBar.fillAmount = progress;
			}

			OnProgress?.Invoke();
			if (gaugeAnimation != null)
			{
				gaugeAnimation.PlayAnimation(progress);
			}
		}

		// Custom SEKAI: the chart, jacket and audio are local files or already registered
		// before this screen opens. There are no asset bundles to download, so this goes
		// to the same finish path that SekaiSL runs after its download completes.
		private void StartDownload()
		{
			status = Status.Downloading;
			currentProgress = 0f;
			UpdateProgress(0f);
			Finish().Forget();
		}

		private async UniTask Finish()
		{
			status = Status.Success;
			UpdateProgress(1f);
			await UniTask.WaitUntil(() => background.CurrentStatus == SekaiBG.Status.Show);
			NextScene();
		}

		private void NextScene()
		{
			StartTransition(OnFinishTransitionFadeOut);
		}

		private void OnFinishTransitionFadeOut()
		{
			SceneManager.Instance.RequestScene(SceneManager.Scene.Core);
			SystemUtility.SafeCallback(OnFinished);
		}
	}
}
