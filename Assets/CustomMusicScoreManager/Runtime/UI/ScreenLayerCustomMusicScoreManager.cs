using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sekai.Live;
using Sekai.MusicScoreMaker.Common;
using Sekai.MusicScoreMaker.Ingame.Models;
using Sekai.MusicScoreMaker.Ingame.Presenters;
using SFB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sekai.CustomMusicScoreManager
{
	public sealed class ScreenLayerCustomMusicScoreManager : ScreenLayer
	{
		private const string BaseFontEbPath = "font/FOT-RodinNTLGPro-EB SDF_Base";

		private const string DynamicFontEbPath = "font/FOT-RodinNTLGPro-EB SDF_Dynamic";

		private const string BaseFontDbPath = "font/FOT-RodinNTLGPro-DB SDF_Base";

		private const string DynamicFontDbPath = "font/FOT-RodinNTLGPro-DB SDF_Dynamic";

		private const int MaxManifestFieldColumnCount = 3;

		private const float ManifestFieldMinWidth = 300f;

		private const float ManifestFieldSpacingX = 22f;

		private const float ManifestFieldLeftPadding = 20f;

		private const float ManifestFieldRightScrollPadding = 44f;

		private const float ActionButtonWidth = 196f;

		private const float ActionButtonHeight = 54f;

		private const float ActionButtonSpacing = 12f;

		private const float ActionButtonsTop = 256f;

		private const float ActionButtonsToFormGap = 22f;

		private const float ManifestFormBottom = 112f;

		private const float BestResultPreferredWidth = 500f;

		private const float BestResultMinWidth = 420f;

		private const float BestResultHeight = 168f;

		private const float BestResultTop = 28f;

		private const float BestResultRight = 28f;

		private const float BestResultGap = 24f;

		private const int SekaiBestMaxListCount = 120;

		private const int NoteSkinTypeCount = 2;

		private const int NoteSeTypeCount = 2;

		private const int NoteEffectTypeCount = 2;

		private const float MinVisualAlphaPercent = 10f;

		private const float MaxVisualAlphaPercent = 100f;

		private const int MinTeamPower = 1;

		private const int MaxTeamPower = 999999;

		private const float SettingsDialogWidth = 1250f;

		private const float SettingsDialogHeight = 1000f;

		private const float SettingsTabWidth = 172f;

		private const float SettingsTabHeight = 44f;

		private const float SettingRowHeight = 54f;

		private const float SettingControlWidth = 232f;

		private const float SettingFieldHeight = 44f;

		private static readonly Color32 SettingsTabActiveColor = new Color32(24, 29, 36, 255);

		private static readonly Color32 SettingsTabInactiveColor = new Color32(40, 47, 57, 255);

		private static readonly Color32 SettingsTabActiveTextColor = new Color32(240, 245, 250, 255);

		private static readonly Color32 SettingsTabInactiveTextColor = new Color32(158, 170, 183, 255);

		private static readonly Color32 SettingsAccentColor = new Color32(92, 168, 255, 255);

		private static readonly Color32 SettingsRowDividerColor = new Color32(52, 61, 73, 255);

		private static readonly string[] DifficultyTypes =
		{
			"easy",
			"normal",
			"hard",
			"expert",
			"master",
			"append"
		};

		private static readonly string[] DifficultyDisplayNames =
		{
			"EASY",
			"NORMAL",
			"HARD",
			"EXPERT",
			"MASTER",
			"APPEND"
		};

		private static TMP_FontAsset _baseFontEB;

		private static TMP_FontAsset _baseFontDB;

		private static bool _fontAssetSetup;

		private readonly List<RowView> _rows = new List<RowView>();
		private RectTransform _listContent;
		private RectTransform _actionButtonsContent;
		private ScrollRect _manifestFormScroll;
		private RectTransform _manifestFormScrollRect;
		private RectTransform _manifestFieldGrid;
		private GridLayoutGroup _manifestFieldLayout;
		private HorizontalLayoutGroup _actionButtonsLayout;
		private TextMeshProUGUI _emptyText;
		private TextMeshProUGUI _statusText;
		private RectTransform _detailPanel;
		private TextMeshProUGUI _detailTitle;
		private TextMeshProUGUI _detailMeta;
		private TextMeshProUGUI _detailStatus;
		private RectTransform _bestResultPanel;
		private TextMeshProUGUI _bestResultLeftText;
		private TextMeshProUGUI _bestResultRightText;
		private Image _jacketImage;
		private Button _editButton;
		private Button _playButton;
		private Button _autoButton;
		private Button _exportMp4Button;
		private Button _duplicateButton;
		private Button _deleteButton;
		private Button _exportButton;
		private Button _saveManifestButton;
		private Button _audioSelectButton;
		private Button _jacketSelectButton;
		private Button _scoreSelectButton;
		private Button _videoSelectButton;
		private RectTransform _settingsOverlay;
		private ScrollRect _settingsScroll;
		private readonly List<SettingsTabView> _settingsTabs = new List<SettingsTabView>();
		private TMP_InputField _settingLiveBgmInput;
		private TMP_InputField _settingLiveSeInput;
		private TMP_InputField _settingNoteSpeedInput;
		private TMP_InputField _settingTimingAdjustInput;
		private TMP_InputField _settingNoteShowRateInput;
		private TMP_InputField _settingNoteLineAlphaInput;
		private TMP_InputField _settingGuideLineAlphaInput;
		private TMP_InputField _settingBackgroundBrightnessInput;
		private TMP_InputField _settingTeamPowerInput;
		private TextMeshProUGUI _settingNoteSkinLabel;
		private int _settingNoteSkinIndex;
		private TextMeshProUGUI _settingNoteSeLabel;
		private int _settingNoteSeIndex;
		private TextMeshProUGUI _settingNoteEffectLabel;
		private int _settingNoteEffectIndex;
		private TextMeshProUGUI _settingSimultaneousLineLabel;
		private bool _settingSimultaneousLineEnabled;
		private TextMeshProUGUI _settingMusicInfoDisplayModeLabel;
		private int _settingMusicInfoDisplayMode;
		private TextMeshProUGUI _settingLiveBackgroundModeLabel;
		private int _settingLiveBackgroundMode;
		private TextMeshProUGUI _settingFastLateFlickLabel;
		private bool _settingFastLateFlickEnabled;
		private TextMeshProUGUI _settingFullscreenLabel;
		private TextMeshProUGUI _settingUiAspectRatioLabel;

		private TextMeshProUGUI _settingLanguageLabel;
		private bool _settingFullscreenEnabled;
		private int _settingUiAspectRatioIndex;
		private TMP_InputField _titleInput;
		private TMP_InputField _scoreTitleInput;
		private TMP_InputField _userInput;
		private TMP_InputField _composerInput;
		private TMP_InputField _lyricistInput;
		private TMP_InputField _arrangerInput;
		private TMP_InputField _singerInput;
		private TMP_InputField _collaborationLabelInput;
		private TMP_InputField _descriptionInput;
		private RectTransform _difficultyFieldRect;
		private TextMeshProUGUI _difficultyLabel;
		private Button _difficultyButton;
		private int _difficultyIndex = 4;
		private TMP_InputField _levelInput;
		private TMP_InputField _durationInput;
		private TMP_InputField _fillerInput;
		private TMP_InputField _audioInput;
		private TMP_InputField _jacketInput;
		private TMP_InputField _scoreInput;
		private TMP_InputField _videoInput;
		private IReadOnlyList<CustomMusicScoreManagerItem> _items = Array.Empty<CustomMusicScoreManagerItem>();
		private CustomMusicScoreManagerItem _selected;
		private Sprite _jacketSprite;
		private RectTransform _sekaiBestOverlay;
		private RectTransform _sekaiBestListContent;
		private TMP_InputField _sekaiBestSearchInput;
		private TextMeshProUGUI _sekaiBestStatusText;
		private TextMeshProUGUI _sekaiBestEmptyText;
		private TextMeshProUGUI _sekaiBestDetailTitle;
		private TextMeshProUGUI _sekaiBestDetailMeta;
		private Button _sekaiBestDifficultyButton;
		private TextMeshProUGUI _sekaiBestDifficultyLabel;
		private Button _sekaiBestVocalButton;
		private TextMeshProUGUI _sekaiBestVocalLabel;
		private Button _sekaiBestVideoButton;
		private TextMeshProUGUI _sekaiBestVideoLabel;
		private Button _sekaiBestFetchButton;
		private Button _sekaiBestRefreshButton;
		private readonly List<SekaiBestRowView> _sekaiBestRowViews = new List<SekaiBestRowView>();
		private SekaiBestCatalog _sekaiBestCatalog;
		private SekaiBestMusic _sekaiBestSelectedMusic;
		private IReadOnlyList<SekaiBestDifficulty> _sekaiBestDifficulties = Array.Empty<SekaiBestDifficulty>();
		private int _sekaiBestDifficultyIndex;
		private IReadOnlyList<SekaiBestVocal> _sekaiBestVocals = Array.Empty<SekaiBestVocal>();
		private int _sekaiBestVocalIndex;
		private bool _sekaiBestHasVideo;
		private bool _sekaiBestIncludeVideo = true;
		private bool _sekaiBestLoading;
		private bool _sekaiBestImporting;
		private int _sekaiBestVideoCheckGeneration;
		private CancellationTokenSource _sekaiBestCts;

		protected override void Awake()
		{
			base.Awake();
			BuildView();
		}

		protected override void OnBoot(BootArgBase bootData)
		{
			RefreshList();
		}

		protected override void OnScreenStart()
		{
			RefreshList();
		}

		private void LateUpdate()
		{
			if (isActiveAndEnabled
				&& _statusText != null
				&& CustomMusicScoreVideoExporter.TryConsumeStatus(out string videoStatus))
			{
				SetStatus(videoStatus);
			}
#if UNITY_EDITOR || UNITY_STANDALONE
			RefreshExportMp4Button();
#endif

			UpdateActionButtonLayout();
			UpdateManifestFieldLayout();
			UpdateDetailHeaderLayout();
		}

		protected override void OnExited()
		{
			CloseSekaiBestDialog();
			ClearLoadedJacket();
			base.OnExited();
		}

		private void BuildView()
		{
			RectTransform root = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
			Stretch(root);

			Image background = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
			background.color = new Color32(21, 25, 31, 255);

			RectTransform topBar = CreatePanel("TopBar", root, new Color32(31, 37, 45, 255));
			SetStretchTop(topBar, 0f, 0f, 0f, 108f);

			TextMeshProUGUI title = CreateText("Title", topBar, $"Custom SEKAI {Application.version}", 40, FontStyles.Bold, TextAlignmentOptions.Left);
			SetAnchor(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(560f, 0f));

			RectTransform toolbar = CreateRect("Toolbar", topBar);
			SetAnchor(toolbar, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(1180f, 0f));
			HorizontalLayoutGroup toolbarLayout = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
			toolbarLayout.childAlignment = TextAnchor.MiddleRight;
			toolbarLayout.childControlWidth = false;
			toolbarLayout.childControlHeight = false;
			toolbarLayout.spacing = 14f;
			CreateLocalizedButton("SettingsButton", toolbar, "WORD_CMS_SETTINGS", OpenSettings, 150f, 56f);
			CreateLocalizedButton("RefreshButton", toolbar, "WORD_CMS_REFRESH", RefreshList, 150f, 56f);
			CreateLocalizedButton("NewButton", toolbar, "WORD_CMS_NEW", CreateEntry, 132f, 56f);
			CreateLocalizedButton("ImportButton", toolbar, "WORD_CMS_IMPORT", ImportEntry, 150f, 56f);
			CreateButton("SekaiBestButton", toolbar, "sekai.best", OpenSekaiBestDialog, 170f, 56f);

			RectTransform body = CreateRect("Body", root);
			SetStretchOffsets(body, 28f, 28f, 28f, 136f);

			RectTransform listPanel = CreatePanel("ListPanel", body, new Color32(26, 31, 38, 255));
			SetAnchor(listPanel, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(620f, 0f));

			RectTransform listHeader = CreateRect("ListHeader", listPanel);
			SetStretchTop(listHeader, 18f, 20f, 18f, 50f);
			TextMeshProUGUI listTitle = CreateLocalizedText("ListTitle", listHeader, "WORD_CMS_LOCAL_SCORES", 26, FontStyles.Bold, TextAlignmentOptions.Left);
			Stretch(listTitle.rectTransform);

			ScrollRect scrollRect = CreateScrollRect("ScoreScroll", listPanel, out _listContent);
			SetStretchOffsets(scrollRect.GetComponent<RectTransform>(), 16f, 16f, 16f, 88f);

			_emptyText = CreateLocalizedText("EmptyText", listPanel, "WORD_CMS_NO_LOCAL_SCORES", 24, FontStyles.Normal, TextAlignmentOptions.Center);
			SetStretchOffsets(_emptyText.rectTransform, 28f, 100f, 28f, 100f);

			RectTransform detailPanel = CreatePanel("DetailPanel", body, new Color32(28, 34, 42, 255));
			_detailPanel = detailPanel;
			SetStretchOffsets(detailPanel, 688f, 0f, 0f, 0f);

			_jacketImage = CreateImage("Jacket", detailPanel, new Color32(42, 49, 58, 255));
			SetAnchor(_jacketImage.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(200f, 200f));
			_jacketImage.preserveAspect = true;

			_detailTitle = CreateLocalizedText("DetailTitle", detailPanel, "WORD_CMS_SELECT_SCORE", 38, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(_detailTitle.rectTransform, 252f, 30f, 30f, 54f);

			_detailMeta = CreateText("DetailMeta", detailPanel, string.Empty, 22, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchTop(_detailMeta.rectTransform, 252f, 88f, 30f, 88f);

			_detailStatus = CreateText("DetailStatus", detailPanel, string.Empty, 22, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(_detailStatus.rectTransform, 252f, 184f, 30f, 38f);

			_bestResultPanel = CreatePanel("BestResult", detailPanel, new Color32(22, 27, 34, 255));
			SetAnchor(_bestResultPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BestResultRight, -BestResultTop), new Vector2(BestResultPreferredWidth, BestResultHeight));
			VerticalLayoutGroup bestResultLayout = _bestResultPanel.gameObject.AddComponent<VerticalLayoutGroup>();
			bestResultLayout.padding = new RectOffset(18, 18, 14, 14);
			bestResultLayout.spacing = 6f;
			bestResultLayout.childControlWidth = true;
			bestResultLayout.childControlHeight = true;
			bestResultLayout.childForceExpandWidth = true;
			bestResultLayout.childForceExpandHeight = false;
			TextMeshProUGUI bestResultTitle = CreateLocalizedText("Title", _bestResultPanel, "WORD_CMS_BEST_RESULT", 22, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement bestResultTitleLayout = bestResultTitle.gameObject.AddComponent<LayoutElement>();
			bestResultTitleLayout.minHeight = 30f;
			bestResultTitleLayout.preferredHeight = 30f;
			RectTransform bestResultContent = CreateRect("Content", _bestResultPanel);
			LayoutElement bestResultContentLayout = bestResultContent.gameObject.AddComponent<LayoutElement>();
			bestResultContentLayout.minHeight = 92f;
			bestResultContentLayout.preferredHeight = 92f;
			HorizontalLayoutGroup bestResultContentGroup = bestResultContent.gameObject.AddComponent<HorizontalLayoutGroup>();
			bestResultContentGroup.spacing = 24f;
			bestResultContentGroup.childControlWidth = true;
			bestResultContentGroup.childControlHeight = true;
			bestResultContentGroup.childForceExpandWidth = true;
			bestResultContentGroup.childForceExpandHeight = true;
			_bestResultLeftText = CreateText("LeftText", bestResultContent, string.Empty, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			_bestResultLeftText.enableWordWrapping = false;
			_bestResultLeftText.overflowMode = TextOverflowModes.Overflow;
			_bestResultLeftText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
			_bestResultRightText = CreateText("RightText", bestResultContent, string.Empty, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			_bestResultRightText.enableWordWrapping = false;
			_bestResultRightText.overflowMode = TextOverflowModes.Overflow;
			_bestResultRightText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
			_bestResultPanel.gameObject.SetActive(false);

			RectTransform actionButtons = CreateRect("ActionButtons", detailPanel);
			SetStretchTop(actionButtons, 28f, ActionButtonsTop, 28f, ActionButtonHeight);
			_actionButtonsContent = actionButtons;
			_actionButtonsLayout = actionButtons.gameObject.AddComponent<HorizontalLayoutGroup>();
			_actionButtonsLayout.spacing = ActionButtonSpacing;
			_actionButtonsLayout.childAlignment = TextAnchor.MiddleLeft;
			_actionButtonsLayout.childControlWidth = true;
			_actionButtonsLayout.childControlHeight = true;
			_actionButtonsLayout.childForceExpandWidth = true;
			_actionButtonsLayout.childForceExpandHeight = false;
			_editButton = CreateLocalizedButton("EditButton", actionButtons, "WORD_CMS_EDIT", OpenEditor, ActionButtonWidth, ActionButtonHeight);
			_playButton = CreateLocalizedButton("PlayButton", actionButtons, "WORD_CMS_PLAY", PlaySelected, ActionButtonWidth, ActionButtonHeight);
			_autoButton = CreateLocalizedButton("AutoButton", actionButtons, "WORD_CMS_AUTO", AutoPlaySelected, ActionButtonWidth, ActionButtonHeight);
			_duplicateButton = CreateLocalizedButton("DuplicateButton", actionButtons, "WORD_CMS_DUPLICATE", DuplicateSelected, ActionButtonWidth, ActionButtonHeight);
			_exportButton = CreateLocalizedButton("ExportButton", actionButtons, "WORD_CMS_EXPORT_ZIP", ExportSelected, ActionButtonWidth, ActionButtonHeight);
#if UNITY_EDITOR || UNITY_STANDALONE
			_exportMp4Button = CreateLocalizedButton("ExportMp4Button", actionButtons, "WORD_CMS_EXPORT_MP4", ExportMp4Selected, ActionButtonWidth, ActionButtonHeight);
#endif
			_deleteButton = CreateLocalizedButton("DeleteButton", actionButtons, "WORD_CMS_DELETE", DeleteSelected, ActionButtonWidth, ActionButtonHeight, new Color32(110, 49, 57, 255));

			ScrollRect formScroll = CreateMaskedScrollRect("ManifestFormScroll", detailPanel, out RectTransform form);
			_manifestFormScroll = formScroll;
			_manifestFormScrollRect = formScroll.GetComponent<RectTransform>();
			SetStretchOffsets(_manifestFormScrollRect, 28f, ManifestFormBottom, 28f, ActionButtonsTop + ActionButtonHeight + ActionButtonsToFormGap);
			VerticalLayoutGroup formLayout = form.gameObject.AddComponent<VerticalLayoutGroup>();
			formLayout.spacing = 14f;
			formLayout.padding = new RectOffset(Mathf.RoundToInt(ManifestFieldLeftPadding), Mathf.RoundToInt(ManifestFieldRightScrollPadding), 20, 20);
			formLayout.childControlWidth = true;
			formLayout.childControlHeight = false;
			ContentSizeFitter formFitter = form.gameObject.AddComponent<ContentSizeFitter>();
			formFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_manifestFieldGrid = CreateRect("FieldGrid", form);
			_manifestFieldLayout = _manifestFieldGrid.gameObject.AddComponent<GridLayoutGroup>();
			_manifestFieldLayout.cellSize = new Vector2(ManifestFieldMinWidth, 116f);
			_manifestFieldLayout.spacing = new Vector2(ManifestFieldSpacingX, 20f);
			_manifestFieldLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
			_manifestFieldLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			_manifestFieldLayout.constraintCount = MaxManifestFieldColumnCount;
			ContentSizeFitter fieldFitter = _manifestFieldGrid.gameObject.AddComponent<ContentSizeFitter>();
			fieldFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_titleInput = CreateInputField(_manifestFieldGrid, "曲名", "title", "WORD_CMS_FIELD_TITLE");
			_scoreTitleInput = CreateInputField(_manifestFieldGrid, "谱面标题", "scoreTitle", "WORD_CMS_FIELD_SCORE_TITLE");
			_userInput = CreateInputField(_manifestFieldGrid, "作者", "userName", "WORD_CMS_FIELD_AUTHOR");
			_audioInput = CreateInputField(_manifestFieldGrid, "音频", "audioFileName", ReplaceSelectedAudio, out _audioSelectButton, "WORD_CMS_FIELD_AUDIO");
			_jacketInput = CreateInputField(_manifestFieldGrid, "封面", "jacketFileName", ReplaceSelectedJacket, out _jacketSelectButton, "WORD_CMS_FIELD_JACKET");
			_scoreInput = CreateInputField(_manifestFieldGrid, "谱面", "scoreFileName", ReplaceSelectedScore, out _scoreSelectButton, "WORD_CMS_FIELD_SCORE");
			_videoInput = CreateInputField(_manifestFieldGrid, "2DMV", "videoFileName", ReplaceSelectedVideo, out _videoSelectButton, "WORD_CMS_FIELD_VIDEO");
			_fillerInput = CreateInputField(_manifestFieldGrid, "前置空白秒", "fillerSec", "WORD_CMS_FIELD_FILLER");
			_durationInput = CreateInputField(_manifestFieldGrid, "编辑时长秒", "secForMusicScoreMaker", "WORD_CMS_FIELD_DURATION");
			_difficultyButton = CreateDifficultySelector(_manifestFieldGrid);
			_levelInput = CreateInputField(_manifestFieldGrid, "等级", "playLevel", "WORD_CMS_FIELD_LEVEL");
			_composerInput = CreateInputField(_manifestFieldGrid, "作曲", "composer", "WORD_CMS_FIELD_COMPOSER");
			_lyricistInput = CreateInputField(_manifestFieldGrid, "作词", "lyricist", "WORD_CMS_FIELD_LYRICIST");
			_arrangerInput = CreateInputField(_manifestFieldGrid, "编曲", "arranger", "WORD_CMS_FIELD_ARRANGER");
			_singerInput = CreateInputField(_manifestFieldGrid, "歌手", "singer", "WORD_CMS_FIELD_SINGER");
			_collaborationLabelInput = CreateInputField(_manifestFieldGrid, "联动标签", "collaborationLabel", "WORD_CMS_FIELD_COLLABORATION");
			_descriptionInput = CreateInputField(_manifestFieldGrid, "描述", "description", "WORD_CMS_FIELD_DESCRIPTION");
			RectTransform saveRow = CreateRect("SaveManifestRow", detailPanel);
			SetStretchBottom(saveRow, 28f, 28f, 28f, 64f);
			HorizontalLayoutGroup saveRowGroup = saveRow.gameObject.AddComponent<HorizontalLayoutGroup>();
			saveRowGroup.childControlWidth = true;
			saveRowGroup.childControlHeight = true;
			saveRowGroup.childForceExpandWidth = false;
			saveRowGroup.childForceExpandHeight = false;
			saveRowGroup.childAlignment = TextAnchor.MiddleLeft;
			_saveManifestButton = CreateLocalizedButton("SaveManifestButton", saveRow, "WORD_CMS_SAVE_MANIFEST", SaveSelectedManifest, 230f, 58f);
			_statusText = CreateText("StatusText", saveRow, string.Empty, 21, FontStyles.Normal, TextAlignmentOptions.Right);
			_statusText.raycastTarget = false;
			LayoutElement statusLayout = _statusText.gameObject.AddComponent<LayoutElement>();
			statusLayout.flexibleWidth = 1f;
			statusLayout.minHeight = 58f;
			statusLayout.preferredHeight = 58f;

			BuildSettingsOverlay(root);
			UpdateSelection(null);
		}

		private void BuildSettingsOverlay(RectTransform root)
		{
			_settingsOverlay = CreatePanel("SettingsOverlay", root, new Color32(0, 0, 0, 176));
			Stretch(_settingsOverlay);
			_settingsOverlay.gameObject.SetActive(false);

			RectTransform dialog = CreatePanel("SettingsDialog", _settingsOverlay, new Color32(31, 37, 45, 255));
			SetAnchor(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SettingsDialogWidth, SettingsDialogHeight));

			VerticalLayoutGroup dialogLayout = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
			dialogLayout.padding = new RectOffset(28, 28, 24, 24);
			dialogLayout.spacing = 12f;
			dialogLayout.childControlWidth = true;
			dialogLayout.childControlHeight = true;
			dialogLayout.childForceExpandWidth = true;
			dialogLayout.childForceExpandHeight = false;

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_SETTINGS_TITLE", 34, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
			titleLayout.preferredHeight = 44f;

			RectTransform tabBar = CreateRect("SettingsTabs", dialog);
			LayoutElement tabBarLayout = tabBar.gameObject.AddComponent<LayoutElement>();
			tabBarLayout.preferredHeight = SettingsTabHeight;
			tabBarLayout.minHeight = SettingsTabHeight;
			HorizontalLayoutGroup tabBarGroup = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
			tabBarGroup.spacing = 4f;
			tabBarGroup.childAlignment = TextAnchor.MiddleLeft;
			tabBarGroup.childControlWidth = false;
			tabBarGroup.childControlHeight = true;
			tabBarGroup.childForceExpandWidth = false;
			tabBarGroup.childForceExpandHeight = false;
			CreateSettingsTab(tabBar, "WORD_CMS_SETTINGS_TAB_GENERAL");
			CreateSettingsTab(tabBar, "WORD_CMS_SETTINGS_TAB_GAMEPLAY");
			CreateSettingsTab(tabBar, "WORD_CMS_SETTINGS_TAB_APPEARANCE");

			ScrollRect settingsScroll = CreateMaskedScrollRect("SettingsScroll", dialog, out RectTransform settingsContent);
			_settingsScroll = settingsScroll;
			settingsScroll.scrollSensitivity = 48f;
			LayoutElement settingsScrollLayout = settingsScroll.gameObject.AddComponent<LayoutElement>();
			settingsScrollLayout.preferredHeight = 440f;
			settingsScrollLayout.minHeight = 240f;
			settingsScrollLayout.flexibleHeight = 1f;

			VerticalLayoutGroup settingsLayout = settingsContent.gameObject.AddComponent<VerticalLayoutGroup>();
			settingsLayout.padding = new RectOffset(0, 0, 0, 0);
			settingsLayout.spacing = 0f;
			settingsLayout.childControlWidth = true;
			settingsLayout.childControlHeight = false;
			settingsLayout.childForceExpandWidth = true;
			settingsLayout.childForceExpandHeight = false;
			ContentSizeFitter settingsFitter = settingsContent.gameObject.AddComponent<ContentSizeFitter>();
			settingsFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			RectTransform generalPage = CreateSettingsPage("GeneralPage", settingsContent, 0);
			CreateSettingSectionHeader(generalPage, "WORD_CMS_SETTINGS_SECTION_INTERFACE");
			CreateSettingLanguageSelector(generalPage);
			CreateSettingFullscreenSelector(generalPage);
			CreateSettingUiAspectRatioSelector(generalPage);
			CreateSettingSectionHeader(generalPage, "WORD_CMS_SETTINGS_SECTION_AUDIO");
			_settingLiveBgmInput = CreateSettingInputRow(generalPage, "WORD_CMS_SETTING_MUSIC_VOLUME", "0.0 - 1.0");
			_settingLiveSeInput = CreateSettingInputRow(generalPage, "WORD_CMS_SETTING_SE_VOLUME", "0.0 - 1.0");

			RectTransform gameplayPage = CreateSettingsPage("GameplayPage", settingsContent, 1);
			CreateSettingSectionHeader(gameplayPage, "WORD_CMS_SETTINGS_SECTION_NOTES");
			_settingNoteSpeedInput = CreateSettingInputRow(gameplayPage, "WORD_CMS_SETTING_NOTE_SPEED", "1.0 - 12.0");
			_settingTimingAdjustInput = CreateSettingInputRow(gameplayPage, "WORD_CMS_SETTING_TIMING_OFFSET", "-20.0 - 20.0");
			_settingNoteShowRateInput = CreateSettingInputRow(gameplayPage, "WORD_CMS_SETTING_NOTE_HIDE_RATE", "0 - 100");
			CreateSettingSectionHeader(gameplayPage, "WORD_CMS_SETTINGS_SECTION_JUDGMENT");
			CreateSettingSimultaneousLineSelector(gameplayPage);
			CreateSettingFastLateFlickSelector(gameplayPage);
			CreateSettingSectionHeader(gameplayPage, "WORD_CMS_SETTINGS_SECTION_SCORE");
			_settingTeamPowerInput = CreateSettingInputRow(gameplayPage, "WORD_CMS_SETTING_TEAM_POWER", "1 - 999999");

			RectTransform appearancePage = CreateSettingsPage("AppearancePage", settingsContent, 2);
			CreateSettingSectionHeader(appearancePage, "WORD_CMS_SETTINGS_SECTION_NOTES");
			CreateSettingNoteSkinSelector(appearancePage);
			CreateSettingNoteSeSelector(appearancePage);
			CreateSettingNoteEffectSelector(appearancePage);
			_settingNoteLineAlphaInput = CreateSettingInputRow(appearancePage, "WORD_CMS_SETTING_NOTE_ALPHA", "10 - 100");
			_settingGuideLineAlphaInput = CreateSettingInputRow(appearancePage, "WORD_CMS_SETTING_GUIDE_ALPHA", "10 - 100");
			CreateSettingSectionHeader(appearancePage, "WORD_CMS_SETTINGS_SECTION_LIVE");
			_settingBackgroundBrightnessInput = CreateSettingInputRow(appearancePage, "WORD_CMS_SETTING_BG_BRIGHTNESS", "0 - 100");
			CreateSettingMusicInfoDisplayModeSelector(appearancePage);
			CreateSettingLiveBackgroundModeSelector(appearancePage);

			RectTransform buttonRow = CreateRect("ButtonRow", dialog);
			LayoutElement buttonRowLayout = buttonRow.gameObject.AddComponent<LayoutElement>();
			buttonRowLayout.preferredHeight = 58f;
			buttonRowLayout.minHeight = 58f;
			HorizontalLayoutGroup buttonRowGroup = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
			buttonRowGroup.spacing = 14f;
			buttonRowGroup.childAlignment = TextAnchor.MiddleRight;
			buttonRowGroup.childControlWidth = false;
			buttonRowGroup.childControlHeight = false;
			buttonRowGroup.childForceExpandWidth = false;
			buttonRowGroup.childForceExpandHeight = false;

			CreateLocalizedButton("CancelButton", buttonRow, "WORD_CMS_CANCEL", CloseSettings, 150f, 52f);
			CreateLocalizedButton("SaveButton", buttonRow, "WORD_CMS_SAVE", SaveSettings, 150f, 52f);
			SetSettingsTab(0);
		}

		private void CreateSettingsTab(Transform parent, string wordingKey)
		{
			RectTransform tab = CreateRect("Tab", parent);
			LayoutElement tabLayout = tab.gameObject.AddComponent<LayoutElement>();
			tabLayout.preferredWidth = SettingsTabWidth;
			tabLayout.minWidth = SettingsTabWidth;
			tabLayout.preferredHeight = SettingsTabHeight;
			tabLayout.minHeight = SettingsTabHeight;

			Image background = tab.gameObject.AddComponent<Image>();
			background.color = SettingsTabInactiveColor;
			Button button = tab.gameObject.AddComponent<Button>();
			button.targetGraphic = background;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(226, 236, 246, 255);
			colors.pressedColor = new Color32(198, 216, 232, 255);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			int index = _settingsTabs.Count;
			button.onClick.AddListener(() => SetSettingsTab(index));

			TextMeshProUGUI label = CreateLocalizedText("Label", tab, wordingKey, 21, FontStyles.Bold, TextAlignmentOptions.Center);
			label.raycastTarget = false;
			label.color = SettingsTabInactiveTextColor;
			Stretch(label.rectTransform);

			Image underline = CreateImage("Underline", tab, SettingsAccentColor);
			underline.raycastTarget = false;
			SetStretchBottom(underline.rectTransform, 0f, 0f, 0f, 3f);

			_settingsTabs.Add(new SettingsTabView(button, background, underline, label));
		}

		private void SetSettingsTab(int index)
		{
			if (_settingsTabs.Count == 0)
			{
				return;
			}

			index = Mathf.Clamp(index, 0, _settingsTabs.Count - 1);
			for (int i = 0; i < _settingsTabs.Count; i++)
			{
				SettingsTabView tab = _settingsTabs[i];
				bool isSelected = i == index;
				if (tab.Background != null)
				{
					tab.Background.color = isSelected ? SettingsTabActiveColor : SettingsTabInactiveColor;
				}
				if (tab.Label != null)
				{
					tab.Label.color = isSelected ? SettingsTabActiveTextColor : SettingsTabInactiveTextColor;
				}
				if (tab.Underline != null)
				{
					tab.Underline.gameObject.SetActive(isSelected);
				}
				if (tab.Page != null)
				{
					tab.Page.gameObject.SetActive(isSelected);
				}
			}

			if (_settingsScroll != null)
			{
				_settingsScroll.verticalNormalizedPosition = 1f;
				if (_settingsScroll.content != null)
				{
					LayoutRebuilder.ForceRebuildLayoutImmediate(_settingsScroll.content);
				}
			}
		}

		private RectTransform CreateSettingsPage(string name, Transform parent, int tabIndex)
		{
			RectTransform page = CreateRect(name, parent);
			page.anchorMin = new Vector2(0f, 1f);
			page.anchorMax = new Vector2(1f, 1f);
			page.pivot = new Vector2(0.5f, 1f);
			VerticalLayoutGroup pageLayout = page.gameObject.AddComponent<VerticalLayoutGroup>();
			pageLayout.padding = new RectOffset(0, 0, 0, 0);
			pageLayout.spacing = 0f;
			pageLayout.childControlWidth = true;
			pageLayout.childControlHeight = true;
			pageLayout.childForceExpandWidth = true;
			pageLayout.childForceExpandHeight = false;
			ContentSizeFitter pageFitter = page.gameObject.AddComponent<ContentSizeFitter>();
			pageFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			if (tabIndex >= 0 && tabIndex < _settingsTabs.Count)
			{
				_settingsTabs[tabIndex].Page = page;
			}
			return page;
		}

		private void CreateSettingSectionHeader(Transform parent, string titleKey)
		{
			RectTransform header = CreateRect("SectionHeader", parent);
			LayoutElement headerLayout = header.gameObject.AddComponent<LayoutElement>();
			headerLayout.preferredHeight = 52f;
			headerLayout.minHeight = 52f;

			TextMeshProUGUI label = CreateLocalizedText("Title", header, titleKey, 20, FontStyles.Bold, TextAlignmentOptions.BottomLeft);
			label.color = new Color32(150, 162, 176, 255);
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 2f, 14f, 2f, 10f);

			Image line = CreateImage("Line", header, SettingsRowDividerColor);
			line.raycastTarget = false;
			SetStretchBottom(line.rectTransform, 0f, 0f, 0f, 1f);
		}

		private RectTransform CreateSettingRow(Transform parent, string labelKey)
		{
			RectTransform row = CreateRect("SettingRow", parent);
			LayoutElement rowLayout = row.gameObject.AddComponent<LayoutElement>();
			rowLayout.preferredHeight = SettingRowHeight;
			rowLayout.minHeight = SettingRowHeight;

			HorizontalLayoutGroup rowGroup = row.gameObject.AddComponent<HorizontalLayoutGroup>();
			rowGroup.spacing = 24f;
			rowGroup.childAlignment = TextAnchor.MiddleLeft;
			rowGroup.childControlWidth = true;
			rowGroup.childControlHeight = true;
			rowGroup.childForceExpandWidth = false;
			rowGroup.childForceExpandHeight = false;

			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 23, FontStyles.Normal, TextAlignmentOptions.Left);
			label.raycastTarget = false;
			LayoutElement labelLayout = label.gameObject.AddComponent<LayoutElement>();
			labelLayout.flexibleWidth = 1f;
			labelLayout.preferredHeight = SettingRowHeight;
			labelLayout.minHeight = SettingRowHeight;

			Image divider = CreateImage("Divider", row, SettingsRowDividerColor);
			divider.raycastTarget = false;
			LayoutElement dividerLayout = divider.gameObject.AddComponent<LayoutElement>();
			dividerLayout.ignoreLayout = true;
			SetStretchBottom(divider.rectTransform, 0f, 0f, 0f, 1f);
			return row;
		}

		private TMP_InputField CreateSettingInputRow(Transform parent, string labelKey, string placeholder)
		{
			RectTransform row = CreateSettingRow(parent, labelKey);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
			fieldObject.transform.SetParent(row, false);
			RectTransform fieldRect = fieldObject.GetComponent<RectTransform>();
			LayoutElement fieldLayout = fieldObject.AddComponent<LayoutElement>();
			fieldLayout.preferredWidth = SettingControlWidth;
			fieldLayout.minWidth = SettingControlWidth;
			fieldLayout.preferredHeight = SettingFieldHeight;
			fieldLayout.minHeight = SettingFieldHeight;
			fieldObject.GetComponent<Image>().color = new Color32(22, 26, 32, 255);

			RectTransform textArea = CreateRect("Text Area", fieldRect);
			textArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(textArea, 14f, 7f, 14f, 7f);

			TextMeshProUGUI text = CreateText("Text", textArea, string.Empty, 22, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(text.rectTransform, 4f, 0f, 4f, 0f);
			text.raycastTarget = false;

			TextMeshProUGUI placeholderText = CreateText("Placeholder", textArea, placeholder, 22, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(placeholderText.rectTransform, 4f, 0f, 4f, 0f);
			placeholderText.color = new Color32(136, 146, 158, 180);
			placeholderText.raycastTarget = false;

			TMP_InputField input = fieldObject.GetComponent<TMP_InputField>();
			input.textViewport = textArea;
			input.textComponent = text;
			input.placeholder = placeholderText;
			input.targetGraphic = fieldObject.GetComponent<Image>();
			return input;
		}

		private Button CreateSettingCycleRow(Transform parent, string labelKey, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI valueLabel)
		{
			RectTransform row = CreateSettingRow(parent, labelKey);
			Button button = CreateButton("Button", row, string.Empty, onClick, SettingControlWidth, SettingFieldHeight);
			valueLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
			return button;
		}

		private void OpenSettings()
		{
			ApplicationLocalSettings localSettings = ApplicationLocalSettings.LoadFromStorage();
			ApplicationLocalSettings.VolumeSettings liveVolume = localSettings.LiveVolume ?? localSettings.SetupLiveVolume();
			LiveSettingData liveSettingData = LiveSettingData.LoadFromStorage();

			_settingLiveBgmInput.SetTextWithoutNotify(FormatSettingValue(liveVolume.Bgm));
			_settingLiveSeInput.SetTextWithoutNotify(FormatSettingValue(liveVolume.Se));
			_settingNoteSpeedInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.NoteSpeed));
			_settingTimingAdjustInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.TimingAdjustData));
			_settingNoteShowRateInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData._noteShowRate * 100f));
			_settingNoteLineAlphaInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.GetNoteAlpha() * 100f));
			_settingGuideLineAlphaInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.GetGuideAlpha() * 100f));
			_settingBackgroundBrightnessInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.Brightness * 100f));
			_settingTeamPowerInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.TeamPower ?? Sekai.Core.Live.ScoreLogic.DefaultTeamPower));
			SetSettingNoteSkinIndex(liveSettingData.NoteSkinIndex);
			SetSettingNoteSeIndex(liveSettingData.NoteSeIndex);
			SetSettingNoteEffectIndex(liveSettingData.NoteEffect);
			SetSettingSimultaneousLine(liveSettingData.UseSimultaneousPushingLine);
			SetSettingMusicInfoDisplayMode(liveSettingData.CustomMusicScoreMusicInfoDisplayMode ?? LiveSettingData.MusicInfoDisplayModeCustomScore);
			SetSettingLiveBackgroundMode(liveSettingData.CustomMusicScoreLiveBackgroundMode ?? LiveSettingData.CustomMusicScoreBackgroundMode2DMV);
			SetSettingFastLateFlick(liveSettingData.IsFastLateFlick);
			SetSettingFullscreen(localSettings.FullscreenEnabled ?? Screen.fullScreen);
			SetSettingUiAspectRatioIndex(ScreenConfig.GetUiAspectRatioIndex(localSettings.UiAspectRatio));
			_settingsOverlay.gameObject.SetActive(true);
			_settingsOverlay.SetAsLastSibling();
			SetSettingsTab(0);
		}

		private void CloseSettings()
		{
			if (_settingsOverlay != null)
			{
				_settingsOverlay.gameObject.SetActive(false);
			}
		}

		private void SaveSettings()
		{
			ApplicationLocalSettings localSettings = ApplicationLocalSettings.LoadFromStorage();
			ApplicationLocalSettings.VolumeSettings liveVolume = localSettings.LiveVolume ?? localSettings.SetupLiveVolume();
			LiveSettingData liveSettingData = LiveSettingData.LoadFromStorage();

			liveVolume.Bgm = ParseClampedSetting(_settingLiveBgmInput.text, 0f, 1f, liveVolume.Bgm);
			liveVolume.Se = ParseClampedSetting(_settingLiveSeInput.text, 0f, 1f, liveVolume.Se);
			liveSettingData.NoteSpeed = ParseClampedSetting(_settingNoteSpeedInput.text, LiveConfig.MinNoteSpeed, LiveConfig.MaxNoteSpeed, liveSettingData.NoteSpeed);
			liveSettingData.TimingAdjustData = ParseClampedSetting(
				_settingTimingAdjustInput.text,
				LiveConfig.MinNoteTiming,
				LiveConfig.MaxNoteTiming,
				liveSettingData.TimingAdjustData);
			liveSettingData.SetNoteShowRate(ParseClampedSetting(
				_settingNoteShowRateInput.text,
				LiveConfig.MinNoteShowRate,
				LiveConfig.MaxNoteShowRate,
				liveSettingData._noteShowRate * 100f));
			liveSettingData.NoteAlpha = ParseClampedSetting(
				_settingNoteLineAlphaInput.text,
				MinVisualAlphaPercent,
				MaxVisualAlphaPercent,
				liveSettingData.GetNoteAlpha() * 100f) / 100f;
			liveSettingData.GuideAlpha = ParseClampedSetting(
				_settingGuideLineAlphaInput.text,
				MinVisualAlphaPercent,
				MaxVisualAlphaPercent,
				liveSettingData.GetGuideAlpha() * 100f) / 100f;
			liveSettingData.Brightness = ParseClampedSetting(
				_settingBackgroundBrightnessInput.text,
				LiveConfig.MinBrightness,
				LiveConfig.MaxBrightness,
				liveSettingData.Brightness * 100f) / 100f;
			liveSettingData.NoteSkinIndex = _settingNoteSkinIndex;
			liveSettingData.NoteSeIndex = _settingNoteSeIndex;
			liveSettingData.NoteEffect = _settingNoteEffectIndex;
			liveSettingData.UseSimultaneousPushingLine = _settingSimultaneousLineEnabled;
			liveSettingData.CustomMusicScoreMusicInfoDisplayMode = _settingMusicInfoDisplayMode;
			liveSettingData.CustomMusicScoreLiveBackgroundMode = _settingLiveBackgroundMode;
			liveSettingData.IsFastLateFlick = _settingFastLateFlickEnabled;
			liveSettingData.TeamPower = Mathf.RoundToInt(ParseClampedSetting(
				_settingTeamPowerInput.text,
				MinTeamPower,
				MaxTeamPower,
				liveSettingData.TeamPower ?? Sekai.Core.Live.ScoreLogic.DefaultTeamPower));
			if (ShouldShowDesktopFullscreenSetting())
			{
				localSettings.FullscreenEnabled = _settingFullscreenEnabled;
			}

			string uiAspectRatio = ScreenConfig.GetUiAspectRatioId(_settingUiAspectRatioIndex);
			localSettings.UiAspectRatio = uiAspectRatio;

			ApplicationLocalSettings.SaveToStorage(localSettings);
			LiveSettingData.SaveToStorage(liveSettingData);
			if (ShouldShowDesktopFullscreenSetting())
			{
				ScreenConfig.SetStandaloneFullscreen(_settingFullscreenEnabled);
			}

			ScreenConfig.SetUiAspectRatio(uiAspectRatio);
			SoundManager.Instance.SetupVolume(1f, liveVolume.Bgm, liveVolume.Se, liveVolume.Voice);
			LiveConfig.LongNoteAlpha = liveSettingData.GetNoteAlpha();
			LiveConfig.GuideAlpha = liveSettingData.GetGuideAlpha();
			LiveConfig.SetNoteSkinAssetBundleName(liveSettingData.NoteSkinIndex);
			LiveConfig.SetNoteSeName(liveSettingData.NoteSeIndex);
			LiveConfig.SetNoteEffectName(liveSettingData.NoteEffect);

			_settingLiveBgmInput.SetTextWithoutNotify(FormatSettingValue(liveVolume.Bgm));
			_settingLiveSeInput.SetTextWithoutNotify(FormatSettingValue(liveVolume.Se));
			_settingNoteSpeedInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.NoteSpeed));
			_settingTimingAdjustInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.TimingAdjustData));
			_settingNoteShowRateInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData._noteShowRate * 100f));
			_settingNoteLineAlphaInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.GetNoteAlpha() * 100f));
			_settingGuideLineAlphaInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.GetGuideAlpha() * 100f));
			_settingBackgroundBrightnessInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.Brightness * 100f));
			_settingTeamPowerInput.SetTextWithoutNotify(FormatSettingValue(liveSettingData.TeamPower ?? 0));
			SetSettingNoteSkinIndex(liveSettingData.NoteSkinIndex);
			SetSettingNoteSeIndex(liveSettingData.NoteSeIndex);
			SetSettingNoteEffectIndex(liveSettingData.NoteEffect);
			SetSettingSimultaneousLine(liveSettingData.UseSimultaneousPushingLine);
			SetSettingMusicInfoDisplayMode(liveSettingData.CustomMusicScoreMusicInfoDisplayMode ?? LiveSettingData.MusicInfoDisplayModeCustomScore);
			SetSettingLiveBackgroundMode(liveSettingData.CustomMusicScoreLiveBackgroundMode ?? LiveSettingData.CustomMusicScoreBackgroundMode2DMV);
			SetSettingFastLateFlick(liveSettingData.IsFastLateFlick);
			SetSettingFullscreen(localSettings.FullscreenEnabled ?? Screen.fullScreen);
			SetSettingUiAspectRatioIndex(ScreenConfig.GetUiAspectRatioIndex(uiAspectRatio));
			CloseSettings();
			SetStatus(L("WORD_CMS_SETTINGS_SAVED"));
		}

		private static float ParseClampedSetting(string text, float min, float max, float fallback)
		{
			if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
			{
				value = fallback;
			}
			return Mathf.Clamp(value, min, max);
		}

		private static string FormatSettingValue(float value)
		{
			return value.ToString("0.###", CultureInfo.InvariantCulture);
		}

		private void CreateSettingNoteSkinSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_NOTE_SKIN", CycleSettingNoteSkin, out _settingNoteSkinLabel);
			SetSettingNoteSkinIndex(0);
		}

		private void CycleSettingNoteSkin()
		{
			SetSettingNoteSkinIndex((_settingNoteSkinIndex + 1) % NoteSkinTypeCount);
		}

		private void SetSettingNoteSkinIndex(int index)
		{
			_settingNoteSkinIndex = Mathf.Clamp(index, 0, NoteSkinTypeCount - 1);
			if (_settingNoteSkinLabel != null)
			{
				_settingNoteSkinLabel.text = string.Format("custom{0:00}", _settingNoteSkinIndex + 1);
			}
		}

		private void CreateSettingNoteSeSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_NOTE_SE", CycleSettingNoteSe, out _settingNoteSeLabel);
			SetSettingNoteSeIndex(0);
		}

		private void CycleSettingNoteSe()
		{
			SetSettingNoteSeIndex((_settingNoteSeIndex + 1) % NoteSeTypeCount);
		}

		private void SetSettingNoteSeIndex(int index)
		{
			_settingNoteSeIndex = Mathf.Clamp(index, 0, NoteSeTypeCount - 1);
			if (_settingNoteSeLabel != null)
			{
				_settingNoteSeLabel.text = LiveConfig.GetNoteSeViewName(_settingNoteSeIndex);
			}
		}

		private void CreateSettingNoteEffectSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_NOTE_EFFECT", CycleSettingNoteEffect, out _settingNoteEffectLabel);
			SetSettingNoteEffectIndex(0);
		}

		private void CycleSettingNoteEffect()
		{
			SetSettingNoteEffectIndex((_settingNoteEffectIndex + 1) % NoteEffectTypeCount);
		}

		private void SetSettingNoteEffectIndex(int index)
		{
			_settingNoteEffectIndex = Mathf.Clamp(index, 0, NoteEffectTypeCount - 1);
			if (_settingNoteEffectLabel != null)
			{
				_settingNoteEffectLabel.text = string.Format("TYPE {0}", _settingNoteEffectIndex + 1);
			}
		}

		private void CreateSettingSimultaneousLineSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_MULTI_LINE", CycleSettingSimultaneousLine, out _settingSimultaneousLineLabel);
			SetSettingSimultaneousLine(true);
		}

		private void CycleSettingSimultaneousLine()
		{
			SetSettingSimultaneousLine(!_settingSimultaneousLineEnabled);
		}

		private void SetSettingSimultaneousLine(bool enabled)
		{
			_settingSimultaneousLineEnabled = enabled;
			if (_settingSimultaneousLineLabel != null)
			{
				_settingSimultaneousLineLabel.text = enabled ? L("WORD_CMS_ON") : L("WORD_CMS_OFF");
			}
		}

		private void CreateSettingMusicInfoDisplayModeSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_MUSIC_INFO", CycleSettingMusicInfoDisplayMode, out _settingMusicInfoDisplayModeLabel);
			SetSettingMusicInfoDisplayMode(LiveSettingData.MusicInfoDisplayModeCustomScore);
		}

		private void CycleSettingMusicInfoDisplayMode()
		{
			int nextMode = _settingMusicInfoDisplayMode == LiveSettingData.MusicInfoDisplayModeCustomScore
				? LiveSettingData.MusicInfoDisplayModeNormal
				: LiveSettingData.MusicInfoDisplayModeCustomScore;
			SetSettingMusicInfoDisplayMode(nextMode);
		}

		private void SetSettingMusicInfoDisplayMode(int mode)
		{
			_settingMusicInfoDisplayMode = mode == LiveSettingData.MusicInfoDisplayModeNormal
				? LiveSettingData.MusicInfoDisplayModeNormal
				: LiveSettingData.MusicInfoDisplayModeCustomScore;
			if (_settingMusicInfoDisplayModeLabel != null)
			{
				_settingMusicInfoDisplayModeLabel.text = _settingMusicInfoDisplayMode == LiveSettingData.MusicInfoDisplayModeCustomScore
					? L("WORD_CMS_MODE_CUSTOM_SCORE")
					: L("WORD_CMS_MODE_NORMAL");
			}
		}

		private void CreateSettingLiveBackgroundModeSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_LIVE_BACKGROUND", CycleSettingLiveBackgroundMode, out _settingLiveBackgroundModeLabel);
			SetSettingLiveBackgroundMode(LiveSettingData.CustomMusicScoreBackgroundMode2DMV);
		}

		private void CycleSettingLiveBackgroundMode()
		{
			int nextMode = _settingLiveBackgroundMode == LiveSettingData.CustomMusicScoreBackgroundMode2DMV
				? LiveSettingData.CustomMusicScoreBackgroundModeJacket
				: LiveSettingData.CustomMusicScoreBackgroundMode2DMV;
			SetSettingLiveBackgroundMode(nextMode);
		}

		private void SetSettingLiveBackgroundMode(int mode)
		{
			_settingLiveBackgroundMode = mode == LiveSettingData.CustomMusicScoreBackgroundModeJacket
				? LiveSettingData.CustomMusicScoreBackgroundModeJacket
				: LiveSettingData.CustomMusicScoreBackgroundMode2DMV;
			if (_settingLiveBackgroundModeLabel != null)
			{
				_settingLiveBackgroundModeLabel.text = _settingLiveBackgroundMode == LiveSettingData.CustomMusicScoreBackgroundMode2DMV
					? "2DMV"
					: L("WORD_CMS_COVER");
			}
		}

		private void CreateSettingFastLateFlickSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_JUDGE_DISPLAY", CycleSettingFastLateFlick, out _settingFastLateFlickLabel);
			SetSettingFastLateFlick(false);
		}

		private void CycleSettingFastLateFlick()
		{
			SetSettingFastLateFlick(!_settingFastLateFlickEnabled);
		}

		private void SetSettingFastLateFlick(bool enabled)
		{
			_settingFastLateFlickEnabled = enabled;
			if (_settingFastLateFlickLabel != null)
			{
				_settingFastLateFlickLabel.text = enabled ? L("WORD_CMS_ON") : L("WORD_CMS_OFF");
			}
		}

		private void CreateSettingFullscreenSelector(Transform parent)
		{
			Button button = CreateSettingCycleRow(parent, "WORD_CMS_SETTING_FULLSCREEN", CycleSettingFullscreen, out _settingFullscreenLabel);
			if (button != null && button.transform.parent != null)
			{
				button.transform.parent.gameObject.SetActive(ShouldShowDesktopFullscreenSetting());
			}
			SetSettingFullscreen(Screen.fullScreen);
		}

		private void CycleSettingFullscreen()
		{
			SetSettingFullscreen(!_settingFullscreenEnabled);
		}

		private void SetSettingFullscreen(bool enabled)
		{
			_settingFullscreenEnabled = enabled;
			if (_settingFullscreenLabel != null)
			{
				_settingFullscreenLabel.text = enabled ? L("WORD_CMS_ON") : L("WORD_CMS_OFF");
			}
		}

		private void CreateSettingUiAspectRatioSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_SETTING_UI_ASPECT_RATIO", CycleSettingUiAspectRatio, out _settingUiAspectRatioLabel);
			SetSettingUiAspectRatioIndex(0);
		}

		private void CycleSettingUiAspectRatio()
		{
			SetSettingUiAspectRatioIndex((_settingUiAspectRatioIndex + 1) % ScreenConfig.UiAspectRatioPresets.Length);
		}

		private void SetSettingUiAspectRatioIndex(int index)
		{
			_settingUiAspectRatioIndex = Mathf.Clamp(index, 0, ScreenConfig.UiAspectRatioPresets.Length - 1);
			if (_settingUiAspectRatioLabel != null)
			{
				string id = ScreenConfig.GetUiAspectRatioId(_settingUiAspectRatioIndex);
				_settingUiAspectRatioLabel.text = id == ScreenConfig.UiAspectRatioDevice ? L("WORD_CMS_ASPECT_DEVICE") : id;
			}
		}

		private void CreateSettingLanguageSelector(Transform parent)
		{
			CreateSettingCycleRow(parent, "WORD_CMS_LANGUAGE", CycleSettingLanguage, out _settingLanguageLabel);
			SetSettingLanguageLabel();
		}

		private void CycleSettingLanguage()
		{
			Language[] languages = LanguageUtility.SupportedLanguages;
			int currentIndex = Array.IndexOf(languages, WordingManager.CurrentLanguage);
			Language nextLanguage = languages[(currentIndex + 1 + languages.Length) % languages.Length];
			WordingManager.SetLanguage(nextLanguage);
			SetSettingLanguageLabel();
			SetSettingSimultaneousLine(_settingSimultaneousLineEnabled);
			SetSettingFastLateFlick(_settingFastLateFlickEnabled);
			SetSettingFullscreen(_settingFullscreenEnabled);
			SetSettingUiAspectRatioIndex(_settingUiAspectRatioIndex);
			SetSettingMusicInfoDisplayMode(_settingMusicInfoDisplayMode);
			SetSettingLiveBackgroundMode(_settingLiveBackgroundMode);
			RefreshList();
			SetStatus(L("WORD_CMS_SETTINGS_SAVED"));
		}

		private void SetSettingLanguageLabel()
		{
			if (_settingLanguageLabel != null)
			{
				_settingLanguageLabel.text = LanguageUtility.GetNativeName(WordingManager.CurrentLanguage);
			}
		}

		private static bool ShouldShowDesktopFullscreenSetting()
		{
#if UNITY_STANDALONE || UNITY_EDITOR
			return true;
#else
			return false;
#endif
		}

		private void UpdateManifestFieldLayout()
		{
			if (_manifestFieldGrid == null || _manifestFieldLayout == null)
			{
				return;
			}

			float availableWidth = GetManifestFieldAvailableWidth();
			if (availableWidth <= 0f)
			{
				return;
			}

			int columnCount = CalculateManifestColumnCount(availableWidth);
			float spacingWidth = _manifestFieldLayout.spacing.x * (columnCount - 1);
			float cellWidth = Mathf.Floor((availableWidth - spacingWidth) / columnCount);
			cellWidth = Mathf.Max(1f, cellWidth);
			Vector2 cellSize = _manifestFieldLayout.cellSize;
			bool gridWidthChanged = Mathf.Abs(_manifestFieldGrid.rect.width - availableWidth) > 0.5f;
			if (_manifestFieldLayout.constraintCount == columnCount && Mathf.Abs(cellSize.x - cellWidth) <= 0.5f && !gridWidthChanged)
			{
				return;
			}

			_manifestFieldGrid.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, availableWidth);
			_manifestFieldLayout.constraintCount = columnCount;
			_manifestFieldLayout.cellSize = new Vector2(cellWidth, cellSize.y);
			LayoutRebuilder.MarkLayoutForRebuild(_manifestFieldGrid);
			if (_manifestFieldGrid.parent is RectTransform parent)
			{
				LayoutRebuilder.MarkLayoutForRebuild(parent);
			}
		}

		private float GetManifestFieldAvailableWidth()
		{
			if (_manifestFormScroll != null && _manifestFormScroll.viewport != null)
			{
				return _manifestFormScroll.viewport.rect.width - ManifestFieldLeftPadding - ManifestFieldRightScrollPadding;
			}

			return _manifestFieldGrid.rect.width;
		}

		private void UpdateActionButtonLayout()
		{
			if (_actionButtonsContent == null || _actionButtonsLayout == null)
			{
				return;
			}

			float availableWidth = _actionButtonsContent.rect.width;
			if (availableWidth <= 0f)
			{
				return;
			}

			int childCount = 0;
			for (int i = 0; i < _actionButtonsContent.childCount; i++)
			{
				if (_actionButtonsContent.GetChild(i).gameObject.activeSelf)
				{
					childCount++;
				}
			}
			if (childCount <= 0)
			{
				return;
			}

			float totalSpacing = ActionButtonSpacing * Mathf.Max(0, childCount - 1);
			float buttonWidth = Mathf.Max(1f, Mathf.Floor((availableWidth - totalSpacing) / childCount));
			bool layoutChanged = false;
			for (int i = 0; i < _actionButtonsContent.childCount; i++)
			{
				Transform child = _actionButtonsContent.GetChild(i);
				if (!child.gameObject.activeSelf)
				{
					continue;
				}
				LayoutElement layoutElement = child.GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					continue;
				}

				if (Mathf.Abs(layoutElement.minWidth - 1f) > 0.5f
					|| Mathf.Abs(layoutElement.preferredWidth - buttonWidth) > 0.5f
					|| Mathf.Abs(layoutElement.flexibleWidth - 1f) > 0.5f
					|| Mathf.Abs(layoutElement.minHeight - ActionButtonHeight) > 0.5f
					|| Mathf.Abs(layoutElement.preferredHeight - ActionButtonHeight) > 0.5f)
				{
					layoutElement.minWidth = 1f;
					layoutElement.preferredWidth = buttonWidth;
					layoutElement.flexibleWidth = 1f;
					layoutElement.preferredHeight = ActionButtonHeight;
					layoutElement.minHeight = ActionButtonHeight;
					layoutChanged = true;
				}
			}

			float actionHeight = ActionButtonHeight;
			float formTop = ActionButtonsTop + actionHeight + ActionButtonsToFormGap;
			bool actionHeightChanged = Mathf.Abs(_actionButtonsContent.rect.height - actionHeight) > 0.5f;
			bool formTopChanged = _manifestFormScrollRect != null && Mathf.Abs(_manifestFormScrollRect.offsetMax.y + formTop) > 0.5f;
			if (!layoutChanged && !actionHeightChanged && !formTopChanged)
			{
				return;
			}

			SetStretchTop(_actionButtonsContent, 28f, ActionButtonsTop, 28f, actionHeight);
			if (_manifestFormScrollRect != null)
			{
				SetStretchOffsets(_manifestFormScrollRect, 28f, ManifestFormBottom, 28f, formTop);
			}
			LayoutRebuilder.MarkLayoutForRebuild(_actionButtonsContent);
		}

		private void UpdateDetailHeaderLayout()
		{
			if (_detailPanel == null || _detailTitle == null || _detailMeta == null || _detailStatus == null)
			{
				return;
			}

			float panelWidth = _detailPanel.rect.width;
			if (panelWidth <= 0f)
			{
				return;
			}

			bool showBestResult = _selected != null && panelWidth >= 980f;
			float bestWidth = Mathf.Clamp(panelWidth * 0.36f, BestResultMinWidth, BestResultPreferredWidth);
			float textRight = showBestResult ? BestResultRight + bestWidth + BestResultGap : 30f;
			SetStretchTop(_detailTitle.rectTransform, 252f, 30f, textRight, 54f);
			SetStretchTop(_detailMeta.rectTransform, 252f, 88f, textRight, 88f);
			SetStretchTop(_detailStatus.rectTransform, 252f, 184f, textRight, 38f);

			if (_bestResultPanel == null)
			{
				return;
			}

			_bestResultPanel.gameObject.SetActive(showBestResult);
			if (!showBestResult)
			{
				return;
			}

			SetAnchor(_bestResultPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BestResultRight, -BestResultTop), new Vector2(bestWidth, BestResultHeight));
		}

		private static int CalculateManifestColumnCount(float availableWidth)
		{
			for (int columns = MaxManifestFieldColumnCount; columns > 1; columns--)
			{
				float requiredWidth = ManifestFieldMinWidth * columns + ManifestFieldSpacingX * (columns - 1);
				if (availableWidth >= requiredWidth)
				{
					return columns;
				}
			}

			return 1;
		}

		private void RefreshList()
		{
			_items = CustomMusicScoreManagerService.LoadItems();
			foreach (RowView row in _rows)
			{
				if (row.Root != null)
				{
					Destroy(row.Root);
				}
			}
			_rows.Clear();

			foreach (CustomMusicScoreManagerItem item in _items)
			{
				RowView row = CreateRow(_listContent, item);
				_rows.Add(row);
			}

			_emptyText.gameObject.SetActive(_items.Count == 0);
			CustomMusicScoreManagerItem selected = null;
			if (_selected != null)
			{
				string selectedPath = _selected.Entry.RootDirectory;
				for (int i = 0; i < _items.Count; i++)
				{
					if (string.Equals(_items[i].Entry.RootDirectory, selectedPath, StringComparison.OrdinalIgnoreCase))
					{
						selected = _items[i];
						break;
					}
				}
			}
			UpdateSelection(selected ?? (_items.Count > 0 ? _items[0] : null));
			SetStatus(string.Format(CultureInfo.InvariantCulture, L("WORD_CMS_STATUS_LOADED_FORMAT"), _items.Count));
		}

		private RowView CreateRow(RectTransform parent, CustomMusicScoreManagerItem item)
		{
			GameObject root = new GameObject("EntryCell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			RectTransform rect = root.GetComponent<RectTransform>();
			rect.sizeDelta = new Vector2(0f, 116f);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredHeight = 116f;
			layout.minHeight = 116f;

			Image image = root.GetComponent<Image>();
			image.color = new Color32(39, 46, 55, 255);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.onClick.AddListener(() => UpdateSelection(item));

			TextMeshProUGUI title = CreateText("Title", rect, item.Entry.Manifest.scoreTitle, 26, FontStyles.Bold, TextAlignmentOptions.Left);
			SetAnchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(-44f, 36f));

			string metaText = item.Entry.Manifest.title;
			if (!string.IsNullOrEmpty(item.Entry.Manifest.userName))
			{
				metaText += "  " + item.Entry.Manifest.userName;
			}
			if (!string.IsNullOrEmpty(item.Entry.Manifest.musicDifficultyType))
			{
				metaText += "  " + item.Entry.Manifest.musicDifficultyType.ToUpperInvariant();
			}
			TextMeshProUGUI meta = CreateText("Meta", rect, metaText, 20, FontStyles.Normal, TextAlignmentOptions.Left);
			SetAnchor(meta.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(22f, 16f), new Vector2(-210f, 30f));

			TextMeshProUGUI status = CreateText("Status", rect, item.StatusText, 20, FontStyles.Bold, TextAlignmentOptions.Right);
			SetAnchor(status.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-22f, 16f), new Vector2(178f, 30f));
			status.color = item.HasAudio && item.HasScore ? new Color32(126, 221, 166, 255) : new Color32(255, 184, 100, 255);

			return new RowView(root, image, item);
		}

