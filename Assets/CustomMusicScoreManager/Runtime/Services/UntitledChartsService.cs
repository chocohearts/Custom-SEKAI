using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sekai.MusicScoreMaker.Common;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

namespace Sekai.CustomMusicScoreManager
{
	public sealed class UntitledChartsChart
	{
		public string Id;

		public string Title;

		public string Artists;

		public string Charter;

		public string Difficulty;

		public int Rating;

		public string Status;

		public int LikeCount;

		public int CommentCount;

		public List<string> Tags = new List<string>();

		public string Description;

		public string JacketUrl;

		public string MusicUrl;

		public string ChartUrl;
	}

	public sealed class UntitledChartsPage
	{
		public List<UntitledChartsChart> Items = new List<UntitledChartsChart>();

		public int Page;

		public int PageCount = 1;
	}

	public sealed class UntitledChartsAccount
	{
		public string Id;

		public string Username;

		public long Handle;
	}

	public sealed class UntitledChartsLoginStart
	{
		public string Id;

		public string PollSecret;

		public string OpenUrl;
	}

	public enum UntitledChartsLoginState
	{
		Pending,
		Approved,
		Expired
	}

	public sealed class UntitledChartsLoginResult
	{
		public UntitledChartsLoginState State;

		public string Session;

		public DateTime ExpiresAtUtc;
	}

	/// <summary>
	/// Client for the public UntitledCharts API (https://api.untitledcharts.com). Sign-in uses the
	/// website login handshake: the API hands out a login request, the user approves it in Sonolus,
	/// and the API then returns a session key for the signed-in account.
	/// </summary>
	public static class UntitledChartsService
	{
		public const string ApiBaseUrl = "https://api.untitledcharts.com";

		public const string SiteBaseUrl = "https://untitledcharts.com";

		public const string SonolusHost = "untitledcharts.com";

		private const string OpenLoginBaseUrl = "https://open.sonolus.com/external-login/";

		private const string SessionPrefsKey = "UntitledCharts.Session";

		private const string SessionExpiryPrefsKey = "UntitledCharts.SessionExpiry";

		private const string UserAgent = "CustomSEKAI/1.0 (+https://github.com/UntitledCharts)";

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

		public static void ClearSession()
		{
			PlayerPrefs.DeleteKey(SessionPrefsKey);
			PlayerPrefs.DeleteKey(SessionExpiryPrefsKey);
			PlayerPrefs.Save();
		}

		private static void StoreSession(string session, DateTime expiresAtUtc)
		{
			PlayerPrefs.SetString(SessionPrefsKey, session ?? string.Empty);
			PlayerPrefs.SetString(SessionExpiryPrefsKey, expiresAtUtc.Ticks.ToString(CultureInfo.InvariantCulture));
			PlayerPrefs.Save();
		}

		public static string BuildOpenUrl(string requestId)
		{
			return OpenLoginBaseUrl + SonolusHost + "/sonolus/authenticate_external?id=" + UnityWebRequest.EscapeURL(requestId ?? string.Empty);
		}

		public static async UniTask<UntitledChartsLoginStart> StartLoginAsync(CancellationToken token)
		{
			(long status, string body) = await SendAsync(ApiBaseUrl + "/v1/sessions/website/login-requests", "POST", null, null, token);
			if (status != 200 && status != 201)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_HTTP_FORMAT"), status));
			}

