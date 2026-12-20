using CP;
using Cysharp.Threading.Tasks;
using Sekai.Core.Live;


using UnityEngine;

namespace Sekai.Core
{
	public class EntryPoint : global::UnityEngine.MonoBehaviour
	{
		private static PlayMode playMode;

		public static PlayMode PlayMode
		{
			get
			{
				return playMode;
			}
			set
			{
				playMode = value;
			}
		}

		private void Awake()
		{
			CreateController().Forget();
		}

		private async global::Cysharp.Threading.Tasks.UniTask<global::Sekai.Core.BaseController> CreateController()
		{
			await global::Cysharp.Threading.Tasks.UniTask.WaitUntil(() => (uint)(ShaderPreloader.Status + -1) > 1u);
			ShaderPreloader.Status = ShaderPreloader.PreloadStatus.None;
			global::Sekai.SceneTransitionLoadingIndicator sceneTransitionLoadingIndicator = global::UnityEngine.Object.FindObjectOfType<global::Sekai.SceneTransitionLoadingIndicator>();
			if (sceneTransitionLoadingIndicator != null)
			{
				global::UnityEngine.Object.Destroy(sceneTransitionLoadingIndicator.gameObject);
			}
			PlayMode playMode = EntryPoint.playMode;
			BaseController result;
			switch (playMode)
			{
			case PlayMode.SoloLive:
			case PlayMode.MusicVideo:
				result = gameObject.AddComponent<global::Sekai.Core.Live.SoloLiveController>();
				break;
			case PlayMode.None:
				global::CP.LogUtility.LogError("シーン読み込み失敗");
				result = null;
				break;
			default:
				global::CP.LogUtility.LogWarning("Unsupported Core PlayMode: {0}", playMode);
				result = null;
				break;
			}
			return result;
		}
	}
}