using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sekai.MusicScoreMaker.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sekai.CustomMusicScoreManager
{
	public sealed partial class ScreenLayerCustomMusicScoreManager
	{
		private const int UntitledChartsPageSize = 10;

		private static readonly string[] UntitledChartsDifficulties =
		{
			null,
			"easy",
			"normal",
			"hard",
			"expert",
			"master",
			"append"
		};

		private static readonly string[] UntitledChartsDifficultyLabels =
		{
			"WORD_CMS_UC_DIFFICULTY_ANY",
			"EASY",
			"NORMAL",
			"HARD",
			"EXPERT",
			"MASTER",
			"APPEND"
		};

		private static readonly string[] UntitledChartsSortLabels =
		{
			"WORD_CMS_UC_SORT_NEWEST",
			"WORD_CMS_UC_SORT_LIKES",
			"WORD_CMS_UC_SORT_RATING"
		};

		private static readonly string[] UntitledChartsSortKeys =
		{
			"created_at",
			"likes",
			"rating"
		};

		private RectTransform _untitledOverlay;
		private RectTransform _untitledListContent;
		private TMP_InputField _untitledSearchInput;
		private TextMeshProUGUI _untitledStatusText;
		private TextMeshProUGUI _untitledEmptyText;
		private TextMeshProUGUI _untitledAccountText;
		private TextMeshProUGUI _untitledDetailTitle;
		private TextMeshProUGUI _untitledDetailMeta;
		private TextMeshProUGUI _untitledDetailTags;
		private TextMeshProUGUI _untitledPageLabel;
		private Button _untitledSignInButton;
		private TextMeshProUGUI _untitledSignInLabel;
		private Button _untitledMyChartsButton;
		private TextMeshProUGUI _untitledMyChartsLabel;
		private Button _untitledDifficultyButton;
		private TextMeshProUGUI _untitledDifficultyLabel;
		private Button _untitledSortButton;
		private TextMeshProUGUI _untitledSortLabel;
		private Button _untitledPrevButton;
		private Button _untitledNextButton;
		private Button _untitledImportButton;
		private readonly List<UntitledChartsRowView> _untitledRows = new List<UntitledChartsRowView>();
		private UntitledChartsChart _untitledSelected;
		private UntitledChartsAccount _untitledAccount;
		private int _untitledPage;
		private int _untitledPageCount = 1;
		private int _untitledDifficultyIndex;
		private int _untitledSortIndex;
		private bool _untitledMyCharts;
		private bool _untitledLoading;
		private bool _untitledImporting;
		private bool _untitledSigningIn;
		private CancellationTokenSource _untitledCts;
		private CancellationTokenSource _untitledSignInCts;

		private void OpenUntitledChartsDialog()
		{
			EnsureUntitledChartsOverlay();
			if (_untitledOverlay == null)
			{
				SetStatus(L("WORD_CMS_UC_STATUS_OPEN_FAILED"));
				return;
			}

			_untitledOverlay.gameObject.SetActive(true);
			_untitledOverlay.SetAsLastSibling();
			_untitledCts?.Cancel();
			_untitledCts?.Dispose();
			_untitledCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			RefreshUntitledAccountAsync().Forget();
			RefreshUntitledChartsAsync(0).Forget();
			UpdateUntitledButtons();
		}

		private void CloseUntitledChartsDialog()
		{
			_untitledSignInCts?.Cancel();
			_untitledSignInCts?.Dispose();
			_untitledSignInCts = null;
			_untitledSigningIn = false;
			_untitledCts?.Cancel();
			_untitledCts?.Dispose();
			_untitledCts = null;
			if (_untitledOverlay != null)
			{
				_untitledOverlay.gameObject.SetActive(false);
			}
		}

		private void EnsureUntitledChartsOverlay()
		{
			if (_untitledOverlay != null)
			{
				return;
			}

			RectTransform root = GetComponent<RectTransform>();
			if (root == null)
			{
				return;
			}

			RectTransform overlay = CreatePanel("UntitledChartsOverlay", root, new Color32(0, 0, 0, 190));
			Stretch(overlay);
			_untitledOverlay = overlay;

			RectTransform dialog = CreatePanel("UntitledChartsDialog", overlay, new Color32(31, 37, 45, 255));
			SetAnchor(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 860f));

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_UC_TITLE", 36, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 32f, 24f, 460f, 52f);

			_untitledAccountText = CreateText("AccountText", dialog, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Right);
			_untitledAccountText.color = new Color32(160, 172, 184, 255);
			_untitledAccountText.raycastTarget = false;
			SetStretchTop(_untitledAccountText.rectTransform, 520f, 34f, 190f, 34f);

			Button closeButton = CreateLocalizedButton("CloseButton", dialog, "WORD_CMS_CLOSE", CloseUntitledChartsDialog, 130f, 52f);
			SetAnchor(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(130f, 52f));

			Image searchBox = CreateImage("SearchBox", dialog, new Color32(22, 26, 32, 255));
			SetStretchTop(searchBox.rectTransform, 32f, 96f, 828f, 58f);
			RectTransform searchTextArea = CreateRect("TextArea", searchBox.rectTransform);
			searchTextArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(searchTextArea, 16f, 6f, 16f, 6f);

			TextMeshProUGUI searchText = CreateText("Text", searchTextArea, string.Empty, 23, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchText.rectTransform, 4f, 0f, 4f, 0f);
			searchText.raycastTarget = false;
			TextMeshProUGUI searchPlaceholder = CreateLocalizedText("Placeholder", searchTextArea, "WORD_CMS_UC_SEARCH_PLACEHOLDER", 23, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchPlaceholder.rectTransform, 4f, 0f, 4f, 0f);
			searchPlaceholder.color = new Color32(136, 146, 158, 180);
			searchPlaceholder.raycastTarget = false;

			_untitledSearchInput = searchBox.gameObject.AddComponent<TMP_InputField>();
			_untitledSearchInput.textViewport = searchTextArea;
			_untitledSearchInput.textComponent = searchText;
			_untitledSearchInput.placeholder = searchPlaceholder;
			_untitledSearchInput.targetGraphic = searchBox;
			_untitledSearchInput.onEndEdit.AddListener(_ => RefreshUntitledChartsAsync(0).Forget());
			_untitledSearchInput.onSubmit.AddListener(_ => RefreshUntitledChartsAsync(0).Forget());

			_untitledSignInButton = CreateButton("SignInButton", dialog, L("WORD_CMS_UC_SIGN_IN"), StartUntitledSignIn, 256f, 58f);
			SetAnchor(_untitledSignInButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-178f, -96f), new Vector2(256f, 58f));
			_untitledSignInLabel = _untitledSignInButton.GetComponentInChildren<TextMeshProUGUI>();

			Button refreshButton = CreateLocalizedButton("RefreshButton", dialog, "WORD_CMS_UC_REFRESH", () => RefreshUntitledChartsAsync(_untitledPage).Forget(), 130f, 58f);
			SetAnchor(refreshButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -96f), new Vector2(130f, 58f));

			_untitledMyChartsButton = CreateButton("MyChartsButton", dialog, L("WORD_CMS_UC_ALL_CHARTS"), ToggleUntitledMyCharts, 220f, 48f);
			SetAnchor(_untitledMyChartsButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -166f), new Vector2(220f, 48f));
			_untitledMyChartsLabel = _untitledMyChartsButton.GetComponentInChildren<TextMeshProUGUI>();

			_untitledDifficultyButton = CreateButton("DifficultyButton", dialog, L("WORD_CMS_UC_DIFFICULTY_ANY"), CycleUntitledDifficulty, 220f, 48f);
			SetAnchor(_untitledDifficultyButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(264f, -166f), new Vector2(220f, 48f));
			_untitledDifficultyLabel = _untitledDifficultyButton.GetComponentInChildren<TextMeshProUGUI>();

			_untitledSortButton = CreateButton("SortButton", dialog, L("WORD_CMS_UC_SORT_NEWEST"), CycleUntitledSort, 220f, 48f);
			SetAnchor(_untitledSortButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(496f, -166f), new Vector2(220f, 48f));
			_untitledSortLabel = _untitledSortButton.GetComponentInChildren<TextMeshProUGUI>();

			ScrollRect listScroll = CreateScrollRect("ChartScroll", dialog, out _untitledListContent);
			SetStretchOffsets(listScroll.GetComponent<RectTransform>(), 32f, 136f, 540f, 226f);

			_untitledEmptyText = CreateLocalizedText("EmptyText", dialog, "WORD_CMS_UC_STATUS_LOADING", 22, FontStyles.Normal, TextAlignmentOptions.Center);
			_untitledEmptyText.raycastTarget = false;
			SetStretchOffsets(_untitledEmptyText.rectTransform, 32f, 136f, 540f, 226f);

			_untitledPrevButton = CreateButton("PrevButton", dialog, "< " + L("WORD_CMS_UC_PREV"), () => ChangeUntitledPage(-1).Forget(), 150f, 46f);
			SetAnchor(_untitledPrevButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 74f), new Vector2(150f, 46f));

			_untitledNextButton = CreateButton("NextButton", dialog, L("WORD_CMS_UC_NEXT") + " >", () => ChangeUntitledPage(1).Forget(), 150f, 46f);
			SetAnchor(_untitledNextButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(194f, 74f), new Vector2(150f, 46f));

			_untitledPageLabel = CreateText("PageLabel", dialog, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.Left);
			_untitledPageLabel.color = new Color32(160, 172, 184, 255);
			_untitledPageLabel.raycastTarget = false;
			SetStretchBottom(_untitledPageLabel.rectTransform, 360f, 82f, 540f, 34f);

			RectTransform detail = CreatePanel("ChartDetail", dialog, new Color32(28, 34, 42, 255));
			SetStretchOffsets(detail, 800f, 96f, 32f, 230f);
			VerticalLayoutGroup detailLayout = detail.gameObject.AddComponent<VerticalLayoutGroup>();
			detailLayout.padding = new RectOffset(24, 24, 22, 22);
			detailLayout.spacing = 12f;
			detailLayout.childControlWidth = true;
			detailLayout.childControlHeight = true;
			detailLayout.childForceExpandWidth = true;
			detailLayout.childForceExpandHeight = false;

			_untitledDetailTitle = CreateLocalizedText("ChartTitle", detail, "WORD_CMS_UC_DETAIL_EMPTY", 30, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement detailTitleLayout = _untitledDetailTitle.gameObject.AddComponent<LayoutElement>();
			detailTitleLayout.minHeight = 84f;
			detailTitleLayout.preferredHeight = 84f;
			_untitledDetailTitle.enableWordWrapping = true;
			_untitledDetailTitle.overflowMode = TextOverflowModes.Ellipsis;

			_untitledDetailMeta = CreateText("ChartMeta", detail, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			LayoutElement detailMetaLayout = _untitledDetailMeta.gameObject.AddComponent<LayoutElement>();
			detailMetaLayout.minHeight = 190f;
			detailMetaLayout.preferredHeight = 190f;
			_untitledDetailMeta.enableWordWrapping = true;
			_untitledDetailMeta.overflowMode = TextOverflowModes.Ellipsis;

			_untitledDetailTags = CreateText("ChartTags", detail, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			LayoutElement detailTagsLayout = _untitledDetailTags.gameObject.AddComponent<LayoutElement>();
			detailTagsLayout.minHeight = 96f;
			detailTagsLayout.preferredHeight = 96f;
			_untitledDetailTags.enableWordWrapping = true;
			_untitledDetailTags.overflowMode = TextOverflowModes.Ellipsis;
			_untitledDetailTags.color = new Color32(160, 172, 184, 255);

			TextMeshProUGUI hint = CreateLocalizedText("Hint", detail, "WORD_CMS_UC_HINT", 18, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			hint.enableWordWrapping = true;
			hint.overflowMode = TextOverflowModes.Ellipsis;
			hint.color = new Color32(136, 146, 158, 255);
			LayoutElement hintLayout = hint.gameObject.AddComponent<LayoutElement>();
			hintLayout.minHeight = 96f;
			hintLayout.preferredHeight = 96f;

			RectTransform spacer = CreateRect("Spacer", detail);
			LayoutElement spacerLayout = spacer.gameObject.AddComponent<LayoutElement>();
			spacerLayout.minHeight = 1f;
			spacerLayout.flexibleHeight = 1f;

			_untitledStatusText = CreateText("StatusText", dialog, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.Left);
			_untitledStatusText.enableWordWrapping = true;
			_untitledStatusText.overflowMode = TextOverflowModes.Ellipsis;
			_untitledStatusText.color = new Color32(160, 172, 184, 255);
			_untitledStatusText.raycastTarget = false;
			SetStretchBottom(_untitledStatusText.rectTransform, 32f, 22f, 500f, 44f);

			_untitledImportButton = CreateLocalizedButton("ImportButton", dialog, "WORD_CMS_UC_IMPORT", StartUntitledImport, 320f, 54f);
			SetAnchor(_untitledImportButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 20f), new Vector2(320f, 54f));

			_untitledOverlay.gameObject.SetActive(false);
			UpdateUntitledButtons();
		}

		private void ToggleUntitledMyCharts()
		{
			if (!UntitledChartsService.HasSession)
			{
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_REQUIRED"));
				return;
			}
			_untitledMyCharts = !_untitledMyCharts;
			RefreshUntitledChartsAsync(0).Forget();
		}

		private void CycleUntitledDifficulty()
		{
			_untitledDifficultyIndex = (_untitledDifficultyIndex + 1) % UntitledChartsDifficulties.Length;
			RefreshUntitledChartsAsync(0).Forget();
		}

		private void CycleUntitledSort()
		{
			_untitledSortIndex = (_untitledSortIndex + 1) % UntitledChartsSortKeys.Length;
			RefreshUntitledChartsAsync(0).Forget();
		}

		private async UniTask ChangeUntitledPage(int delta)
		{
			int page = Math.Max(0, Math.Min(_untitledPageCount - 1, _untitledPage + delta));
			if (page == _untitledPage)
			{
				return;
			}
			await RefreshUntitledChartsAsync(page);
		}

		private async UniTask RefreshUntitledAccountAsync()
		{
			if (!UntitledChartsService.HasSession)
			{
				_untitledAccount = null;
				RefreshUntitledAccountText();
				UpdateUntitledButtons();
				return;
			}

			try
			{
				CancellationToken token = _untitledCts?.Token ?? this.GetCancellationTokenOnDestroy();
				_untitledAccount = await UntitledChartsService.GetMeAsync(token);
			}
			catch (OperationCanceledException)
			{
				return;
			}
			catch
			{
				_untitledAccount = null;
			}
			RefreshUntitledAccountText();
			UpdateUntitledButtons();
		}

		private void RefreshUntitledAccountText()
		{
			if (_untitledAccountText != null)
			{
				_untitledAccountText.text = _untitledAccount == null ? string.Empty : string.Format(L("WORD_CMS_UC_ACCOUNT_FORMAT"), _untitledAccount.Username, _untitledAccount.Handle);
			}
			if (_untitledSignInLabel != null)
			{
				_untitledSignInLabel.text = L(UntitledChartsService.HasSession ? "WORD_CMS_UC_SIGN_OUT" : "WORD_CMS_UC_SIGN_IN");
			}
			if (_untitledMyChartsLabel != null)
			{
				_untitledMyChartsLabel.text = L(_untitledMyCharts ? "WORD_CMS_UC_MY_CHARTS" : "WORD_CMS_UC_ALL_CHARTS");
			}
			if (_untitledMyChartsButton != null)
			{
				_untitledMyChartsButton.interactable = UntitledChartsService.HasSession || _untitledMyCharts;
			}
		}

		private async UniTask RefreshUntitledChartsAsync(int page)
		{
			if (_untitledLoading || _untitledImporting)
			{
				return;
			}
			if (_untitledMyCharts && !UntitledChartsService.HasSession)
			{
				_untitledMyCharts = false;
			}

			_untitledLoading = true;
			UpdateUntitledButtons();
			SetUntitledStatus(L("WORD_CMS_UC_STATUS_LOADING"));
			if (_untitledEmptyText != null)
			{
				_untitledEmptyText.text = L("WORD_CMS_UC_STATUS_LOADING");
				_untitledEmptyText.gameObject.SetActive(true);
			}
			ClearUntitledRows();

			try
			{
				CancellationToken token = _untitledCts?.Token ?? this.GetCancellationTokenOnDestroy();
				string search = _untitledSearchInput != null ? _untitledSearchInput.text : string.Empty;
				string difficulty = UntitledChartsDifficulties[_untitledDifficultyIndex];
				UntitledChartsPage result = await UntitledChartsService.ListChartsAsync(
					_untitledMyCharts,
					Math.Max(0, page),
					search,
					difficulty,
					UntitledChartsSortKeys[_untitledSortIndex],
					"desc",
					token);

				_untitledPage = result.Page;
				_untitledPageCount = Math.Max(1, result.PageCount);
				foreach (UntitledChartsChart chart in result.Items)
				{
					_untitledRows.Add(CreateUntitledChartsRow(chart));
				}

				if (_untitledEmptyText != null)
				{
					_untitledEmptyText.text = L("WORD_CMS_UC_STATUS_EMPTY");
					_untitledEmptyText.gameObject.SetActive(result.Items.Count == 0);
				}
				SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_COUNT_FORMAT"), result.Items.Count, _untitledPage + 1, _untitledPageCount));

				if (_untitledSelected == null || result.Items.All(item => item.Id != _untitledSelected.Id))
				{
					SelectUntitledChart(result.Items.FirstOrDefault());
				}
				else
				{
					UpdateUntitledRowSelection();
					UpdateUntitledDetail();
					UpdateUntitledButtons();
				}

				if (_untitledPageLabel != null)
				{
					_untitledPageLabel.text = string.Format(L("WORD_CMS_UC_PAGE_FORMAT"), _untitledPage + 1, _untitledPageCount);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_LOAD_FAILED_FORMAT"), exception.Message));
				if (_untitledEmptyText != null)
				{
					_untitledEmptyText.text = L("WORD_CMS_UC_STATUS_LOAD_FAILED");
					_untitledEmptyText.gameObject.SetActive(true);
				}
			}
			finally
			{
				_untitledLoading = false;
				UpdateUntitledButtons();
			}
		}

		private void ClearUntitledRows()
		{
			foreach (UntitledChartsRowView row in _untitledRows)
			{
				if (row.Root != null)
				{
					row.Root.SetActive(false);
					Destroy(row.Root);
				}
			}
			_untitledRows.Clear();
		}

		private UntitledChartsRowView CreateUntitledChartsRow(UntitledChartsChart chart)
		{
			GameObject root = new GameObject("ChartCell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(_untitledListContent, false);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredHeight = 96f;
			layout.minHeight = 96f;

			Image image = root.GetComponent<Image>();
			image.color = new Color32(39, 46, 55, 255);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			button.colors = colors;
			button.onClick.AddListener(() => SelectUntitledChart(chart));

			TextMeshProUGUI title = CreateText("Title", root.transform, chart.Title, 23, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 18f, 10f, 18f, 38f);

			string difficulty = string.IsNullOrEmpty(chart.Difficulty) ? "—" : chart.Difficulty.ToUpperInvariant() + " " + chart.Rating.ToString(CultureInfo.InvariantCulture);
			TextMeshProUGUI meta = CreateText("Meta", root.transform, string.Format(L("WORD_CMS_UC_ROW_META_FORMAT"), DisplayUntitledText(chart.Charter), difficulty, chart.LikeCount), 18, FontStyles.Normal, TextAlignmentOptions.Left);
			meta.color = new Color32(160, 172, 184, 255);
			SetStretchTop(meta.rectTransform, 18f, 52f, 18f, 30f);
			return new UntitledChartsRowView(root, image, chart);
		}

		private void SelectUntitledChart(UntitledChartsChart chart)
		{
			_untitledSelected = chart;
			UpdateUntitledRowSelection();
			UpdateUntitledDetail();
			UpdateUntitledButtons();
		}

		private void UpdateUntitledRowSelection()
		{
			foreach (UntitledChartsRowView row in _untitledRows)
			{
				if (row.Background != null)
				{
					row.Background.color = row.Chart == _untitledSelected ? new Color32(52, 91, 112, 255) : new Color32(39, 46, 55, 255);
				}
			}
		}

		private void UpdateUntitledDetail()
		{
			if (_untitledDetailTitle == null)
			{
				return;
			}

			UntitledChartsChart chart = _untitledSelected;
			if (chart == null)
			{
				_untitledDetailTitle.text = L("WORD_CMS_UC_DETAIL_EMPTY");
				_untitledDetailMeta.text = string.Empty;
				_untitledDetailTags.text = string.Empty;
				return;
			}

			_untitledDetailTitle.text = chart.Title;
			string difficulty = string.IsNullOrEmpty(chart.Difficulty) ? "—" : chart.Difficulty.ToUpperInvariant() + "  Lv." + chart.Rating.ToString(CultureInfo.InvariantCulture);
			_untitledDetailMeta.text = string.Format(
				L("WORD_CMS_UC_DETAIL_META_FORMAT"),
				DisplayUntitledText(chart.Artists),
				DisplayUntitledText(chart.Charter),
				difficulty,
				chart.LikeCount,
				chart.CommentCount,
				chart.Status) + "\n\n" + DisplayUntitledText(chart.Description);
			_untitledDetailTags.text = chart.Tags == null || chart.Tags.Count == 0
				? string.Empty
				: string.Format(L("WORD_CMS_UC_DETAIL_TAGS_FORMAT"), string.Join(", ", chart.Tags));
		}

		private static string DisplayUntitledText(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
		}

		private void UpdateUntitledButtons()
		{
			bool busy = _untitledLoading || _untitledImporting;
			if (_untitledImportButton != null)
			{
				_untitledImportButton.interactable = _untitledSelected != null && !busy;
			}
			if (_untitledPrevButton != null)
			{
				_untitledPrevButton.interactable = !busy && _untitledPage > 0;
			}
			if (_untitledNextButton != null)
			{
				_untitledNextButton.interactable = !busy && _untitledPage + 1 < _untitledPageCount;
			}
			if (_untitledDifficultyButton != null)
			{
				_untitledDifficultyButton.interactable = !busy;
				if (_untitledDifficultyLabel != null)
				{
					string key = UntitledChartsDifficultyLabels[_untitledDifficultyIndex];
					_untitledDifficultyLabel.text = key.StartsWith("WORD_", StringComparison.Ordinal) ? L(key) : key;
				}
			}
			if (_untitledSortButton != null)
			{
				_untitledSortButton.interactable = !busy;
				if (_untitledSortLabel != null)
				{
					_untitledSortLabel.text = L(UntitledChartsSortLabels[_untitledSortIndex]);
				}
			}
			if (_untitledSignInButton != null)
			{
				_untitledSignInButton.interactable = !_untitledImporting;
			}
			if (_untitledMyChartsButton != null)
			{
				_untitledMyChartsButton.interactable = !busy && (UntitledChartsService.HasSession || _untitledMyCharts);
			}
			if (_untitledSearchInput != null)
			{
				_untitledSearchInput.interactable = !_untitledImporting;
			}
			RefreshUntitledAccountText();
		}

		private void SetUntitledStatus(string message)
		{
			if (_untitledStatusText != null)
			{
				_untitledStatusText.text = message ?? string.Empty;
			}
		}

		private void StartUntitledSignIn()
		{
			if (_untitledSigningIn)
			{
				_untitledSignInCts?.Cancel();
				return;
			}
			if (UntitledChartsService.HasSession)
			{
				UntitledChartsService.ClearSession();
				_untitledAccount = null;
				_untitledMyCharts = false;
				RefreshUntitledAccountText();
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGNED_OUT"));
				RefreshUntitledChartsAsync(0).Forget();
				return;
			}

			RunUntitledSignInAsync().Forget();
		}

		private async UniTaskVoid RunUntitledSignInAsync()
		{
			_untitledSigningIn = true;
			_untitledSignInCts?.Cancel();
			_untitledSignInCts?.Dispose();
			_untitledSignInCts = CancellationTokenSource.CreateLinkedTokenSource(_untitledCts?.Token ?? this.GetCancellationTokenOnDestroy());
			CancellationToken token = _untitledSignInCts.Token;
			UpdateUntitledButtons();
			if (_untitledSignInLabel != null)
			{
				_untitledSignInLabel.text = L("WORD_CMS_UC_CANCEL");
			}

			try
			{
				UntitledChartsLoginStart login = await UntitledChartsService.StartLoginAsync(token);
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_OPENED"));
				Application.OpenURL(login.OpenUrl);

				for (int attempt = 0; attempt < 300; attempt++)
				{
					await UniTask.Delay(1000, DelayType.Realtime, PlayerLoopTiming.Update, token);
					UntitledChartsLoginResult result = await UntitledChartsService.PollLoginAsync(login.Id, login.PollSecret, token);
					if (result.State == UntitledChartsLoginState.Approved)
					{
						await RefreshUntitledAccountAsync();
						string name = _untitledAccount?.Username ?? string.Empty;
						SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_SIGN_IN_DONE_FORMAT"), name));
						await RefreshUntitledChartsAsync(0);
						return;
					}
					if (result.State == UntitledChartsLoginState.Expired)
					{
						SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_EXPIRED"));
						return;
					}
					SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_WAITING"));
				}
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_EXPIRED"));
			}
			catch (OperationCanceledException)
			{
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_CANCELLED"));
			}
			catch (Exception exception)
			{
				SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_SIGN_IN_FAILED_FORMAT"), exception.Message));
			}
			finally
			{
				_untitledSigningIn = false;
				if (_untitledSignInLabel != null)
				{
					_untitledSignInLabel.text = L(UntitledChartsService.HasSession ? "WORD_CMS_UC_SIGN_OUT" : "WORD_CMS_UC_SIGN_IN");
				}
				UpdateUntitledButtons();
			}
		}

		private void StartUntitledImport()
		{
			if (_untitledImporting)
			{
				return;
			}
			if (_untitledSelected == null)
			{
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_SELECT_CHART_FIRST"));
				return;
			}
			ImportUntitledChartAsync(_untitledSelected).Forget();
		}

		private async UniTaskVoid ImportUntitledChartAsync(UntitledChartsChart chart)
		{
			_untitledImporting = true;
			UpdateUntitledButtons();
			try
			{
				CancellationToken token = _untitledCts?.Token ?? this.GetCancellationTokenOnDestroy();
				SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORTING_FORMAT"), chart.Title));
				CustomMusicScoreEntry entry = await UntitledChartsService.ImportAsync(chart, SetUntitledStatus, token);
				CloseUntitledChartsDialog();
				_selected = new CustomMusicScoreManagerItem(entry, DateTime.Now, File.Exists(entry.ManifestPath), File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORTED_FORMAT"), chart.Title));
			}
			catch (OperationCanceledException)
			{
				SetUntitledStatus(L("WORD_CMS_UC_STATUS_CANCELLED"));
			}
			catch (Exception exception)
			{
				SetUntitledStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORT_FAILED_FORMAT"), exception.Message));
			}
			finally
			{
				_untitledImporting = false;
				UpdateUntitledButtons();
			}
		}

		private sealed class UntitledChartsRowView
		{
			public GameObject Root { get; }

			public Image Background { get; }

			public UntitledChartsChart Chart { get; }

			public UntitledChartsRowView(GameObject root, Image background, UntitledChartsChart chart)
			{
				Root = root;
				Background = background;
				Chart = chart;
			}
		}
	}
}
