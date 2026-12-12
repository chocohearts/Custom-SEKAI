using TMPro;
using UnityEngine;

namespace Sekai
{
	/// <summary>
	/// Puts a wording key on a TextMeshPro text built at runtime and refreshes
	/// it when the language changes.
	/// </summary>
	public sealed class LocalizedTMPText : MonoBehaviour
	{
		[SerializeField]
		private string wordingKey;

		private object[] formatArgs;

		public string WordingKey => wordingKey;

		public void SetKey(string key, params object[] args)
		{
			wordingKey = key;
			formatArgs = args;
			Apply();
		}

		public void Apply()
		{
			TMP_Text target = GetComponent<TMP_Text>();
			if (target == null)
			{
				return;
			}

			if (string.IsNullOrEmpty(wordingKey))
			{
				target.text = string.Empty;
				return;
			}

			target.text = formatArgs != null && formatArgs.Length > 0
				? WordingManager.GetFormat(wordingKey, formatArgs)
				: WordingManager.Get(wordingKey);
		}
	}
}