			JObject json = ParseObject(body);
			string id = json?.Value<string>("id");
			string secret = json?.Value<string>("poll_secret");
			if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(secret))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_BAD_RESPONSE"));
			}
			return new UntitledChartsLoginStart { Id = id, PollSecret = secret, OpenUrl = BuildOpenUrl(id) };
		}

		public static async UniTask<UntitledChartsLoginResult> PollLoginAsync(string id, string secret, CancellationToken token)
		{
			string url = ApiBaseUrl + "/v1/sessions/website/login-requests/" + UnityWebRequest.EscapeURL(id ?? string.Empty) + "?poll_secret=" + UnityWebRequest.EscapeURL(secret ?? string.Empty);
			(long status, string body) = await SendAsync(url, "GET", null, null, token);
			if (status == 202)
			{
				return new UntitledChartsLoginResult { State = UntitledChartsLoginState.Pending };
			}
			if (status == 404)
			{
				return new UntitledChartsLoginResult { State = UntitledChartsLoginState.Expired };
			}
			if (status == 401 || status == 403)
			{
				return new UntitledChartsLoginResult { State = UntitledChartsLoginState.Expired };
			}
			if (status != 200)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_HTTP_FORMAT"), status));
			}

			JObject json = ParseObject(body);
			string session = json?.Value<string>("session");
			string expires = json?.Value<string>("expires_at");
			if (string.IsNullOrEmpty(session))
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_BAD_RESPONSE"));
			}

			DateTime expiresAt = DateTime.UtcNow.AddDays(30);
			if (!string.IsNullOrEmpty(expires) && DateTime.TryParse(expires, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
			{
				expiresAt = parsed.ToUniversalTime();
			}
			StoreSession(session, expiresAt);
			return new UntitledChartsLoginResult { State = UntitledChartsLoginState.Approved, Session = session, ExpiresAtUtc = expiresAt };
		}

		public static async UniTask<UntitledChartsAccount> GetMeAsync(CancellationToken token)
		{
			string key = SessionKey;
			if (string.IsNullOrEmpty(key))
			{
				return null;
			}

			(long status, string body) = await SendAsync(ApiBaseUrl + "/v1/me", "GET", null, key, token);
			if (status == 401)
			{
				ClearSession();
				return null;
			}
			if (status != 200)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_HTTP_FORMAT"), status));
			}

			JObject account = ParseObject(body)?.Value<JObject>("account");
			if (account == null)
			{
				return null;
			}
			return new UntitledChartsAccount
			{
				Id = account.Value<string>("id"),
				Username = account.Value<string>("username"),
				Handle = account.Value<long?>("handle") ?? 0L
			};
		}

		public static async UniTask<UntitledChartsPage> ListChartsAsync(bool myCharts, int page, string search, string difficulty, string sortBy, string sortOrder, CancellationToken token)
		{
			List<string> query = new List<string>
			{
				"page=" + Math.Max(0, page).ToString(CultureInfo.InvariantCulture),
				"status=" + (myCharts ? "ALL" : "PUBLIC"),
				"sort_by=" + UnityWebRequest.EscapeURL(sortBy),
				"sort_order=" + UnityWebRequest.EscapeURL(sortOrder)
			};
			if (!string.IsNullOrWhiteSpace(search))
			{
				query.Add("meta_includes=" + UnityWebRequest.EscapeURL(search.Trim()));
			}
			if (!string.IsNullOrWhiteSpace(difficulty))
			{
				query.Add("difficulty=" + UnityWebRequest.EscapeURL(difficulty));
			}

			string key = myCharts ? SessionKey : (HasSession ? SessionKey : null);
			(long status, string body) = await SendAsync(ApiBaseUrl + "/v1/charts?" + string.Join("&", query), "GET", null, key, token);
			if (status == 401)
			{
				ClearSession();
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SIGN_IN_REQUIRED"));
			}
			if (status != 200)
			{
				throw new InvalidOperationException(string.Format(WordingManager.Get("WORD_CMS_UC_STATUS_HTTP_FORMAT"), status));
			}

			JObject json = ParseObject(body);
			UntitledChartsPage result = new UntitledChartsPage();
			if (json == null)
			{
				return result;
			}
			result.Page = json.Value<int?>("page") ?? 0;
			result.PageCount = Math.Max(1, json.Value<int?>("page_count") ?? 1);
			if (json["items"] is JArray items)
			{
				foreach (JToken item in items)
				{
					UntitledChartsChart chart = ParseChart(item as JObject);
					if (chart != null)
					{
						result.Items.Add(chart);
					}
				}
			}
			return result;
		}

		private static UntitledChartsChart ParseChart(JObject json)
		{
			if (json == null)
			{
				return null;
			}

			JObject files = json.Value<JObject>("files");
			JObject owner = json.Value<JObject>("owner");
			UntitledChartsChart chart = new UntitledChartsChart
			{
				Id = json.Value<string>("id"),
				Title = json.Value<string>("title") ?? string.Empty,
				Artists = json.Value<string>("artists") ?? string.Empty,
				Charter = json.Value<string>("charter") ?? owner?.Value<string>("username") ?? string.Empty,
				Difficulty = json.Value<string>("difficulty"),
				Rating = json.Value<int?>("rating") ?? 0,
				Status = json.Value<string>("status") ?? string.Empty,
				LikeCount = json.Value<int?>("like_count") ?? 0,
				CommentCount = json.Value<int?>("comment_count") ?? 0,
				Description = json.Value<string>("description"),
				JacketUrl = files?.Value<JObject>("jacket")?.Value<string>("url"),
				MusicUrl = files?.Value<JObject>("music")?.Value<string>("url"),
				ChartUrl = files?.Value<JObject>("chart")?.Value<string>("url")
			};

			if (json["tags"] is JArray tags)
			{
				foreach (JToken tag in tags)
				{
					if (tag.Type == JTokenType.String)
					{
						chart.Tags.Add(tag.Value<string>());
					}
				}
			}
			return string.IsNullOrEmpty(chart.Id) ? null : chart;
		}

		public static async UniTask<CustomMusicScoreEntry> ImportAsync(UntitledChartsChart chart, Action<string> progress, CancellationToken token)
		{
			if (chart == null)
			{
				throw new InvalidOperationException(WordingManager.Get("WORD_CMS_UC_STATUS_SELECT_CHART_FIRST"));
			}
			if (string.IsNullOrEmpty(chart.ChartUrl))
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
				progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_CHART"));
				await DownloadFileAsync(chart.ChartUrl, chartTemp, token);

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
				string difficulty = NormalizeDifficulty(chart.Difficulty);
				manifest.title = chart.Title;
				manifest.scoreTitle = string.IsNullOrWhiteSpace(chart.Difficulty) ? chart.Title : chart.Title + " [" + chart.Difficulty.ToUpperInvariant() + "]";
				manifest.userName = chart.Charter ?? string.Empty;
				manifest.composer = chart.Artists ?? string.Empty;
				manifest.singer = string.Empty;
				manifest.arranger = string.Empty;
				manifest.lyricist = string.Empty;
				manifest.collaborationLabel = string.Empty;
				manifest.musicDifficultyType = difficulty;
				manifest.playLevel = Math.Max(0, chart.Rating);
				manifest.description = BuildDescription(chart);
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

				if (!string.IsNullOrEmpty(chart.MusicUrl))
				{
					progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_AUDIO"));
					await DownloadFileAsync(chart.MusicUrl, audioTemp, token);
					entry = CustomMusicScoreManagerService.ReplaceAudioFile(entry, audioTemp) ?? entry;
				}

				if (!string.IsNullOrEmpty(chart.JacketUrl))
				{
					try
					{
						progress?.Invoke(WordingManager.Get("WORD_CMS_UC_STATUS_DOWNLOADING_JACKET"));
						await DownloadFileAsync(chart.JacketUrl, jacketTemp, token);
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

		private static string BuildDescription(UntitledChartsChart chart)
		{
			StringBuilder text = new StringBuilder();
			if (!string.IsNullOrWhiteSpace(chart.Description))
			{
				text.Append(chart.Description.Trim());
			}
			if (text.Length > 0)
			{
				text.Append('\n');
			}
			text.Append(SiteBaseUrl).Append("/charts/").Append(chart.Id);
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

		private static async UniTask<(long Status, string Body)> SendAsync(string url, string method, string body, string bearer, CancellationToken token)
		{
			using UnityWebRequest request = new UnityWebRequest(url, method);
			request.downloadHandler = new DownloadHandlerBuffer();
			request.timeout = JsonTimeoutSeconds;
			request.SetRequestHeader("User-Agent", UserAgent);
			request.SetRequestHeader("Accept", "application/json");
			if (!string.IsNullOrEmpty(bearer))
			{
				request.SetRequestHeader("Authorization", "Bearer " + bearer);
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
			string directory = Path.Combine(Application.temporaryCachePath, "UntitledCharts");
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
