using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sekai.MusicScoreMaker.Common;
using UnityEngine;
using UnityEngine.Networking;

namespace Sekai.CustomMusicScoreManager
{
	public sealed class NextSekaiLevel
	{
		public string Name;

		public string Title;

		public string Artists;

		public string Author;

		public string AuthorHandle;

		public string Difficulty;

		public int Rating;

		public string Status = "published";

		public int LikeCount;

		public int CommentCount;

		public string Description;

		public string JacketUrl;

		public string MusicUrl;

		public string ChartUrl;

		public List<string> Tags = new List<string>();
	}

	public sealed class NextSekaiPage
	{
		public List<NextSekaiLevel> Items = new List<NextSekaiLevel>();

		public string Cursor;
	}

	public sealed class NextSekaiAccount
	{
		public string Title;

		public string Handle;
	}

	public sealed class NextSekaiLoginStart
	{
		public string Key;

		public string OpenUrl;
	}

	public enum NextSekaiLoginState
	{
		Pending,
		Approved,
		Expired
	}

	public sealed class NextSekaiLoginResult
	{
		public NextSekaiLoginState State;

		public string Session;

		public DateTime ExpiresAtUtc;
	}

	/// <summary>
	/// Client for the public Next SEKAI Sonolus API (https://coconut.sonolus.com/next-sekai).
	/// Sign-in uses the Sonolus website handshake: a SHA-1 challenge opens Sonolus for approval,
	/// and the server then returns a session for the signed-in account.
	/// </summary>
	public static class NextSekaiService
	{
		public const string SiteBaseUrl = "https://coconut.sonolus.com/next-sekai";

		public const string SonolusBaseUrl = SiteBaseUrl + "/sonolus";

		private const string OpenLoginBaseUrl = "https://open.sonolus.com/external-login/";

		private const string LoginHostPath = "coconut.sonolus.com/next-sekai";

		private const string SessionPrefsKey = "NextSekai.Session";

		private const string SessionExpiryPrefsKey = "NextSekai.SessionExpiry";

		private const string AccountTitlePrefsKey = "NextSekai.AccountTitle";

		private const string AccountHandlePrefsKey = "NextSekai.AccountHandle";

		private const string UserAgent = "CustomSEKAI/1.0 (+https://github.com/chocohearts/Custom-SEKAI)";

		private const string LocalizationQuery = "localization=en&fallbackLocalization=en";

		private const int JsonTimeoutSeconds = 45;

		private const int DownloadTimeoutSeconds = 180;

		public static string SessionKey
		{
			get
			{
				string key = PlayerPrefs.GetString(SessionPrefsKey, string.Empty);
				if (string.IsNullOrEmpty(key))
				{
					return string.Empty;
				}
				long expiryTicks = long.TryParse(PlayerPrefs.GetString(SessionExpiryPrefsKey, "0"), out long parsed) ? parsed : 0L;
				if (expiryTicks > 0L && DateTime.UtcNow.Ticks >= expiryTicks)
				{
					ClearSession();
					return string.Empty;
				}
				return key;
			}
		}

		public static bool HasSession => !string.IsNullOrEmpty(SessionKey);

		public static NextSekaiAccount Account
		{
			get
			{
				if (!HasSession)
				{
					return null;
				}
				string title = PlayerPrefs.GetString(AccountTitlePrefsKey, string.Empty);
				if (string.IsNullOrEmpty(title))
				{
					return null;
				}
				return new NextSekaiAccount
				{
					Title = title,
					Handle = PlayerPrefs.GetString(AccountHandlePrefsKey, string.Empty)
				};
			}
		}

		public static void ClearSession()
		{
			PlayerPrefs.DeleteKey(SessionPrefsKey);
			PlayerPrefs.DeleteKey(SessionExpiryPrefsKey);
			PlayerPrefs.DeleteKey(AccountTitlePrefsKey);
			PlayerPrefs.DeleteKey(AccountHandlePrefsKey);
			PlayerPrefs.Save();
		}