#if UNITY_EDITOR || UNITY_STANDALONE
		private void RefreshExportMp4Button()
		{
			if (_exportMp4Button == null)
			{
				return;
			}

			bool hasSelection = _selected != null && _selected.Entry != null;
			_exportMp4Button.gameObject.SetActive(hasSelection);
			_exportMp4Button.interactable = hasSelection
				&& _selected.HasScore
				&& _selected.HasAudio
				&& !CustomMusicScoreVideoExporter.IsBusy;
		}
#endif

		private void UpdateSelection(CustomMusicScoreManagerItem item)
		{
			_selected = item;
			foreach (RowView row in _rows)
			{
				row.Background.color = row.Item == item ? new Color32(52, 91, 112, 255) : new Color32(39, 46, 55, 255);
			}

			bool hasSelection = item != null;
			_editButton.interactable = hasSelection && item.IsReadyForEdit;
			_playButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_autoButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_duplicateButton.interactable = hasSelection;
			_deleteButton.interactable = hasSelection;
			_exportButton.interactable = hasSelection;
#if UNITY_EDITOR || UNITY_STANDALONE
			RefreshExportMp4Button();
#endif
			_saveManifestButton.interactable = hasSelection;
			_audioSelectButton.interactable = hasSelection;
			_jacketSelectButton.interactable = hasSelection;
			_scoreSelectButton.interactable = hasSelection;
			_videoSelectButton.interactable = hasSelection;
			SetFormInteractable(hasSelection);

			if (!hasSelection)
			{
				_detailTitle.text = L("WORD_CMS_SELECT_SCORE");
				_detailMeta.text = string.Empty;
				_detailStatus.text = string.Empty;
				SetBestResultText(null);
				ClearLoadedJacket();
				ClearForm();
				return;
			}

			CustomMusicScoreManifest manifest = item.Entry.Manifest;
			_detailTitle.text = manifest.scoreTitle;
			_detailMeta.text = string.Format(
				CultureInfo.InvariantCulture,
				L("WORD_CMS_DETAIL_META"),
				manifest.title,
				manifest.id,
				item.Entry.RootDirectory,
				item.LastWriteTime);
			_detailStatus.text = item.StatusText;
			_detailStatus.color = item.HasAudio && item.HasScore ? new Color32(126, 221, 166, 255) : new Color32(255, 184, 100, 255);
			UpdateBestResult(manifest);
			LoadJacket(item.Entry.JacketPath);
			LoadForm(manifest);
		}

		private void UpdateBestResult(CustomMusicScoreManifest manifest)
		{
			if (manifest != null && CustomMusicScorePlayHistoryStorage.TryLoadBestResult(manifest.id, out CustomMusicScorePlayHistoryRecord record))
			{
				SetBestResultText(record);
				return;
			}

			SetBestResultText(null);
		}

		private void SetBestResultText(CustomMusicScorePlayHistoryRecord record)
		{
			if (_bestResultLeftText == null || _bestResultRightText == null)
			{
				return;
			}

			if (record == null)
			{
				_bestResultLeftText.text = _selected == null ? string.Empty : L("WORD_CMS_NO_PLAY_RECORD");
				_bestResultRightText.text = string.Empty;
				return;
			}

			_bestResultLeftText.text = string.Format(
				CultureInfo.InvariantCulture,
				"COMBO: {0}/{1}\nPERFECT: {2}\nGREAT: {3}",
				record.maxCombo,
				record.totalComboCount,
				record.perfectCount,
				record.greatCount);
			_bestResultRightText.text = string.Format(
				CultureInfo.InvariantCulture,
				"GOOD: {0}\nBAD: {1}\nMISS: {2}",
				record.goodCount,
				record.badCount,
				record.missCount);
		}

		private void CreateEntry()
		{
			CustomMusicScoreEntry entry = CustomMusicScoreManagerService.CreateNewEntry();
			_selected = entry == null ? null : new CustomMusicScoreManagerItem(
				entry,
				DateTime.Now,
				true,
				File.Exists(entry.ScorePath),
				File.Exists(entry.AudioPath),
				File.Exists(entry.JacketPath));
			RefreshList();
			SetStatus(L("WORD_CMS_STATUS_CREATED"));
		}

		private void OpenEditor()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = CustomMusicScoreStorage.LoadEntry(_selected.Entry.RootDirectory);
			if (entry == null)
			{
				SetStatus(L("WORD_CMS_STATUS_LOAD_FAILED"));
				RefreshList();
				return;
			}

			ScreenLayerMusicScoreMaker.BootArg bootArg = new ScreenLayerMusicScoreMaker.BootArg
			{
				musicId = entry.MusicId,
				difficulty = entry.Manifest.musicDifficultyType,
				vocalId = 0,
				baseMusicDifficultyId = -1,
				MusicScoreMakerData = entry.LoadScore(),
				LastSavedDataHash = null,
				CurrentMusicScoreScale = 1f,
				FromScreenType = MenuScreenType.MusicScoreMakerTop,
				CustomMusicScoreEntry = entry
			};

			ScreenManager.Instance?.PushUIScreen(MenuScreenType.MusicScoreMaker, bootArg, false);
		}

		private void PlaySelected()
		{
			PlaySelectedAsync(false).Forget();
		}

		private void AutoPlaySelected()
		{
			PlaySelectedAsync(true).Forget();
		}

		private void ExportMp4Selected()
		{
			ExportMp4Async().Forget();
		}

		private async UniTask ExportMp4Async()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			if (CustomMusicScoreVideoExporter.IsBusy)
			{
				SetStatus(L("WORD_CMS_STATUS_VIDEO_EXPORT_BUSY"));
				return;
			}
			if (!CustomMusicScoreVideoExporter.TryFindFfmpeg(out _))
			{
				SetStatus(L("WORD_CMS_STATUS_FFMPEG_NOT_FOUND"));
				return;
			}

			CustomMusicScoreEntry exportEntry = SaveSelectedManifestFromForm(refreshList: false)
				?? CustomMusicScoreStorage.LoadEntry(_selected.Entry.RootDirectory);
			if (exportEntry == null)
			{
				SetStatus(L("WORD_CMS_STATUS_LOAD_FAILED"));
				return;
			}
			if (!File.Exists(exportEntry.ScorePath))
			{
				SetStatus(L("WORD_CMS_STATUS_SCORE_NOT_FOUND"));
				return;
			}
			if (!File.Exists(exportEntry.AudioPath))
			{
				SetStatus(L("WORD_CMS_STATUS_AUDIO_NOT_FOUND"));
				return;
			}

			MusicScoreMakerData exportScoreData = exportEntry.LoadScore();
			if (exportScoreData == null)
			{
				SetStatus(L("WORD_CMS_STATUS_SCORE_LOAD_FAILED"));
				return;
			}
			if (!HasPlayableNotes(exportScoreData))
			{
				SetStatus(L("WORD_CMS_STATUS_NO_NOTES"));
				return;
			}

			SetStatus(L("WORD_CMS_STATUS_AUDIO_LOADING"));
			if (!await exportEntry.RegisterAudioAsync(this.GetCancellationTokenOnDestroy()))
			{
				SetStatus(L("WORD_CMS_STATUS_AUDIO_LOAD_FAILED"));
				return;
			}

			LiveBundleBuildData liveBundleBuildData = Resources.Load<LiveBundleBuildData>(LiveConfig.ConfigBundleNamePath);
			MusicScore musicScore = exportScoreData.ToMusicScore(liveBundleBuildData);
			if (musicScore?.NoteArray == null || musicScore.NoteArray.Length == 0)
			{
				SetStatus(L("WORD_CMS_STATUS_NO_NOTES"));
				return;
			}

			string title = string.IsNullOrEmpty(exportEntry.Manifest.scoreTitle)
				? exportEntry.Manifest.title
				: exportEntry.Manifest.scoreTitle;
			if (!CustomMusicScoreVideoExporter.BeginLive(exportEntry, musicScore, title))
			{
				return;
			}

			if (!StartLiveForExport(exportEntry, exportScoreData))
			{
				string message = L("WORD_CMS_STATUS_BOOT_FAILED");
				SetStatus(message);
				CustomMusicScoreVideoExporter.NotifyStartFailed(message);
				return;
			}
			SetStatus(L("WORD_CMS_STATUS_AUTO_STARTING"));
