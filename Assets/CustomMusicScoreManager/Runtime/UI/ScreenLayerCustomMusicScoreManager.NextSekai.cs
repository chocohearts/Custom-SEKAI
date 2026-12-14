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
		private const float NextSekaiFilterButtonWidth = 180f;

		private static readonly string[] NextSekaiDifficulties =
		{
			null,
			"1",
			"2",
			"3",
			"4",
			"5",
			"6"
		};

		private static readonly string[] NextSekaiDifficultyLabels =
		{
			"WORD_CMS_UC_DIFFICULTY_ANY",
			"EASY",
			"NORMAL",
			"HARD",
			"EXPERT",
			"MASTER",
			"APPEND"
		};

		private static readonly string[] NextSekaiSortKeys =
		{
			"newest",
			"popular",
			"default"
		};

		private static readonly string[] NextSekaiSortLabels =
		{
			"WORD_CMS_NS_SORT_NEWEST",
			"WORD_CMS_NS_SORT_POPULAR",
			"WORD_CMS_NS_SORT_DEFAULT"
		};

		private static readonly string[] NextSekaiStatusKeys =
		{
			"published",
			"reviewing",
			"draft"
		};

		private static readonly string[] NextSekaiStatusLabels =
		{
			"WORD_CMS_NS_STATUS_PUBLISHED",
			"WORD_CMS_NS_STATUS_REVIEWING",
			"WORD_CMS_NS_STATUS_DRAFT"
		};

		private RectTransform _nextSekaiOverlay;
		private RectTransform _nextSekaiListContent;
		private TMP_InputField _nextSekaiSearchInput;
		private TextMeshProUGUI _nextSekaiStatusText;
		private TextMeshProUGUI _nextSekaiEmptyText;
		private TextMeshProUGUI _nextSekaiAccountText;
		private TextMeshProUGUI _nextSekaiDetailTitle;
		private TextMeshProUGUI _nextSekaiDetailMeta;
		private TextMeshProUGUI _nextSekaiDetailTags;
		private TextMeshProUGUI _nextSekaiPageLabel;
		private Button _nextSekaiSignInButton;
		private TextMeshProUGUI _nextSekaiSignInLabel;
		private Button _nextSekaiMyChartsButton;
		private TextMeshProUGUI _nextSekaiMyChartsLabel;
		private Button _nextSekaiStatusButton;
		private TextMeshProUGUI _nextSekaiStatusLabel;
		private Button _nextSekaiDifficultyButton;
		private TextMeshProUGUI _nextSekaiDifficultyLabel;
		private Button _nextSekaiSortButton;
		private TextMeshProUGUI _nextSekaiSortLabel;
		private Button _nextSekaiPrevButton;
		private Button _nextSekaiNextButton;
		private Button _nextSekaiImportButton;
		private readonly List<NextSekaiRowView> _nextSekaiRows = new List<NextSekaiRowView>();
		private readonly List<string> _nextSekaiCursors = new List<string>();
		private NextSekaiLevel _nextSekaiSelected;
		private NextSekaiAccount _nextSekaiAccount;
		private int _nextSekaiPage;
		private int _nextSekaiDifficultyIndex;
		private int _nextSekaiSortIndex;
		private int _nextSekaiStatusIndex;
		private bool _nextSekaiMyCharts;
		private bool _nextSekaiHasNext;
		private bool _nextSekaiLoading;
		private bool _nextSekaiImporting;
		private bool _nextSekaiSigningIn;
		private CancellationTokenSource _nextSekaiCts;
		private CancellationTokenSource _nextSekaiSignInCts;

		private void OpenNextSekaiDialog()
		{
			EnsureNextSekaiOverlay();
			if (_nextSekaiOverlay == null)
			{
				SetStatus(L("WORD_CMS_NS_STATUS_OPEN_FAILED"));
				return;
			}

			_nextSekaiOverlay.gameObject.SetActive(true);
			_nextSekaiOverlay.SetAsLastSibling();
			_nextSekaiCts?.Cancel();
			_nextSekaiCts?.Dispose();
			_nextSekaiCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			RefreshNextSekaiAccount();
			ResetNextSekaiPagingAsync().Forget();
			UpdateNextSekaiButtons();
		}

		private void CloseNextSekaiDialog()
		{
			_nextSekaiSignInCts?.Cancel();
			_nextSekaiSignInCts?.Dispose();
			_nextSekaiSignInCts = null;
			_nextSekaiSigningIn = false;
			_nextSekaiCts?.Cancel();
			_nextSekaiCts?.Dispose();
			_nextSekaiCts = null;
			if (_nextSekaiOverlay != null)
			{
				_nextSekaiOverlay.gameObject.SetActive(false);
			}
		}

		private void EnsureNextSekaiOverlay()
		{
			if (_nextSekaiOverlay != null)
			{
				return;
			}

			RectTransform root = GetComponent<RectTransform>();
			if (root == null)
			{
				return;
			}

			RectTransform overlay = CreatePanel("NextSekaiOverlay", root, new Color32(0, 0, 0, 190));
			Stretch(overlay);
			_nextSekaiOverlay = overlay;

			RectTransform dialog = CreatePanel("NextSekaiDialog", overlay, new Color32(31, 37, 45, 255));
			SetAnchor(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 860f));

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_NS_TITLE", 36, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 32f, 24f, 460f, 52f);

			_nextSekaiAccountText = CreateText("AccountText", dialog, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Right);
			_nextSekaiAccountText.color = new Color32(160, 172, 184, 255);
			_nextSekaiAccountText.raycastTarget = false;
			SetStretchTop(_nextSekaiAccountText.rectTransform, 520f, 34f, 190f, 34f);

			Button closeButton = CreateLocalizedButton("CloseButton", dialog, "WORD_CMS_CLOSE", CloseNextSekaiDialog, 130f, 52f);
			SetAnchor(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(130f, 52f));

			Image searchBox = CreateImage("SearchBox", dialog, new Color32(22, 26, 32, 255));
			SetStretchTop(searchBox.rectTransform, 32f, 96f, 828f, 58f);
			RectTransform searchTextArea = CreateRect("TextArea", searchBox.rectTransform);
			searchTextArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(searchTextArea, 16f, 6f, 16f, 6f);

			TextMeshProUGUI searchText = CreateText("Text", searchTextArea, string.Empty, 23, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchText.rectTransform, 4f, 0f, 4f, 0f);
			searchText.raycastTarget = false;
			TextMeshProUGUI searchPlaceholder = CreateLocalizedText("Placeholder", searchTextArea, "WORD_CMS_NS_SEARCH_PLACEHOLDER", 23, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchPlaceholder.rectTransform, 4f, 0f, 4f, 0f);
			searchPlaceholder.color = new Color32(136, 146, 158, 180);
			searchPlaceholder.raycastTarget = false;

			_nextSekaiSearchInput = searchBox.gameObject.AddComponent<TMP_InputField>();
			_nextSekaiSearchInput.textViewport = searchTextArea;
			_nextSekaiSearchInput.textComponent = searchText;
			_nextSekaiSearchInput.placeholder = searchPlaceholder;
			_nextSekaiSearchInput.targetGraphic = searchBox;
			_nextSekaiSearchInput.onEndEdit.AddListener(_ => ResetNextSekaiPagingAsync().Forget());
			_nextSekaiSearchInput.onSubmit.AddListener(_ => ResetNextSekaiPagingAsync().Forget());

			_nextSekaiSignInButton = CreateButton("SignInButton", dialog, L("WORD_CMS_UC_SIGN_IN"), StartNextSekaiSignIn, 256f, 58f);
			SetAnchor(_nextSekaiSignInButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-178f, -96f), new Vector2(256f, 58f));
			_nextSekaiSignInLabel = _nextSekaiSignInButton.GetComponentInChildren<TextMeshProUGUI>();

			Button refreshButton = CreateLocalizedButton("RefreshButton", dialog, "WORD_CMS_UC_REFRESH", () => ResetNextSekaiPagingAsync().Forget(), 130f, 58f);
			SetAnchor(refreshButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -96f), new Vector2(130f, 58f));

			_nextSekaiMyChartsButton = CreateButton("MyChartsButton", dialog, L("WORD_CMS_UC_ALL_CHARTS"), ToggleNextSekaiMyCharts, NextSekaiFilterButtonWidth, 48f);
			SetAnchor(_nextSekaiMyChartsButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -166f), new Vector2(NextSekaiFilterButtonWidth, 48f));
			_nextSekaiMyChartsLabel = _nextSekaiMyChartsButton.GetComponentInChildren<TextMeshProUGUI>();

			_nextSekaiStatusButton = CreateButton("StatusButton", dialog, L("WORD_CMS_NS_STATUS_PUBLISHED"), CycleNextSekaiStatus, NextSekaiFilterButtonWidth, 48f);
			SetAnchor(_nextSekaiStatusButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(222f, -166f), new Vector2(NextSekaiFilterButtonWidth, 48f));
			_nextSekaiStatusLabel = _nextSekaiStatusButton.GetComponentInChildren<TextMeshProUGUI>();

			_nextSekaiDifficultyButton = CreateButton("DifficultyButton", dialog, L("WORD_CMS_UC_DIFFICULTY_ANY"), CycleNextSekaiDifficulty, NextSekaiFilterButtonWidth, 48f);
			SetAnchor(_nextSekaiDifficultyButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(412f, -166f), new Vector2(NextSekaiFilterButtonWidth, 48f));
			_nextSekaiDifficultyLabel = _nextSekaiDifficultyButton.GetComponentInChildren<TextMeshProUGUI>();

			_nextSekaiSortButton = CreateButton("SortButton", dialog, L("WORD_CMS_NS_SORT_NEWEST"), CycleNextSekaiSort, NextSekaiFilterButtonWidth, 48f);
			SetAnchor(_nextSekaiSortButton.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(602f, -166f), new Vector2(NextSekaiFilterButtonWidth, 48f));
			_nextSekaiSortLabel = _nextSekaiSortButton.GetComponentInChildren<TextMeshProUGUI>();

			ScrollRect listScroll = CreateScrollRect("ChartScroll", dialog, out _nextSekaiListContent);
			SetStretchOffsets(listScroll.GetComponent<RectTransform>(), 32f, 136f, 540f, 226f);

			_nextSekaiEmptyText = CreateLocalizedText("EmptyText", dialog, "WORD_CMS_UC_STATUS_LOADING", 22, FontStyles.Normal, TextAlignmentOptions.Center);
			_nextSekaiEmptyText.raycastTarget = false;
			SetStretchOffsets(_nextSekaiEmptyText.rectTransform, 32f, 136f, 540f, 226f);

			_nextSekaiPrevButton = CreateButton("PrevButton", dialog, "< " + L("WORD_CMS_UC_PREV"), () => ChangeNextSekaiPage(-1).Forget(), 150f, 46f);
			SetAnchor(_nextSekaiPrevButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 74f), new Vector2(150f, 46f));

			_nextSekaiNextButton = CreateButton("NextButton", dialog, L("WORD_CMS_UC_NEXT") + " >", () => ChangeNextSekaiPage(1).Forget(), 150f, 46f);
			SetAnchor(_nextSekaiNextButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(194f, 74f), new Vector2(150f, 46f));

			_nextSekaiPageLabel = CreateText("PageLabel", dialog, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.Left);
			_nextSekaiPageLabel.color = new Color32(160, 172, 184, 255);
			_nextSekaiPageLabel.raycastTarget = false;
			SetStretchBottom(_nextSekaiPageLabel.rectTransform, 360f, 82f, 540f, 34f);

			RectTransform detail = CreatePanel("ChartDetail", dialog, new Color32(28, 34, 42, 255));
			SetStretchOffsets(detail, 800f, 96f, 32f, 230f);
			VerticalLayoutGroup detailLayout = detail.gameObject.AddComponent<VerticalLayoutGroup>();
			detailLayout.padding = new RectOffset(24, 24, 22, 22);
			detailLayout.spacing = 12f;
			detailLayout.childControlWidth = true;
			detailLayout.childControlHeight = true;
			detailLayout.childForceExpandWidth = true;
			detailLayout.childForceExpandHeight = false;

			_nextSekaiDetailTitle = CreateLocalizedText("ChartTitle", detail, "WORD_CMS_UC_DETAIL_EMPTY", 30, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement detailTitleLayout = _nextSekaiDetailTitle.gameObject.AddComponent<LayoutElement>();
			detailTitleLayout.minHeight = 84f;
			detailTitleLayout.preferredHeight = 84f;
			_nextSekaiDetailTitle.enableWordWrapping = true;
			_nextSekaiDetailTitle.overflowMode = TextOverflowModes.Ellipsis;

			_nextSekaiDetailMeta = CreateText("ChartMeta", detail, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			LayoutElement detailMetaLayout = _nextSekaiDetailMeta.gameObject.AddComponent<LayoutElement>();
			detailMetaLayout.minHeight = 190f;
			detailMetaLayout.preferredHeight = 190f;
			_nextSekaiDetailMeta.enableWordWrapping = true;
			_nextSekaiDetailMeta.overflowMode = TextOverflowModes.Ellipsis;

			_nextSekaiDetailTags = CreateText("ChartTags", detail, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			LayoutElement detailTagsLayout = _nextSekaiDetailTags.gameObject.AddComponent<LayoutElement>();
			detailTagsLayout.minHeight = 96f;
			detailTagsLayout.preferredHeight = 96f;
			_nextSekaiDetailTags.enableWordWrapping = true;
			_nextSekaiDetailTags.overflowMode = TextOverflowModes.Ellipsis;
			_nextSekaiDetailTags.color = new Color32(160, 172, 184, 255);

			TextMeshProUGUI hint = CreateLocalizedText("Hint", detail, "WORD_CMS_NS_HINT", 18, FontStyles.Normal, TextAlignmentOptions.TopLeft);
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

			_nextSekaiStatusText = CreateText("StatusText", dialog, string.Empty, 19, FontStyles.Normal, TextAlignmentOptions.Left);
			_nextSekaiStatusText.enableWordWrapping = true;
			_nextSekaiStatusText.overflowMode = TextOverflowModes.Ellipsis;
			_nextSekaiStatusText.color = new Color32(160, 172, 184, 255);
			_nextSekaiStatusText.raycastTarget = false;
			SetStretchBottom(_nextSekaiStatusText.rectTransform, 32f, 22f, 500f, 44f);

			_nextSekaiImportButton = CreateLocalizedButton("ImportButton", dialog, "WORD_CMS_UC_IMPORT", StartNextSekaiImport, 320f, 54f);
			SetAnchor(_nextSekaiImportButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 20f), new Vector2(320f, 54f));

			_nextSekaiOverlay.gameObject.SetActive(false);
			UpdateNextSekaiButtons();
		}

		private void ToggleNextSekaiMyCharts()
		{
			if (!NextSekaiService.HasSession)
			{
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_REQUIRED"));
				return;
			}
			_nextSekaiMyCharts = !_nextSekaiMyCharts;
			ResetNextSekaiPagingAsync().Forget();
		}

		private void CycleNextSekaiStatus()
		{
			_nextSekaiStatusIndex = (_nextSekaiStatusIndex + 1) % NextSekaiStatusKeys.Length;
			ResetNextSekaiPagingAsync().Forget();
		}

		private void CycleNextSekaiDifficulty()
		{
			_nextSekaiDifficultyIndex = (_nextSekaiDifficultyIndex + 1) % NextSekaiDifficulties.Length;
			ResetNextSekaiPagingAsync().Forget();
		}

		private void CycleNextSekaiSort()
		{
			_nextSekaiSortIndex = (_nextSekaiSortIndex + 1) % NextSekaiSortKeys.Length;
			ResetNextSekaiPagingAsync().Forget();
		}

		private async UniTask ResetNextSekaiPagingAsync()
		{
			_nextSekaiPage = 0;
			_nextSekaiHasNext = false;
			_nextSekaiCursors.Clear();
			_nextSekaiCursors.Add(null);
			await RefreshNextSekaiLevelsAsync(0);
		}

		private async UniTask ChangeNextSekaiPage(int delta)
		{
			int page = _nextSekaiPage + delta;
			if (page < 0 || page >= _nextSekaiCursors.Count)
			{
				return;
			}
			if (delta > 0 && !_nextSekaiHasNext)
			{
				return;
			}
			await RefreshNextSekaiLevelsAsync(page);
		}

		private void RefreshNextSekaiAccount()
		{
			_nextSekaiAccount = NextSekaiService.Account;
			RefreshNextSekaiAccountText();
			UpdateNextSekaiButtons();
		}

		private void RefreshNextSekaiAccountText()
		{
			if (_nextSekaiAccountText != null)
			{
				_nextSekaiAccountText.text = _nextSekaiAccount == null ? string.Empty : string.Format(L("WORD_CMS_NS_ACCOUNT_FORMAT"), _nextSekaiAccount.Title);
			}
			if (_nextSekaiSignInLabel != null)
			{
				_nextSekaiSignInLabel.text = L(NextSekaiService.HasSession ? "WORD_CMS_UC_SIGN_OUT" : "WORD_CMS_UC_SIGN_IN");
			}
			if (_nextSekaiMyChartsLabel != null)
			{
				_nextSekaiMyChartsLabel.text = L(_nextSekaiMyCharts ? "WORD_CMS_UC_MY_CHARTS" : "WORD_CMS_UC_ALL_CHARTS");
			}
		}

		private async UniTask RefreshNextSekaiLevelsAsync(int page)
		{
			if (_nextSekaiLoading || _nextSekaiImporting)
			{
				return;
			}
			if (page < 0 || page >= _nextSekaiCursors.Count)
			{
				return;
			}
			if (_nextSekaiMyCharts && !NextSekaiService.HasSession)
			{
				_nextSekaiMyCharts = false;
			}

			_nextSekaiLoading = true;
			UpdateNextSekaiButtons();
			SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_LOADING"));
			if (_nextSekaiEmptyText != null)
			{
				_nextSekaiEmptyText.text = L("WORD_CMS_UC_STATUS_LOADING");
				_nextSekaiEmptyText.gameObject.SetActive(true);
			}
			ClearNextSekaiRows();

			try
			{
				CancellationToken token = _nextSekaiCts?.Token ?? this.GetCancellationTokenOnDestroy();
				string search = _nextSekaiSearchInput != null ? _nextSekaiSearchInput.text : string.Empty;
				string cursor = _nextSekaiCursors[page];
				NextSekaiPage result = await NextSekaiService.ListLevelsAsync(
					_nextSekaiMyCharts,
					_nextSekaiMyCharts ? string.Empty : search,
					NextSekaiDifficulties[_nextSekaiDifficultyIndex],
					NextSekaiSortKeys[_nextSekaiSortIndex],
					NextSekaiStatusKeys[_nextSekaiStatusIndex],
					cursor,
					token);

				_nextSekaiPage = page;
				_nextSekaiHasNext = !string.IsNullOrEmpty(result.Cursor);
				if (_nextSekaiHasNext)
				{
					if (_nextSekaiCursors.Count <= page + 1)
					{
						_nextSekaiCursors.Add(result.Cursor);
					}
					else
					{
						_nextSekaiCursors[page + 1] = result.Cursor;
					}
				}
				else if (_nextSekaiCursors.Count > page + 1)
				{
					_nextSekaiCursors.RemoveRange(page + 1, _nextSekaiCursors.Count - page - 1);
				}

				foreach (NextSekaiLevel level in result.Items)
				{
					_nextSekaiRows.Add(CreateNextSekaiRow(level));
				}

				if (_nextSekaiEmptyText != null)
				{
					_nextSekaiEmptyText.text = L("WORD_CMS_UC_STATUS_EMPTY");
					_nextSekaiEmptyText.gameObject.SetActive(result.Items.Count == 0);
				}
				SetNextSekaiStatus(string.Format(L("WORD_CMS_NS_STATUS_COUNT_FORMAT"), result.Items.Count, _nextSekaiPage + 1));

				if (_nextSekaiSelected == null || result.Items.All(item => item.Name != _nextSekaiSelected.Name))
				{
					SelectNextSekaiLevel(result.Items.FirstOrDefault());
				}
				else
				{
					UpdateNextSekaiRowSelection();
					UpdateNextSekaiDetail();
					UpdateNextSekaiButtons();
				}

				if (_nextSekaiPageLabel != null)
				{
					_nextSekaiPageLabel.text = string.Format(L("WORD_CMS_NS_PAGE_FORMAT"), _nextSekaiPage + 1);
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				SetNextSekaiStatus(string.Format(L("WORD_CMS_UC_STATUS_LOAD_FAILED_FORMAT"), exception.Message));
				if (_nextSekaiEmptyText != null)
				{
					_nextSekaiEmptyText.text = L("WORD_CMS_UC_STATUS_LOAD_FAILED");
					_nextSekaiEmptyText.gameObject.SetActive(true);
				}
			}
			finally
			{
				_nextSekaiLoading = false;
				UpdateNextSekaiButtons();
			}
		}

		private void ClearNextSekaiRows()
		{
			foreach (NextSekaiRowView row in _nextSekaiRows)
			{
				if (row.Root != null)
				{
					row.Root.SetActive(false);
					Destroy(row.Root);
				}
			}
			_nextSekaiRows.Clear();
		}

		private NextSekaiRowView CreateNextSekaiRow(NextSekaiLevel level)
		{
			GameObject root = new GameObject("ChartCell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(_nextSekaiListContent, false);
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
			button.onClick.AddListener(() => SelectNextSekaiLevel(level));

			TextMeshProUGUI title = CreateText("Title", root.transform, level.Title, 23, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 18f, 10f, 18f, 38f);

			string difficulty = string.IsNullOrEmpty(level.Difficulty) ? "—" : level.Difficulty.ToUpperInvariant() + " " + level.Rating.ToString(CultureInfo.InvariantCulture);
			TextMeshProUGUI meta = CreateText("Meta", root.transform, string.Format(L("WORD_CMS_UC_ROW_META_FORMAT"), DisplayNextSekaiText(level.Author), difficulty, level.LikeCount), 18, FontStyles.Normal, TextAlignmentOptions.Left);
			meta.color = new Color32(160, 172, 184, 255);
			SetStretchTop(meta.rectTransform, 18f, 52f, 18f, 30f);
			return new NextSekaiRowView(root, image, level);
		}

		private void SelectNextSekaiLevel(NextSekaiLevel level)
		{
			_nextSekaiSelected = level;
			UpdateNextSekaiRowSelection();
			UpdateNextSekaiDetail();
			UpdateNextSekaiButtons();
		}

		private void UpdateNextSekaiRowSelection()
		{
			foreach (NextSekaiRowView row in _nextSekaiRows)
			{
				if (row.Background != null)
				{
					row.Background.color = row.Level == _nextSekaiSelected ? new Color32(52, 91, 112, 255) : new Color32(39, 46, 55, 255);
				}
			}
		}

		private void UpdateNextSekaiDetail()
		{
			if (_nextSekaiDetailTitle == null)
			{
				return;
			}

			NextSekaiLevel level = _nextSekaiSelected;
			if (level == null)
			{
				_nextSekaiDetailTitle.text = L("WORD_CMS_UC_DETAIL_EMPTY");
				_nextSekaiDetailMeta.text = string.Empty;
				_nextSekaiDetailTags.text = string.Empty;
				return;
			}

			_nextSekaiDetailTitle.text = level.Title;
			string difficulty = string.IsNullOrEmpty(level.Difficulty) ? "—" : level.Difficulty.ToUpperInvariant() + "  Lv." + level.Rating.ToString(CultureInfo.InvariantCulture);
			_nextSekaiDetailMeta.text = string.Format(
				L("WORD_CMS_NS_DETAIL_META_FORMAT"),
				DisplayNextSekaiText(level.Artists),
				DisplayNextSekaiText(level.Author),
				difficulty,
				level.LikeCount,
				level.CommentCount,
				NextSekaiStatusLabel(level.Status));
			_nextSekaiDetailTags.text = level.Tags == null || level.Tags.Count == 0
				? string.Empty
				: string.Format(L("WORD_CMS_UC_DETAIL_TAGS_FORMAT"), string.Join(", ", level.Tags));
		}

		private string NextSekaiStatusLabel(string status)
		{
			switch (status)
			{
				case "draft":
					return L("WORD_CMS_NS_STATUS_DRAFT");
				case "reviewing":
					return L("WORD_CMS_NS_STATUS_REVIEWING");
				default:
					return L("WORD_CMS_NS_STATUS_PUBLISHED");
			}
		}

		private static string DisplayNextSekaiText(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
		}

		private void UpdateNextSekaiButtons()
		{
			bool busy = _nextSekaiLoading || _nextSekaiImporting;
			if (_nextSekaiImportButton != null)
			{
				_nextSekaiImportButton.interactable = _nextSekaiSelected != null && !busy;
			}
			if (_nextSekaiPrevButton != null)
			{
				_nextSekaiPrevButton.interactable = !busy && _nextSekaiPage > 0;
			}
			if (_nextSekaiNextButton != null)
			{
				_nextSekaiNextButton.interactable = !busy && _nextSekaiHasNext;
			}
			if (_nextSekaiDifficultyButton != null)
			{
				_nextSekaiDifficultyButton.interactable = !busy && !_nextSekaiMyCharts;
				if (_nextSekaiDifficultyLabel != null)
				{
					string key = NextSekaiDifficultyLabels[_nextSekaiDifficultyIndex];
					_nextSekaiDifficultyLabel.text = key.StartsWith("WORD_", StringComparison.Ordinal) ? L(key) : key;
				}
			}
			if (_nextSekaiSortButton != null)
			{
				_nextSekaiSortButton.interactable = !busy && !_nextSekaiMyCharts;
				if (_nextSekaiSortLabel != null)
				{
					_nextSekaiSortLabel.text = L(NextSekaiSortLabels[_nextSekaiSortIndex]);
				}
			}
			if (_nextSekaiStatusButton != null)
			{
				_nextSekaiStatusButton.interactable = !busy && _nextSekaiMyCharts;
				if (_nextSekaiStatusLabel != null)
				{
					_nextSekaiStatusLabel.text = L(NextSekaiStatusLabels[_nextSekaiStatusIndex]);
				}
			}
			if (_nextSekaiSignInButton != null)
			{
				_nextSekaiSignInButton.interactable = !_nextSekaiImporting;
			}
			if (_nextSekaiMyChartsButton != null)
			{
				_nextSekaiMyChartsButton.interactable = !busy && NextSekaiService.HasSession;
			}
			if (_nextSekaiSearchInput != null)
			{
				_nextSekaiSearchInput.interactable = !busy && !_nextSekaiMyCharts;
			}
			RefreshNextSekaiAccountText();
		}

		private void SetNextSekaiStatus(string message)
		{
			if (_nextSekaiStatusText != null)
			{
				_nextSekaiStatusText.text = message ?? string.Empty;
			}
		}

		private void StartNextSekaiSignIn()
		{
			if (_nextSekaiSigningIn)
			{
				_nextSekaiSignInCts?.Cancel();
				return;
			}
			if (NextSekaiService.HasSession)
			{
				NextSekaiService.ClearSession();
				_nextSekaiAccount = null;
				_nextSekaiMyCharts = false;
				RefreshNextSekaiAccount();
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGNED_OUT"));
				ResetNextSekaiPagingAsync().Forget();
				return;
			}

			RunNextSekaiSignInAsync().Forget();
		}

		private async UniTaskVoid RunNextSekaiSignInAsync()
		{
			_nextSekaiSigningIn = true;
			_nextSekaiSignInCts?.Cancel();
			_nextSekaiSignInCts?.Dispose();
			_nextSekaiSignInCts = CancellationTokenSource.CreateLinkedTokenSource(_nextSekaiCts?.Token ?? this.GetCancellationTokenOnDestroy());
			CancellationToken token = _nextSekaiSignInCts.Token;
			UpdateNextSekaiButtons();
			if (_nextSekaiSignInLabel != null)
			{
				_nextSekaiSignInLabel.text = L("WORD_CMS_UC_CANCEL");
			}

			try
			{
				NextSekaiLoginStart login = NextSekaiService.StartLogin();
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_OPENED"));
				Application.OpenURL(login.OpenUrl);

				for (int attempt = 0; attempt < 60; attempt++)
				{
					await UniTask.Delay(2000, DelayType.Realtime, PlayerLoopTiming.Update, token);
					NextSekaiLoginResult result = await NextSekaiService.PollLoginAsync(login.Key, token);
					if (result.State == NextSekaiLoginState.Approved)
					{
						RefreshNextSekaiAccount();
						string name = _nextSekaiAccount?.Title ?? string.Empty;
						SetNextSekaiStatus(string.Format(L("WORD_CMS_UC_STATUS_SIGN_IN_DONE_FORMAT"), name));
						await ResetNextSekaiPagingAsync();
						return;
					}
					if (result.State == NextSekaiLoginState.Expired)
					{
						SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_EXPIRED"));
						return;
					}
					SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_WAITING"));
				}
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SIGN_IN_EXPIRED"));
			}
			catch (OperationCanceledException)
			{
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_CANCELLED"));
			}
			catch (Exception exception)
			{
				SetNextSekaiStatus(string.Format(L("WORD_CMS_UC_STATUS_SIGN_IN_FAILED_FORMAT"), exception.Message));
			}
			finally
			{
				_nextSekaiSigningIn = false;
				if (_nextSekaiSignInLabel != null)
				{
					_nextSekaiSignInLabel.text = L(NextSekaiService.HasSession ? "WORD_CMS_UC_SIGN_OUT" : "WORD_CMS_UC_SIGN_IN");
				}
				UpdateNextSekaiButtons();
			}
		}

		private void StartNextSekaiImport()
		{
			if (_nextSekaiImporting)
			{
				return;
			}
			if (_nextSekaiSelected == null)
			{
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_SELECT_CHART_FIRST"));
				return;
			}
			ImportNextSekaiLevelAsync(_nextSekaiSelected).Forget();
		}

		private async UniTaskVoid ImportNextSekaiLevelAsync(NextSekaiLevel level)
		{
			_nextSekaiImporting = true;
			UpdateNextSekaiButtons();
			try
			{
				CancellationToken token = _nextSekaiCts?.Token ?? this.GetCancellationTokenOnDestroy();
				SetNextSekaiStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORTING_FORMAT"), level.Title));
				CustomMusicScoreEntry entry = await NextSekaiService.ImportAsync(level, SetNextSekaiStatus, token);
				CloseNextSekaiDialog();
				_selected = new CustomMusicScoreManagerItem(entry, DateTime.Now, File.Exists(entry.ManifestPath), File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORTED_FORMAT"), level.Title));
			}
			catch (OperationCanceledException)
			{
				SetNextSekaiStatus(L("WORD_CMS_UC_STATUS_CANCELLED"));
			}
			catch (Exception exception)
			{
				SetNextSekaiStatus(string.Format(L("WORD_CMS_UC_STATUS_IMPORT_FAILED_FORMAT"), exception.Message));
			}
			finally
			{
				_nextSekaiImporting = false;
				UpdateNextSekaiButtons();
			}
		}

		private sealed class NextSekaiRowView
		{
			public GameObject Root { get; }

			public Image Background { get; }

			public NextSekaiLevel Level { get; }

			public NextSekaiRowView(GameObject root, Image background, NextSekaiLevel level)
			{
				Root = root;
				Background = background;
				Level = level;
			}
		}
	}
}