		public static NextSekaiLoginStart StartLogin()
		{
			string key = Guid.NewGuid().ToString();
			return new NextSekaiLoginStart
			{
				Key = key,
				OpenUrl = OpenLoginBaseUrl + LoginHostPath + "/sonolus/web/authenticate/" + Sha1Hex(key)
			};
		}

		public static async UniTask<NextSekaiLoginResult> PollLoginAsync(string key, CancellationToken token)
		{
			string url = SonolusBaseUrl + "/web/authenticate?" + LocalizationQuery;
			(long status, string body) = await SendAsync(url, "POST", JsonConvert.SerializeObject(new { key }), null, token);
			if (status != 200)
			{
				return new NextSekaiLoginResult { State = NextSekaiLoginState.Pending };
			}

			JObject json = ParseObject(body);
			string session = json?.Value<string>("session");
			if (string.IsNullOrEmpty(session))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_NS_STATUS_BAD_RESPONSE"));
			}

			long expiration = json.Value<long?>("expiration") ?? 0L;
			DateTime expiresAt = expiration > 0L
				? DateTimeOffset.FromUnixTimeMilliseconds(expiration).UtcDateTime
				: DateTime.UtcNow.AddMinutes(30);
			if (expiresAt <= DateTime.UtcNow)
			{
				return new NextSekaiLoginResult { State = NextSekaiLoginState.Expired };
			}

			string title = CleanAuthor(json.Value<string>("title"));
			StoreSession(session, expiresAt, title);
			return new NextSekaiLoginResult { State = NextSekaiLoginState.Approved, Session = session, ExpiresAtUtc = expiresAt };
		}

		public static async UniTask<NextSekaiPage> ListLevelsAsync(bool myCharts, string search, string difficultyTagId, string sort, string status, string cursor, CancellationToken token)
		{
			string session = SessionKey;
			NextSekaiAccount account = Account;
			List<string> query = new List<string>();
			if (myCharts)
			{
				if (string.IsNullOrEmpty(session) || account == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SIGN_IN_REQUIRED"));
				}
				query.Add("type=filter");
				query.Add("author=" + UnityWebRequest.EscapeURL(string.IsNullOrEmpty(account.Handle) ? account.Title : account.Handle));
				query.Add("status=" + UnityWebRequest.EscapeURL(string.IsNullOrEmpty(status) ? "published" : status));
			}
			else
			{
				query.Add("type=advanced");
				if (!string.IsNullOrWhiteSpace(search))
				{
					query.Add("keywords=" + UnityWebRequest.EscapeURL(search.Trim()));
				}
				if (!string.IsNullOrEmpty(difficultyTagId))
				{
					query.Add("includeTagIds=" + UnityWebRequest.EscapeURL(difficultyTagId));
				}
				query.Add("sort=" + UnityWebRequest.EscapeURL(string.IsNullOrEmpty(sort) ? "newest" : sort));
			}
			if (!string.IsNullOrEmpty(cursor))
			{
				query.Add("cursor=" + UnityWebRequest.EscapeURL(cursor));
			}
			query.Add(LocalizationQuery);

			(long statusCode, string body) = await SendAsync(SonolusBaseUrl + "/levels/list?" + string.Join("&", query), "GET", null, session, token);
			if (statusCode == 401)
			{
				ClearSession();
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SIGN_IN_REQUIRED"));
			}
			if (statusCode != 200)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_NS_STATUS_HTTP_FORMAT"), statusCode));
			}