#else
			SetStatus(L("WORD_CMS_STATUS_VIDEO_EXPORT_UNSUPPORTED"));
#endif
		}

		private bool StartLiveForExport(CustomMusicScoreEntry entry, MusicScoreMakerData scoreData)
		{
			FreeLiveBootData bootData = CreateDirectPlayBootData(entry, scoreData, true);
			if (bootData == null)
			{
				return false;
			}

			UserDataManager.Instance.FreeLiveBootData = bootData;
			Sekai.Core.EntryPoint.PlayMode = Sekai.Core.PlayMode.SoloLive;
			LiveTransitioner.SafeForceFinish(null);
			ScreenManager.Instance?.PushUIScreen(MenuScreenType.LiveLoading, false);
			return true;
		}

		private async UniTask PlaySelectedAsync(bool isAuto)
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = SaveSelectedManifestFromForm(refreshList: false);
			entry ??= CustomMusicScoreStorage.LoadEntry(_selected.Entry.RootDirectory);
			if (entry == null)
			{
				SetStatus(L("WORD_CMS_STATUS_LOAD_FAILED"));
				RefreshList();
				return;
			}

			if (!File.Exists(entry.ScorePath))
			{
				SetStatus(L("WORD_CMS_STATUS_SCORE_NOT_FOUND"));
				return;
			}
			if (!File.Exists(entry.AudioPath))
			{
				SetStatus(L("WORD_CMS_STATUS_AUDIO_NOT_FOUND"));
				return;
			}

			MusicScoreMakerData scoreData = entry.LoadScore();
			if (scoreData == null)
			{
				SetStatus(L("WORD_CMS_STATUS_SCORE_LOAD_FAILED"));
				return;
			}
			if (!HasPlayableNotes(scoreData))
			{
				SetStatus(L("WORD_CMS_STATUS_NO_NOTES"));
				return;
			}

			SetStatus(L("WORD_CMS_STATUS_AUDIO_LOADING"));
			bool audioReady = await entry.RegisterAudioAsync(this.GetCancellationTokenOnDestroy());
			if (!audioReady)
			{
				SetStatus(L("WORD_CMS_STATUS_AUDIO_LOAD_FAILED"));
				return;
			}

			FreeLiveBootData bootData = CreateDirectPlayBootData(entry, scoreData, isAuto);
			if (bootData == null)
			{
				SetStatus(L("WORD_CMS_STATUS_BOOT_FAILED"));
				return;
			}

			UserDataManager.Instance.FreeLiveBootData = bootData;
			Sekai.Core.EntryPoint.PlayMode = Sekai.Core.PlayMode.SoloLive;
			LiveTransitioner.SafeForceFinish(null);
			ScreenManager.Instance?.PushUIScreen(MenuScreenType.LiveLoading, false);
			SetStatus(isAuto ? L("WORD_CMS_STATUS_AUTO_STARTING") : L("WORD_CMS_STATUS_PLAY_STARTING"));
		}

		private static bool HasPlayableNotes(MusicScoreMakerData data)
		{
			return data?.NoteList != null && data.NoteList.Exists(note => note != null);
		}

		private FreeLiveBootData CreateDirectPlayBootData(CustomMusicScoreEntry entry, MusicScoreMakerData scoreData, bool isAuto)
		{
			if (entry == null || scoreData == null)
			{
				return null;
			}

			LiveBundleBuildData liveBundleBuildData = Resources.Load<LiveBundleBuildData>(LiveConfig.ConfigBundleNamePath);
			MusicScore musicScore = scoreData.ToMusicScore(liveBundleBuildData);
			int deckId = UserDataManager.Instance.SelectedDeckId;
			MasterMusicDifficulty difficulty = CreateDirectPlayDifficulty(entry, musicScore);
			string difficultyString = difficulty?.musicDifficulty ?? "master";
			LiveSettingData liveSettingData = LiveSettingData.LoadFromStorage();
			MusicCategory musicCategory = ResolveDirectPlayMusicCategory(liveSettingData);

			// Matches the original manager play route: normal FreeLive, not editor test play.
			FreeLiveBootData bootData = new FreeLiveBootData(
				entry.MusicId,
				difficultyString,
				0,
				deckId,
				LivePlayMode.Free,
				LiveMusicData.CollaborationModeState.Off,
				musicCategory);

			bootData.LiveEventData = new LiveEventData(Array.Empty<IngameLotterySkill>(), Array.Empty<IngameComboCutin>(), deckId, isAuto);
			bootData.LiveSettingData = liveSettingData;
			bootData.MVQualityType = bootData.LiveSettingData?.QualityType ?? Sekai.MVQualityType.Default;
			bootData.MusicCategory = musicCategory;
			bootData.IsAuto = isAuto;
			bootData.IsCustomMusicScore = true;
			bootData.IsOfficialMusicScore = false;
			bootData.ReturnScreenType = MenuScreenType.MusicScoreMakerTop;
			bootData.canSkipDisplayMusicInfo = false;
			bootData.ReleaseTransitionBeforeMusicStart = true;
			bootData.CustomMusicScoreId = entry.Manifest.id;
			bootData.CustomMusicScorePath = entry.RootDirectory;
			bootData.CustomMusicScoreTitle = entry.Manifest.scoreTitle;
			bootData.CustomMusicScoreAuthorName = entry.Manifest.userName;
			bootData.CustomMusicScoreCollaborationLabel = entry.Manifest.collaborationLabel;

			if (bootData.MusicData != null)
			{
				bootData.MusicData.Music = CreateDirectPlayMusic(entry);
				bootData.MusicData.Difficulty = difficulty;
				bootData.MusicData.Vocal = CreateDirectPlayVocal(entry);
				bootData.MusicData.Score = new MasterPlayLevelScore
				{
					liveType = LiveType.solo.ToString(),
					playLevel = entry.Manifest.playLevel
				};
				bootData.MusicData.IsTestPlay = false;
				bootData.MusicData.IsUseCustomScore = true;
				bootData.MusicData.CustomPlayLevel = entry.Manifest.playLevel;
				bootData.MusicData.MusicScore = musicScore;
				bootData.MusicData.StartMusicTimeMs = 0L;
				bootData.MusicData.PlayStartEffectEnabled = true;
			}

			return bootData;
		}

		private static MusicCategory ResolveDirectPlayMusicCategory(LiveSettingData liveSettingData)
		{
			return liveSettingData?.UsesCustomMusicScore2DMVBackground == true
				? MusicCategory.mv_2d
				: MusicCategory.image;
		}

		private static MasterMusicDifficulty CreateDirectPlayDifficulty(CustomMusicScoreEntry entry, MusicScore musicScore)
		{
			return new MasterMusicDifficulty
			{
				id = MasterMusicDifficulty.INVALID_ID,
				musicId = entry.MusicId,
				musicDifficulty = NormalizeDifficulty(entry.Manifest.musicDifficultyType),
				playLevel = entry.Manifest.playLevel,
				totalNoteCount = LiveUtility.CalculateTotalComboCount(musicScore)
			};
		}

		private static MasterMusic CreateDirectPlayMusic(CustomMusicScoreEntry entry)
		{
			return new MasterMusic
			{
				id = entry.MusicId,
				title = entry.Manifest.title,
				lyricist = entry.Manifest.lyricist,
				composer = entry.Manifest.composer,
				arranger = entry.Manifest.arranger,
				assetbundleName = entry.AudioCueName,
				fillerSec = entry.Manifest.fillerSec,
				secForMusicScoreMaker = entry.MusicDurationSec,
				isAvailableForMusicScoreMaker = true
			};
		}

		private static MasterMusicVocal CreateDirectPlayVocal(CustomMusicScoreEntry entry)
		{
			return new MasterMusicVocal
			{
				id = 0,
				musicId = entry.MusicId,
				musicVocalType = MusicVocalType.original_song.ToString(),
				caption = entry.Manifest.singer,
				assetbundleName = entry.AudioCueName
			};
		}

		private static string NormalizeDifficulty(string difficulty)
		{
			return string.IsNullOrWhiteSpace(difficulty) || string.Equals(difficulty, "none", StringComparison.OrdinalIgnoreCase)
				? "master"
				: difficulty.ToLowerInvariant();
		}

		private void DuplicateSelected()
		{
			if (_selected == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = CustomMusicScoreManagerService.DuplicateEntry(_selected.Entry);
			_selected = entry == null ? null : new CustomMusicScoreManagerItem(entry, DateTime.Now, true, File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
			RefreshList();
			SetStatus(L("WORD_CMS_STATUS_DUPLICATED"));
		}

		private void DeleteSelected()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = _selected.Entry;
			string title = string.IsNullOrWhiteSpace(entry.Manifest.scoreTitle) ? entry.Manifest.title : entry.Manifest.scoreTitle;
			Common2ButtonDialog dialog = ScreenManager.Instance?.Show2ButtonDialog<Common2ButtonDialog>(
				DialogType.Common2ButtonDialog,
				null,
				"WORD_DELETE",
				"WORD_CANCEL",
				() => ConfirmDeleteSelected(entry, title),
				null,
				DisplayLayerType.Layer_Dialog,
				DialogSize.Manual,
				true);
			if (dialog != null)
			{
				dialog.SetMessageBodyText(string.Format(L("WORD_CMS_DELETE_CONFIRM"), title));
				return;
			}

			ConfirmDeleteSelected(entry, title);
		}

		private void ConfirmDeleteSelected(CustomMusicScoreEntry entry, string title)
		{
			if (entry == null)
			{
				return;
			}

			string deletedRoot = entry.RootDirectory;
			CustomMusicScoreManagerService.DeleteEntry(entry);
			if (_selected != null && string.Equals(_selected.Entry.RootDirectory, deletedRoot, StringComparison.OrdinalIgnoreCase))
			{
				_selected = null;
			}
			RefreshList();
			SetStatus(string.Format(L("WORD_CMS_STATUS_DELETED_FORMAT"), title));
		}

		private void ExportSelected()
		{
			if (_selected == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string defaultName = _selected.Entry.Manifest.scoreTitle + "_" + _selected.Entry.Manifest.id;
			string destination = SaveStandaloneFile(L("WORD_CMS_DIALOG_EXPORT_SCORE"), CustomMusicScoreStorage.RootDirectory, defaultName, "zip");
			if (string.IsNullOrEmpty(destination))
			{
				return;
			}

			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry, destination);
			SetStatus(string.IsNullOrEmpty(path) ? L("WORD_CMS_STATUS_EXPORT_FAILED") : string.Format(L("WORD_CMS_STATUS_EXPORTED_FORMAT"), path));
#elif UNITY_ANDROID || UNITY_IOS
			ExportSelectedNative();
#else
			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry);
			SetStatus(string.IsNullOrEmpty(path) ? L("WORD_CMS_STATUS_EXPORT_FAILED") : string.Format(L("WORD_CMS_STATUS_EXPORTED_FORMAT"), path));
#endif
		}

		private void ImportEntry()
		{
#if UNITY_EDITOR || UNITY_STANDALONE
			CustomMusicScoreEntry entry = null;
			string path = PickStandaloneFile(
				L("WORD_CMS_DIALOG_IMPORT_SCORE_ZIP"),
				string.Empty,
				new ExtensionFilter(L("WORD_CMS_FILTER_SCORE_ZIP"), "zip"));
			if (!string.IsNullOrEmpty(path))
			{
				entry = CustomMusicScoreManagerService.ImportZip(path);
			}
			else
			{
				string folder = PickStandaloneFolder(L("WORD_CMS_DIALOG_IMPORT_SCORE_FOLDER"), string.Empty);
				if (!string.IsNullOrEmpty(folder))
				{
					entry = CustomMusicScoreManagerService.ImportFolder(folder);
				}
			}
			ApplyImportedEntry(entry);
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				L("WORD_CMS_DIALOG_IMPORT_SCORE_ZIP"),
				L("WORD_CMS_STATUS_IMPORT_CANCELLED"),
				path => ApplyImportedEntry(CustomMusicScoreManagerService.ImportZip(path)),
				"zip");
			return;
