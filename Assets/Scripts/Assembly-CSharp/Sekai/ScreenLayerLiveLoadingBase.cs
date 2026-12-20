using System;
using DG.Tweening;
using UnityEngine;

namespace Sekai
{
	public class ScreenLayerLiveLoadingBase : ScreenLayer
	{
		[SerializeField]
		protected GameObject transitionerPrefab;

		[SerializeField]
		protected SekaiBG background;

		[SerializeField]
		protected CanvasGroup frontGroup;

		protected LiveTransitioner transitioner;

		protected override void OnBoot(BootArgBase bootArg)
		{
			ScreenBootDone();
		}

		protected override void OnInitComponent()
		{
			background.Initialize();
			background.Show(OnShowUI, OnShowBackground);
			frontGroup.alpha = 0f;
			DOTween.To(() => frontGroup.alpha, x => frontGroup.alpha = x, 1f, 0.2f).SetDelay(0.1f);
		}

		protected void OnShowUI()
		{
		}

		protected void OnShowBackground()
		{
		}

		public void StartTransition(Action onFinished)
		{
			background.Transition();
			if (transitionerPrefab == null)
			{
				onFinished?.Invoke();
				return;
			}

			GameObject transitionerObject = Instantiate(transitionerPrefab);
			transitionerObject.name = transitionerPrefab.name;
			transitioner = transitionerObject.GetComponent<LiveTransitioner>();
			if (transitioner == null)
			{
				Destroy(transitionerObject);
				onFinished?.Invoke();
				return;
			}

			transitioner.Play(onFinished);
		}

		protected void StartDummyTransitioner()
		{
			if (transitionerPrefab == null)
			{
				return;
			}

			GameObject transitionerObject = Instantiate(transitionerPrefab);
			transitionerObject.name = transitionerPrefab.name;
			transitioner = transitionerObject.GetComponent<LiveTransitioner>();
			if (transitioner == null)
			{
				Destroy(transitionerObject);
				return;
			}

			transitioner.PlayDummy();
		}

		public void ReturnScreen(Action onFinished)
		{
			frontGroup.alpha = 0f;
			background.Hidden(() =>
			{
				ScreenManager.Instance.RemoveScreen(screenData.ScreenType);
				onFinished?.Invoke();
			});
		}

		protected override void OnScreenStart()
		{
		}

		protected override void OnFinishStartAnimation()
		{
		}

		public override void OnWillExit()
		{
			ScreenWillExitDone();
		}

		protected override void OnExitStart()
		{
		}

		protected override void OnExited()
		{
		}

		protected override void OnExitScene()
		{
		}
	}
}