			JObject json = ParseObject(body);
			NextSekaiPage result = new NextSekaiPage();
			if (json == null)
			{
				return result;
			}
			result.Cursor = json.Value<string>("cursor");
			if (json["items"] is JArray items)
			{
				foreach (JToken item in items)
				{
					NextSekaiLevel level = ParseLevel(item as JObject);
					if (level != null)
					{
						result.Items.Add(level);
					}
				}
			}
			return result;
		}

		public static async UniTask<NextSekaiLevel> GetLevelAsync(string name, CancellationToken token)
		{
			if (string.IsNullOrEmpty(name))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SELECT_CHART_FIRST"));
			}

			string url = SonolusBaseUrl + "/levels/" + UnityWebRequest.EscapeURL(name) + "?" + LocalizationQuery;
			(long status, string body) = await SendAsync(url, "GET", null, SessionKey, token);
			if (status != 200)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_NS_STATUS_HTTP_FORMAT"), status));
			}

			JObject json = ParseObject(body);
			NextSekaiLevel level = ParseLevel(json?.Value<JObject>("item"));
			if (level == null)
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_NS_STATUS_BAD_RESPONSE"));
			}
			level.Description = ResolveText(json.Value<string>("description"));
			return level;
		}

		public static async UniTask<CustomMusicScoreEntry> ImportAsync(NextSekaiLevel level, Action<string> progress, CancellationToken token)
		{
			if (level == null)
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SELECT_CHART_FIRST"));
			}

			progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_CHART"));
			NextSekaiLevel detail = await GetLevelAsync(level.Name, token);
			if (string.IsNullOrEmpty(detail.ChartUrl))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_NO_CHART_FILE"));
			}

			string chartTemp = CreateTempPath(".chart");
			string susTemp = CreateTempPath(".sus");
			string audioTemp = CreateTempPath(".mp3");
			string jacketTemp = CreateTempPath(".png");
			CustomMusicScoreEntry entry = null;
			try
			{
				await DownloadFileAsync(detail.ChartUrl, chartTemp, token);

				progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_CONVERTING_CHART"));
				byte[] chartBytes = File.ReadAllBytes(chartTemp);
				SonolusLevelDataConverter.ConversionResult converted = SonolusLevelDataConverter.Convert(chartBytes);
				File.WriteAllText(susTemp, converted.SusText, new UTF8Encoding(false));

				progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_CREATING_ENTRY"));
				entry = CustomMusicScoreManagerService.CreateNewEntry();
				if (entry == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_CREATE_FAILED"));
				}

				CustomMusicScoreManifest manifest = entry.Manifest;
				manifest.title = detail.Title;
				manifest.scoreTitle = string.IsNullOrWhiteSpace(detail.Difficulty) ? detail.Title : detail.Title + " [" + detail.Difficulty.ToUpperInvariant() + "]";
				manifest.userName = detail.Author ?? string.Empty;
				manifest.composer = detail.Artists ?? string.Empty;
				manifest.singer = string.Empty;
				manifest.arranger = string.Empty;
				manifest.lyricist = string.Empty;
				manifest.collaborationLabel = string.Empty;
				manifest.musicDifficultyType = NormalizeDifficulty(detail.Difficulty);
				manifest.playLevel = Math.Max(0, detail.Rating);
				manifest.description = BuildDescription(detail);
				manifest.secForMusicScoreMaker = (int)Math.Ceiling(Math.Max(0.0, converted.DurationSeconds));
				manifest.previewStartTimeSec = 0f;
				manifest.fillerSec = 0f;
				manifest.Normalize();
				entry = CustomMusicScoreManagerService.SaveManifest(entry, manifest) ?? entry;

				progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_CONVERTING_CHART"));
				entry = CustomMusicScoreManagerService.ReplaceScoreFile(entry, susTemp);
				if (entry == null)
				{
					throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SCORE_CONVERT_FAILED"));
				}

				if (!string.IsNullOrEmpty(detail.MusicUrl))
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_AUDIO"));
					await DownloadFileAsync(detail.MusicUrl, audioTemp, token);
					entry = CustomMusicScoreManagerService.ReplaceAudioFile(entry, audioTemp) ?? entry;
				}

				if (!string.IsNullOrEmpty(detail.JacketUrl))
				{
					try
					{
						progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_JACKET"));
						await DownloadFileAsync(detail.JacketUrl, jacketTemp, token);
						entry = CustomMusicScoreManagerService.ReplaceJacketFile(entry, jacketTemp) ?? entry;
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch
					{
						progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_NO_JACKET"));
					}
				}

				progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_COMPLETED"));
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
				DeleteTempFile(susTemp);
				DeleteTempFile(audioTemp);
				DeleteTempFile(jacketTemp);
			}
		}

		private static NextSekaiLevel ParseLevel(JObject json)
		{
			if (json == null)
			{
				return null;
			}

			JObject authorUser = json.Value<JObject>("authorUser");
			NextSekaiLevel level = new NextSekaiLevel
			{
				Name = json.Value<string>("name"),
				Title = ResolveText(json.Value<string>("title")),
				Artists = ResolveText(json.Value<string>("artists")),
				Author = CleanAuthor(json.Value<string>("author")),
				AuthorHandle = authorUser?.Value<string>("handle") ?? string.Empty,
				Rating = json.Value<int?>("rating") ?? 0,
				Status = "published",
				JacketUrl = json.Value<JObject>("cover")?.Value<string>("url"),
				MusicUrl = json.Value<JObject>("bgm")?.Value<string>("url"),
				ChartUrl = json.Value<JObject>("data")?.Value<string>("url")
			};
			if (string.IsNullOrEmpty(level.Author))
			{
				level.Author = CleanAuthor(authorUser?.Value<string>("title"));
			}

			if (json["tags"] is JArray tags)
			{
				foreach (JToken token in tags)
				{
					JObject tag = token as JObject;
					if (tag == null)
					{
						continue;
					}
					string title = tag.Value<string>("title") ?? string.Empty;
					if (string.IsNullOrEmpty(title) || title.StartsWith("##", StringComparison.Ordinal))
					{
						continue;
					}

					string icon = tag.Value<string>("icon");
					if (icon == "heartHollow")
					{
						level.LikeCount = ParseInt(title) ?? level.LikeCount;
						continue;
					}
					if (icon == "comment")
					{
						level.CommentCount = ParseInt(title) ?? level.CommentCount;
						continue;
					}

					string difficulty = DifficultyFromTag(title);
					if (!string.IsNullOrEmpty(difficulty))
					{
						if (string.IsNullOrEmpty(level.Difficulty))
						{
							level.Difficulty = difficulty;
						}
						continue;
					}
					if (title == "#DRAFT")
					{
						level.Status = "draft";
						continue;
					}
					if (title == "#REVIEWING" || title == "Reviewing")
					{
						level.Status = "reviewing";
						continue;
					}

					if (ParseInt(title).HasValue || title == "#PUBLISHED")
					{
						continue;
					}
					level.Tags.Add(title);
				}
			}

			return string.IsNullOrEmpty(level.Name) ? null : level;
		}

		private static string DifficultyFromTag(string tag)
		{
			switch (tag)
			{
				case "#EASY":
					return "easy";
				case "#NORMAL":
					return "normal";
				case "#HARD":
					return "hard";
				case "#EXPERT":
					return "expert";
				case "#MASTER":
					return "master";
				case "#APPEND":
					return "append";
				default:
					return null;
			}
		}

		private static int? ParseInt(string text)
		{
			return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : (int?)null;
		}

		private static string CleanAuthor(string author)
		{
			string text = ResolveText(author);
			if (text.StartsWith("##:", StringComparison.Ordinal))
			{
				text = text.Substring(3);
			}
			return text.Trim();
		}

		private static string ResolveText(string value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return value ?? string.Empty;
			}

			string text = value.Trim();
			const string Prefix = "##LOCALIZE:";
			if (!text.StartsWith(Prefix, StringComparison.Ordinal))
			{
				return text;
			}

			try
			{
				JObject json = JObject.Parse(text.Substring(Prefix.Length));
				string[] keys = { "en", "ja", "ko", "es", "zhs", "zht" };
				foreach (string key in keys)
				{
					string localized = json.Value<string>(key);
					if (!string.IsNullOrWhiteSpace(localized))
					{
						return localized.Trim();
					}
				}
				foreach (JProperty property in json.Properties())
				{
					if (!string.IsNullOrWhiteSpace(property.Value?.ToString()))
					{
						return property.Value.ToString().Trim();
					}
				}
			}
			catch (JsonException)
			{
			}
			return text;
		}

		private static string BuildDescription(NextSekaiLevel level)
		{
			StringBuilder text = new StringBuilder();
			if (!string.IsNullOrWhiteSpace(level.Description))
			{
				text.Append(level.Description.Trim());
				text.Append('\n');
			}
			text.Append(SiteBaseUrl).Append("/levels/").Append(level.Name);
			return text.ToString();
		}

		private static string NormalizeDifficulty(string difficulty)
		{
			switch ((difficulty ?? string.Empty).Trim().ToLowerInvariant())
			{
				case "easy":
				case "normal":
				case "hard":
				case "expert":
				case "master":
				case "append":
					return difficulty.Trim().ToLowerInvariant();
				default:
					return "master";
			}
		}

		private static void StoreSession(string session, DateTime expiresAtUtc, string title)
		{
			PlayerPrefs.SetString(SessionPrefsKey, session ?? string.Empty);
			PlayerPrefs.SetString(SessionExpiryPrefsKey, expiresAtUtc.Ticks.ToString(CultureInfo.InvariantCulture));
			PlayerPrefs.SetString(AccountTitlePrefsKey, title ?? string.Empty);
			PlayerPrefs.SetString(AccountHandlePrefsKey, ExtractHandle(title));
			PlayerPrefs.Save();
		}

		private static string ExtractHandle(string title)
		{
			if (string.IsNullOrEmpty(title))
			{
				return string.Empty;
			}
			int index = title.LastIndexOf('#');
			if (index < 0 || index + 1 >= title.Length)
			{
				return string.Empty;
			}
			string handle = title.Substring(index + 1);
			return handle.All(char.IsDigit) ? handle : string.Empty;
		}

		private static string Sha1Hex(string value)
		{
			using SHA1 sha1 = SHA1.Create();
			byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(value ?? string.Empty));
			StringBuilder text = new StringBuilder(hash.Length * 2);
			foreach (byte b in hash)
			{
				text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
			}
			return text.ToString();
		}

		private static JObject ParseObject(string body)
		{
			if (string.IsNullOrWhiteSpace(body))
			{
				return null;
			}
			try
			{
				return JObject.Parse(body);
			}
			catch (JsonException)
			{
				return null;
			}
		}

		private static async UniTask<(long Status, string Body)> SendAsync(string url, string method, string body, string session, CancellationToken token)
		{
			using UnityWebRequest request = new UnityWebRequest(url, method);
			request.downloadHandler = new DownloadHandlerBuffer();
			request.timeout = JsonTimeoutSeconds;
			request.SetRequestHeader("User-Agent", UserAgent);
			request.SetRequestHeader("Accept", "application/json");
			if (!string.IsNullOrEmpty(session))
			{
				request.SetRequestHeader("Sonolus-Session", session);
			}
			if (method != "GET")
			{
				byte[] payload = string.IsNullOrEmpty(body) ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(body);
				request.uploadHandler = new UploadHandlerRaw(payload);
				request.SetRequestHeader("Content-Type", "application/json");
			}

			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			await UniTask.WaitUntil(() => operation.isDone, cancellationToken: token);
			token.ThrowIfCancellationRequested();

			if (request.result == UnityWebRequest.Result.ConnectionError)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_NETWORK_FAILED_FORMAT"), request.error));
			}
			return (request.responseCode, request.downloadHandler?.text ?? string.Empty);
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

			using UnityWebRequest request = new UnityWebRequest(url, "GET");
			request.downloadHandler = new DownloadHandlerFile(path);
			request.timeout = DownloadTimeoutSeconds;
			request.SetRequestHeader("User-Agent", UserAgent);
			UnityWebRequestAsyncOperation operation = request.SendWebRequest();
			await UniTask.WaitUntil(() => operation.isDone, cancellationToken: token);
			token.ThrowIfCancellationRequested();
			if (request.result != UnityWebRequest.Result.Success)
			{
				DeleteTempFile(path);
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOAD_FAILED_FORMAT"), request.responseCode));
			}
		}

		private static string CreateTempPath(string extension)
		{
			string directory = Path.Combine(Application.temporaryCachePath, "NextSekai");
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
	}
}