#else
			SetStatus(L("WORD_CMS_STATUS_RUNTIME_IMPORT_UNSUPPORTED"));
			return;
#endif
        }

        private void ApplyImportedEntry(CustomMusicScoreEntry entry)
		{
			if (entry != null)
			{
				_selected = new CustomMusicScoreManagerItem(entry, DateTime.Now, true, File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(L("WORD_CMS_STATUS_IMPORTED"));
			}
			else
			{
				SetStatus(L("WORD_CMS_STATUS_IMPORT_CANCELLED"));
			}
		}

		private void ReplaceSelectedAudio()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				L("WORD_CMS_DIALOG_IMPORT_AUDIO"),
				string.Empty,
				new ExtensionFilter(L("WORD_CMS_FILTER_AUDIO"), "ogg", "mp3", "wav"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus(L("WORD_CMS_STATUS_AUDIO_IMPORT_CANCELLED"));
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceAudioFile, L("WORD_CMS_STATUS_AUDIO_IMPORTED"));
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				L("WORD_CMS_DIALOG_IMPORT_AUDIO"),
				L("WORD_CMS_STATUS_AUDIO_IMPORT_CANCELLED"),
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceAudioFile, L("WORD_CMS_STATUS_AUDIO_IMPORTED")),
				"ogg",
				"mp3",
				"wav");
#else
			SetStatus(L("WORD_CMS_STATUS_AUDIO_IMPORT_UNSUPPORTED"));
#endif
		}

		private void ReplaceSelectedJacket()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				L("WORD_CMS_DIALOG_IMPORT_JACKET"),
				string.Empty,
				new ExtensionFilter(L("WORD_CMS_FILTER_IMAGE"), "png", "jpg", "jpeg"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus(L("WORD_CMS_STATUS_JACKET_IMPORT_CANCELLED"));
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceJacketFile, L("WORD_CMS_STATUS_JACKET_IMPORTED"));
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				L("WORD_CMS_DIALOG_IMPORT_JACKET"),
				L("WORD_CMS_STATUS_JACKET_IMPORT_CANCELLED"),
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceJacketFile, L("WORD_CMS_STATUS_JACKET_IMPORTED")),
				"png",
				"jpg",
				"jpeg");
#else
			SetStatus(L("WORD_CMS_STATUS_JACKET_IMPORT_UNSUPPORTED"));
#endif
		}

		private void ReplaceSelectedScore()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				L("WORD_CMS_DIALOG_IMPORT_SCORE_FILE"),
				string.Empty,
				new ExtensionFilter(L("WORD_CMS_FILTER_SCORE_FILE"), "json", "txt", "sus"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus(L("WORD_CMS_STATUS_SCORE_IMPORT_CANCELLED"));
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceScoreFile, L("WORD_CMS_STATUS_SCORE_IMPORTED"));
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				L("WORD_CMS_DIALOG_IMPORT_SCORE_FILE"),
				L("WORD_CMS_STATUS_SCORE_IMPORT_CANCELLED"),
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceScoreFile, L("WORD_CMS_STATUS_SCORE_IMPORTED")),
				"json",
				"txt",
				"sus");
#else
			SetStatus(L("WORD_CMS_STATUS_SCORE_IMPORT_UNSUPPORTED"));
#endif
		}

		private void ReplaceSelectedVideo()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				L("WORD_CMS_DIALOG_IMPORT_VIDEO"),
				string.Empty,
				new ExtensionFilter(L("WORD_CMS_FILTER_VIDEO"), "mp4"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus(L("WORD_CMS_STATUS_VIDEO_IMPORT_CANCELLED"));
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceVideoFile, L("WORD_CMS_STATUS_VIDEO_IMPORTED"));
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				L("WORD_CMS_DIALOG_IMPORT_VIDEO"),
				L("WORD_CMS_STATUS_VIDEO_IMPORT_CANCELLED"),
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceVideoFile, L("WORD_CMS_STATUS_VIDEO_IMPORTED")),
				"mp4");
#else
			SetStatus(L("WORD_CMS_STATUS_VIDEO_IMPORT_UNSUPPORTED"));
#endif
		}

#if UNITY_EDITOR || UNITY_STANDALONE
		private static string PickStandaloneFile(string title, string directory, params ExtensionFilter[] filters)
		{
			string[] paths = StandaloneFileBrowser.OpenFilePanel(title, directory ?? string.Empty, filters, false);
			return paths != null && paths.Length > 0 ? paths[0] : string.Empty;
		}

		private static string PickStandaloneFolder(string title, string directory)
		{
			string[] paths = StandaloneFileBrowser.OpenFolderPanel(title, directory ?? string.Empty, false);
			return paths != null && paths.Length > 0 ? paths[0] : string.Empty;
		}

		private static string SaveStandaloneFile(string title, string directory, string defaultName, string extension)
		{
			return StandaloneFileBrowser.SaveFilePanel(title, directory ?? string.Empty, defaultName ?? string.Empty, extension);
		}
#endif

#if UNITY_ANDROID || UNITY_IOS
		private void ExportSelectedNative()
		{
			if (NativeFilePicker.IsFilePickerBusy())
			{
				SetStatus(L("WORD_CMS_STATUS_PICKER_BUSY"));
				return;
			}

			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry);
			if (string.IsNullOrEmpty(path))
			{
				SetStatus(L("WORD_CMS_STATUS_EXPORT_FAILED"));
				return;
			}

			if (!NativeFilePicker.CanExportFiles())
			{
				SetStatus(string.Format(L("WORD_CMS_STATUS_EXPORT_UNSUPPORTED_FORMAT"), path));
				return;
			}

			SetStatus(L("WORD_CMS_STATUS_SELECT_EXPORT_LOCATION"));
			NativeFilePicker.ExportFile(path, success =>
			{
				if (this == null)
				{
					return;
				}

				SetStatus(success ? string.Format(L("WORD_CMS_STATUS_EXPORTED_FORMAT"), path) : L("WORD_CMS_STATUS_EXPORT_CANCELLED"));
			});
		}

		private void PickNativeFile(string title, string cancelStatus, Action<string> onPicked, params string[] extensions)
		{
			if (NativeFilePicker.IsFilePickerBusy())
			{
				SetStatus(L("WORD_CMS_STATUS_PICKER_BUSY"));
				return;
			}

			SetStatus(title + "...");
			NativeFilePicker.PickFile(path =>
			{
				if (this == null)
				{
					return;
				}

				if (string.IsNullOrEmpty(path))
				{
					SetStatus(cancelStatus);
					return;
				}

				onPicked?.Invoke(path);
			}, CreateNativeFileTypes(extensions));
		}

		private static string[] CreateNativeFileTypes(params string[] extensions)
		{
#if UNITY_ANDROID
			// Android SAF filters by MIME rather than extension, and custom extensions
			// such as .sus are often greyed out. Let the picker show all files and
			// validate the selected extension in the import/replace service instead.
			return Array.Empty<string>();
#else
			if (extensions == null || extensions.Length == 0)
			{
				return Array.Empty<string>();
			}

			List<string> fileTypes = new List<string>();
			for (int i = 0; i < extensions.Length; i++)
			{
				string extension = extensions[i];
				if (string.IsNullOrWhiteSpace(extension))
				{
					continue;
				}

				extension = extension.Trim().TrimStart('.');
				AddNativeFileTypesForExtension(fileTypes, extension);
			}

			return fileTypes.ToArray();
#endif
		}

#if !UNITY_ANDROID
		private static void AddNativeFileTypesForExtension(List<string> fileTypes, string extension)
		{
			if (string.IsNullOrEmpty(extension))
			{
				return;
			}

			if (extension.IndexOf("/", StringComparison.Ordinal) >= 0)
			{
				AddNativeFileType(fileTypes, extension);
				return;
			}

			string fileType = NativeFilePicker.ConvertExtensionToFileType(extension);
			AddNativeFileType(fileTypes, fileType);
		}

		private static void AddNativeFileType(List<string> fileTypes, string fileType)
		{
			if (!string.IsNullOrEmpty(fileType) && !fileTypes.Contains(fileType))
			{
				fileTypes.Add(fileType);
			}
		}
#endif
#endif

		private void ReplaceSelectedFile(
			string sourcePath,
			Func<CustomMusicScoreEntry, string, CustomMusicScoreEntry> replaceFile,
			string successStatus)
		{
			try
			{
				CustomMusicScoreEntry entry = replaceFile(_selected.Entry, sourcePath);
				if (entry == null)
				{
					SetStatus(L("WORD_CMS_STATUS_IMPORT_FAILED"));
					return;
				}

				_selected = new CustomMusicScoreManagerItem(
					entry,
					DateTime.Now,
					File.Exists(entry.ManifestPath),
					File.Exists(entry.ScorePath),
					File.Exists(entry.AudioPath),
					File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(string.Format(L("WORD_CMS_STATUS_REPLACED_FORMAT"), successStatus, Path.GetFileName(sourcePath)));
			}
			catch (Exception ex)
			{
				SetStatus(ex.Message);
			}
		}

		private void SaveSelectedManifest()
		{
			CustomMusicScoreEntry savedEntry = SaveSelectedManifestFromForm(refreshList: true);
			SetStatus(savedEntry != null ? L("WORD_CMS_STATUS_MANIFEST_SAVED") : L("WORD_CMS_STATUS_MANIFEST_SAVE_FAILED"));
		}

		private CustomMusicScoreEntry SaveSelectedManifestFromForm(bool refreshList)
		{
			if (_selected?.Entry == null)
			{
				return null;
			}

			CustomMusicScoreManifest manifest = _selected.Entry.Manifest;
			manifest.title = _titleInput.text;
			manifest.scoreTitle = _scoreTitleInput.text;
			manifest.userName = _userInput.text;
			manifest.composer = _composerInput.text;
			manifest.lyricist = _lyricistInput.text;
			manifest.arranger = _arrangerInput.text;
			manifest.singer = _singerInput.text;
			manifest.collaborationLabel = _collaborationLabelInput.text;
			manifest.description = _descriptionInput.text;
			manifest.musicDifficultyType = GetSelectedDifficultyType();
			manifest.audioFileName = Path.GetFileName(_audioInput.text);
			manifest.jacketFileName = Path.GetFileName(_jacketInput.text);
			manifest.scoreFileName = Path.GetFileName(_scoreInput.text);
			manifest.videoFileName = Path.GetFileName(_videoInput.text);
			if (int.TryParse(_levelInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
			{
				manifest.playLevel = level;
			}
			if (int.TryParse(_durationInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int duration))
			{
				manifest.secForMusicScoreMaker = duration;
			}
			if (float.TryParse(_fillerInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float filler))
			{
				manifest.fillerSec = filler;
			}

			CustomMusicScoreEntry savedEntry = CustomMusicScoreManagerService.SaveManifest(_selected.Entry, manifest);
			if (savedEntry != null)
			{
				_selected = new CustomMusicScoreManagerItem(
					savedEntry,
					DateTime.Now,
					File.Exists(savedEntry.ManifestPath),
					File.Exists(savedEntry.ScorePath),
					File.Exists(savedEntry.AudioPath),
					File.Exists(savedEntry.JacketPath));
			}
			if (refreshList)
			{
				RefreshList();
			}
			return savedEntry;
		}

		private void LoadForm(CustomMusicScoreManifest manifest)
		{
			_titleInput.SetTextWithoutNotify(manifest.title);
			_scoreTitleInput.SetTextWithoutNotify(manifest.scoreTitle);
			_userInput.SetTextWithoutNotify(manifest.userName);
			_composerInput.SetTextWithoutNotify(manifest.composer);
			_lyricistInput.SetTextWithoutNotify(manifest.lyricist);
			_arrangerInput.SetTextWithoutNotify(manifest.arranger);
			_singerInput.SetTextWithoutNotify(manifest.singer);
			_collaborationLabelInput.SetTextWithoutNotify(manifest.collaborationLabel);
			_descriptionInput.SetTextWithoutNotify(manifest.description);
			SetDifficultyDropdownValue(manifest.musicDifficultyType);
			_levelInput.SetTextWithoutNotify(manifest.playLevel.ToString(CultureInfo.InvariantCulture));
			_durationInput.SetTextWithoutNotify(manifest.secForMusicScoreMaker.ToString(CultureInfo.InvariantCulture));
			_fillerInput.SetTextWithoutNotify(manifest.fillerSec.ToString(CultureInfo.InvariantCulture));
			_audioInput.SetTextWithoutNotify(manifest.audioFileName);
			_jacketInput.SetTextWithoutNotify(manifest.jacketFileName);
			_scoreInput.SetTextWithoutNotify(manifest.scoreFileName);
			_videoInput.SetTextWithoutNotify(manifest.videoFileName);
		}

		private void ClearForm()
		{
			TMP_InputField[] inputs =
			{
				_titleInput, _scoreTitleInput, _userInput, _composerInput, _lyricistInput, _arrangerInput, _singerInput, _collaborationLabelInput, _descriptionInput, _levelInput,
				_durationInput, _fillerInput, _audioInput, _jacketInput, _scoreInput, _videoInput
			};
			foreach (TMP_InputField input in inputs)
			{
				input.SetTextWithoutNotify(string.Empty);
			}
			SetDifficultyDropdownValue("master");
		}

		private void SetFormInteractable(bool interactable)
		{
			TMP_InputField[] inputs =
			{
				_titleInput, _scoreTitleInput, _userInput, _composerInput, _lyricistInput, _arrangerInput, _singerInput, _collaborationLabelInput, _descriptionInput, _levelInput,
				_durationInput, _fillerInput, _audioInput, _jacketInput, _scoreInput, _videoInput
			};
			foreach (TMP_InputField input in inputs)
			{
				input.interactable = interactable;
			}
			_difficultyButton.interactable = interactable;
		}

		private string GetSelectedDifficultyType()
		{
			int index = _difficultyIndex;
			if (index < 0 || index >= DifficultyTypes.Length)
			{
				return "master";
			}
			return DifficultyTypes[index];
		}

		private void SetDifficultyDropdownValue(string difficultyType)
		{
			int index = GetDifficultyIndex(difficultyType);
			_difficultyIndex = index;
			if (_difficultyLabel != null)
			{
				_difficultyLabel.text = DifficultyDisplayNames[index];
			}
		}

		private static int GetDifficultyIndex(string difficultyType)
		{
			for (int i = 0; i < DifficultyTypes.Length; i++)
			{
				if (string.Equals(DifficultyTypes[i], difficultyType, StringComparison.OrdinalIgnoreCase))
				{
					return i;
				}
			}
			return 4;
		}

		private void LoadJacket(string path)
		{
			ClearLoadedJacket();
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				_jacketImage.sprite = null;
				_jacketImage.color = new Color32(42, 49, 58, 255);
				return;
			}

			byte[] bytes = File.ReadAllBytes(path);
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			if (!texture.LoadImage(bytes))
			{
				Destroy(texture);
				return;
			}

			_jacketSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
			_jacketImage.sprite = _jacketSprite;
			_jacketImage.color = Color.white;
		}

		private void ClearLoadedJacket()
		{
			if (_jacketSprite == null)
			{
				return;
			}

			Texture texture = _jacketSprite.texture;
			Destroy(_jacketSprite);
			if (texture != null)
			{
				Destroy(texture);
			}
			_jacketSprite = null;
			if (_jacketImage != null)
			{
				_jacketImage.sprite = null;
			}
		}

		private void SetStatus(string message)
		{
			if (_statusText != null)
			{
				_statusText.text = message ?? string.Empty;
			}
		}

		private void OpenSekaiBestDialog()
		{
			EnsureSekaiBestOverlay();
			if (_sekaiBestOverlay == null)
			{
				SetStatus(L("WORD_CMS_STATUS_SEKAI_BEST_OPEN_FAILED"));
				return;
			}

			_sekaiBestOverlay.gameObject.SetActive(true);
			_sekaiBestOverlay.SetAsLastSibling();
			_sekaiBestCts?.Cancel();
			_sekaiBestCts?.Dispose();
			_sekaiBestCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			if (_sekaiBestCatalog == null)
			{
				LoadSekaiBestCatalogAsync(false, _sekaiBestCts.Token).Forget();
			}
			else
			{
				RefreshSekaiBestSongList();
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_COUNT_SEARCH_FORMAT"), _sekaiBestCatalog.Musics.Count(x => x != null && (x.isAvailableForMusicScoreMaker || x.secForMusicScoreMaker > 0))));
			}
			UpdateSekaiBestButtons();
		}

		private void CloseSekaiBestDialog()
		{
			_sekaiBestVideoCheckGeneration++;
			_sekaiBestCts?.Cancel();
			_sekaiBestCts?.Dispose();
			_sekaiBestCts = null;
			if (_sekaiBestOverlay != null)
			{
				_sekaiBestOverlay.gameObject.SetActive(false);
			}
		}

		private void EnsureSekaiBestOverlay()
		{
			if (_sekaiBestOverlay != null)
			{
				return;
			}

			RectTransform root = GetComponent<RectTransform>();
			if (root == null)
			{
				return;
			}

			RectTransform overlay = CreatePanel("SekaiBestOverlay", root, new Color32(0, 0, 0, 190));
			Stretch(overlay);
			_sekaiBestOverlay = overlay;

			RectTransform dialog = CreatePanel("SekaiBestDialog", overlay, new Color32(31, 37, 45, 255));
			SetAnchor(dialog, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 860f));

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_SEKAI_BEST_TITLE", 36, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 32f, 24f, 240f, 52f);

			Button closeButton = CreateLocalizedButton("CloseButton", dialog, "WORD_CMS_CLOSE", CloseSekaiBestDialog, 130f, 52f);
			SetAnchor(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(130f, 52f));

			Image searchBox = CreateImage("SearchBox", dialog, new Color32(22, 26, 32, 255));
			SetStretchTop(searchBox.rectTransform, 32f, 96f, 270f, 60f);
			RectTransform searchTextArea = CreateRect("TextArea", searchBox.rectTransform);
			searchTextArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(searchTextArea, 16f, 6f, 16f, 6f);

			TextMeshProUGUI searchText = CreateText("Text", searchTextArea, string.Empty, 24, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchText.rectTransform, 4f, 0f, 4f, 0f);
			searchText.raycastTarget = false;
			TextMeshProUGUI searchPlaceholder = CreateLocalizedText("Placeholder", searchTextArea, "WORD_CMS_SEKAI_BEST_SEARCH_PLACEHOLDER", 24, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchPlaceholder.rectTransform, 4f, 0f, 4f, 0f);
			searchPlaceholder.color = new Color32(136, 146, 158, 180);
			searchPlaceholder.raycastTarget = false;

			_sekaiBestSearchInput = searchBox.gameObject.AddComponent<TMP_InputField>();
			_sekaiBestSearchInput.textViewport = searchTextArea;
			_sekaiBestSearchInput.textComponent = searchText;
			_sekaiBestSearchInput.placeholder = searchPlaceholder;
			_sekaiBestSearchInput.targetGraphic = searchBox;
			_sekaiBestSearchInput.onValueChanged.AddListener(value => RefreshSekaiBestSongList());

			_sekaiBestRefreshButton = CreateLocalizedButton("RefreshButton", dialog, "WORD_CMS_SEKAI_BEST_REFRESH", RefreshSekaiBestCatalog, 220f, 60f);
			SetAnchor(_sekaiBestRefreshButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -96f), new Vector2(220f, 60f));

			ScrollRect listScroll = CreateScrollRect("SekaiBestSongScroll", dialog, out _sekaiBestListContent);
			SetStretchOffsets(listScroll.GetComponent<RectTransform>(), 32f, 96f, 540f, 178f);

			_sekaiBestEmptyText = CreateLocalizedText("EmptyText", dialog, "WORD_CMS_SEKAI_BEST_LOADING", 24, FontStyles.Normal, TextAlignmentOptions.Center);
			_sekaiBestEmptyText.raycastTarget = false;
			SetStretchOffsets(_sekaiBestEmptyText.rectTransform, 32f, 96f, 540f, 178f);

			RectTransform detail = CreatePanel("SekaiBestDetail", dialog, new Color32(28, 34, 42, 255));
			SetStretchOffsets(detail, 800f, 96f, 32f, 178f);
			VerticalLayoutGroup detailLayout = detail.gameObject.AddComponent<VerticalLayoutGroup>();
			detailLayout.padding = new RectOffset(24, 24, 22, 22);
			detailLayout.spacing = 12f;
			detailLayout.childControlWidth = true;
			detailLayout.childControlHeight = true;
			detailLayout.childForceExpandWidth = true;
			detailLayout.childForceExpandHeight = false;

			_sekaiBestDetailTitle = CreateLocalizedText("SongTitle", detail, "WORD_CMS_SEKAI_BEST_SELECT_SONG", 30, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement detailTitleLayout = _sekaiBestDetailTitle.gameObject.AddComponent<LayoutElement>();
			detailTitleLayout.minHeight = 84f;
			detailTitleLayout.preferredHeight = 84f;
			_sekaiBestDetailTitle.enableWordWrapping = true;
			_sekaiBestDetailTitle.overflowMode = TextOverflowModes.Ellipsis;

			_sekaiBestDetailMeta = CreateText("SongMeta", detail, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			LayoutElement detailMetaLayout = _sekaiBestDetailMeta.gameObject.AddComponent<LayoutElement>();
			detailMetaLayout.minHeight = 118f;
			detailMetaLayout.preferredHeight = 118f;
			_sekaiBestDetailMeta.enableWordWrapping = true;
			_sekaiBestDetailMeta.overflowMode = TextOverflowModes.Ellipsis;

			_sekaiBestDifficultyButton = CreateSekaiBestSelector(detail, "WORD_CMS_FIELD_DIFFICULTY", CycleSekaiBestDifficulty, out _sekaiBestDifficultyLabel);
			_sekaiBestVocalButton = CreateSekaiBestSelector(detail, "WORD_CMS_SEKAI_BEST_VOCAL", CycleSekaiBestVocal, out _sekaiBestVocalLabel);
			_sekaiBestVideoButton = CreateSekaiBestSelector(detail, "WORD_CMS_SEKAI_BEST_VIDEO", ToggleSekaiBestVideo, out _sekaiBestVideoLabel);

			TextMeshProUGUI hint = CreateLocalizedText("Hint", detail, "WORD_CMS_SEKAI_BEST_HINT", 18, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			hint.enableWordWrapping = true;
			hint.overflowMode = TextOverflowModes.Ellipsis;
			hint.color = new Color32(136, 146, 158, 255);
			LayoutElement hintLayout = hint.gameObject.AddComponent<LayoutElement>();
			hintLayout.minHeight = 70f;
			hintLayout.preferredHeight = 70f;

			RectTransform spacer = CreateRect("Spacer", detail);
			LayoutElement spacerLayout = spacer.gameObject.AddComponent<LayoutElement>();
			spacerLayout.minHeight = 1f;
			spacerLayout.flexibleHeight = 1f;

			_sekaiBestStatusText = CreateText("StatusText", dialog, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Left);
			_sekaiBestStatusText.enableWordWrapping = true;
			_sekaiBestStatusText.overflowMode = TextOverflowModes.Ellipsis;
			_sekaiBestStatusText.color = new Color32(160, 172, 184, 255);
			_sekaiBestStatusText.raycastTarget = false;
			SetStretchBottom(_sekaiBestStatusText.rectTransform, 32f, 24f, 420f, 48f);

			_sekaiBestFetchButton = CreateLocalizedButton("FetchButton", dialog, "WORD_CMS_SEKAI_BEST_DOWNLOAD", StartSekaiBestImport, 360f, 60f);
			SetAnchor(_sekaiBestFetchButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 24f), new Vector2(360f, 60f));

			_sekaiBestOverlay.gameObject.SetActive(false);
		}

		private Button CreateSekaiBestSelector(Transform parent, string wordingKey, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI valueLabel)
		{
			RectTransform row = CreateRect(wordingKey + "Row", parent);
			LayoutElement rowLayout = row.gameObject.AddComponent<LayoutElement>();
			rowLayout.minHeight = 58f;
			rowLayout.preferredHeight = 58f;
			HorizontalLayoutGroup rowGroup = row.gameObject.AddComponent<HorizontalLayoutGroup>();
			rowGroup.spacing = 12f;
			rowGroup.childAlignment = TextAnchor.MiddleLeft;
			rowGroup.childControlWidth = true;
			rowGroup.childControlHeight = true;
			rowGroup.childForceExpandWidth = false;
			rowGroup.childForceExpandHeight = false;

			TextMeshProUGUI title = CreateLocalizedText("Label", row, wordingKey, 22, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement titleLayout = title.gameObject.AddComponent<LayoutElement>();
			titleLayout.minWidth = 96f;
			titleLayout.preferredWidth = 96f;
			titleLayout.minHeight = 58f;
			titleLayout.preferredHeight = 58f;

			Button button = CreateButton("Button", row, "—", onClick, 320f, 58f);
			LayoutElement buttonLayout = button.GetComponent<LayoutElement>();
			buttonLayout.minWidth = 0f;
			buttonLayout.flexibleWidth = 1f;
			valueLabel = button.GetComponentInChildren<TextMeshProUGUI>();
			return button;
		}

		private void RefreshSekaiBestCatalog()
		{
			if (_sekaiBestLoading || _sekaiBestImporting)
			{
				return;
			}
			CancellationToken token = _sekaiBestCts?.Token ?? this.GetCancellationTokenOnDestroy();
			LoadSekaiBestCatalogAsync(true, token).Forget();
		}

		private async UniTask LoadSekaiBestCatalogAsync(bool forceReload, CancellationToken token)
		{
			_sekaiBestLoading = true;
			UpdateSekaiBestButtons();
			SetSekaiBestStatus(forceReload ? L("WORD_CMS_SEKAI_BEST_STATUS_REFRESHING") : L("WORD_CMS_SEKAI_BEST_STATUS_LOADING"));
			try
			{
				SekaiBestCatalog catalog = await SekaiBestService.LoadCatalogAsync(forceReload, token);
				if (catalog == null)
				{
					throw new InvalidOperationException(L("WORD_CMS_SEKAI_BEST_STATUS_EMPTY_LIST"));
				}
				_sekaiBestCatalog = catalog;
				RefreshSekaiBestSongList();
				int playableCount = catalog.Musics.Count(x => x != null && (x.isAvailableForMusicScoreMaker || x.secForMusicScoreMaker > 0));
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_COUNT_FORMAT"), playableCount, Math.Min(playableCount, SekaiBestMaxListCount)));
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_LOAD_FAILED_FORMAT"), exception.Message));
				if (_sekaiBestEmptyText != null)
				{
					_sekaiBestEmptyText.text = L("WORD_CMS_SEKAI_BEST_STATUS_LOAD_FAILED");
					_sekaiBestEmptyText.gameObject.SetActive(true);
				}
			}
			finally
			{
				_sekaiBestLoading = false;
				UpdateSekaiBestButtons();
			}
		}

		private void RefreshSekaiBestSongList()
		{
			foreach (SekaiBestRowView row in _sekaiBestRowViews)
			{
				if (row.Root != null)
				{
					row.Root.SetActive(false);
					Destroy(row.Root);
				}
			}
			_sekaiBestRowViews.Clear();

			if (_sekaiBestCatalog == null || _sekaiBestListContent == null)
			{
				if (_sekaiBestEmptyText != null)
				{
					_sekaiBestEmptyText.text = L("WORD_CMS_SEKAI_BEST_LOADING");
					_sekaiBestEmptyText.gameObject.SetActive(true);
				}
				return;
			}

			string query = _sekaiBestSearchInput != null ? (_sekaiBestSearchInput.text ?? string.Empty).Trim() : string.Empty;
			IEnumerable<SekaiBestMusic> source = _sekaiBestCatalog.Musics.Where(x => x != null && (x.isAvailableForMusicScoreMaker || x.secForMusicScoreMaker > 0));
			if (!string.IsNullOrEmpty(query))
			{
				source = source.Where(x => MatchesSekaiBestQuery(x, query));
			}

			List<SekaiBestMusic> items = source.OrderByDescending(x => x.id).Take(SekaiBestMaxListCount).ToList();
			foreach (SekaiBestMusic music in items)
			{
				_sekaiBestRowViews.Add(CreateSekaiBestRow(music));
			}

			if (_sekaiBestEmptyText != null)
			{
				_sekaiBestEmptyText.text = string.IsNullOrEmpty(query) ? L("WORD_CMS_SEKAI_BEST_EMPTY_NO_SONG") : L("WORD_CMS_SEKAI_BEST_EMPTY_NO_MATCH");
				_sekaiBestEmptyText.gameObject.SetActive(items.Count == 0);
			}

			if (_sekaiBestSelectedMusic == null && items.Count > 0)
			{
				SelectSekaiBestMusic(items[0]);
			}
			else
			{
				UpdateSekaiBestRowSelection();
			}
		}

		private static bool MatchesSekaiBestQuery(SekaiBestMusic music, string query)
		{
			if (ContainsSekaiBestText(music.title, query) || ContainsSekaiBestText(music.composer, query) || ContainsSekaiBestText(music.lyricist, query))
			{
				return true;
			}
			return music.id.ToString(CultureInfo.InvariantCulture).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static bool ContainsSekaiBestText(string value, string query)
		{
			return !string.IsNullOrEmpty(value) && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private SekaiBestRowView CreateSekaiBestRow(SekaiBestMusic music)
		{
			GameObject root = new GameObject("SongCell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(_sekaiBestListContent, false);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredHeight = 92f;
			layout.minHeight = 92f;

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
			button.onClick.AddListener(() => SelectSekaiBestMusic(music));

			TextMeshProUGUI title = CreateText("Title", root.transform, music.title, 24, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 18f, 10f, 18f, 36f);

			string composer = string.IsNullOrWhiteSpace(music.composer) ? L("WORD_CMS_SEKAI_BEST_UNKNOWN_COMPOSER") : music.composer;
			TextMeshProUGUI meta = CreateText("Meta", root.transform, "#" + music.id.ToString(CultureInfo.InvariantCulture) + "  ·  " + composer + "  ·  " + FormatSekaiBestSeconds(music.secForMusicScoreMaker), 18, FontStyles.Normal, TextAlignmentOptions.Left);
			meta.color = new Color32(160, 172, 184, 255);
			SetStretchTop(meta.rectTransform, 18f, 48f, 18f, 30f);
			return new SekaiBestRowView(root, image, music);
		}

		private void UpdateSekaiBestRowSelection()
		{
			foreach (SekaiBestRowView row in _sekaiBestRowViews)
			{
				if (row.Background != null)
				{
					row.Background.color = row.Music == _sekaiBestSelectedMusic ? new Color32(52, 91, 112, 255) : new Color32(39, 46, 55, 255);
				}
			}
		}

		private void SelectSekaiBestMusic(SekaiBestMusic music)
		{
			_sekaiBestSelectedMusic = music;
			UpdateSekaiBestRowSelection();
			if (music == null || _sekaiBestCatalog == null)
			{
				_sekaiBestDifficulties = Array.Empty<SekaiBestDifficulty>();
				_sekaiBestVocals = Array.Empty<SekaiBestVocal>();
				_sekaiBestDifficultyIndex = 0;
				_sekaiBestVocalIndex = 0;
				_sekaiBestHasVideo = false;
				_sekaiBestIncludeVideo = false;
				UpdateSekaiBestDetail();
				UpdateSekaiBestButtons();
				return;
			}

			_sekaiBestDifficulties = _sekaiBestCatalog.Difficulties
				.Where(x => x != null && x.musicId == music.id)
				.OrderBy(x => GetSekaiBestDifficultyOrder(x.musicDifficulty))
				.ToArray();
			_sekaiBestDifficultyIndex = Math.Max(0, _sekaiBestDifficulties.Count - 1);
			for (int i = 0; i < _sekaiBestDifficulties.Count; i++)
			{
				if (string.Equals(_sekaiBestDifficulties[i].musicDifficulty, "master", StringComparison.OrdinalIgnoreCase))
				{
					_sekaiBestDifficultyIndex = i;
					break;
				}
			}

			_sekaiBestVocals = _sekaiBestCatalog.Vocals
				.Where(x => x != null && x.musicId == music.id && !string.IsNullOrEmpty(x.assetbundleName))
				.OrderBy(x => GetSekaiBestVocalOrder(x.musicVocalType))
				.ToArray();
			_sekaiBestVocalIndex = 0;
			_sekaiBestHasVideo = false;
			_sekaiBestIncludeVideo = true;
			BeginSekaiBestVideoCheck();
			UpdateSekaiBestDetail();
			UpdateSekaiBestButtons();
		}

		private static int GetSekaiBestDifficultyOrder(string difficulty)
		{
			switch ((difficulty ?? string.Empty).ToLowerInvariant())
			{
				case "easy":
					return 0;
				case "normal":
					return 1;
				case "hard":
					return 2;
				case "expert":
					return 3;
				case "master":
					return 4;
				case "append":
					return 5;
				default:
					return 6;
			}
		}

		private static int GetSekaiBestVocalOrder(string vocalType)
		{
			switch ((vocalType ?? string.Empty).ToLowerInvariant())
			{
				case "original_song":
					return 0;
				case "sekai":
					return 1;
				case "virtual_singer":
					return 2;
				case "another_vocal":
					return 3;
				default:
					return 4;
			}
		}

		private void UpdateSekaiBestDetail()
		{
			if (_sekaiBestDetailTitle == null)
			{
				return;
			}

			if (_sekaiBestSelectedMusic == null)
			{
				_sekaiBestDetailTitle.text = L("WORD_CMS_SEKAI_BEST_SELECT_SONG");
				_sekaiBestDetailMeta.text = L("WORD_CMS_SEKAI_BEST_DETAIL_EMPTY");
				if (_sekaiBestDifficultyLabel != null)
				{
					_sekaiBestDifficultyLabel.text = "—";
				}
				if (_sekaiBestVocalLabel != null)
				{
					_sekaiBestVocalLabel.text = "—";
				}
				SetSekaiBestVideoText("—");
				return;
			}

			SekaiBestMusic music = _sekaiBestSelectedMusic;
			_sekaiBestDetailTitle.text = music.title;
			_sekaiBestDetailMeta.text = string.Format(L("WORD_CMS_SEKAI_BEST_DETAIL_META_FORMAT"), music.id, DisplaySekaiBestText(music.composer), DisplaySekaiBestText(music.lyricist), FormatSekaiBestSeconds(music.secForMusicScoreMaker), _sekaiBestVocals.Count);
			RefreshSekaiBestDifficultyLabel();
			RefreshSekaiBestVocalLabel();
		}

		private static string DisplaySekaiBestText(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? "—" : value;
		}

		private static string FormatSekaiBestSeconds(int seconds)
		{
			if (seconds <= 0)
			{
				return "--:--";
			}
			return (seconds / 60).ToString(CultureInfo.InvariantCulture) + ":" + (seconds % 60).ToString("D2", CultureInfo.InvariantCulture);
		}

		private SekaiBestDifficulty GetSekaiBestDifficulty()
		{
			if (_sekaiBestDifficultyIndex < 0 || _sekaiBestDifficultyIndex >= _sekaiBestDifficulties.Count)
			{
				return null;
			}
			return _sekaiBestDifficulties[_sekaiBestDifficultyIndex];
		}

		private SekaiBestVocal GetSekaiBestVocal()
		{
			if (_sekaiBestVocalIndex < 0 || _sekaiBestVocalIndex >= _sekaiBestVocals.Count)
			{
				return null;
			}
			return _sekaiBestVocals[_sekaiBestVocalIndex];
		}

		private void RefreshSekaiBestDifficultyLabel()
		{
			if (_sekaiBestDifficultyLabel == null)
			{
				return;
			}
			SekaiBestDifficulty difficulty = GetSekaiBestDifficulty();
			_sekaiBestDifficultyLabel.text = difficulty == null ? "—" : (difficulty.musicDifficulty ?? "master").ToUpperInvariant() + "  Lv." + difficulty.playLevel.ToString(CultureInfo.InvariantCulture);
		}

		private void RefreshSekaiBestVocalLabel()
		{
			if (_sekaiBestVocalLabel == null)
			{
				return;
			}
			SekaiBestVocal vocal = GetSekaiBestVocal();
			if (vocal == null)
			{
				_sekaiBestVocalLabel.text = "—";
				return;
			}
			_sekaiBestVocalLabel.text = string.IsNullOrWhiteSpace(vocal.caption) ? vocal.musicVocalType : vocal.musicVocalType + "  ·  " + vocal.caption;
		}

		private void SetSekaiBestVideoText(string text)
		{
			if (_sekaiBestVideoLabel != null)
			{
				_sekaiBestVideoLabel.text = string.Format("{0}: {1}", L("WORD_CMS_SEKAI_BEST_VIDEO"), text);
			}
		}

		private void CycleSekaiBestDifficulty()
		{
			if (_sekaiBestDifficulties.Count == 0)
			{
				return;
			}
			_sekaiBestDifficultyIndex = (_sekaiBestDifficultyIndex + 1) % _sekaiBestDifficulties.Count;
			RefreshSekaiBestDifficultyLabel();
		}

		private void CycleSekaiBestVocal()
		{
			if (_sekaiBestVocals.Count == 0)
			{
				return;
			}
			_sekaiBestVocalIndex = (_sekaiBestVocalIndex + 1) % _sekaiBestVocals.Count;
			RefreshSekaiBestVocalLabel();
			BeginSekaiBestVideoCheck();
		}

		private void ToggleSekaiBestVideo()
		{
			if (!_sekaiBestHasVideo)
			{
				return;
			}
			_sekaiBestIncludeVideo = !_sekaiBestIncludeVideo;
			SetSekaiBestVideoText(_sekaiBestIncludeVideo ? L("WORD_CMS_SEKAI_BEST_VIDEO_INCLUDED") : L("WORD_CMS_SEKAI_BEST_VIDEO_EXCLUDED"));
		}

		private void BeginSekaiBestVideoCheck()
		{
			int generation = ++_sekaiBestVideoCheckGeneration;
			SekaiBestMusic music = _sekaiBestSelectedMusic;
			SekaiBestVocal vocal = GetSekaiBestVocal();
			if (music == null || vocal == null)
			{
				_sekaiBestHasVideo = false;
				SetSekaiBestVideoText("—");
				UpdateSekaiBestButtons();
				return;
			}

			_sekaiBestHasVideo = false;
			SetSekaiBestVideoText(L("WORD_CMS_SEKAI_BEST_VIDEO_CHECKING"));
			CheckSekaiBestVideoAsync(generation, music.id, vocal.id).Forget();
		}

		private async UniTask CheckSekaiBestVideoAsync(int generation, int musicId, int vocalId)
		{
			try
			{
				CancellationToken token = _sekaiBestCts?.Token ?? this.GetCancellationTokenOnDestroy();
				string url = await SekaiBestService.FindVideoUrlAsync(_sekaiBestCatalog, musicId, vocalId, token);
				if (generation != _sekaiBestVideoCheckGeneration)
				{
					return;
				}
				_sekaiBestHasVideo = !string.IsNullOrEmpty(url);
				SetSekaiBestVideoText(_sekaiBestHasVideo ? (_sekaiBestIncludeVideo ? L("WORD_CMS_SEKAI_BEST_VIDEO_INCLUDED") : L("WORD_CMS_SEKAI_BEST_VIDEO_EXCLUDED")) : L("WORD_CMS_SEKAI_BEST_VIDEO_NONE"));
				UpdateSekaiBestButtons();
			}
			catch (OperationCanceledException)
			{
			}
			catch
			{
				if (generation == _sekaiBestVideoCheckGeneration)
				{
					_sekaiBestHasVideo = false;
					SetSekaiBestVideoText(L("WORD_CMS_SEKAI_BEST_VIDEO_UNKNOWN"));
					UpdateSekaiBestButtons();
				}
			}
		}

		private void UpdateSekaiBestButtons()
		{
			bool hasSelection = _sekaiBestSelectedMusic != null;
			bool busy = _sekaiBestLoading || _sekaiBestImporting;
			if (_sekaiBestFetchButton != null)
			{
				_sekaiBestFetchButton.interactable = hasSelection && !busy && _sekaiBestDifficulties.Count > 0 && _sekaiBestVocals.Count > 0;
			}
			if (_sekaiBestDifficultyButton != null)
			{
				_sekaiBestDifficultyButton.interactable = hasSelection && !busy && _sekaiBestDifficulties.Count > 1;
			}
			if (_sekaiBestVocalButton != null)
			{
				_sekaiBestVocalButton.interactable = hasSelection && !busy && _sekaiBestVocals.Count > 1;
			}
			if (_sekaiBestVideoButton != null)
			{
				_sekaiBestVideoButton.interactable = hasSelection && !busy && _sekaiBestHasVideo;
			}
			if (_sekaiBestRefreshButton != null)
			{
				_sekaiBestRefreshButton.interactable = !busy;
			}
			if (_sekaiBestSearchInput != null)
			{
				_sekaiBestSearchInput.interactable = !_sekaiBestImporting;
			}
		}

		private void SetSekaiBestStatus(string message)
		{
			if (_sekaiBestStatusText != null)
			{
				_sekaiBestStatusText.text = message ?? string.Empty;
			}
		}

		private void StartSekaiBestImport()
		{
			if (_sekaiBestImporting)
			{
				return;
			}
			if (_sekaiBestSelectedMusic == null)
			{
				SetSekaiBestStatus(L("WORD_CMS_SEKAI_BEST_STATUS_SELECT_SONG_FIRST"));
				return;
			}
			if (GetSekaiBestDifficulty() == null)
			{
				SetSekaiBestStatus(L("WORD_CMS_SEKAI_BEST_STATUS_NO_DIFFICULTY"));
				return;
			}
			if (GetSekaiBestVocal() == null)
			{
				SetSekaiBestStatus(L("WORD_CMS_SEKAI_BEST_STATUS_NO_VOCAL"));
				return;
			}
			ImportSekaiBestAsync().Forget();
		}

		private async UniTask ImportSekaiBestAsync()
		{
			SekaiBestMusic music = _sekaiBestSelectedMusic;
			SekaiBestDifficulty difficulty = GetSekaiBestDifficulty();
			SekaiBestVocal vocal = GetSekaiBestVocal();
			bool includeVideo = _sekaiBestHasVideo && _sekaiBestIncludeVideo;
			_sekaiBestImporting = true;
			UpdateSekaiBestButtons();
			try
			{
				CancellationToken token = _sekaiBestCts?.Token ?? this.GetCancellationTokenOnDestroy();
				CustomMusicScoreEntry entry = await SekaiBestService.ImportFromSekaiBestAsync(music, difficulty, vocal, includeVideo, SetSekaiBestStatus, token);
				CloseSekaiBestDialog();
				_selected = new CustomMusicScoreManagerItem(entry, DateTime.Now, File.Exists(entry.ManifestPath), File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(string.Format(L("WORD_CMS_STATUS_SEKAI_BEST_FETCHED_FORMAT"), music.title));
			}
			catch (OperationCanceledException)
			{
				SetSekaiBestStatus(L("WORD_CMS_STATUS_CANCELLED"));
			}
			catch (Exception exception)
			{
				SetSekaiBestStatus(string.Format(L("WORD_CMS_STATUS_FETCH_FAILED_FORMAT"), exception.Message));
			}
			finally
			{
				_sekaiBestImporting = false;
				UpdateSekaiBestButtons();
			}
		}

		private static TMP_InputField CreateInputField(Transform parent, string label, string placeholder, string wordingKey)
		{
			Button actionButton;
			return CreateInputField(parent, label, placeholder, null, out actionButton, wordingKey);
		}

		private Button CreateDifficultySelector(Transform parent)
		{
			GameObject root = new GameObject("DifficultyInput", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.AddComponent<LayoutElement>();
			layoutElement.preferredHeight = 116f;
			layoutElement.minHeight = 116f;

			VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
			vertical.spacing = 12f;
			vertical.childControlWidth = true;
			vertical.childControlHeight = false;

			TextMeshProUGUI labelText = CreateLocalizedText("Label", root.transform, "WORD_CMS_FIELD_DIFFICULTY", 23, FontStyles.Bold, TextAlignmentOptions.Left);
			labelText.rectTransform.sizeDelta = new Vector2(0f, 30f);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(Button));
			fieldObject.transform.SetParent(root.transform, false);
			_difficultyFieldRect = fieldObject.GetComponent<RectTransform>();
			_difficultyFieldRect.sizeDelta = new Vector2(0f, 70f);
			Image fieldImage = fieldObject.GetComponent<Image>();
			fieldImage.color = new Color32(22, 26, 32, 255);

			Button button = fieldObject.GetComponent<Button>();
			button.targetGraphic = fieldImage;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(CycleDifficulty);

			_difficultyLabel = CreateText("Label", _difficultyFieldRect, string.Empty, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			_difficultyLabel.raycastTarget = false;
			SetStretchOffsets(_difficultyLabel.rectTransform, 18f, 0f, 124f, 0f);

			TextMeshProUGUI hint = CreateLocalizedText("Hint", _difficultyFieldRect, "WORD_CMS_CHANGE", 19, FontStyles.Bold, TextAlignmentOptions.Center);
			hint.raycastTarget = false;
			SetAnchor(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(104f, 0f));
			SetDifficultyDropdownValue("master");
			return button;
		}

		private void CycleDifficulty()
		{
			_difficultyIndex = (_difficultyIndex + 1) % DifficultyTypes.Length;
			SetDifficultyDropdownValue(DifficultyTypes[_difficultyIndex]);
		}

		private static TMP_InputField CreateInputField(
			Transform parent,
			string label,
			string placeholder,
			UnityEngine.Events.UnityAction onClick,
			out Button actionButton,
			string wordingKey)
		{
			actionButton = null;
			GameObject root = new GameObject(label + "Input", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.AddComponent<LayoutElement>();
			layoutElement.preferredHeight = 116f;
			layoutElement.minHeight = 116f;
			VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
			vertical.spacing = 12f;
			vertical.childControlWidth = true;
			vertical.childControlHeight = false;

			TextMeshProUGUI labelText = string.IsNullOrEmpty(wordingKey)
				? CreateText("Label", root.transform, label, 23, FontStyles.Bold, TextAlignmentOptions.Left)
				: CreateLocalizedText("Label", root.transform, wordingKey, 23, FontStyles.Bold, TextAlignmentOptions.Left);
			labelText.rectTransform.sizeDelta = new Vector2(0f, 30f);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
			fieldObject.transform.SetParent(root.transform, false);
			RectTransform fieldRect = fieldObject.GetComponent<RectTransform>();
			fieldRect.sizeDelta = new Vector2(0f, 70f);
			fieldObject.GetComponent<Image>().color = new Color32(22, 26, 32, 255);

			RectTransform textArea = CreateRect("Text Area", fieldRect);
			textArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(textArea, 14f, 7f, onClick == null ? 14f : 126f, 7f);

			TextMeshProUGUI text = CreateText("Text", textArea, string.Empty, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(text.rectTransform, 4f, 0f, 4f, 0f);
			text.raycastTarget = false;

			TextMeshProUGUI placeholderText = CreateText("Placeholder", textArea, placeholder, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(placeholderText.rectTransform, 4f, 0f, 4f, 0f);
			placeholderText.color = new Color32(136, 146, 158, 180);
			placeholderText.raycastTarget = false;

			if (onClick != null)
			{
				GameObject actionObject = new GameObject("SelectButton", typeof(RectTransform), typeof(Image), typeof(Button));
				actionObject.transform.SetParent(fieldRect, false);
				RectTransform actionRect = actionObject.GetComponent<RectTransform>();
				SetAnchor(actionRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-7f, 0f), new Vector2(110f, -14f));

				Image actionImage = actionObject.GetComponent<Image>();
				actionImage.color = new Color32(62, 78, 92, 255);
				actionButton = actionObject.GetComponent<Button>();
				actionButton.targetGraphic = actionImage;
				actionButton.transition = Selectable.Transition.ColorTint;
				ColorBlock colors = actionButton.colors;
				colors.normalColor = Color.white;
				colors.highlightedColor = new Color32(220, 238, 255, 255);
				colors.pressedColor = new Color32(180, 213, 242, 255);
				colors.disabledColor = new Color32(120, 126, 132, 120);
				actionButton.colors = colors;
				actionButton.onClick.AddListener(onClick);

				TextMeshProUGUI actionLabel = CreateLocalizedText("Label", actionRect, "WORD_CMS_IMPORT_FILE", 20, FontStyles.Bold, TextAlignmentOptions.Center);
				actionLabel.enableWordWrapping = false;
				actionLabel.overflowMode = TextOverflowModes.Ellipsis;
				Stretch(actionLabel.rectTransform);
			}

			TMP_InputField input = fieldObject.GetComponent<TMP_InputField>();
			input.textViewport = textArea;
			input.textComponent = text;
			input.placeholder = placeholderText;
			input.targetGraphic = fieldObject.GetComponent<Image>();
			return input;
		}

		private static Button CreateFormButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
		{
			GameObject root = new GameObject(name + "Cell", typeof(RectTransform), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.GetComponent<LayoutElement>();
			layoutElement.preferredHeight = 86f;
			layoutElement.minHeight = 86f;

			GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
			buttonObject.transform.SetParent(root.transform, false);
			RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
			SetStretchOffsets(buttonRect, 0f, 10f, 0f, 10f);

			Image image = buttonObject.GetComponent<Image>();
			image.color = new Color32(54, 67, 80, 255);
			Button button = buttonObject.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(onClick);

			TextMeshProUGUI text = CreateText("Label", buttonRect, label, 20, FontStyles.Bold, TextAlignmentOptions.Center);
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			Stretch(text.rectTransform);
			return button;
		}

		private static Button CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float width, float height, Color32? color = null)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			RectTransform rect = root.GetComponent<RectTransform>();
			rect.sizeDelta = new Vector2(width, height);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredWidth = width;
			layout.preferredHeight = height;

			Image image = root.GetComponent<Image>();
			image.color = color ?? new Color32(54, 67, 80, 255);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(onClick);

			TextMeshProUGUI text = CreateText("Label", rect, label, 20, FontStyles.Bold, TextAlignmentOptions.Center);
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			Stretch(text.rectTransform);
			return button;
		}

		private static ScrollRect CreateHorizontalScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();
			scrollRect.horizontal = true;
			scrollRect.vertical = false;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;

			RectTransform viewport = CreateRect("Viewport", root.transform);
			viewport.gameObject.AddComponent<RectMask2D>();
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 0f);
			content.anchorMax = new Vector2(0f, 1f);
			content.pivot = new Vector2(0f, 0.5f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = Vector2.zero;

			HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
			layout.spacing = 12f;
			layout.padding = new RectOffset(0, 0, 7, 7);
			layout.childControlWidth = false;
			layout.childControlHeight = false;
			layout.childAlignment = TextAnchor.MiddleLeft;

			ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			scrollRect.viewport = viewport;
			scrollRect.content = content;
			return scrollRect;
		}

		private static ScrollRect CreateScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();

			Image viewportImage = CreateImage("Viewport", root.transform, new Color32(20, 24, 30, 255));
			Mask mask = viewportImage.gameObject.AddComponent<Mask>();
			mask.showMaskGraphic = false;
			RectTransform viewport = viewportImage.rectTransform;
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = Vector2.zero;
			VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
			layout.spacing = 12f;
			layout.padding = new RectOffset(10, 10, 10, 10);
			layout.childControlWidth = true;
			layout.childControlHeight = false;
			ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			scrollRect.viewport = viewport;
			scrollRect.content = content;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			return scrollRect;
		}

		private static ScrollRect CreateMaskedScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			root.GetComponent<Image>().color = new Color32(24, 29, 36, 255);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();

			RectTransform viewport = CreateRect("Viewport", root.transform);
			viewport.gameObject.AddComponent<RectMask2D>();
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = new Vector2(0f, 430f);

			scrollRect.viewport = viewport;
			scrollRect.content = content;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			return scrollRect;
		}

		private static RectTransform CreatePanel(string name, Transform parent, Color32 color)
		{
			Image image = CreateImage(name, parent, color);
			return image.rectTransform;
		}

		private static Image CreateImage(string name, Transform parent, Color32 color)
		{
			GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
			go.transform.SetParent(parent, false);
			Image image = go.GetComponent<Image>();
			image.color = color;
			return image;
		}

		private static string L(string key)
		{
			return WordingManager.Get(key);
		}

		private static TextMeshProUGUI CreateLocalizedText(string name, Transform parent, string key, float fontSize, FontStyles style, TextAlignmentOptions alignment)
		{
			TextMeshProUGUI text = CreateText(name, parent, L(key), fontSize, style, alignment);
			text.gameObject.AddComponent<LocalizedTMPText>().SetKey(key);
			return text;
		}

		private static Button CreateLocalizedButton(string name, Transform parent, string key, UnityEngine.Events.UnityAction onClick, float width, float height, Color32? color = null)
		{
			Button button = CreateButton(name, parent, L(key), onClick, width, height, color);
			TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
			if (label != null)
			{
				label.gameObject.AddComponent<LocalizedTMPText>().SetKey(key);
			}
			return button;
		}

		private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, FontStyles style, TextAlignmentOptions alignment)
		{
			GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
			go.transform.SetParent(parent, false);
			TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
			TMP_FontAsset fontAsset = GetOriginalFontAsset(style);
			if (fontAsset != null)
			{
				tmp.font = fontAsset;
			}
			tmp.text = text;
			tmp.fontSize = fontSize;
			tmp.fontStyle = style;
			tmp.alignment = alignment;
			tmp.color = new Color32(238, 243, 247, 255);
			tmp.enableWordWrapping = false;
			tmp.overflowMode = TextOverflowModes.Ellipsis;
			return tmp;
		}

		private static TMP_FontAsset GetOriginalFontAsset(FontStyles style)
		{
			SetupOriginalFontAssets();
			return (style & FontStyles.Bold) != 0 ? _baseFontEB : _baseFontDB;
		}

		private static void SetupOriginalFontAssets()
		{
			if (_fontAssetSetup)
			{
				return;
			}

			_baseFontEB = Resources.Load<TMP_FontAsset>(BaseFontEbPath);
			_baseFontDB = Resources.Load<TMP_FontAsset>(BaseFontDbPath);
			TMP_FontAsset dynamicFontEB = Resources.Load<TMP_FontAsset>(DynamicFontEbPath);
			TMP_FontAsset dynamicFontDB = Resources.Load<TMP_FontAsset>(DynamicFontDbPath);
			AddFallbackFontAsset(_baseFontEB, dynamicFontEB);
			AddFallbackFontAsset(_baseFontDB, dynamicFontDB);
			_fontAssetSetup = true;
		}

		private static void AddFallbackFontAsset(TMP_FontAsset fontAsset, TMP_FontAsset fallbackFontAsset)
		{
			if (fontAsset == null || fallbackFontAsset == null)
			{
				return;
			}

			if (fontAsset.fallbackFontAssetTable == null)
			{
				fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
			}

			if (!fontAsset.fallbackFontAssetTable.Contains(fallbackFontAsset))
			{
				fontAsset.fallbackFontAssetTable.Add(fallbackFontAsset);
			}
		}

		private static RectTransform CreateRect(string name, Transform parent)
		{
			GameObject go = new GameObject(name, typeof(RectTransform));
			go.transform.SetParent(parent, false);
			return go.GetComponent<RectTransform>();
		}

		private static void Stretch(RectTransform rect)
		{
			SetAnchor(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		}

		private static void SetStretchOffsets(RectTransform rect, float left, float bottom, float right, float top)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, -top);
		}

		private static void SetStretchTop(RectTransform rect, float left, float top, float right, float height)
		{
			rect.anchorMin = new Vector2(0f, 1f);
			rect.anchorMax = new Vector2(1f, 1f);
			rect.pivot = new Vector2(0.5f, 1f);
			rect.offsetMin = new Vector2(left, -top - height);
			rect.offsetMax = new Vector2(-right, -top);
		}

		private static void SetStretchBottom(RectTransform rect, float left, float bottom, float right, float height)
		{
			rect.anchorMin = new Vector2(0f, 0f);
			rect.anchorMax = new Vector2(1f, 0f);
			rect.pivot = new Vector2(0.5f, 0f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, bottom + height);
		}

		private static void SetAnchor(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
		{
			rect.anchorMin = anchorMin;
			rect.anchorMax = anchorMax;
			rect.pivot = pivot;
			rect.anchoredPosition = anchoredPosition;
			rect.sizeDelta = sizeDelta;
		}

		private sealed class SekaiBestRowView
		{
			public GameObject Root { get; }

			public Image Background { get; }

			public SekaiBestMusic Music { get; }

			public SekaiBestRowView(GameObject root, Image background, SekaiBestMusic music)
			{
				Root = root;
				Background = background;
				Music = music;
			}
		}

		private sealed class SettingsTabView
		{
			public Button Button { get; }

			public Image Background { get; }

			public Image Underline { get; }

			public TextMeshProUGUI Label { get; }

			public RectTransform Page { get; set; }

			public SettingsTabView(Button button, Image background, Image underline, TextMeshProUGUI label)
			{
				Button = button;
				Background = background;
				Underline = underline;
				Label = label;
			}
		}

		private sealed class RowView
		{
			public GameObject Root { get; }

			public Image Background { get; }

			public CustomMusicScoreManagerItem Item { get; }

			public RowView(GameObject root, Image background, CustomMusicScoreManagerItem item)
			{
				Root = root;
				Background = background;
				Item = item;
			}
		}
	}
}
