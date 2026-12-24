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

		private const float ManifestFieldMinWidth = 240f;

		private const float ManifestFieldSpacingX = 18f;

		private const float ManifestFieldSpacingY = 14f;

		private const float ManifestFieldLeftPadding = 0f;

		private const float ManifestFieldRightScrollPadding = 14f;

		private const float ManifestFieldHeight = 92f;

		private const float ManifestFieldControlHeight = 48f;

		private const float ManifestWarningHeight = 96f;

		private const float ListPanelWidth = 610f;

		private const float PanelGap = 28f;

		private const float TopBarHeight = 74f;

		private const float DetailHeaderHeight = 176f;

		private const float DetailBottomBarHeight = 86f;

		private const float DifficultyCardHeight = 84f;

		private const float DifficultyCardDefaultWidth = 112f;

		private const float DifficultyCardSpacing = 10f;

		private const float SecondaryActionHeight = 44f;

		private const int ButtonCornerRadius = 5;

		private const int SekaiBestMaxListCount = 120;

		private const int NoteSkinTypeCount = 2;

		private const int NoteSeTypeCount = 2;

		private const int NoteEffectTypeCount = 2;

		private const float MinVisualAlphaPercent = 10f;

		private const float MaxVisualAlphaPercent = 100f;

		private const int MinTeamPower = 1;

		private const int MaxTeamPower = 999999;

		private const float GuideDialogWidth = 1180f;

		private const float GuideDialogHeight = 840f;

		private const float SettingsDialogWidth = 1440f;

		private const float SettingsDialogHeight = 860f;

		private const float SettingsSidebarWidth = 256f;

		private const float SettingsContentLeft = 288f;

		private const float SettingsContentRight = 26f;

		private const float SettingsContentTop = 22f;

		private const float SettingsContentBottom = 22f;

		private const float SettingsColumnGap = 40f;

		private const float SettingsColumnWidth = 543f;

		private static readonly Color32 BgLavender = new Color32(13, 20, 44, 255);

		private static readonly Color32 CardSurface = new Color32(16, 21, 40, 238);

		private static readonly Color32 DialogSurface = new Color32(16, 21, 40, 246);

		private static readonly Color32 ClearButtonFill = new Color32(255, 255, 255, 51);

		private static readonly Color32 ClearButtonSelectedFill = new Color32(255, 255, 255, 90);

		private static readonly Color32 ClearButtonText = new Color32(255, 255, 255, 250);

		private static readonly Color32 ClearButtonTextMuted = new Color32(232, 239, 255, 218);

		private static readonly Color32 HeaderColor = new Color32(24, 38, 82, 255);

		private static readonly Color32 OverlayDimColor = new Color32(5, 9, 24, 182);

		private static readonly Color32 InkDark = new Color32(244, 247, 255, 255);

		private static readonly Color32 InkMuted = new Color32(191, 204, 233, 255);

		private static readonly Color32 InkSoft = new Color32(148, 164, 204, 255);

		private static readonly Color32 Slate = new Color32(56, 73, 148, 235);

		private static readonly Color32 SlateLight = new Color32(211, 221, 245, 255);

		private static readonly Color32 AccentCyan = new Color32(76, 205, 240, 255);

		private static readonly Color32 AccentCyanDark = new Color32(132, 226, 255, 255);

		private static readonly Color32 AccentCyanSoft = new Color32(23, 58, 92, 255);

		private static readonly Color32 InputBackground = new Color32(8, 13, 28, 235);

		private static readonly Color32 OutlineColor = new Color32(255, 255, 255, 140);

		private static readonly Color32 DividerColor = new Color32(255, 255, 255, 58);

		private static readonly Color32 RowSelectedColor = new Color32(38, 62, 110, 255);

		private static readonly Color32 DangerColor = new Color32(255, 120, 146, 255);

		private static readonly Color32 SuccessColor = new Color32(78, 220, 178, 255);

		private static readonly Color32 WarningColor = new Color32(255, 184, 96, 255);

		private static readonly Color32 WarningSurfaceColor = new Color32(88, 54, 16, 198);

		private static readonly Color32 WarningOutlineColor = new Color32(255, 198, 124, 232);

		private static readonly Color32 WarningTextColor = new Color32(255, 229, 188, 255);

		private static readonly Color32 JacketFallbackColor = new Color32(44, 62, 116, 255);

		private static readonly Color32 SettingsTabActiveColor = new Color32(255, 255, 255, 36);

		private static readonly Color32 SettingsTabInactiveColor = new Color32(255, 255, 255, 12);

		private static readonly Color32 SettingsTabActiveTextColor = new Color32(255, 255, 255, 255);

		private static readonly Color32 SettingsTabInactiveTextColor = new Color32(191, 204, 233, 255);

		private static readonly Color32 SettingsAccentColor = new Color32(76, 205, 240, 255);

		private static readonly Color32 SettingsRowDividerColor = new Color32(255, 255, 255, 44);

		private static readonly Color32 SettingsNavSelectedFill = new Color32(255, 255, 255, 90);

		private static readonly Color32 SettingsNavSelectedOutline = new Color32(255, 255, 255, 110);

		private static readonly Color32 SettingsNavText = new Color32(192, 205, 235, 255);

		private static readonly Color32 SettingsPillOutline = new Color32(255, 255, 255, 170);

		private static readonly Color32 SettingsTrough = new Color32(8, 13, 28, 255);

		private static readonly Color32 SettingsHairline = new Color32(255, 255, 255, 140);

		private static readonly Color32 SettingsValueChip = new Color32(8, 13, 28, 255);

		private static readonly Color32 SettingsMutedText = new Color32(174, 189, 222, 255);

		private static readonly Color32 SettingsPreviewBg = new Color32(7, 11, 24, 255);

		private static readonly Color32 SettingsSwitchOff = new Color32(105, 126, 170, 190);

		private static readonly Color32[] DifficultyColors =
		{
			new Color32(17, 221, 119, 255),
			new Color32(51, 204, 255, 255),
			new Color32(255, 204, 0, 255),
			new Color32(255, 68, 119, 255),
			new Color32(204, 51, 255, 255),
			new Color32(255, 124, 218, 255)
		};

		private static readonly Color32 AppendGradientStart = new Color32(172, 147, 255, 255);

		private static readonly Color32 AppendGradientEnd = new Color32(255, 124, 218, 255);

		private static readonly Dictionary<string, Sprite> RoundedSpriteCache = new Dictionary<string, Sprite>();

		private static readonly Dictionary<int, Sprite> AppendGradientSpriteCache = new Dictionary<int, Sprite>();

		private static Sprite _circleSprite;

		private static Sprite _backdropPhotoSprite;

		private static readonly (string TitleKey, string BodyKey)[] GuideSectionKeys =
		{
			("WORD_CMS_GUIDE_CREATE_TITLE", "WORD_CMS_GUIDE_CREATE_BODY"),
			("WORD_CMS_GUIDE_IMPORT_TITLE", "WORD_CMS_GUIDE_IMPORT_BODY"),
			("WORD_CMS_GUIDE_SEKAI_BEST_TITLE", "WORD_CMS_GUIDE_SEKAI_BEST_BODY"),
			("WORD_CMS_GUIDE_EDIT_TITLE", "WORD_CMS_GUIDE_EDIT_BODY"),
			("WORD_CMS_GUIDE_DATA_TITLE", "WORD_CMS_GUIDE_DATA_BODY")
		};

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
		private ScrollRect _manifestFormScroll;
		private RectTransform _manifestFieldGrid;
		private GridLayoutGroup _manifestFieldLayout;
		private RectTransform _manifestWarningPanel;
		private TextMeshProUGUI _emptyText;
		private TextMeshProUGUI _listCountText;
		private TextMeshProUGUI _statusText;
		private RectTransform _detailPanel;
		private RectTransform _detailBody;
		private RectTransform _detailLeftColumn;
		private RectTransform _detailRightColumn;
		private TextMeshProUGUI _detailTitle;
		private TextMeshProUGUI _detailSubtitle;
		private TextMeshProUGUI _detailMeta;
		private TextMeshProUGUI _detailBadgeText;
		private TextMeshProUGUI _detailStatus;
		private Image _detailStatusChip;
		private GridLayoutGroup _difficultyGridLayout;
		private GridLayoutGroup _secondaryActionsLayout;
		private TextMeshProUGUI _difficultySummaryText;
		private TextMeshProUGUI _jacketNoteText;
		private readonly List<Button> _difficultyButtons = new List<Button>();
		private readonly List<Image> _difficultyCardFills = new List<Image>();
		private readonly List<Image> _difficultyCardOutlines = new List<Image>();
		private readonly List<TextMeshProUGUI> _difficultyCardNames = new List<TextMeshProUGUI>();
		private readonly List<TextMeshProUGUI> _difficultyCardLevels = new List<TextMeshProUGUI>();
		private CustomMusicScorePlayHistoryRecord _bestRecord;
		private float _lastDetailLeftWidth = -1f;
		private RectTransform _bestResultPanel;
		private TextMeshProUGUI _bestResultLeftText;
		private TextMeshProUGUI _bestResultRightText;
		private Image _jacketImage;
		private Button _editButton;
		private Button _playButton;
		private Button _autoButton;
		private Button _duplicateButton;
		private Button _deleteButton;
		private Button _exportButton;
		private Button _exportSusButton;
		private Button _saveManifestButton;
		private Button _audioSelectButton;
		private Button _jacketSelectButton;
		private Button _scoreSelectButton;
		private Button _videoSelectButton;
		private RectTransform _settingsOverlay;
		private ScrollRect _settingsScroll;
		private RectTransform _guideOverlay;
		private ScrollRect _guideScroll;
		private readonly List<SettingsNavView> _settingsNavItems = new List<SettingsNavView>();
		private readonly List<RectTransform> _settingsPages = new List<RectTransform>();
		private readonly List<Button> _settingAspectRatioButtons = new List<Button>();
		private readonly List<Image> _settingAspectRatioFills = new List<Image>();
		private readonly List<Image> _settingAspectRatioOutlines = new List<Image>();
		private readonly List<TextMeshProUGUI> _settingAspectRatioLabels = new List<TextMeshProUGUI>();
		private TextMeshProUGUI _settingNoteSpeedText;
		private TextMeshProUGUI _settingTimingText;
		private TextMeshProUGUI _settingHideRateText;
		private TextMeshProUGUI _settingNoteAlphaText;
		private TextMeshProUGUI _settingGuideAlphaText;
		private TextMeshProUGUI _settingBrightnessText;
		private TMP_InputField _settingTeamPowerInput;
		private float _settingNoteSpeedValue = LiveConfig.DefaultNoteSpeed;
		private float _settingTimingValue = LiveConfig.DefaultNoteTiming;
		private float _settingHideRateValue;
		private float _settingNoteAlphaValue = 100f;
		private float _settingGuideAlphaValue = 60f;
		private float _settingBrightnessValue = 100f;
		private SettingsSegmentedView _settingNoteSkinSeg;
		private int _settingNoteSkinIndex;
		private SettingsSegmentedView _settingNoteSeSeg;
		private int _settingNoteSeIndex;
		private SettingsSegmentedView _settingNoteEffectSeg;
		private int _settingNoteEffectIndex;
		private SettingsSegmentedView _settingMusicInfoSeg;
		private int _settingMusicInfoDisplayMode = LiveSettingData.MusicInfoDisplayModeCustomScore;
		private SettingsSegmentedView _settingLiveBackgroundSeg;
		private int _settingLiveBackgroundMode = LiveSettingData.CustomMusicScoreBackgroundMode2DMV;
		private SettingsSwitchView _settingMvLineSwitch;
		private bool _settingMvLineEnabled = true;
		private SettingsSegmentedView _settingLanguageSeg;
		private SettingsSwitchView _settingSimultaneousLineSwitch;
		private bool _settingSimultaneousLineEnabled = true;
		private SettingsSwitchView _settingFastLateFlickSwitch;
		private bool _settingFastLateFlickEnabled;
		private SettingsSwitchView _settingFullscreenSwitch;
		private bool _settingFullscreenEnabled;
		private int _settingUiAspectRatioIndex;
		private SettingsSliderView _settingBgmSlider;
		private SettingsSliderView _settingSeSlider;
		private float _settingBgmValue = 1f;
		private float _settingSeValue = 1f;
		private Image _settingSkinPreviewImage;
		private TextMeshProUGUI _settingSkinPreviewEmptyText;
		private Image _settingLongPreviewImage;
		private Image _settingGuidePreviewImage;
		private Sprite _settingSkinPreviewCustom01Sprite;
		private Sprite _settingSkinPreviewCustom02Sprite;
		private Sprite _settingLongPreviewSprite;
		private Sprite _settingGuidePreviewSprite;
		private uint _settingsLongTestPlaybackId;
		private float _settingsLongTestEndTime;
		private TMP_InputField _titleInput;
		private TMP_InputField _scoreTitleInput;
		private TMP_InputField _userInput;
		private TMP_InputField _composerInput;
		private TMP_InputField _lyricistInput;
		private TMP_InputField _arrangerInput;
		private TMP_InputField _singerInput;
		private TMP_InputField _collaborationLabelInput;
		private TMP_InputField _descriptionInput;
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
		private Button _sekaiBestServerButton;
		private TextMeshProUGUI _sekaiBestServerLabel;
		private int _sekaiBestServerIndex;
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
		private int _sekaiBestLoadGeneration;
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
			if (_settingsLongTestPlaybackId != 0 && Time.unscaledTime >= _settingsLongTestEndTime)
			{
				StopSettingsLongTestSound();
			}
			UpdateDetailColumnLayout();
			UpdateManifestFieldLayout();
		}

		protected override void OnExited()
		{
			StopSettingsLongTestSound();
			CloseGuide();
			CloseSekaiBestDialog();
			ClearLoadedJacket();
			base.OnExited();
		}

		private void BuildView()
		{
			RectTransform root = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
			Stretch(root);

			Image background = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
			background.color = BgLavender;
			BuildBackdrop(root);

			RectTransform topBar = CreateRect("TopBar", root);
			SetStretchTop(topBar, 32f, 22f, 32f, TopBarHeight);

			RectTransform brandHolder = CreateRect("BrandCard", topBar);
			SetAnchor(brandHolder, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(364f, 0f));
			RectTransform brand = CreateCardSurface(brandHolder, CardSurface, 10);

			Image logo = CreateRoundedImage("Logo", brand, AccentCyan, 14);
			SetAnchor(logo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(48f, 48f));
			Sprite appIcon = Resources.Load<Sprite>("app_icon");
			if (appIcon != null)
			{
				logo.sprite = appIcon;
				logo.type = Image.Type.Simple;
				logo.preserveAspect = true;
				logo.color = Color.white;
			}
			else
			{
				TextMeshProUGUI logoText = CreateText("LogoText", logo.rectTransform, "SL", 21, FontStyles.Bold, TextAlignmentOptions.Center);
				logoText.color = Color.white;
				logoText.raycastTarget = false;
				Stretch(logoText.rectTransform);
			}

			TextMeshProUGUI title = CreateText("Title", brand, "Custom SEKAI", 25, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 80f, 9f, 14f, 32f);
			TextMeshProUGUI subtitle = CreateText("Subtitle", brand, string.Empty, 16, FontStyles.Normal, TextAlignmentOptions.Left);
			subtitle.gameObject.AddComponent<LocalizedTMPText>().SetKey("WORD_CMS_SUBTITLE_FORMAT", Application.version);
			subtitle.color = InkMuted;
			SetStretchTop(subtitle.rectTransform, 80f, 40f, 12f, 24f);

			RectTransform toolbarHolder = CreateRect("ToolbarCard", topBar);
			SetAnchor(toolbarHolder, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(868f, 0f));
			RectTransform toolbarCard = CreateCardSurface(toolbarHolder, CardSurface, 10);
			RectTransform toolbar = CreateRect("Toolbar", toolbarCard);
			SetStretchOffsets(toolbar, 10f, 10f, 10f, 10f);
			HorizontalLayoutGroup toolbarLayout = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
			toolbarLayout.childAlignment = TextAnchor.MiddleRight;
			toolbarLayout.childControlWidth = false;
			toolbarLayout.childControlHeight = false;
			toolbarLayout.childForceExpandWidth = false;
			toolbarLayout.childForceExpandHeight = false;
			toolbarLayout.spacing = 8f;
			Button settingsButton = CreateLocalizedButton("SettingsButton", toolbar, "WORD_CMS_SETTINGS", OpenSettings, 138f, 50f);
			StylePillButton(settingsButton, InputBackground, OutlineColor, InkDark);
			Button guideButton = CreateLocalizedButton("GuideButton", toolbar, "WORD_CMS_GUIDE", OpenGuide, 112f, 50f);
			StylePillButton(guideButton, CardSurface, AccentCyan, AccentCyanDark);
			Button refreshButton = CreateLocalizedButton("RefreshButton", toolbar, "WORD_CMS_REFRESH", RefreshList, 138f, 50f);
			StylePillButton(refreshButton, InputBackground, OutlineColor, InkDark);
			Button newButton = CreateLocalizedButton("NewButton", toolbar, "WORD_CMS_NEW", CreateEntry, 120f, 50f);
			StylePillButton(newButton, Slate, new Color32(255, 255, 255, 150), Color.white);
			Button importButton = CreateLocalizedButton("ImportButton", toolbar, "WORD_CMS_IMPORT", ImportEntry, 136f, 50f);
			StylePillButton(importButton, InputBackground, OutlineColor, InkDark);
			Button sekaiBestButton = CreateButton("SekaiBestButton", toolbar, "pjsk.moe", OpenSekaiBestDialog, 156f, 50f);
			StylePillButton(sekaiBestButton, AccentCyanSoft, OutlineColor, AccentCyanDark);

			RectTransform body = CreateRect("Body", root);
			SetStretchOffsets(body, 32f, 28f, 32f, 122f);

			RectTransform listHolder = CreateRect("ListPanel", body);
			SetAnchor(listHolder, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(ListPanelWidth, 0f));
			RectTransform listPanel = CreateCardSurface(listHolder, CardSurface, 12);

			Image activeTab = CreateRoundedImage("ActiveTab", listPanel, ClearButtonSelectedFill, 6);
			SetAnchor(activeTab.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(232f, 44f));
			TextMeshProUGUI listTitle = CreateLocalizedText("ListTitle", activeTab.rectTransform, "WORD_CMS_LOCAL_SCORES", 21, FontStyles.Bold, TextAlignmentOptions.Center);
			listTitle.color = Color.white;
			listTitle.raycastTarget = false;
			SetStretchOffsets(listTitle.rectTransform, 12f, 0f, 12f, 0f);

			Image countChip = CreateRoundedImage("CountChip", listPanel, InputBackground, 18);
			SetAnchor(countChip.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(64f, 40f));
			_listCountText = CreateText("Count", countChip.rectTransform, "0", 18, FontStyles.Bold, TextAlignmentOptions.Center);
			_listCountText.color = InkMuted;
			_listCountText.raycastTarget = false;
			Stretch(_listCountText.rectTransform);

			Image listDivider = CreateRoundedImage("Divider", listPanel, DividerColor, 1);
			listDivider.raycastTarget = false;
			SetStretchTop(listDivider.rectTransform, 24f, 82f, 24f, 2f);

			ScrollRect scrollRect = CreateScrollRect("ScoreScroll", listPanel, out _listContent);
			SetStretchOffsets(scrollRect.GetComponent<RectTransform>(), 14f, 14f, 14f, 88f);

			_emptyText = CreateLocalizedText("EmptyText", listPanel, "WORD_CMS_NO_LOCAL_SCORES", 22, FontStyles.Normal, TextAlignmentOptions.Center);
			_emptyText.color = InkMuted;
			_emptyText.raycastTarget = false;
			SetStretchOffsets(_emptyText.rectTransform, 32f, 100f, 32f, 140f);

			RectTransform detailHolder = CreateRect("DetailPanel", body);
			SetStretchOffsets(detailHolder, ListPanelWidth + PanelGap, 0f, 0f, 0f);
			RectTransform detailPanel = CreateCardSurface(detailHolder, CardSurface, 12);
			_detailPanel = detailPanel;

			Image header = CreateRoundedImage("Header", detailPanel, HeaderColor, 12, true, false);
			SetStretchTop(header.rectTransform, 0f, 0f, 0f, DetailHeaderHeight);
			RectTransform headerRect = header.rectTransform;

			Image jacketFrame = CreateRoundedImage("JacketFrame", headerRect, new Color32(255, 255, 255, 44), 24);
			jacketFrame.raycastTarget = false;
			SetAnchor(jacketFrame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -18f), new Vector2(140f, 140f));

			_jacketImage = CreateImage("Jacket", headerRect, JacketFallbackColor);
			ApplyRoundedSprite(_jacketImage, 20);
			_jacketImage.raycastTarget = false;
			SetAnchor(_jacketImage.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -22f), new Vector2(132f, 132f));
			_jacketNoteText = CreateText("Note", _jacketImage.rectTransform, "♪", 46, FontStyles.Bold, TextAlignmentOptions.Center);
			_jacketNoteText.color = new Color32(255, 255, 255, 210);
			_jacketNoteText.raycastTarget = false;
			Stretch(_jacketNoteText.rectTransform);

			Image badge = CreateRoundedImage("Badge", headerRect, new Color32(255, 255, 255, 38), 11);
			badge.raycastTarget = false;
			SetAnchor(badge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(182f, -22f), new Vector2(132f, 32f));
			_detailBadgeText = CreateText("Text", badge.rectTransform, string.Empty, 16, FontStyles.Bold, TextAlignmentOptions.Center);
			_detailBadgeText.color = new Color32(234, 233, 245, 255);
			_detailBadgeText.raycastTarget = false;
			SetStretchOffsets(_detailBadgeText.rectTransform, 8f, 0f, 8f, 0f);

			_detailTitle = CreateText("DetailTitle", headerRect, L("WORD_CMS_SELECT_SCORE"), 34, FontStyles.Bold, TextAlignmentOptions.Left);
			_detailTitle.color = Color.white;
			SetStretchTop(_detailTitle.rectTransform, 182f, 58f, 44f, 44f);

			_detailSubtitle = CreateText("DetailSubtitle", headerRect, string.Empty, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			_detailSubtitle.color = new Color32(216, 214, 232, 255);
			SetStretchTop(_detailSubtitle.rectTransform, 182f, 102f, 44f, 30f);

			_detailMeta = CreateText("DetailMeta", headerRect, string.Empty, 17, FontStyles.Normal, TextAlignmentOptions.Left);
			_detailMeta.color = new Color32(194, 192, 216, 255);
			SetStretchTop(_detailMeta.rectTransform, 182f, 136f, 44f, 26f);

			_detailStatusChip = CreateRoundedImage("StatusChip", headerRect, new Color32(255, 255, 255, 36), 17);
			_detailStatusChip.raycastTarget = false;
			SetAnchor(_detailStatusChip.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -22f), new Vector2(168f, 34f));
			_detailStatus = CreateText("Text", _detailStatusChip.rectTransform, string.Empty, 17, FontStyles.Bold, TextAlignmentOptions.Center);
			_detailStatus.raycastTarget = false;
			SetStretchOffsets(_detailStatus.rectTransform, 10f, 0f, 10f, 0f);

			_detailBody = CreateRect("DetailBody", detailPanel);
			SetStretchOffsets(_detailBody, 28f, DetailBottomBarHeight + 6f, 24f, DetailHeaderHeight + 4f);
			_detailLeftColumn = CreateRect("LeftColumn", _detailBody);
			_detailRightColumn = CreateRect("RightColumn", _detailBody);

			ScrollRect leftScroll = CreateMaskedScrollRect("LeftScroll", _detailLeftColumn, out RectTransform leftContent);
			Stretch(leftScroll.GetComponent<RectTransform>());
			leftScroll.scrollSensitivity = 40f;
			VerticalLayoutGroup leftLayout = leftContent.gameObject.AddComponent<VerticalLayoutGroup>();
			leftLayout.padding = new RectOffset(0, 12, 0, 8);
			leftLayout.spacing = 12f;
			leftLayout.childControlWidth = true;
			leftLayout.childControlHeight = false;
			leftLayout.childForceExpandWidth = true;
			leftLayout.childForceExpandHeight = false;
			ContentSizeFitter leftFitter = leftContent.gameObject.AddComponent<ContentSizeFitter>();
			leftFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			CreateSectionHeader(leftContent, "WORD_CMS_FIELD_DIFFICULTY", 0f);

			_difficultyGridLayout = CreateDifficultyGrid(leftContent);
			_difficultyGridLayout.GetComponent<RectTransform>().gameObject.name = "DifficultyGrid";
			for (int i = 0; i < DifficultyTypes.Length; i++)
			{
				CreateDifficultyCard(_difficultyGridLayout.transform, i);
			}

			_difficultySummaryText = CreateText("DifficultySummary", leftContent, string.Empty, 17, FontStyles.Normal, TextAlignmentOptions.Left);
			_difficultySummaryText.color = InkMuted;
			_difficultySummaryText.raycastTarget = false;
			AddFixedHeight(_difficultySummaryText.gameObject, 24f);

			CreateBestResultPanel(leftContent);
			CreateSecondaryActions(leftContent);

			RectTransform rightHeader = CreateRect("SettingsHeader", _detailRightColumn);
			SetStretchTop(rightHeader, 0f, 0f, 0f, 38f);
			RectTransform settingsTitle = CreateSectionHeader(rightHeader, "WORD_CMS_SETTINGS_TITLE", 130f);
			Stretch(settingsTitle);
			_saveManifestButton = CreateLocalizedButton("SaveManifestButton", rightHeader, "WORD_CMS_SAVE_MANIFEST", SaveSelectedManifest, 116f, 38f);
			SetAnchor(_saveManifestButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-2f, 0f), new Vector2(116f, 38f));
			StylePillButton(_saveManifestButton, CardSurface, AccentCyan, AccentCyanDark);

			CreateManifestWarning(_detailRightColumn);

			ScrollRect formScroll = CreateMaskedScrollRect("ManifestFormScroll", _detailRightColumn, out RectTransform form);
			_manifestFormScroll = formScroll;
			SetStretchOffsets(formScroll.GetComponent<RectTransform>(), 0f, 0f, 0f, 48f);
			formScroll.scrollSensitivity = 40f;
			VerticalLayoutGroup formLayout = form.gameObject.AddComponent<VerticalLayoutGroup>();
			formLayout.spacing = 0f;
			formLayout.padding = new RectOffset(Mathf.RoundToInt(ManifestFieldLeftPadding), Mathf.RoundToInt(ManifestFieldRightScrollPadding), 14, 20);
			formLayout.childControlWidth = true;
			formLayout.childControlHeight = false;
			formLayout.childForceExpandWidth = true;
			formLayout.childForceExpandHeight = false;
			ContentSizeFitter formFitter = form.gameObject.AddComponent<ContentSizeFitter>();
			formFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_manifestFieldGrid = CreateRect("FieldGrid", form);
			_manifestFieldLayout = _manifestFieldGrid.gameObject.AddComponent<GridLayoutGroup>();
			_manifestFieldLayout.cellSize = new Vector2(ManifestFieldMinWidth, ManifestFieldHeight);
			_manifestFieldLayout.spacing = new Vector2(ManifestFieldSpacingX, ManifestFieldSpacingY);
			_manifestFieldLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
			_manifestFieldLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			_manifestFieldLayout.constraintCount = MaxManifestFieldColumnCount;
			_manifestFieldLayout.childAlignment = TextAnchor.UpperLeft;
			ContentSizeFitter fieldFitter = _manifestFieldGrid.gameObject.AddComponent<ContentSizeFitter>();
			fieldFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_titleInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_TITLE");
			_scoreTitleInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_SCORE_TITLE");
			_userInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_AUTHOR");
			_levelInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_LEVEL");
			_levelInput.contentType = TMP_InputField.ContentType.Standard;
			_levelInput.characterValidation = TMP_InputField.CharacterValidation.None;
			_durationInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_DURATION");
			_fillerInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_FILLER");
			_composerInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_COMPOSER");
			_lyricistInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_LYRICIST");
			_arrangerInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_ARRANGER");
			_singerInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_SINGER");
			_collaborationLabelInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_COLLABORATION");
			_descriptionInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_DESCRIPTION");
			_audioInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_AUDIO", ReplaceSelectedAudio, out _audioSelectButton);
			_jacketInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_JACKET", ReplaceSelectedJacket, out _jacketSelectButton);
			_scoreInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_SCORE", ReplaceSelectedScore, out _scoreSelectButton);
			_videoInput = CreateInputField(_manifestFieldGrid, "WORD_CMS_FIELD_VIDEO", ReplaceSelectedVideo, out _videoSelectButton);
			_levelInput.onValueChanged.AddListener(OnLevelInputChanged);

			Image bottomDivider = CreateRoundedImage("BottomDivider", detailPanel, DividerColor, 1);
			bottomDivider.raycastTarget = false;
			SetStretchBottom(bottomDivider.rectTransform, 24f, DetailBottomBarHeight, 24f, 2f);

			RectTransform bottomBar = CreateRect("BottomBar", detailPanel);
			SetStretchBottom(bottomBar, 26f, 16f, 22f, 54f);
			HorizontalLayoutGroup bottomLayout = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
			bottomLayout.spacing = 10f;
			bottomLayout.childAlignment = TextAnchor.MiddleRight;
			bottomLayout.childControlWidth = true;
			bottomLayout.childControlHeight = true;
			bottomLayout.childForceExpandWidth = false;
			bottomLayout.childForceExpandHeight = false;

			_statusText = CreateText("StatusText", bottomBar, string.Empty, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			_statusText.color = InkMuted;
			_statusText.raycastTarget = false;
			LayoutElement statusLayout = _statusText.gameObject.AddComponent<LayoutElement>();
			statusLayout.flexibleWidth = 1f;
			statusLayout.minWidth = 80f;
			statusLayout.minHeight = 50f;
			statusLayout.preferredHeight = 50f;

			_autoButton = CreateLocalizedButton("AutoButton", bottomBar, "WORD_CMS_AUTO", AutoPlaySelected, 98f, 50f);
			StylePillButton(_autoButton, CardSurface, OutlineColor, InkDark);
			_editButton = CreateLocalizedButton("EditButton", bottomBar, "WORD_CMS_EDIT", OpenEditor, 98f, 50f);
			StylePillButton(_editButton, CardSurface, OutlineColor, InkDark);
			_playButton = CreateLocalizedButton("PlayButton", bottomBar, "WORD_CMS_PLAY", PlaySelected, 124f, 50f);
			StylePillButton(_playButton, AccentCyan, new Color32(255, 255, 255, 190), Color.white);

			BuildSettingsOverlay(root);
			UpdateSelection(null);
		}

		private static readonly float[] SettingsFineSteps = { 1f, 0.1f, 0.01f };

		private void BuildSettingsOverlay(RectTransform root)
		{
			_settingsOverlay = CreatePanel("SettingsOverlay", root, OverlayDimColor);
			Stretch(_settingsOverlay);
			_settingsOverlay.gameObject.SetActive(false);

			RectTransform dialogHolder = CreateRect("SettingsDialog", _settingsOverlay);
			SetAnchor(dialogHolder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SettingsDialogWidth, SettingsDialogHeight));
			RectTransform dialog = CreateCardSurface(dialogHolder, DialogSurface, 14);

			LoadSettingsPreviewSprites();
			BuildSettingsSidebar(dialog);

			Image dividerImage = CreateImage("SidebarDivider", dialog, SettingsRowDividerColor);
			dividerImage.raycastTarget = false;
			RectTransform divider = dividerImage.rectTransform;
			divider.anchorMin = new Vector2(0f, 0f);
			divider.anchorMax = new Vector2(0f, 1f);
			divider.pivot = new Vector2(0f, 0.5f);
			divider.anchoredPosition = new Vector2(SettingsSidebarWidth, 0f);
			divider.sizeDelta = new Vector2(1f, -34f);

			RectTransform contentArea = CreateRect("SettingsContent", dialog);
			contentArea.anchorMin = Vector2.zero;
			contentArea.anchorMax = Vector2.one;
			contentArea.pivot = new Vector2(0.5f, 0.5f);
			contentArea.offsetMin = new Vector2(SettingsContentLeft, SettingsContentBottom);
			contentArea.offsetMax = new Vector2(-SettingsContentRight, -SettingsContentTop);

			ScrollRect scroll = CreateMaskedScrollRect("SettingsScroll", contentArea, out RectTransform scrollContent);
			_settingsScroll = scroll;
			Stretch(scroll.GetComponent<RectTransform>());
			scroll.scrollSensitivity = 48f;
			scrollContent.sizeDelta = new Vector2(0f, 520f);

			_settingsPages.Clear();
			_settingsPages.Add(BuildSettingsNotesPage(scrollContent));
			_settingsPages.Add(BuildSettingsLookPage(scrollContent));
			_settingsPages.Add(BuildSettingsVolumePage(scrollContent));
			_settingsPages.Add(BuildSettingsDeckPage(scrollContent));
			_settingsPages.Add(BuildSettingsMorePage(scrollContent));

			SetSettingsTab(0);
		}

		private void BuildSettingsSidebar(RectTransform dialog)
		{
			RectTransform sidebar = CreateRect("Sidebar", dialog);
			sidebar.anchorMin = new Vector2(0f, 0f);
			sidebar.anchorMax = new Vector2(0f, 1f);
			sidebar.pivot = new Vector2(0f, 0.5f);
			sidebar.anchoredPosition = Vector2.zero;
			sidebar.sizeDelta = new Vector2(SettingsSidebarWidth, 0f);

			Button backButton = CreateSettingsPill(sidebar, "BackButton", L("WORD_CMS_BACK"), CloseSettings, 22f, 22f, 204f, 48f, false, 20, false);
			AttachWordingKey(backButton, "WORD_CMS_BACK");
			TextMeshProUGUI chevron = CreateText("Chevron", backButton.transform, "‹", 30, FontStyles.Normal, TextAlignmentOptions.Center);
			chevron.color = SettingsMutedText;
			chevron.raycastTarget = false;
			SetAnchor(chevron.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46f, 1f), new Vector2(24f, 32f));

			_settingsNavItems.Clear();
			string[] pageKeys =
			{
				"WORD_CMS_SETTINGS_PAGE_NOTES",
				"WORD_CMS_SETTINGS_PAGE_LOOK",
				"WORD_CMS_SETTINGS_PAGE_VOLUME",
				"WORD_CMS_SETTINGS_PAGE_DECK",
				"WORD_CMS_SETTINGS_PAGE_MORE"
			};
			float navY = 94f;
			for (int i = 0; i < pageKeys.Length; i++)
			{
				RectTransform holder = CreateTopLeftRect("Nav" + i, sidebar, 22f, navY, 204f, 44f);
				Image background = holder.gameObject.AddComponent<Image>();
				background.color = ClearButtonFill;
				ApplyRoundedSprite(background, ButtonCornerRadius);
				Button button = holder.gameObject.AddComponent<Button>();
				button.targetGraphic = background;
				button.transition = Selectable.Transition.ColorTint;
				ColorBlock colors = button.colors;
				colors.normalColor = Color.white;
				colors.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
				colors.pressedColor = new Color(0.88f, 0.92f, 0.98f, 1f);
				colors.selectedColor = Color.white;
				colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
				colors.fadeDuration = 0.08f;
				button.colors = colors;
				int index = i;
				button.onClick.AddListener(() => SetSettingsTab(index));

				TextMeshProUGUI label = CreateLocalizedText("Label", holder, pageKeys[i], 21, FontStyles.Normal, TextAlignmentOptions.Left);
				label.color = SettingsNavText;
				label.raycastTarget = false;
				SetStretchOffsets(label.rectTransform, 18f, 0f, 8f, 0f);
				_settingsNavItems.Add(new SettingsNavView(button, background, null, label));
				navY += 48f;
			}

			Button saveButton = CreateSettingsPill(sidebar, "SaveSettingsButton", L("WORD_CMS_SAVE"), SaveSettings, 0f, 0f, 204f, 48f, true, 21, true);
			AttachWordingKey(saveButton, "WORD_CMS_SAVE");
			RectTransform saveHolder = saveButton.transform.parent as RectTransform;
			if (saveHolder != null)
			{
				saveHolder.anchorMin = new Vector2(0f, 0f);
				saveHolder.anchorMax = new Vector2(0f, 0f);
				saveHolder.pivot = new Vector2(0f, 0f);
				saveHolder.anchoredPosition = new Vector2(22f, 22f);
				saveHolder.sizeDelta = new Vector2(204f, 48f);
			}
		}

		private RectTransform BuildSettingsNotesPage(RectTransform scrollContent)
		{
			RectTransform page = CreateSettingsPageObject("NotesPage", scrollContent);
			SettingsColumn left = new SettingsColumn(page, "LeftColumn", 0f, SettingsColumnWidth);
			SettingsColumn right = new SettingsColumn(page, "RightColumn", SettingsColumnWidth + SettingsColumnGap, SettingsColumnWidth);

			AddSettingsSection(left, "WORD_CMS_SETTINGS_SECTION_SPEED", 0f);
			_settingNoteSpeedText = AddSettingsFineStepper(left, "WORD_CMS_SETTING_NOTE_SPEED", () => _settingNoteSpeedValue, value => _settingNoteSpeedValue = value, LiveConfig.MinNoteSpeed, LiveConfig.MaxNoteSpeed, SettingsFineSteps, "0.00", 10f);
			_settingTimingText = AddSettingsFineStepper(left, "WORD_CMS_SETTING_TIMING_OFFSET", () => _settingTimingValue, value => _settingTimingValue = value, LiveConfig.MinNoteTiming, LiveConfig.MaxNoteTiming, SettingsFineSteps, "0.00", 10f);
			_settingHideRateText = AddSettingsHideStepper(left, "WORD_CMS_SETTING_NOTE_HIDE_RATE", () => _settingHideRateValue, value => _settingHideRateValue = value, 0f, 100f, 4f);
			AddSettingsHint(left, "WORD_CMS_SETTING_HIDE_HINT", 2f, 10f);

			AddSettingsSection(right, "WORD_CMS_SETTINGS_SECTION_LOOK_SOUND", 0f);
			_settingNoteSkinSeg = AddSettingsChoiceRow(right, "WORD_CMS_SETTING_NOTE_SKIN", new[] { "1", "2" }, _settingNoteSkinIndex, OnSettingNoteSkinSelected, 270f, 10f);
			AddSettingsSkinPreview(right, 10f);
			_settingNoteAlphaText = AddSettingsCompactStepper(right, "WORD_CMS_SETTING_NOTE_ALPHA", () => _settingNoteAlphaValue, value =>
			{
				_settingNoteAlphaValue = value;
				UpdateSettingsLinePreviews();
			}, MinVisualAlphaPercent, MaxVisualAlphaPercent, 5f, "F0", 6f);
			_settingGuideAlphaText = AddSettingsCompactStepper(right, "WORD_CMS_SETTING_GUIDE_ALPHA", () => _settingGuideAlphaValue, value =>
			{
				_settingGuideAlphaValue = value;
				UpdateSettingsLinePreviews();
			}, MinVisualAlphaPercent, MaxVisualAlphaPercent, 5f, "F0", 10f);
			AddSettingsLinePreviews(right, 12f);
			_settingNoteSeSeg = AddSettingsChoiceRow(right, "WORD_CMS_SETTING_NOTE_SE", new[] { "1", "2" }, _settingNoteSeIndex, OnSettingNoteSeSelected, 270f, 6f);
			AddSettingsTapTestRow(right, 6f);

			ApplySettingsPageHeight(page, left, right);
			return page;
		}

		private RectTransform BuildSettingsLookPage(RectTransform scrollContent)
		{
			RectTransform page = CreateSettingsPageObject("LookPage", scrollContent);
			SettingsColumn left = new SettingsColumn(page, "LeftColumn", 0f, SettingsColumnWidth);
			SettingsColumn right = new SettingsColumn(page, "RightColumn", SettingsColumnWidth + SettingsColumnGap, SettingsColumnWidth);

			AddSettingsSection(left, "WORD_CMS_SETTINGS_PAGE_LOOK", 0f);
			_settingBrightnessText = AddSettingsCompactStepper(left, "WORD_CMS_SETTING_BG_BRIGHTNESS", () => _settingBrightnessValue, value => _settingBrightnessValue = value, LiveConfig.MinBrightness, LiveConfig.MaxBrightness, 10f, "F0", 8f);
			_settingNoteEffectSeg = AddSettingsChoiceRow(left, "WORD_CMS_SETTING_NOTE_EFFECT", new[] { L("WORD_CMS_SETTING_EFFECT_STANDARD"), L("WORD_CMS_SETTING_EFFECT_COMPACT") }, _settingNoteEffectIndex, OnSettingNoteEffectSelected, 270f, 8f);
			_settingMusicInfoSeg = AddSettingsChoiceRow(left, "WORD_CMS_SETTING_MUSIC_INFO", new[] { L("WORD_CMS_MODE_CUSTOM_SCORE"), L("WORD_CMS_MODE_NORMAL") }, _settingMusicInfoDisplayMode == LiveSettingData.MusicInfoDisplayModeNormal ? 1 : 0, OnSettingMusicInfoSelected, 320f, 8f, 16);
			_settingLiveBackgroundSeg = AddSettingsChoiceRow(left, "WORD_CMS_SETTING_LIVE_BACKGROUND", new[] { "2DMV", L("WORD_CMS_COVER") }, _settingLiveBackgroundMode == LiveSettingData.CustomMusicScoreBackgroundModeJacket ? 1 : 0, OnSettingLiveBackgroundSelected, 270f, 8f);
			_settingMvLineSwitch = AddSettingsSwitchRow(left, "WORD_CMS_SETTING_MV_LINE", _settingMvLineEnabled, value => _settingMvLineEnabled = value, "WORD_CMS_SETTING_MV_LINE_HINT", 8f);

			AddSettingsSection(right, "WORD_CMS_SETTINGS_SECTION_ASSIST", 0f);
			_settingSimultaneousLineSwitch = AddSettingsSwitchRow(right, "WORD_CMS_SETTING_MULTI_LINE", _settingSimultaneousLineEnabled, value => _settingSimultaneousLineEnabled = value, "WORD_CMS_SETTING_MULTI_LINE_HINT", 8f);
			_settingFastLateFlickSwitch = AddSettingsSwitchRow(right, "WORD_CMS_SETTING_JUDGE_DISPLAY", _settingFastLateFlickEnabled, value => _settingFastLateFlickEnabled = value, "WORD_CMS_SETTING_JUDGE_DISPLAY_HINT", 4f);

			ApplySettingsPageHeight(page, left, right);
			return page;
		}

		private RectTransform BuildSettingsVolumePage(RectTransform scrollContent)
		{
			RectTransform page = CreateSettingsPageObject("VolumePage", scrollContent);
			SettingsColumn left = new SettingsColumn(page, "LeftColumn", 0f, SettingsColumnWidth);
			SettingsColumn right = new SettingsColumn(page, "RightColumn", SettingsColumnWidth + SettingsColumnGap, SettingsColumnWidth);

			AddSettingsSection(left, "WORD_CMS_SETTINGS_SECTION_LIVE_VOLUME", 0f);
			_settingBgmSlider = AddSettingsVolumeSlider(left, "WORD_CMS_SETTING_SONG_VOLUME", _settingBgmValue, value => _settingBgmValue = value, 6f);
			_settingSeSlider = AddSettingsVolumeSlider(left, "WORD_CMS_SETTING_TAP_VOLUME", _settingSeValue, value => _settingSeValue = value, 8f);
			AddSettingsHint(left, "WORD_CMS_SETTINGS_VOLUME_HINT", 4f, 10f);

			ApplySettingsPageHeight(page, left, right);
			return page;
		}

		private RectTransform BuildSettingsDeckPage(RectTransform scrollContent)
		{
			RectTransform page = CreateSettingsPageObject("DeckPage", scrollContent);
			SettingsColumn left = new SettingsColumn(page, "LeftColumn", 0f, SettingsColumnWidth);
			SettingsColumn right = new SettingsColumn(page, "RightColumn", SettingsColumnWidth + SettingsColumnGap, SettingsColumnWidth);

			AddSettingsSection(left, "WORD_CMS_SETTINGS_SECTION_DECK", 0f);
			RectTransform row = left.Add("TeamPowerRow", 48f, 6f);
			TextMeshProUGUI label = CreateLocalizedText("Label", row, "WORD_CMS_SETTING_TEAM_POWER", 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, 214f, 0f);
			_settingTeamPowerInput = CreateSettingsInputChip(row, left.Width - 200f, 3f, 200f, 42f);
			AddSettingsHint(left, "WORD_CMS_SETTING_TEAM_POWER_HINT", 2f, 10f);

			ApplySettingsPageHeight(page, left, right);
			return page;
		}

		private RectTransform BuildSettingsMorePage(RectTransform scrollContent)
		{
			RectTransform page = CreateSettingsPageObject("MorePage", scrollContent);
			SettingsColumn left = new SettingsColumn(page, "LeftColumn", 0f, SettingsColumnWidth);
			SettingsColumn right = new SettingsColumn(page, "RightColumn", SettingsColumnWidth + SettingsColumnGap, SettingsColumnWidth);

			AddSettingsSection(left, "WORD_CMS_SETTINGS_SECTION_GENERAL", 0f);
			_settingLanguageSeg = AddSettingsFullChoice(left, "WORD_CMS_LANGUAGE", GetSettingsLanguageLabels(), GetSettingLanguageIndex(), OnSettingLanguageSelected, 12f, 17);
			if (ShouldShowDesktopFullscreenSetting())
			{
				_settingFullscreenSwitch = AddSettingsSwitchRow(left, "WORD_CMS_SETTING_FULLSCREEN", _settingFullscreenEnabled, value => _settingFullscreenEnabled = value, null, 8f);
			}

			AddSettingsSection(right, "WORD_CMS_SETTINGS_SECTION_INTERFACE", 0f);
			AddSettingsAspectRatioGrid(right, 8f);

			ApplySettingsPageHeight(page, left, right);
			return page;
		}

		private static RectTransform CreateSettingsPageObject(string name, RectTransform scrollContent)
		{
			RectTransform page = CreateRect(name, scrollContent);
			page.anchorMin = new Vector2(0f, 1f);
			page.anchorMax = new Vector2(1f, 1f);
			page.pivot = new Vector2(0.5f, 1f);
			page.anchoredPosition = Vector2.zero;
			page.sizeDelta = new Vector2(0f, 520f);
			return page;
		}

		private static void ApplySettingsPageHeight(RectTransform page, SettingsColumn left, SettingsColumn right)
		{
			page.sizeDelta = new Vector2(0f, Mathf.Max(left.Y, right.Y) + 24f);
		}

		private static void AddSettingsSection(SettingsColumn col, string titleKey, float gapBefore)
		{
			col.Space(gapBefore);
			RectTransform row = col.Add("Section", 42f, 6f);
			Image bar = CreateRoundedImage("Accent", row, AccentCyan, 2);
			bar.raycastTarget = false;
			SetAnchor(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), new Vector2(7f, 26f));
			bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);

			TextMeshProUGUI title = CreateLocalizedText("Title", row, titleKey, 24, FontStyles.Bold, TextAlignmentOptions.Left);
			title.color = InkDark;
			title.raycastTarget = false;
			SetStretchOffsets(title.rectTransform, 24f, 0f, 0f, 0f);
		}

		private static void AddSettingsHint(SettingsColumn col, string wordingKey, float gapBefore, float gapAfter)
		{
			col.Space(gapBefore);
			RectTransform row = col.Add("Hint", 42f, gapAfter);
			TextMeshProUGUI text = CreateLocalizedText("Text", row, wordingKey, 15, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			text.color = SettingsMutedText;
			text.enableWordWrapping = true;
			text.overflowMode = TextOverflowModes.Overflow;
			text.raycastTarget = false;
			Stretch(text.rectTransform);
		}

		private static string FormatSettingsNumber(float value, string format)
		{
			return value.ToString(format, CultureInfo.InvariantCulture);
		}

		private static void AttachWordingKey(Button button, string wordingKey)
		{
			if (button == null)
			{
				return;
			}
			TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
			if (label != null)
			{
				label.gameObject.AddComponent<LocalizedTMPText>().SetKey(wordingKey);
			}
		}

		private static RectTransform CreateTopLeftRect(string name, Transform parent, float x, float y, float width, float height)
		{
			RectTransform rect = CreateRect(name, parent);
			SetAnchor(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
			return rect;
		}

		private static Button CreateSettingsPill(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick, float x, float y, float width, float height, bool accent = false, int fontSize = 20, bool bold = true)
		{
			RectTransform holder = CreateTopLeftRect(name, parent, x, y, width, height);
			int radius = ButtonCornerRadius;

			GameObject surfaceObject = new GameObject("Surface", typeof(RectTransform), typeof(Image), typeof(Button));
			surfaceObject.transform.SetParent(holder, false);
			RectTransform surfaceRect = surfaceObject.GetComponent<RectTransform>();
			Stretch(surfaceRect);
			Image surface = surfaceObject.GetComponent<Image>();
			surface.color = ClearButtonFill;
			ApplyRoundedSprite(surface, radius);
			Button button = surfaceObject.GetComponent<Button>();
			button.targetGraphic = surface;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.86f, 0.94f, 1f, 1f);
			colors.pressedColor = new Color(0.7f, 0.82f, 0.95f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.6f, 0.64f, 0.72f, 0.35f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			if (onClick != null)
			{
				button.onClick.AddListener(onClick);
			}

			TextMeshProUGUI text = CreateText("Label", surfaceRect, label, fontSize, bold ? FontStyles.Bold : FontStyles.Normal, TextAlignmentOptions.Center);
			text.color = ClearButtonText;
			text.raycastTarget = false;
			Stretch(text.rectTransform);
			text.rectTransform.offsetMin = new Vector2(8f, 0f);
			text.rectTransform.offsetMax = new Vector2(-8f, 0f);
			return button;
		}

		private SettingsSegmentedView CreateSettingsSegmented(Transform parent, string name, string[] labels, int selected, float x, float y, float width, float height, Action<int> onSelected, int fontSize = 19)
		{
			RectTransform holder = CreateTopLeftRect(name, parent, x, y, width, height);
			Image trough = holder.gameObject.AddComponent<Image>();
			trough.color = SettingsTrough;
			int radius = ButtonCornerRadius + 4;
			ApplyRoundedSprite(trough, radius);
			Image outline = CreateImage("Outline", holder, SettingsHairline);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);
			ApplyRoundedOutlineSprite(outline, radius, 1f);

			int count = labels.Length;
			const float pad = 4f;
			const float gap = 4f;
			float segmentWidth = (width - pad * 2f - gap * (count - 1)) / count;
			float segmentHeight = height - pad * 2f;
			SettingsSegmentedView view = new SettingsSegmentedView
			{
				Fills = new Image[count],
				Labels = new TextMeshProUGUI[count],
				Buttons = new Button[count]
			};

			for (int i = 0; i < count; i++)
			{
				RectTransform segRect = CreateTopLeftRect("Segment" + i, holder, pad + i * (segmentWidth + gap), pad, segmentWidth, segmentHeight);
				Image fill = segRect.gameObject.AddComponent<Image>();
				ApplyRoundedSprite(fill, ButtonCornerRadius);
				Button button = segRect.gameObject.AddComponent<Button>();
				button.targetGraphic = fill;
				button.transition = Selectable.Transition.None;
				int index = i;
				button.onClick.AddListener(() => onSelected?.Invoke(index));

				TextMeshProUGUI label = CreateText("Label", segRect, labels[i], fontSize, FontStyles.Normal, TextAlignmentOptions.Center);
				label.raycastTarget = false;
				Stretch(label.rectTransform);
				label.rectTransform.offsetMin = new Vector2(4f, 0f);
				label.rectTransform.offsetMax = new Vector2(-4f, 0f);

				view.Fills[i] = fill;
				view.Labels[i] = label;
				view.Buttons[i] = button;
			}

			UpdateSettingsSegmented(view, selected);
			return view;
		}

		private static void UpdateSettingsSegmented(SettingsSegmentedView view, int selected)
		{
			if (view == null || view.Fills == null)
			{
				return;
			}
			view.Selected = Mathf.Clamp(selected, 0, view.Fills.Length - 1);
			for (int i = 0; i < view.Fills.Length; i++)
			{
				bool on = i == view.Selected;
				if (view.Fills[i] != null)
				{
					view.Fills[i].color = on ? ClearButtonSelectedFill : ClearButtonFill;
				}
				if (view.Labels[i] != null)
				{
					view.Labels[i].fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
					view.Labels[i].color = on ? ClearButtonText : ClearButtonTextMuted;
				}
			}
		}

		private static void SetSettingsSegmentedLabel(SettingsSegmentedView view, int index, string text)
		{
			if (view == null || view.Labels == null || index < 0 || index >= view.Labels.Length || view.Labels[index] == null)
			{
				return;
			}
			view.Labels[index].text = text;
		}

		private TextMeshProUGUI AddSettingsFineStepper(SettingsColumn col, string labelKey, Func<float> getter, Action<float> setter, float min, float max, float[] steps, string format, float gapAfter)
		{
			float value = Mathf.Clamp(getter != null ? getter() : min, min, max);
			RectTransform header = col.Add("StepperHeader", 36f, 8f);
			TextMeshProUGUI label = CreateLocalizedText("Label", header, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, 124f, 0f);

			Image chip = CreateRoundedImage("ValueChip", header, SettingsValueChip, 10);
			chip.raycastTarget = false;
			SetAnchor(chip.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(96f, 34f));
			TextMeshProUGUI valueText = CreateText("Value", chip.rectTransform, FormatSettingsNumber(value, format), 19, FontStyles.Normal, TextAlignmentOptions.Center);
			valueText.color = InkDark;
			valueText.raycastTarget = false;
			Stretch(valueText.rectTransform);

			RectTransform buttons = col.Add("StepperButtons", 44f, gapAfter);
			int stepCount = steps.Length;
			int buttonCount = stepCount * 2;
			const float gap = 8f;
			float buttonWidth = (col.Width - gap * (buttonCount - 1)) / buttonCount;
			for (int i = 0; i < buttonCount; i++)
			{
				bool minus = i < stepCount;
				float step = steps[minus ? i : buttonCount - 1 - i];
				float delta = minus ? -step : step;
				string text = (minus ? "−" : "+") + step.ToString("0.##", CultureInfo.InvariantCulture);
				Button button = CreateSettingsPill(buttons, "StepButton", text, null, i * (buttonWidth + gap), 0f, buttonWidth, 44f, false, 19, true);
				button.onClick.AddListener(() =>
				{
					float current = getter != null ? Mathf.Clamp(getter(), min, max) : value;
					float next = Mathf.Clamp(Mathf.Round((current + delta) * 100f) / 100f, min, max);
					if (Mathf.Approximately(next, current))
					{
						return;
					}
					value = next;
					valueText.text = FormatSettingsNumber(value, format);
					setter?.Invoke(value);
				});
			}
			return valueText;
		}

		private TextMeshProUGUI AddSettingsHideStepper(SettingsColumn col, string labelKey, Func<float> getter, Action<float> setter, float min, float max, float gapAfter)
		{
			float value = Mathf.Clamp(Mathf.Round(getter != null ? getter() : min), min, max);
			RectTransform row = col.Add("HideStepperRow", 44f, gapAfter);
			const float gap = 8f;
			const float buttonWidth = 60f;
			const float chipWidth = 68f;
			const float buttonHeight = 40f;
			float totalWidth = buttonWidth * 4f + chipWidth + gap * 4f;
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, totalWidth + 12f, 0f);

			TextMeshProUGUI valueText = null;
			float x = row.sizeDelta.x - totalWidth;
			float[] deltas = { -10f, -1f, 0f, 1f, 10f };
			for (int i = 0; i < deltas.Length; i++)
			{
				float delta = deltas[i];
				if (delta == 0f)
				{
					Image chip = CreateRoundedImage("ValueChip", row, SettingsValueChip, 10);
					chip.raycastTarget = false;
					SetAnchor(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -3f), new Vector2(chipWidth, 38f));
					valueText = CreateText("Value", chip.rectTransform, FormatSettingsNumber(value, "F0"), 19, FontStyles.Normal, TextAlignmentOptions.Center);
					valueText.color = InkDark;
					valueText.raycastTarget = false;
					Stretch(valueText.rectTransform);
					x += chipWidth + gap;
					continue;
				}
				bool minus = delta < 0f;
				string text = (minus ? "−" : "+") + Mathf.Abs(delta).ToString("0", CultureInfo.InvariantCulture);
				Button button = CreateSettingsPill(row, "HideStep", text, null, x, 2f, buttonWidth, buttonHeight, false, 19, true);
				button.onClick.AddListener(() =>
				{
					float current = getter != null ? Mathf.Clamp(Mathf.Round(getter()), min, max) : value;
					float next = Mathf.Clamp(Mathf.Round(current + delta), min, max);
					if (Mathf.Approximately(next, current))
					{
						return;
					}
					value = next;
					if (valueText != null)
					{
						valueText.text = FormatSettingsNumber(value, "F0");
					}
					setter?.Invoke(value);
				});
				x += buttonWidth + gap;
			}
			return valueText;
		}

		private TextMeshProUGUI AddSettingsCompactStepper(SettingsColumn col, string labelKey, Func<float> getter, Action<float> setter, float min, float max, float step, string format, float gapAfter)
		{
			float value = Mathf.Clamp(getter != null ? getter() : min, min, max);
			RectTransform row = col.Add("CompactStepperRow", 46f, gapAfter);
			const float gap = 8f;
			const float buttonWidth = 44f;
			const float chipWidth = 76f;
			const float height = 40f;
			float totalWidth = buttonWidth * 2f + chipWidth + gap * 2f;
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, totalWidth + 12f, 0f);

			float startX = row.sizeDelta.x - totalWidth;
			Button minusButton = CreateSettingsPill(row, "Minus", "−", null, startX, 3f, buttonWidth, height, false, 22, true);
			Image chip = CreateRoundedImage("ValueChip", row, SettingsValueChip, 10);
			chip.raycastTarget = false;
			SetAnchor(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(startX + buttonWidth + gap, -3f), new Vector2(chipWidth, height));
			TextMeshProUGUI valueText = CreateText("Value", chip.rectTransform, FormatSettingsNumber(value, format), 19, FontStyles.Normal, TextAlignmentOptions.Center);
			valueText.color = InkDark;
			valueText.raycastTarget = false;
			Stretch(valueText.rectTransform);
			Button plusButton = CreateSettingsPill(row, "Plus", "+", null, startX + buttonWidth + gap + chipWidth + gap, 3f, buttonWidth, height, false, 22, true);

			minusButton.onClick.AddListener(() =>
			{
				float current = getter != null ? Mathf.Clamp(getter(), min, max) : value;
				float next = Mathf.Clamp(Mathf.Round(current - step), min, max);
				if (Mathf.Approximately(next, current))
				{
					return;
				}
				value = next;
				valueText.text = FormatSettingsNumber(value, format);
				setter?.Invoke(value);
			});
			plusButton.onClick.AddListener(() =>
			{
				float current = getter != null ? Mathf.Clamp(getter(), min, max) : value;
				float next = Mathf.Clamp(Mathf.Round(current + step), min, max);
				if (Mathf.Approximately(next, current))
				{
					return;
				}
				value = next;
				valueText.text = FormatSettingsNumber(value, format);
				setter?.Invoke(value);
			});
			return valueText;
		}

		private SettingsSegmentedView AddSettingsChoiceRow(SettingsColumn col, string labelKey, string[] labels, int selected, Action<int> onSelected, float controlWidth, float gapAfter, int fontSize = 19)
		{
			RectTransform row = col.Add("ChoiceRow", 48f, gapAfter);
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, controlWidth + 16f, 0f);
			return CreateSettingsSegmented(row, "Segmented", labels, selected, row.sizeDelta.x - controlWidth, 2f, controlWidth, 44f, onSelected, fontSize);
		}

		private SettingsSegmentedView AddSettingsFullChoice(SettingsColumn col, string labelKey, string[] labels, int selected, Action<int> onSelected, float gapAfter, int fontSize = 19)
		{
			RectTransform row = col.Add("FullChoiceRow", 88f, gapAfter);
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchTop(label.rectTransform, 0f, 0f, 0f, 28f);
			return CreateSettingsSegmented(row, "Segmented", labels, selected, 0f, 34f, col.Width, 44f, onSelected, fontSize);
		}

		private void AddSettingsSkinPreview(SettingsColumn col, float gapAfter)
		{
			RectTransform box = col.Add("SkinPreview", 96f, gapAfter);
			Image background = box.gameObject.AddComponent<Image>();
			background.color = SettingsTrough;
			ApplyRoundedSprite(background, 16);
			background.raycastTarget = false;

			_settingSkinPreviewImage = CreateImage("Preview", box, Color.white);
			_settingSkinPreviewImage.raycastTarget = false;
			_settingSkinPreviewImage.preserveAspect = true;
			_settingSkinPreviewImage.enabled = false;
			SetAnchor(_settingSkinPreviewImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(col.Width - 48f, 76f));

			_settingSkinPreviewEmptyText = CreateLocalizedText("Empty", box, "WORD_CMS_SETTING_SKIN_PREVIEW_EMPTY", 17, FontStyles.Normal, TextAlignmentOptions.Center);
			_settingSkinPreviewEmptyText.color = SettingsMutedText;
			_settingSkinPreviewEmptyText.raycastTarget = false;
			Stretch(_settingSkinPreviewEmptyText.rectTransform);
		}

		private void AddSettingsLinePreviews(SettingsColumn col, float gapAfter)
		{
			RectTransform row = col.Add("LinePreviews", 112f, gapAfter);
			float boxWidth = (col.Width - 12f) * 0.5f;
			CreateSettingsLinePreviewBox(row, "LongPreview", 0f, boxWidth, 112f, "WORD_CMS_SETTING_NOTE_LONG_PREVIEW", _settingLongPreviewSprite, out _settingLongPreviewImage);
			CreateSettingsLinePreviewBox(row, "GuidePreview", boxWidth + 12f, boxWidth, 112f, "WORD_CMS_SETTING_GUIDE_PREVIEW", _settingGuidePreviewSprite, out _settingGuidePreviewImage);
			UpdateSettingsLinePreviews();
		}

		private void CreateSettingsLinePreviewBox(Transform parent, string name, float x, float width, float height, string labelKey, Sprite sprite, out Image previewImage)
		{
			RectTransform box = CreateTopLeftRect(name, parent, x, 0f, width, height);
			Image background = box.gameObject.AddComponent<Image>();
			background.color = SettingsPreviewBg;
			ApplyRoundedSprite(background, 16);
			background.raycastTarget = false;
			RectMask2D mask = box.gameObject.AddComponent<RectMask2D>();
			mask.padding = Vector4.zero;

			previewImage = CreateImage("Preview", box, Color.white);
			previewImage.sprite = sprite;
			previewImage.preserveAspect = true;
			previewImage.raycastTarget = false;
			previewImage.enabled = sprite != null;
			SetAnchor(previewImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width * 0.68f, height));

			TextMeshProUGUI label = CreateLocalizedText("Label", box, labelKey, 17, FontStyles.Bold, TextAlignmentOptions.TopLeft);
			label.color = Color.white;
			label.raycastTarget = false;
			SetStretchTop(label.rectTransform, 14f, 8f, 14f, 24f);
		}

		private void AddSettingsTapTestRow(SettingsColumn col, float gapAfter)
		{
			RectTransform row = col.Add("TapTestRow", 44f, gapAfter);
			const float labelWidth = 116f;
			const float gap = 8f;
			float buttonWidth = (col.Width - labelWidth - gap * 3f) / 4f;
			TextMeshProUGUI label = CreateLocalizedText("Label", row, "WORD_CMS_SETTING_TAP_TEST", 20, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetAnchor(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(labelWidth - 8f, 44f));

			string[] keys = { "WORD_CMS_SETTING_TAP", "WORD_CMS_SETTING_FLICK", "WORD_CMS_SETTING_LONG", "WORD_CMS_SETTING_TRACE" };
			string[] cues = { LiveSoundDefine.SE_LIVE_PERFECT, LiveSoundDefine.SE_LIVE_FLICK, LiveSoundDefine.SE_LIVE_LONG, LiveSoundDefine.SE_LIVE_TRACE };
			for (int i = 0; i < keys.Length; i++)
			{
				int index = i;
				Button button = CreateSettingsPill(row, "TestButton" + i, L(keys[i]), null, labelWidth + i * (buttonWidth + gap), 1f, buttonWidth, 42f, false, 18, true);
				AttachWordingKey(button, keys[i]);
				button.onClick.AddListener(() => PlaySettingTestSound(cues[index], index == 2));
			}
		}

		private SettingsSwitchView AddSettingsSwitchRow(SettingsColumn col, string labelKey, bool initial, Action<bool> onChanged, string hintKey, float gapAfter)
		{
			RectTransform row = col.Add("SwitchRow", 46f, hintKey == null ? gapAfter : 0f);
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchOffsets(label.rectTransform, 0f, 0f, 82f, 0f);

			RectTransform trackRect = CreateRect("Switch", row);
			SetAnchor(trackRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(54f, 30f));
			Image track = trackRect.gameObject.AddComponent<Image>();
			ApplyRoundedSprite(track, 15);
			Button button = trackRect.gameObject.AddComponent<Button>();
			button.targetGraphic = track;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.95f, 0.96f, 1f, 1f);
			colors.pressedColor = new Color(0.88f, 0.9f, 0.97f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;

			Image knob = CreateRoundedImage("Knob", trackRect, Color.white, 11);
			knob.raycastTarget = false;
			SetAnchor(knob.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));

			SettingsSwitchView view = new SettingsSwitchView(track, knob.rectTransform, initial);
			UpdateSettingsSwitch(view, initial);
			button.onClick.AddListener(() =>
			{
				view.Value = !view.Value;
				UpdateSettingsSwitch(view, view.Value);
				onChanged?.Invoke(view.Value);
			});

			if (!string.IsNullOrEmpty(hintKey))
			{
				AddSettingsHint(col, hintKey, 2f, gapAfter);
			}
			return view;
		}

		private static void UpdateSettingsSwitch(SettingsSwitchView view, bool on)
		{
			if (view == null)
			{
				return;
			}
			view.Value = on;
			if (view.Track != null)
			{
				view.Track.color = on ? AccentCyan : SettingsSwitchOff;
			}
			if (view.Knob != null)
			{
				view.Knob.anchoredPosition = new Vector2(on ? 40f : 14f, 0f);
			}
		}

		private SettingsSliderView AddSettingsVolumeSlider(SettingsColumn col, string labelKey, float initial, Action<float> onChanged, float gapAfter)
		{
			float value = Mathf.Clamp01(initial);
			RectTransform row = col.Add("VolumeRow", 48f, gapAfter);
			TextMeshProUGUI label = CreateLocalizedText("Label", row, labelKey, 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetAnchor(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(114f, 48f));

			RectTransform sliderRect = CreateRect("Slider", row);
			sliderRect.anchorMin = new Vector2(0f, 0.5f);
			sliderRect.anchorMax = new Vector2(1f, 0.5f);
			sliderRect.pivot = new Vector2(0.5f, 0.5f);
			sliderRect.offsetMin = new Vector2(124f, -14f);
			sliderRect.offsetMax = new Vector2(-64f, 14f);

			Image track = CreateRoundedImage("Track", sliderRect, new Color32(255, 255, 255, 38), 3);
			track.raycastTarget = false;
			SetAnchor(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 6f));

			RectTransform fillArea = CreateRect("Fill Area", sliderRect);
			fillArea.anchorMin = new Vector2(0f, 0.5f);
			fillArea.anchorMax = new Vector2(1f, 0.5f);
			fillArea.pivot = new Vector2(0.5f, 0.5f);
			fillArea.offsetMin = new Vector2(0f, -3f);
			fillArea.offsetMax = new Vector2(0f, 3f);
			Image fill = CreateRoundedImage("Fill", fillArea, AccentCyan, 3);
			fill.raycastTarget = false;
			RectTransform fillRect = fill.rectTransform;
			fillRect.anchorMin = Vector2.zero;
			fillRect.anchorMax = Vector2.one;
			fillRect.pivot = new Vector2(0.5f, 0.5f);
			fillRect.offsetMin = Vector2.zero;
			fillRect.offsetMax = Vector2.zero;

			RectTransform handleArea = CreateRect("Handle Slide Area", sliderRect);
			Stretch(handleArea);
			Image handle = CreateRoundedImage("Handle", handleArea, Color.white, 11);
			handle.raycastTarget = true;
			Image handleRing = CreateImage("Ring", handle.rectTransform, SettingsPillOutline);
			handleRing.raycastTarget = false;
			Stretch(handleRing.rectTransform);
			ApplyRoundedOutlineSprite(handleRing, 11, 1f);
			RectTransform handleRect = handle.rectTransform;
			handleRect.anchorMin = new Vector2(0f, 0.5f);
			handleRect.anchorMax = new Vector2(0f, 0.5f);
			handleRect.pivot = new Vector2(0.5f, 0.5f);
			handleRect.sizeDelta = new Vector2(22f, 22f);

			Slider slider = sliderRect.gameObject.AddComponent<Slider>();
			slider.fillRect = fillRect;
			slider.handleRect = handleRect;
			slider.targetGraphic = handle;
			slider.direction = Slider.Direction.LeftToRight;
			slider.minValue = 0f;
			slider.maxValue = 1f;
			slider.wholeNumbers = false;
			slider.transition = Selectable.Transition.None;
			slider.value = value;

			TextMeshProUGUI valueText = CreateText("Value", row, Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture), 19, FontStyles.Normal, TextAlignmentOptions.Right);
			valueText.color = InkDark;
			valueText.raycastTarget = false;
			SetAnchor(valueText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(48f, 48f));

			SettingsSliderView view = new SettingsSliderView(slider, valueText, value);
			slider.onValueChanged.AddListener(v =>
			{
				view.Value = v;
				if (valueText != null)
				{
					valueText.text = Mathf.RoundToInt(v * 100f).ToString(CultureInfo.InvariantCulture);
				}
				onChanged?.Invoke(v);
			});
			return view;
		}

		private static void UpdateSettingsSlider(SettingsSliderView view, float value)
		{
			if (view == null)
			{
				return;
			}
			value = Mathf.Clamp01(value);
			view.Value = value;
			if (view.Slider != null)
			{
				view.Slider.SetValueWithoutNotify(value);
			}
			if (view.ValueText != null)
			{
				view.ValueText.text = Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture);
			}
		}

		private void AddSettingsAspectRatioGrid(SettingsColumn col, float gapAfter)
		{
			RectTransform block = col.Add("AspectRatioBlock", 128f, gapAfter);
			TextMeshProUGUI label = CreateLocalizedText("Label", block, "WORD_CMS_SETTING_UI_ASPECT_RATIO", 21, FontStyles.Normal, TextAlignmentOptions.Left);
			label.color = InkDark;
			label.raycastTarget = false;
			SetStretchTop(label.rectTransform, 0f, 0f, 0f, 28f);

			const int columns = 4;
			const float gap = 8f;
			const float buttonHeight = 42f;
			float buttonWidth = (col.Width - gap * (columns - 1)) / columns;
			_settingAspectRatioButtons.Clear();
			_settingAspectRatioFills.Clear();
			_settingAspectRatioOutlines.Clear();
			_settingAspectRatioLabels.Clear();
			int count = ScreenConfig.UiAspectRatioPresets.Length;
			for (int i = 0; i < count; i++)
			{
				int index = i;
				float x = (i % columns) * (buttonWidth + gap);
				float y = 36f + (i / columns) * (buttonHeight + gap);
				Button button = CreateSettingsPill(block, "Aspect" + i, GetAspectRatioLabel(i), null, x, y, buttonWidth, buttonHeight, false, 18, true);
				button.onClick.AddListener(() => SetSettingUiAspectRatioIndex(index));
				Image surface = button.GetComponent<Image>();
				Transform outlineTransform = button.transform.Find("Outline");
				Image outline = outlineTransform != null ? outlineTransform.GetComponent<Image>() : null;
				TextMeshProUGUI buttonLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
				_settingAspectRatioButtons.Add(button);
				_settingAspectRatioFills.Add(surface);
				_settingAspectRatioOutlines.Add(outline);
				_settingAspectRatioLabels.Add(buttonLabel);
			}
			SetSettingUiAspectRatioIndex(_settingUiAspectRatioIndex);
		}

		private static TMP_InputField CreateSettingsInputChip(Transform parent, float x, float y, float width, float height)
		{
			RectTransform holder = CreateTopLeftRect("Input", parent, x, y, width, height);
			Image background = holder.gameObject.AddComponent<Image>();
			background.color = SettingsTrough;
			ApplyRoundedSprite(background, 12);
			Image outline = CreateImage("Outline", holder, SettingsHairline);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);
			ApplyRoundedOutlineSprite(outline, 12, 1f);

			RectTransform textArea = CreateRect("Text Area", holder);
			textArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(textArea, 12f, 6f, 12f, 6f);
			TextMeshProUGUI text = CreateText("Text", textArea, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Center);
			text.color = InkDark;
			text.raycastTarget = false;
			Stretch(text.rectTransform);
			TextMeshProUGUI placeholder = CreateText("Placeholder", textArea, "1 - 999999", 19, FontStyles.Normal, TextAlignmentOptions.Center);
			placeholder.color = SettingsMutedText;
			placeholder.raycastTarget = false;
			Stretch(placeholder.rectTransform);

			TMP_InputField input = holder.gameObject.AddComponent<TMP_InputField>();
			input.textViewport = textArea;
			input.textComponent = text;
			input.placeholder = placeholder;
			input.targetGraphic = background;
			input.lineType = TMP_InputField.LineType.SingleLine;
			input.characterLimit = 7;
			return input;
		}

		private void LoadSettingsPreviewSprites()
		{
			if (_settingSkinPreviewCustom01Sprite == null)
			{
				_settingSkinPreviewCustom01Sprite = Resources.Load<Sprite>("cms_note_preview_custom01");
			}
			if (_settingSkinPreviewCustom02Sprite == null)
			{
				_settingSkinPreviewCustom02Sprite = Resources.Load<Sprite>("cms_note_preview_custom02");
			}
			if (_settingLongPreviewSprite == null)
			{
				_settingLongPreviewSprite = Resources.Load<Sprite>("cms_note_preview_long");
			}
			if (_settingGuidePreviewSprite == null)
			{
				_settingGuidePreviewSprite = Resources.Load<Sprite>("cms_note_preview_guide");
			}
		}

		private void UpdateSettingsSkinPreview()
		{
			if (_settingSkinPreviewImage == null)
			{
				return;
			}
			Sprite sprite = null;
			if (_settingNoteSkinIndex == 0)
			{
				sprite = _settingSkinPreviewCustom01Sprite;
			}
			else if (_settingNoteSkinIndex == 1)
			{
				sprite = _settingSkinPreviewCustom02Sprite;
			}
			_settingSkinPreviewImage.sprite = sprite;
			_settingSkinPreviewImage.enabled = sprite != null;
			_settingSkinPreviewImage.color = Color.white;
			if (_settingSkinPreviewEmptyText != null)
			{
				_settingSkinPreviewEmptyText.gameObject.SetActive(sprite == null);
			}
		}

		private void UpdateSettingsLinePreviews()
		{
			if (_settingLongPreviewImage != null)
			{
				Color color = Color.white;
				color.a = Mathf.Clamp01(_settingNoteAlphaValue / 100f);
				_settingLongPreviewImage.color = color;
			}
			if (_settingGuidePreviewImage != null)
			{
				Color color = Color.white;
				color.a = Mathf.Clamp01(_settingGuideAlphaValue / 100f);
				_settingGuidePreviewImage.color = color;
			}
		}

		private void PlaySettingTestSound(string cueName, bool isLong)
		{
			StopSettingsLongTestSound();
			try
			{
				SoundManager sound = SoundManager.Instance;
				if (sound == null)
				{
					return;
				}
				sound.LoadSoundBundle("live/tap_se/" + LiveConfig.GetNoteSeName(_settingNoteSeIndex), true);
				sound.ResumeIngameSe();
				if (isLong)
				{
					_settingsLongTestPlaybackId = sound.PlayIngameSE(cueName);
					_settingsLongTestEndTime = Time.unscaledTime + 2f;
				}
				else
				{
					sound.PlayIngameSEOneShot(cueName);
				}
			}
			catch (Exception exception)
			{
				Debug.LogWarning("[CustomMusicScoreManager] Could not play the test sound: " + exception.Message);
			}
		}

		private void StopSettingsLongTestSound()
		{
			if (_settingsLongTestPlaybackId == 0)
			{
				return;
			}
			uint playbackId = _settingsLongTestPlaybackId;
			_settingsLongTestPlaybackId = 0;
			try
			{
				SoundManager sound = SoundManager.Instance;
				if (sound != null)
				{
					sound.StopSE(playbackId);
				}
			}
			catch (Exception)
			{
			}
		}

		private void OnSettingNoteSkinSelected(int index)
		{
			_settingNoteSkinIndex = Mathf.Clamp(index, 0, NoteSkinTypeCount - 1);
			UpdateSettingsSegmented(_settingNoteSkinSeg, _settingNoteSkinIndex);
			UpdateSettingsSkinPreview();
		}

		private void OnSettingNoteSeSelected(int index)
		{
			_settingNoteSeIndex = Mathf.Clamp(index, 0, NoteSeTypeCount - 1);
			UpdateSettingsSegmented(_settingNoteSeSeg, _settingNoteSeIndex);
		}

		private void OnSettingNoteEffectSelected(int index)
		{
			_settingNoteEffectIndex = Mathf.Clamp(index, 0, NoteEffectTypeCount - 1);
			UpdateSettingsSegmented(_settingNoteEffectSeg, _settingNoteEffectIndex);
		}

		private void OnSettingMusicInfoSelected(int index)
		{
			_settingMusicInfoDisplayMode = index == 1 ? LiveSettingData.MusicInfoDisplayModeNormal : LiveSettingData.MusicInfoDisplayModeCustomScore;
			UpdateSettingsSegmented(_settingMusicInfoSeg, _settingMusicInfoDisplayMode == LiveSettingData.MusicInfoDisplayModeNormal ? 1 : 0);
		}

		private void OnSettingLiveBackgroundSelected(int index)
		{
			_settingLiveBackgroundMode = index == 1 ? LiveSettingData.CustomMusicScoreBackgroundModeJacket : LiveSettingData.CustomMusicScoreBackgroundMode2DMV;
			UpdateSettingsSegmented(_settingLiveBackgroundSeg, _settingLiveBackgroundMode == LiveSettingData.CustomMusicScoreBackgroundModeJacket ? 1 : 0);
		}

		private void OnSettingLanguageSelected(int index)
		{
			Language[] languages = LanguageUtility.SupportedLanguages;
			if (index < 0 || index >= languages.Length)
			{
				return;
			}
			Language next = languages[index];
			if (next != WordingManager.CurrentLanguage)
			{
				WordingManager.SetLanguage(next);
				RefreshDynamicSettingsLabels();
				RefreshList();
				SetStatus(L("WORD_CMS_SETTINGS_SAVED"));
			}
			UpdateSettingsSegmented(_settingLanguageSeg, GetSettingLanguageIndex());
		}

		private static string[] GetSettingsLanguageLabels()
		{
			Language[] languages = LanguageUtility.SupportedLanguages;
			string[] labels = new string[languages.Length];
			for (int i = 0; i < languages.Length; i++)
			{
				labels[i] = LanguageUtility.GetNativeName(languages[i]);
			}
			return labels;
		}

		private static int GetSettingLanguageIndex()
		{
			Language[] languages = LanguageUtility.SupportedLanguages;
			int index = Array.IndexOf(languages, WordingManager.CurrentLanguage);
			return index >= 0 ? index : 0;
		}

		private static string GetAspectRatioLabel(int index)
		{
			string id = ScreenConfig.GetUiAspectRatioId(index);
			return id == ScreenConfig.UiAspectRatioDevice ? L("WORD_CMS_ASPECT_DEVICE") : id;
		}

		private void RefreshDynamicSettingsLabels()
		{
			SetSettingsSegmentedLabel(_settingNoteEffectSeg, 0, L("WORD_CMS_SETTING_EFFECT_STANDARD"));
			SetSettingsSegmentedLabel(_settingNoteEffectSeg, 1, L("WORD_CMS_SETTING_EFFECT_COMPACT"));
			SetSettingsSegmentedLabel(_settingMusicInfoSeg, 0, L("WORD_CMS_MODE_CUSTOM_SCORE"));
			SetSettingsSegmentedLabel(_settingMusicInfoSeg, 1, L("WORD_CMS_MODE_NORMAL"));
			SetSettingsSegmentedLabel(_settingLiveBackgroundSeg, 0, "2DMV");
			SetSettingsSegmentedLabel(_settingLiveBackgroundSeg, 1, L("WORD_CMS_COVER"));
			if (_settingLanguageSeg != null && _settingLanguageSeg.Labels != null)
			{
				Language[] languages = LanguageUtility.SupportedLanguages;
				for (int i = 0; i < _settingLanguageSeg.Labels.Length && i < languages.Length; i++)
				{
					if (_settingLanguageSeg.Labels[i] != null)
					{
						_settingLanguageSeg.Labels[i].text = LanguageUtility.GetNativeName(languages[i]);
					}
				}
			}
			for (int i = 0; i < _settingAspectRatioLabels.Count; i++)
			{
				if (_settingAspectRatioLabels[i] != null)
				{
					_settingAspectRatioLabels[i].text = GetAspectRatioLabel(i);
				}
			}
		}

		private void SetSettingUiAspectRatioIndex(int index)
		{
			_settingUiAspectRatioIndex = Mathf.Clamp(index, 0, ScreenConfig.UiAspectRatioPresets.Length - 1);
			for (int i = 0; i < _settingAspectRatioFills.Count; i++)
			{
				bool selected = i == _settingUiAspectRatioIndex;
				if (_settingAspectRatioFills[i] != null)
				{
					_settingAspectRatioFills[i].color = selected ? ClearButtonSelectedFill : ClearButtonFill;
				}
				if (i < _settingAspectRatioOutlines.Count && _settingAspectRatioOutlines[i] != null)
				{
					_settingAspectRatioOutlines[i].gameObject.SetActive(true);
					_settingAspectRatioOutlines[i].color = selected ? new Color32(255, 255, 255, 235) : new Color32(255, 255, 255, 150);
				}
				if (i < _settingAspectRatioLabels.Count && _settingAspectRatioLabels[i] != null)
				{
					_settingAspectRatioLabels[i].color = selected ? ClearButtonText : ClearButtonTextMuted;
				}
			}
		}

		private void SetSettingsTab(int index)
		{
			if (_settingsPages.Count == 0)
			{
				return;
			}
			index = Mathf.Clamp(index, 0, _settingsPages.Count - 1);
			for (int i = 0; i < _settingsPages.Count; i++)
			{
				if (_settingsPages[i] != null)
				{
					_settingsPages[i].gameObject.SetActive(i == index);
				}
			}
			for (int i = 0; i < _settingsNavItems.Count; i++)
			{
				SettingsNavView nav = _settingsNavItems[i];
				bool selected = i == index;
				if (nav.Background != null)
				{
					nav.Background.color = selected ? SettingsNavSelectedFill : ClearButtonFill;
				}
				if (nav.Outline != null)
				{
					nav.Outline.gameObject.SetActive(selected);
				}
				if (nav.Label != null)
				{
					nav.Label.color = selected ? InkDark : SettingsNavText;
					nav.Label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
				}
			}
			if (_settingsScroll != null && _settingsScroll.content != null)
			{
				float height = _settingsPages[index] != null ? Mathf.Max(_settingsPages[index].sizeDelta.y, 10f) : 520f;
				_settingsScroll.content.sizeDelta = new Vector2(0f, height + 8f);
				_settingsScroll.verticalNormalizedPosition = 1f;
				LayoutRebuilder.ForceRebuildLayoutImmediate(_settingsScroll.content);
			}
		}

		private void OpenSettings()
		{
			ApplicationLocalSettings localSettings = ApplicationLocalSettings.LoadFromStorage();
			ApplicationLocalSettings.VolumeSettings liveVolume = localSettings.LiveVolume ?? localSettings.SetupLiveVolume();
			LiveSettingData liveSettingData = LiveSettingData.LoadFromStorage();

			_settingBgmValue = Mathf.Clamp01(liveVolume.Bgm);
			_settingSeValue = Mathf.Clamp01(liveVolume.Se);
			_settingNoteSpeedValue = Mathf.Clamp(liveSettingData.NoteSpeed, LiveConfig.MinNoteSpeed, LiveConfig.MaxNoteSpeed);
			_settingTimingValue = Mathf.Clamp(liveSettingData.TimingAdjustData, LiveConfig.MinNoteTiming, LiveConfig.MaxNoteTiming);
			_settingHideRateValue = Mathf.Clamp(Mathf.Round(liveSettingData._noteShowRate * 100f), 0f, 100f);
			_settingNoteAlphaValue = Mathf.Clamp(Mathf.Round(liveSettingData.GetNoteAlpha() * 100f), MinVisualAlphaPercent, MaxVisualAlphaPercent);
			_settingGuideAlphaValue = Mathf.Clamp(Mathf.Round(liveSettingData.GetGuideAlpha() * 100f), MinVisualAlphaPercent, MaxVisualAlphaPercent);
			_settingBrightnessValue = Mathf.Clamp(Mathf.Round(liveSettingData.Brightness * 100f), LiveConfig.MinBrightness, LiveConfig.MaxBrightness);
			_settingNoteSkinIndex = Mathf.Clamp(liveSettingData.NoteSkinIndex, 0, NoteSkinTypeCount - 1);
			_settingNoteSeIndex = Mathf.Clamp(liveSettingData.NoteSeIndex, 0, NoteSeTypeCount - 1);
			_settingNoteEffectIndex = Mathf.Clamp(liveSettingData.NoteEffect, 0, NoteEffectTypeCount - 1);
			_settingSimultaneousLineEnabled = liveSettingData.UseSimultaneousPushingLine;
			_settingMusicInfoDisplayMode = liveSettingData.CustomMusicScoreMusicInfoDisplayMode ?? LiveSettingData.MusicInfoDisplayModeCustomScore;
			_settingLiveBackgroundMode = liveSettingData.CustomMusicScoreLiveBackgroundMode ?? LiveSettingData.CustomMusicScoreBackgroundMode2DMV;
			_settingMvLineEnabled = liveSettingData.UsesCustomMusicScore2DMVLine;
			_settingFastLateFlickEnabled = liveSettingData.IsFastLateFlick;
			_settingFullscreenEnabled = localSettings.FullscreenEnabled ?? Screen.fullScreen;
			_settingUiAspectRatioIndex = ScreenConfig.GetUiAspectRatioIndex(localSettings.UiAspectRatio);

			RefreshDynamicSettingsLabels();
			if (_settingNoteSpeedText != null)
			{
				_settingNoteSpeedText.text = FormatSettingsNumber(_settingNoteSpeedValue, "0.00");
			}
			if (_settingTimingText != null)
			{
				_settingTimingText.text = FormatSettingsNumber(_settingTimingValue, "0.00");
			}
			if (_settingHideRateText != null)
			{
				_settingHideRateText.text = FormatSettingsNumber(_settingHideRateValue, "F0");
			}
			if (_settingNoteAlphaText != null)
			{
				_settingNoteAlphaText.text = FormatSettingsNumber(_settingNoteAlphaValue, "F0");
			}
			if (_settingGuideAlphaText != null)
			{
				_settingGuideAlphaText.text = FormatSettingsNumber(_settingGuideAlphaValue, "F0");
			}
			if (_settingBrightnessText != null)
			{
				_settingBrightnessText.text = FormatSettingsNumber(_settingBrightnessValue, "F0");
			}
			if (_settingTeamPowerInput != null)
			{
				_settingTeamPowerInput.SetTextWithoutNotify((liveSettingData.TeamPower ?? Sekai.Core.Live.ScoreLogic.DefaultTeamPower).ToString(CultureInfo.InvariantCulture));
			}
			UpdateSettingsSegmented(_settingNoteSkinSeg, _settingNoteSkinIndex);
			UpdateSettingsSegmented(_settingNoteSeSeg, _settingNoteSeIndex);
			UpdateSettingsSegmented(_settingNoteEffectSeg, _settingNoteEffectIndex);
			UpdateSettingsSegmented(_settingMusicInfoSeg, _settingMusicInfoDisplayMode == LiveSettingData.MusicInfoDisplayModeNormal ? 1 : 0);
			UpdateSettingsSegmented(_settingLiveBackgroundSeg, _settingLiveBackgroundMode == LiveSettingData.CustomMusicScoreBackgroundModeJacket ? 1 : 0);
			UpdateSettingsSegmented(_settingLanguageSeg, GetSettingLanguageIndex());
			UpdateSettingsSwitch(_settingSimultaneousLineSwitch, _settingSimultaneousLineEnabled);
			UpdateSettingsSwitch(_settingFastLateFlickSwitch, _settingFastLateFlickEnabled);
			UpdateSettingsSwitch(_settingMvLineSwitch, _settingMvLineEnabled);
			UpdateSettingsSwitch(_settingFullscreenSwitch, _settingFullscreenEnabled);
			SetSettingUiAspectRatioIndex(_settingUiAspectRatioIndex);
			UpdateSettingsSlider(_settingBgmSlider, _settingBgmValue);
			UpdateSettingsSlider(_settingSeSlider, _settingSeValue);
			UpdateSettingsSkinPreview();
			UpdateSettingsLinePreviews();

			_settingsOverlay.gameObject.SetActive(true);
			_settingsOverlay.SetAsLastSibling();
			SetSettingsTab(0);
		}

		private void CloseSettings()
		{
			StopSettingsLongTestSound();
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

			float bgm = Mathf.Clamp01(_settingBgmSlider != null ? _settingBgmSlider.Value : _settingBgmValue);
			float se = Mathf.Clamp01(_settingSeSlider != null ? _settingSeSlider.Value : _settingSeValue);
			liveVolume.Bgm = bgm;
			liveVolume.Se = se;

			_settingNoteSpeedValue = Mathf.Clamp(Mathf.Round(_settingNoteSpeedValue * 100f) / 100f, LiveConfig.MinNoteSpeed, LiveConfig.MaxNoteSpeed);
			_settingTimingValue = Mathf.Clamp(Mathf.Round(_settingTimingValue * 100f) / 100f, LiveConfig.MinNoteTiming, LiveConfig.MaxNoteTiming);
			_settingHideRateValue = Mathf.Clamp(Mathf.Round(_settingHideRateValue), 0f, 100f);
			_settingNoteAlphaValue = Mathf.Clamp(Mathf.Round(_settingNoteAlphaValue), MinVisualAlphaPercent, MaxVisualAlphaPercent);
			_settingGuideAlphaValue = Mathf.Clamp(Mathf.Round(_settingGuideAlphaValue), MinVisualAlphaPercent, MaxVisualAlphaPercent);
			_settingBrightnessValue = Mathf.Clamp(Mathf.Round(_settingBrightnessValue), LiveConfig.MinBrightness, LiveConfig.MaxBrightness);

			liveSettingData.NoteSpeed = _settingNoteSpeedValue;
			liveSettingData.TimingAdjustData = _settingTimingValue;
			liveSettingData.SetNoteShowRate(_settingHideRateValue);
			liveSettingData.NoteAlpha = _settingNoteAlphaValue / 100f;
			liveSettingData.GuideAlpha = _settingGuideAlphaValue / 100f;
			liveSettingData.Brightness = _settingBrightnessValue / 100f;
			liveSettingData.NoteSkinIndex = _settingNoteSkinIndex;
			liveSettingData.NoteSeIndex = _settingNoteSeIndex;
			liveSettingData.NoteEffect = _settingNoteEffectIndex;
			liveSettingData.UseSimultaneousPushingLine = _settingSimultaneousLineEnabled;
			liveSettingData.CustomMusicScoreMusicInfoDisplayMode = _settingMusicInfoDisplayMode;
			liveSettingData.CustomMusicScoreLiveBackgroundMode = _settingLiveBackgroundMode;
			liveSettingData.CustomMusicScore2DMVLineEnabled = _settingMvLineEnabled;
			liveSettingData.IsFastLateFlick = _settingFastLateFlickEnabled;

			int defaultTeamPower = liveSettingData.TeamPower ?? Sekai.Core.Live.ScoreLogic.DefaultTeamPower;
			int teamPower = defaultTeamPower;
			if (_settingTeamPowerInput != null
				&& int.TryParse(_settingTeamPowerInput.text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedPower))
			{
				teamPower = Mathf.Clamp(parsedPower, MinTeamPower, MaxTeamPower);
			}
			liveSettingData.TeamPower = teamPower;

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

			if (_settingTeamPowerInput != null)
			{
				_settingTeamPowerInput.SetTextWithoutNotify(teamPower.ToString(CultureInfo.InvariantCulture));
			}
			CloseSettings();
			SetStatus(L("WORD_CMS_SETTINGS_SAVED"));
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

		private void UpdateDetailColumnLayout()
		{
			if (_detailBody == null || _detailLeftColumn == null || _detailRightColumn == null)
			{
				return;
			}

			float bodyWidth = _detailBody.rect.width;
			if (bodyWidth <= 0f)
			{
				return;
			}

			float leftWidth = bodyWidth < 620f
				? Mathf.Clamp(bodyWidth * 0.42f, 230f, 360f)
				: Mathf.Clamp(bodyWidth * 0.36f, 260f, 460f);
			if (bodyWidth > PanelGap + 300f)
			{
				leftWidth = Mathf.Min(leftWidth, bodyWidth - PanelGap - 300f);
			}
			leftWidth = Mathf.Max(210f, leftWidth);
			if (Mathf.Abs(leftWidth - _lastDetailLeftWidth) <= 0.5f)
			{
				return;
			}

			_lastDetailLeftWidth = leftWidth;
			SetStretchOffsets(_detailLeftColumn, 0f, 0f, bodyWidth - leftWidth, 0f);
			SetStretchOffsets(_detailRightColumn, leftWidth + PanelGap, 0f, 0f, 0f);

			float leftContentWidth = Mathf.Max(100f, leftWidth - 12f);
			if (_difficultyGridLayout != null)
			{
				float cellWidth = Mathf.Max(56f, Mathf.Floor((leftContentWidth - DifficultyCardSpacing * 2f) / 3f));
				if (Mathf.Abs(_difficultyGridLayout.cellSize.x - cellWidth) > 0.5f)
				{
					_difficultyGridLayout.cellSize = new Vector2(cellWidth, DifficultyCardHeight);
					if (_difficultyCardFills.Count > DifficultyTypes.Length - 1 && _difficultyCardFills[DifficultyTypes.Length - 1] != null)
					{
						_difficultyCardFills[DifficultyTypes.Length - 1].sprite = GetAppendGradientSprite(cellWidth, DifficultyCardHeight);
					}
					LayoutRebuilder.MarkLayoutForRebuild(_difficultyGridLayout.GetComponent<RectTransform>());
				}
			}

			if (_secondaryActionsLayout != null)
			{
				float actionWidth = Mathf.Max(80f, Mathf.Floor((leftContentWidth - 10f) / 2f));
				if (Mathf.Abs(_secondaryActionsLayout.cellSize.x - actionWidth) > 0.5f)
				{
					_secondaryActionsLayout.cellSize = new Vector2(actionWidth, SecondaryActionHeight);
					LayoutRebuilder.MarkLayoutForRebuild(_secondaryActionsLayout.GetComponent<RectTransform>());
				}
			}
		}

		private void CreateManifestWarning(Transform parent)
		{
			_manifestWarningPanel = CreateRoundedPanel("OverlapWarning", parent, WarningSurfaceColor, 16);
			SetStretchTop(_manifestWarningPanel, 0f, 48f, 0f, ManifestWarningHeight);

			Image outline = CreateRoundedOutline("Outline", _manifestWarningPanel, WarningOutlineColor, 16, 1f);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);

			TextMeshProUGUI text = CreateLocalizedText("Text", _manifestWarningPanel, "WORD_CMS_WARNING_OVERLAPPING_NOTES", 16, FontStyles.Bold, TextAlignmentOptions.Left);
			text.color = WarningTextColor;
			text.enableWordWrapping = true;
			text.overflowMode = TextOverflowModes.Overflow;
			text.raycastTarget = false;
			SetStretchOffsets(text.rectTransform, 16f, 12f, 16f, 12f);

			_manifestWarningPanel.gameObject.SetActive(false);
		}

		private void UpdateManifestWarning(CustomMusicScoreManagerItem item)
		{
			if (_manifestWarningPanel == null)
			{
				return;
			}

			bool showWarning = HasOverlappingNotes(item);
			if (_manifestWarningPanel.gameObject.activeSelf == showWarning)
			{
				return;
			}

			_manifestWarningPanel.gameObject.SetActive(showWarning);
			if (_manifestFormScroll != null)
			{
				float formTopOffset = showWarning ? 48f + ManifestWarningHeight + 10f : 48f;
				SetStretchOffsets(_manifestFormScroll.GetComponent<RectTransform>(), 0f, 0f, 0f, formTopOffset);
			}
		}

		private static bool HasOverlappingNotes(CustomMusicScoreManagerItem item)
		{
			if (item?.Entry == null || !item.HasScore)
			{
				return false;
			}

			try
			{
				MusicScoreMakerData data = item.Entry.LoadScore();
				if (data?.NoteList == null || data.NoteList.Count == 0)
				{
					return false;
				}

				data.RecalculateInvalidPlacements();
				List<InvalidPlacementInfo> invalidPlacements = data.InvalidPlacements;
				if (invalidPlacements == null)
				{
					return false;
				}

				for (int i = 0; i < invalidPlacements.Count; i++)
				{
					InvalidPlacementInfo info = invalidPlacements[i];
					if (info != null && info.Type == InvalidPlacementType.LaneOverlap)
					{
						return true;
					}
				}
			}
			catch
			{
				// A broken score must not block selecting the entry.
			}

			return false;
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
				DestroyRow(row);
			}
			_rows.Clear();

			foreach (CustomMusicScoreManagerItem item in _items)
			{
				RowView row = CreateRow(_listContent, item);
				_rows.Add(row);
			}

			if (_listCountText != null)
			{
				_listCountText.text = _items.Count.ToString(CultureInfo.InvariantCulture);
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
			int index = _rows.Count + 1;
			CustomMusicScoreManifest manifest = item.Entry.Manifest;
			GameObject root = new GameObject("EntryCell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			RectTransform rect = root.GetComponent<RectTransform>();
			rect.sizeDelta = new Vector2(0f, 86f);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredHeight = 86f;
			layout.minHeight = 86f;

			Image image = root.GetComponent<Image>();
			image.color = CardSurface;
			ApplyRoundedSprite(image, ButtonCornerRadius);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.94f, 0.97f, 1f, 1f);
			colors.pressedColor = new Color(0.86f, 0.92f, 0.98f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(() => UpdateSelection(item));

			TextMeshProUGUI indexText = CreateText("Index", rect, index.ToString("D2", CultureInfo.InvariantCulture), 19, FontStyles.Bold, TextAlignmentOptions.Center);
			indexText.color = InkSoft;
			indexText.raycastTarget = false;
			SetAnchor(indexText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(42f, 0f));

			Image thumb = CreateImage("Thumbnail", rect, JacketFallbackColor);
			ApplyRoundedSprite(thumb, 14);
			thumb.raycastTarget = false;
			SetAnchor(thumb.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(62f, 62f));
			Sprite jacketSprite = LoadRoundedJacketSprite(item.Entry.JacketPath, 62, 14);
			if (jacketSprite != null)
			{
				thumb.sprite = jacketSprite;
				thumb.type = Image.Type.Simple;
				thumb.color = Color.white;
			}
			else
			{
				TextMeshProUGUI thumbNote = CreateText("Note", thumb.rectTransform, "♪", 26, FontStyles.Bold, TextAlignmentOptions.Center);
				thumbNote.color = AccentCyanDark;
				thumbNote.raycastTarget = false;
				Stretch(thumbNote.rectTransform);
			}

			string chartTitle = string.IsNullOrWhiteSpace(manifest.scoreTitle) ? manifest.title : manifest.scoreTitle;
			TextMeshProUGUI title = CreateText("Title", rect, chartTitle, 24, FontStyles.Bold, TextAlignmentOptions.Left);
			title.color = InkDark;
			title.raycastTarget = false;
			SetStretchTop(title.rectTransform, 134f, 13f, 170f, 34f);

			string metaText = string.IsNullOrWhiteSpace(manifest.title) ? L("WORD_CMS_UNTITLED") : manifest.title;
			if (!string.IsNullOrWhiteSpace(manifest.userName))
			{
				metaText += "  ·  " + manifest.userName;
			}
			TextMeshProUGUI meta = CreateText("Meta", rect, metaText, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			meta.color = InkMuted;
			meta.raycastTarget = false;
			SetStretchTop(meta.rectTransform, 134f, 49f, 170f, 26f);

			int difficultyIndex = GetDifficultyIndex(manifest.musicDifficultyType);
			string difficultyText = DifficultyDisplayNames[difficultyIndex];
			if (manifest.playLevel > 0)
			{
				difficultyText += " " + FormatLevelText(manifest.playLevel, manifest.playLevelPlus);
			}
			TextMeshProUGUI difficulty = CreateText("Difficulty", rect, difficultyText, 17, FontStyles.Bold, TextAlignmentOptions.Right);
			difficulty.color = DifficultyColors[difficultyIndex];
			difficulty.raycastTarget = false;
			SetAnchor(difficulty.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(150f, 28f));

			bool[] readyFlags = { item.HasManifest, item.HasScore, item.HasAudio, item.HasJacket };
			for (int i = 0; i < readyFlags.Length; i++)
			{
				Image dot = CreateImage("Dot", rect, readyFlags[i] ? AccentCyan : new Color32(130, 146, 180, 255));
				dot.sprite = GetCircleSprite();
				dot.type = Image.Type.Simple;
				dot.raycastTarget = false;
				SetAnchor(dot.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f - (readyFlags.Length - 1 - i) * 13f, 18f), new Vector2(7f, 7f));
			}

			return new RowView(root, image, item, jacketSprite);
		}

		private static void DestroyRow(RowView row)
		{
			if (row == null)
			{
				return;
			}

			if (row.JacketSprite != null)
			{
				Texture2D texture = row.JacketSprite.texture;
				Destroy(row.JacketSprite);
				if (texture != null)
				{
					Destroy(texture);
				}
			}

			if (row.Root != null)
			{
				Destroy(row.Root);
			}
		}

		private void UpdateSelection(CustomMusicScoreManagerItem item)
		{
			_selected = item;
			UpdateManifestWarning(item);
			foreach (RowView row in _rows)
			{
				row.Background.color = row.Item == item ? RowSelectedColor : CardSurface;
			}

			bool hasSelection = item != null;
			_editButton.interactable = hasSelection && item.IsReadyForEdit;
			_playButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_autoButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_duplicateButton.interactable = hasSelection;
			_deleteButton.interactable = hasSelection;
			_exportButton.interactable = hasSelection;
			_exportSusButton.interactable = hasSelection && item.HasScore;
			_saveManifestButton.interactable = hasSelection;
			_audioSelectButton.interactable = hasSelection;
			_jacketSelectButton.interactable = hasSelection;
			_scoreSelectButton.interactable = hasSelection;
			_videoSelectButton.interactable = hasSelection;
			SetFormInteractable(hasSelection);

			if (!hasSelection)
			{
				_detailTitle.text = L("WORD_CMS_SELECT_SCORE");
				_detailSubtitle.text = string.Empty;
				_detailMeta.text = string.Empty;
				_detailBadgeText.text = "No. —";
				_detailStatus.text = string.Empty;
				_detailStatusChip.gameObject.SetActive(false);
				_bestRecord = null;
				SetBestResultText(null);
				_bestResultPanel.gameObject.SetActive(false);
				ClearLoadedJacket();
				ClearForm();
				RefreshDifficultyCards();
				UpdateDifficultySummary();
				return;
			}

			CustomMusicScoreManifest manifest = item.Entry.Manifest;
			string chartTitle = string.IsNullOrWhiteSpace(manifest.scoreTitle) ? manifest.title : manifest.scoreTitle;
			string songTitle = manifest.title ?? string.Empty;
			string author = manifest.userName ?? string.Empty;
			_detailTitle.text = chartTitle;
			_detailSubtitle.text = string.Equals(songTitle, chartTitle, StringComparison.OrdinalIgnoreCase)
				? author
				: (string.IsNullOrEmpty(author) ? songTitle : songTitle + "  ·  " + author);
			_detailMeta.text = BuildCreditsLine(manifest, item);
			_detailBadgeText.text = "No. " + manifest.id;
			_detailStatusChip.gameObject.SetActive(true);
			_detailStatus.text = item.StatusText;
			bool ready = item.HasAudio && item.HasScore;
			_detailStatus.color = ready ? new Color32(158, 235, 211, 255) : new Color32(255, 214, 150, 255);
			_detailStatusChip.color = ready ? new Color32(34, 166, 110, 82) : new Color32(224, 146, 66, 82);
			_bestResultPanel.gameObject.SetActive(true);
			UpdateBestResult(manifest);
			LoadJacket(item.Entry.JacketPath);
			LoadForm(manifest);
			RefreshDifficultyCards();
			UpdateDifficultySummary();
		}

		private static string BuildCreditsLine(CustomMusicScoreManifest manifest, CustomMusicScoreManagerItem item)
		{
			List<string> parts = new List<string>();
			AddCredit(parts, L("WORD_CMS_FIELD_LYRICIST"), manifest.lyricist);
			AddCredit(parts, L("WORD_CMS_FIELD_COMPOSER"), manifest.composer);
			AddCredit(parts, L("WORD_CMS_FIELD_ARRANGER"), manifest.arranger);
			AddCredit(parts, L("WORD_CMS_FIELD_SINGER"), manifest.singer);
			if (parts.Count == 0)
			{
				parts.Add("ID " + manifest.id + "  ·  " + item.LastWriteTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
			}
			return string.Join("  ·  ", parts);
		}

		private static void AddCredit(List<string> parts, string label, string value)
		{
			if (!string.IsNullOrWhiteSpace(value))
			{
				parts.Add(label + " " + value.Trim());
			}
		}

		private void UpdateBestResult(CustomMusicScoreManifest manifest)
		{
			if (manifest != null && CustomMusicScorePlayHistoryStorage.TryLoadBestResult(manifest.id, out CustomMusicScorePlayHistoryRecord record))
			{
				_bestRecord = record;
				SetBestResultText(record);
				UpdateDifficultySummary();
				return;
			}

			_bestRecord = null;
			SetBestResultText(null);
			UpdateDifficultySummary();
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
			ExportSelectedNative(entry => CustomMusicScoreManagerService.ExportZip(entry));
#else
			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry);
			SetStatus(string.IsNullOrEmpty(path) ? L("WORD_CMS_STATUS_EXPORT_FAILED") : string.Format(L("WORD_CMS_STATUS_EXPORTED_FORMAT"), path));
#endif
		}

		private void ExportSelectedSus()
		{
			if (_selected == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string defaultName = _selected.Entry.Manifest.scoreTitle + "_" + _selected.Entry.Manifest.id;
			string destination = SaveStandaloneFile(L("WORD_CMS_DIALOG_EXPORT_SUS"), CustomMusicScoreStorage.RootDirectory, defaultName, "sus");
			if (string.IsNullOrEmpty(destination))
			{
				return;
			}

			string path = CustomMusicScoreManagerService.ExportSus(_selected.Entry, destination);
			SetStatus(string.IsNullOrEmpty(path) ? L("WORD_CMS_STATUS_EXPORT_FAILED") : string.Format(L("WORD_CMS_STATUS_EXPORTED_FORMAT"), path));
#elif UNITY_ANDROID || UNITY_IOS
			ExportSelectedNative(entry => CustomMusicScoreManagerService.ExportSus(entry));
#else
			string path = CustomMusicScoreManagerService.ExportSus(_selected.Entry);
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
		private void ExportSelectedNative(Func<CustomMusicScoreEntry, string> exportAction)
		{
			if (NativeFilePicker.IsFilePickerBusy())
			{
				SetStatus(L("WORD_CMS_STATUS_PICKER_BUSY"));
				return;
			}

			string path = _selected != null && exportAction != null ? exportAction(_selected.Entry) : null;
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
			if (TryParseLevelText(_levelInput.text, out int level, out bool levelPlus))
			{
				manifest.playLevel = level;
				manifest.playLevelPlus = levelPlus;
			}
			else if (string.IsNullOrWhiteSpace(_levelInput.text))
			{
				manifest.playLevelPlus = false;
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
			_levelInput.SetTextWithoutNotify(FormatLevelText(manifest.playLevel, manifest.playLevelPlus));
			SetDifficultyDropdownValue(manifest.musicDifficultyType);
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
			for (int i = 0; i < _difficultyButtons.Count; i++)
			{
				_difficultyButtons[i].interactable = interactable;
			}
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
			_difficultyIndex = GetDifficultyIndex(difficultyType);
			RefreshDifficultyCards();
			UpdateDifficultySummary();
		}

		private void CreateDifficultyCard(Transform parent, int index)
		{
			int cardIndex = index;
			Color32 difficultyColor = DifficultyColors[index];
			GameObject root = new GameObject("Difficulty_" + DifficultyDisplayNames[index], typeof(RectTransform), typeof(Image), typeof(Button));
			root.transform.SetParent(parent, false);

			bool initiallySelected = index == _difficultyIndex;
			Image fill = root.GetComponent<Image>();
			if (index == DifficultyTypes.Length - 1)
			{
				fill.sprite = GetAppendGradientSprite(DifficultyCardDefaultWidth, DifficultyCardHeight);
				fill.type = Image.Type.Simple;
				fill.color = new Color(1f, 1f, 1f, initiallySelected ? 1f : 0f);
			}
			else
			{
				Color startColor = difficultyColor;
				startColor.a = initiallySelected ? 1f : 0f;
				fill.color = startColor;
				ApplyRoundedSprite(fill, ButtonCornerRadius);
			}

			Button button = root.GetComponent<Button>();
			button.targetGraphic = fill;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
			colors.pressedColor = new Color(0.86f, 0.91f, 0.97f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(() => SetDifficultySelection(cardIndex));

			Image outline = CreateRoundedOutline("Outline", root.transform, initiallySelected ? Color.white : (Color)difficultyColor, ButtonCornerRadius, 2f);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);

			TextMeshProUGUI name = CreateText("Name", root.transform, DifficultyDisplayNames[index], 16, FontStyles.Bold, TextAlignmentOptions.Center);
			name.color = Color.white;
			name.raycastTarget = false;
			SetStretchTop(name.rectTransform, 4f, 9f, 4f, 24f);

			TextMeshProUGUI level = CreateText("Level", root.transform, "--", 28, FontStyles.Bold, TextAlignmentOptions.Center);
			level.color = new Color32(255, 255, 255, 214);
			level.raycastTarget = false;
			SetStretchTop(level.rectTransform, 4f, 34f, 4f, 38f);

			_difficultyButtons.Add(button);
			_difficultyCardFills.Add(fill);
			_difficultyCardOutlines.Add(outline);
			_difficultyCardNames.Add(name);
			_difficultyCardLevels.Add(level);
		}

		private void SetDifficultySelection(int index)
		{
			_difficultyIndex = Mathf.Clamp(index, 0, DifficultyTypes.Length - 1);
			RefreshDifficultyCards();
			UpdateDifficultySummary();
		}

		private void OnLevelInputChanged(string value)
		{
			RefreshDifficultyCards();
			UpdateDifficultySummary();
		}

		private string GetLevelInputText()
		{
			return _levelInput == null ? string.Empty : (_levelInput.text ?? string.Empty).Trim();
		}

		private static string FormatLevelText(int level, bool plus)
		{
			string text = level.ToString(CultureInfo.InvariantCulture);
			return plus ? text + "+" : text;
		}

		private static bool TryParseLevelText(string text, out int level, out bool plus)
		{
			level = 0;
			plus = false;
			if (string.IsNullOrWhiteSpace(text))
			{
				return false;
			}

			string trimmed = text.Trim();
			if (trimmed.EndsWith("+", StringComparison.Ordinal))
			{
				plus = true;
				trimmed = trimmed.Substring(0, trimmed.Length - 1).Trim();
			}

			return int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out level);
		}

		private void RefreshDifficultyCards()
		{
			string levelText = GetLevelInputText();
			for (int i = 0; i < _difficultyCardFills.Count; i++)
			{
				bool selected = i == _difficultyIndex;
				Color32 difficultyColor = DifficultyColors[i];
				Color fillColor = i == DifficultyTypes.Length - 1 ? Color.white : (Color)difficultyColor;
				fillColor.a = selected ? 1f : 0f;
				_difficultyCardFills[i].color = fillColor;
				_difficultyCardOutlines[i].gameObject.SetActive(true);
				_difficultyCardOutlines[i].color = selected ? Color.white : (Color)difficultyColor;
				_difficultyCardNames[i].color = Color.white;
				_difficultyCardLevels[i].color = selected ? Color.white : new Color32(255, 255, 255, 196);
				_difficultyCardLevels[i].text = selected ? (string.IsNullOrEmpty(levelText) ? "--" : levelText) : "--";
			}
		}

		private void UpdateDifficultySummary()
		{
			if (_difficultySummaryText == null)
			{
				return;
			}

			if (_selected == null)
			{
				_difficultySummaryText.text = string.Empty;
				return;
			}

			string levelText = GetLevelInputText();
			string levelPart = string.IsNullOrEmpty(levelText)
				? DifficultyDisplayNames[_difficultyIndex]
				: DifficultyDisplayNames[_difficultyIndex] + " Lv." + levelText;
			string recordPart = _bestRecord != null
				? L("WORD_CMS_BEST_RESULT") + " " + _bestRecord.totalScore.ToString("N0", CultureInfo.InvariantCulture)
				: L("WORD_CMS_NO_PLAY_RECORD");
			_difficultySummaryText.text = levelPart + "  ·  " + recordPart;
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
			Sprite jacket = LoadRoundedJacketSprite(path, 132, 20);
			if (jacket == null || _jacketImage == null)
			{
				if (jacket != null)
				{
					Texture2D texture = jacket.texture;
					Destroy(jacket);
					if (texture != null)
					{
						Destroy(texture);
					}
				}
				return;
			}

			_jacketSprite = jacket;
			_jacketImage.sprite = jacket;
			_jacketImage.type = Image.Type.Simple;
			_jacketImage.color = Color.white;
			if (_jacketNoteText != null)
			{
				_jacketNoteText.gameObject.SetActive(false);
			}
		}

		private void ClearLoadedJacket()
		{
			if (_jacketSprite != null)
			{
				Texture texture = _jacketSprite.texture;
				Destroy(_jacketSprite);
				if (texture != null)
				{
					Destroy(texture);
				}
				_jacketSprite = null;
			}

			if (_jacketImage != null)
			{
				ApplyRoundedSprite(_jacketImage, 20);
				_jacketImage.color = JacketFallbackColor;
				if (_jacketNoteText != null)
				{
					_jacketNoteText.gameObject.SetActive(true);
				}
			}
		}

		private static Sprite LoadRoundedJacketSprite(string path, int size, int radius)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return null;
			}

			byte[] bytes;
			try
			{
				bytes = File.ReadAllBytes(path);
			}
			catch
			{
				return null;
			}

			Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			try
			{
				if (!source.LoadImage(bytes))
				{
					return null;
				}
				return CreateRoundedJacketSprite(source, size, radius);
			}
			catch
			{
				return null;
			}
			finally
			{
				Destroy(source);
			}
		}

		private static Sprite CreateRoundedJacketSprite(Texture2D source, int size, int radius)
		{
			if (source == null || size <= 0)
			{
				return null;
			}

			int sourceWidth = source.width;
			int sourceHeight = source.height;
			Color[] sourcePixels = source.GetPixels();
			int crop = Mathf.Min(sourceWidth, sourceHeight);
			float offsetX = (sourceWidth - crop) * 0.5f;
			float offsetY = (sourceHeight - crop) * 0.5f;

			Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			texture.name = "RoundedJacket";
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			Color[] pixels = new Color[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float u = (x + 0.5f) / size;
					float v = (y + 0.5f) / size;
					Color color = SampleTextureBilinear(sourcePixels, sourceWidth, sourceHeight, offsetX + u * crop - 0.5f, offsetY + v * crop - 0.5f);
					color.a *= ComputeRoundedRectAlpha(x + 0.5f, y + 0.5f, size, size, radius, true, true);
					pixels[y * size + x] = color;
				}
			}
			texture.SetPixels(pixels);
			texture.Apply(false, false);
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
			sprite.name = "RoundedJacket";
			return sprite;
		}

		private static Color SampleTextureBilinear(Color[] pixels, int width, int height, float x, float y)
		{
			x = Mathf.Clamp(x, 0f, width - 1f);
			y = Mathf.Clamp(y, 0f, height - 1f);
			int x0 = Mathf.FloorToInt(x);
			int y0 = Mathf.FloorToInt(y);
			int x1 = Mathf.Min(x0 + 1, width - 1);
			int y1 = Mathf.Min(y0 + 1, height - 1);
			float tx = x - x0;
			float ty = y - y0;
			Color c00 = pixels[y0 * width + x0];
			Color c10 = pixels[y0 * width + x1];
			Color c01 = pixels[y1 * width + x0];
			Color c11 = pixels[y1 * width + x1];
			return Color.Lerp(Color.Lerp(c00, c10, tx), Color.Lerp(c01, c11, tx), ty);
		}

		private void SetStatus(string message)
		{
			if (_statusText != null)
			{
				_statusText.text = message ?? string.Empty;
			}
		}

		private void OpenGuide()
		{
			EnsureGuideOverlay();
			if (_guideOverlay == null)
			{
				return;
			}
			_guideOverlay.gameObject.SetActive(true);
			_guideOverlay.SetAsLastSibling();
			if (_guideScroll != null && _guideScroll.content != null)
			{
				Canvas.ForceUpdateCanvases();
				LayoutRebuilder.ForceRebuildLayoutImmediate(_guideScroll.content);
				_guideScroll.verticalNormalizedPosition = 1f;
			}
		}

		private void CloseGuide()
		{
			if (_guideOverlay != null)
			{
				_guideOverlay.gameObject.SetActive(false);
			}
		}

		private void EnsureGuideOverlay()
		{
			if (_guideOverlay != null)
			{
				return;
			}

			RectTransform root = GetComponent<RectTransform>();
			if (root == null)
			{
				return;
			}

			RectTransform overlay = CreatePanel("GuideOverlay", root, OverlayDimColor);
			Stretch(overlay);
			_guideOverlay = overlay;

			RectTransform dialogHolder = CreateRect("GuideDialog", overlay);
			SetAnchor(dialogHolder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(GuideDialogWidth, GuideDialogHeight));
			RectTransform dialog = CreateCardSurface(dialogHolder, DialogSurface, 14);

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_GUIDE", 36, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 32f, 24f, 240f, 52f);

			TextMeshProUGUI subtitle = CreateLocalizedText("Subtitle", dialog, "WORD_CMS_GUIDE_SUBTITLE", 20, FontStyles.Normal, TextAlignmentOptions.Left);
			subtitle.color = InkMuted;
			subtitle.raycastTarget = false;
			SetStretchTop(subtitle.rectTransform, 34f, 80f, 240f, 30f);

			Button closeButton = CreateLocalizedButton("CloseButton", dialog, "WORD_CMS_CLOSE", CloseGuide, 130f, 52f);
			SetAnchor(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(130f, 52f));
			StylePillButton(closeButton, CardSurface, OutlineColor, InkDark);

			ScrollRect scroll = CreateMaskedScrollRect("GuideScroll", dialog, out RectTransform content);
			_guideScroll = scroll;
			SetStretchOffsets(scroll.GetComponent<RectTransform>(), 28f, 22f, 28f, 122f);
			scroll.scrollSensitivity = 48f;
			VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
			layout.spacing = 14f;
			layout.padding = new RectOffset(6, 16, 4, 12);
			layout.childControlWidth = true;
			layout.childControlHeight = true;
			layout.childForceExpandWidth = true;
			layout.childForceExpandHeight = false;
			ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			for (int i = 0; i < GuideSectionKeys.Length; i++)
			{
				CreateGuideSection(content, GuideSectionKeys[i].TitleKey, GuideSectionKeys[i].BodyKey);
			}

			_guideOverlay.gameObject.SetActive(false);
		}

		private static void CreateGuideSection(RectTransform content, string titleKey, string bodyKey)
		{
			RectTransform section = CreateRoundedPanel("Section_" + titleKey, content, new Color32(255, 255, 255, 14), 10);
			Image outline = CreateRoundedOutline("Outline", section, OutlineColor, 10, 1f);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);
			LayoutElement outlineLayout = outline.gameObject.AddComponent<LayoutElement>();
			outlineLayout.ignoreLayout = true;

			VerticalLayoutGroup sectionLayout = section.gameObject.AddComponent<VerticalLayoutGroup>();
			sectionLayout.padding = new RectOffset(26, 26, 20, 22);
			sectionLayout.spacing = 10f;
			sectionLayout.childControlWidth = true;
			sectionLayout.childControlHeight = true;
			sectionLayout.childForceExpandWidth = true;
			sectionLayout.childForceExpandHeight = false;

			RectTransform header = CreateRect("Header", section);
			LayoutElement headerLayout = header.gameObject.AddComponent<LayoutElement>();
			headerLayout.minHeight = 34f;
			headerLayout.preferredHeight = 34f;

			Image bar = CreateRoundedImage("Accent", header, SettingsAccentColor, 2);
			bar.raycastTarget = false;
			SetAnchor(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(6f, 0f), new Vector2(7f, 26f));
			bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);

			TextMeshProUGUI heading = CreateLocalizedText("Title", header, titleKey, 25, FontStyles.Bold, TextAlignmentOptions.Left);
			heading.color = InkDark;
			heading.raycastTarget = false;
			SetStretchOffsets(heading.rectTransform, 24f, 0f, 0f, 0f);

			TextMeshProUGUI body = CreateLocalizedText("Body", section, bodyKey, 20, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			body.color = SlateLight;
			body.enableWordWrapping = true;
			body.overflowMode = TextOverflowModes.Overflow;
			body.raycastTarget = false;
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
			RefreshSekaiBestServerLabel();
			SekaiBestCatalog cachedCatalog = SekaiBestService.GetCachedCatalog(GetSekaiBestServer());
			if (cachedCatalog != null)
			{
				_sekaiBestCatalog = cachedCatalog;
			}
			if (_sekaiBestCatalog == null)
			{
				LoadSekaiBestCatalogAsync(false, _sekaiBestCts.Token).Forget();
			}
			else
			{
				RefreshSekaiBestSongList();
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_COUNT_SEARCH_FORMAT"), _sekaiBestCatalog.Musics.Count(x => SekaiBestService.IsMusicPlayable(_sekaiBestCatalog, x))));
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

			RectTransform overlay = CreatePanel("SekaiBestOverlay", root, OverlayDimColor);
			Stretch(overlay);
			_sekaiBestOverlay = overlay;

			RectTransform dialogHolder = CreateRect("SekaiBestDialog", overlay);
			SetAnchor(dialogHolder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320f, 860f));
			RectTransform dialog = CreateCardSurface(dialogHolder, DialogSurface, 14);

			TextMeshProUGUI title = CreateLocalizedText("Title", dialog, "WORD_CMS_SEKAI_BEST_TITLE", 36, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 32f, 24f, 390f, 52f);

			Button closeButton = CreateLocalizedButton("CloseButton", dialog, "WORD_CMS_CLOSE", CloseSekaiBestDialog, 130f, 52f);
			SetAnchor(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(130f, 52f));
			StylePillButton(closeButton, CardSurface, OutlineColor, InkDark);

			Button serverButton = CreateLocalizedButton("ServerButton", dialog, "WORD_CMS_SEKAI_BEST_SERVER", CycleSekaiBestServer, 210f, 52f);
			SetAnchor(serverButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -24f), new Vector2(210f, 52f));
			StylePillButton(serverButton, AccentCyanSoft, OutlineColor, AccentCyanDark);
			_sekaiBestServerButton = serverButton;
			_sekaiBestServerLabel = serverButton.GetComponentInChildren<TextMeshProUGUI>();
			RefreshSekaiBestServerLabel();

			Image searchBox = CreateImage("SearchBox", dialog, InputBackground);
			ApplyRoundedSprite(searchBox, 14);
			SetStretchTop(searchBox.rectTransform, 32f, 96f, 270f, 60f);
			Image searchOutline = CreateRoundedOutline("Outline", searchBox.rectTransform, OutlineColor, 14, 1f);
			searchOutline.raycastTarget = false;
			Stretch(searchOutline.rectTransform);
			RectTransform searchTextArea = CreateRect("TextArea", searchBox.rectTransform);
			searchTextArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(searchTextArea, 16f, 6f, 16f, 6f);

			TextMeshProUGUI searchText = CreateText("Text", searchTextArea, string.Empty, 24, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchText.rectTransform, 4f, 0f, 4f, 0f);
			searchText.raycastTarget = false;
			TextMeshProUGUI searchPlaceholder = CreateLocalizedText("Placeholder", searchTextArea, "WORD_CMS_SEKAI_BEST_SEARCH_PLACEHOLDER", 24, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(searchPlaceholder.rectTransform, 4f, 0f, 4f, 0f);
			searchPlaceholder.color = InkSoft;
			searchPlaceholder.raycastTarget = false;

			_sekaiBestSearchInput = searchBox.gameObject.AddComponent<TMP_InputField>();
			_sekaiBestSearchInput.textViewport = searchTextArea;
			_sekaiBestSearchInput.textComponent = searchText;
			_sekaiBestSearchInput.placeholder = searchPlaceholder;
			_sekaiBestSearchInput.targetGraphic = searchBox;
			_sekaiBestSearchInput.onValueChanged.AddListener(value => RefreshSekaiBestSongList());

			_sekaiBestRefreshButton = CreateLocalizedButton("RefreshButton", dialog, "WORD_CMS_SEKAI_BEST_REFRESH", RefreshSekaiBestCatalog, 220f, 60f);
			SetAnchor(_sekaiBestRefreshButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -96f), new Vector2(220f, 60f));
			StylePillButton(_sekaiBestRefreshButton, AccentCyanSoft, OutlineColor, AccentCyanDark);

			ScrollRect listScroll = CreateScrollRect("SekaiBestSongScroll", dialog, out _sekaiBestListContent);
			SetStretchOffsets(listScroll.GetComponent<RectTransform>(), 32f, 96f, 540f, 178f);

			_sekaiBestEmptyText = CreateLocalizedText("EmptyText", dialog, "WORD_CMS_SEKAI_BEST_LOADING", 24, FontStyles.Normal, TextAlignmentOptions.Center);
			_sekaiBestEmptyText.color = InkMuted;
			_sekaiBestEmptyText.raycastTarget = false;
			SetStretchOffsets(_sekaiBestEmptyText.rectTransform, 32f, 96f, 540f, 178f);

			RectTransform detail = CreateRoundedPanel("SekaiBestDetail", dialog, new Color32(255, 255, 255, 14), 10);
			SetStretchOffsets(detail, 800f, 96f, 32f, 178f);
			Image detailOutline = CreateRoundedOutline("Outline", detail, OutlineColor, 10, 1f);
			detailOutline.raycastTarget = false;
			Stretch(detailOutline.rectTransform);
			detailOutline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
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
			hint.color = InkMuted;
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
			_sekaiBestStatusText.color = InkMuted;
			_sekaiBestStatusText.raycastTarget = false;
			SetStretchBottom(_sekaiBestStatusText.rectTransform, 32f, 24f, 420f, 48f);

			_sekaiBestFetchButton = CreateLocalizedButton("FetchButton", dialog, "WORD_CMS_SEKAI_BEST_DOWNLOAD", StartSekaiBestImport, 360f, 60f);
			SetAnchor(_sekaiBestFetchButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 24f), new Vector2(360f, 60f));
			StylePillButton(_sekaiBestFetchButton, AccentCyan, new Color32(255, 255, 255, 190), Color.white);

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

		private string GetSekaiBestServer()
		{
			string[] servers = SekaiBestService.Servers;
			int index = Mathf.Clamp(_sekaiBestServerIndex, 0, servers.Length - 1);
			return SekaiBestService.NormalizeServer(servers[index]);
		}

		private void RefreshSekaiBestServerLabel()
		{
			if (_sekaiBestServerLabel != null)
			{
				_sekaiBestServerLabel.text = L("WORD_CMS_SEKAI_BEST_SERVER") + ": " + GetSekaiBestServer().ToUpperInvariant();
			}
		}

		private void CycleSekaiBestServer()
		{
			if (_sekaiBestLoading || _sekaiBestImporting)
			{
				return;
			}
			int serverCount = SekaiBestService.Servers.Length;
			if (serverCount <= 1)
			{
				return;
			}

			_sekaiBestServerIndex = (_sekaiBestServerIndex + 1) % serverCount;
			RefreshSekaiBestServerLabel();
			_sekaiBestVideoCheckGeneration++;
			_sekaiBestSelectedMusic = null;
			_sekaiBestDifficulties = Array.Empty<SekaiBestDifficulty>();
			_sekaiBestDifficultyIndex = 0;
			_sekaiBestVocals = Array.Empty<SekaiBestVocal>();
			_sekaiBestVocalIndex = 0;
			_sekaiBestHasVideo = false;
			_sekaiBestIncludeVideo = true;
			_sekaiBestCatalog = SekaiBestService.GetCachedCatalog(GetSekaiBestServer());
			_sekaiBestCts?.Cancel();
			_sekaiBestCts?.Dispose();
			_sekaiBestCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			UpdateSekaiBestDetail();
			if (_sekaiBestCatalog == null)
			{
				LoadSekaiBestCatalogAsync(false, _sekaiBestCts.Token).Forget();
			}
			else
			{
				RefreshSekaiBestSongList();
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_COUNT_SEARCH_FORMAT"), _sekaiBestCatalog.Musics.Count(x => SekaiBestService.IsMusicPlayable(_sekaiBestCatalog, x))));
			}
			UpdateSekaiBestButtons();
		}

		private async UniTask LoadSekaiBestCatalogAsync(bool forceReload, CancellationToken token)
		{
			int generation = ++_sekaiBestLoadGeneration;
			string server = GetSekaiBestServer();
			_sekaiBestLoading = true;
			UpdateSekaiBestButtons();
			SetSekaiBestStatus(forceReload ? L("WORD_CMS_SEKAI_BEST_STATUS_REFRESHING") : L("WORD_CMS_SEKAI_BEST_STATUS_LOADING"));
			try
			{
				SekaiBestCatalog catalog = await SekaiBestService.LoadCatalogAsync(server, forceReload, token);
				if (generation != _sekaiBestLoadGeneration)
				{
					return;
				}
				if (catalog == null)
				{
					throw new InvalidOperationException(L("WORD_CMS_SEKAI_BEST_STATUS_EMPTY_LIST"));
				}
				_sekaiBestCatalog = catalog;
				RefreshSekaiBestSongList();
				int playableCount = catalog.Musics.Count(x => SekaiBestService.IsMusicPlayable(catalog, x));
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_COUNT_FORMAT"), playableCount, Math.Min(playableCount, SekaiBestMaxListCount)));
			}
			catch (OperationCanceledException)
			{
			}
			catch (Exception exception)
			{
				if (generation != _sekaiBestLoadGeneration)
				{
					return;
				}
				SetSekaiBestStatus(string.Format(L("WORD_CMS_SEKAI_BEST_STATUS_LOAD_FAILED_FORMAT"), exception.Message));
				if (_sekaiBestEmptyText != null)
				{
					_sekaiBestEmptyText.text = L("WORD_CMS_SEKAI_BEST_STATUS_LOAD_FAILED");
					_sekaiBestEmptyText.gameObject.SetActive(true);
				}
			}
			finally
			{
				if (generation == _sekaiBestLoadGeneration)
				{
					_sekaiBestLoading = false;
					UpdateSekaiBestButtons();
				}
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
			IEnumerable<SekaiBestMusic> source = _sekaiBestCatalog.Musics.Where(x => SekaiBestService.IsMusicPlayable(_sekaiBestCatalog, x));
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
			image.color = CardSurface;
			ApplyRoundedSprite(image, ButtonCornerRadius);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.94f, 0.97f, 1f, 1f);
			colors.pressedColor = new Color(0.86f, 0.92f, 0.98f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(() => SelectSekaiBestMusic(music));

			TextMeshProUGUI title = CreateText("Title", root.transform, music.title, 24, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(title.rectTransform, 18f, 10f, 18f, 36f);

			string composer = string.IsNullOrWhiteSpace(music.composer) ? L("WORD_CMS_SEKAI_BEST_UNKNOWN_COMPOSER") : music.composer;
			TextMeshProUGUI meta = CreateText("Meta", root.transform, "#" + music.id.ToString(CultureInfo.InvariantCulture) + "  ·  " + composer + "  ·  " + FormatSekaiBestSeconds(music.secForMusicScoreMaker), 18, FontStyles.Normal, TextAlignmentOptions.Left);
			meta.color = InkMuted;
			SetStretchTop(meta.rectTransform, 18f, 48f, 18f, 30f);
			return new SekaiBestRowView(root, image, music);
		}

		private void UpdateSekaiBestRowSelection()
		{
			foreach (SekaiBestRowView row in _sekaiBestRowViews)
			{
				if (row.Background != null)
				{
					row.Background.color = row.Music == _sekaiBestSelectedMusic ? RowSelectedColor : CardSurface;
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
				string url = await SekaiBestService.FindVideoUrlAsync(GetSekaiBestServer(), _sekaiBestCatalog, musicId, vocalId, token);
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
			if (_sekaiBestServerButton != null)
			{
				_sekaiBestServerButton.interactable = !busy && SekaiBestService.Servers.Length > 1;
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
				CustomMusicScoreEntry entry = await SekaiBestService.ImportFromSekaiBestAsync(GetSekaiBestServer(), music, difficulty, vocal, includeVideo, SetSekaiBestStatus, token);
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

		private static TMP_InputField CreateInputField(Transform parent, string wordingKey)
		{
			Button actionButton;
			return CreateInputField(parent, wordingKey, null, out actionButton);
		}

		private static TMP_InputField CreateInputField(
			Transform parent,
			string wordingKey,
			UnityEngine.Events.UnityAction onClick,
			out Button actionButton)
		{
			actionButton = null;
			GameObject root = new GameObject(wordingKey + "Input", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.AddComponent<LayoutElement>();
			layoutElement.preferredHeight = ManifestFieldHeight;
			layoutElement.minHeight = ManifestFieldHeight;
			VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
			vertical.spacing = 7f;
			vertical.padding = new RectOffset(0, 0, 0, 0);
			vertical.childControlWidth = true;
			vertical.childControlHeight = false;
			vertical.childForceExpandHeight = false;

			TextMeshProUGUI labelText = CreateLocalizedText("Label", root.transform, wordingKey, 19, FontStyles.Bold, TextAlignmentOptions.Left);
			labelText.color = InkDark;
			labelText.raycastTarget = false;
			labelText.rectTransform.sizeDelta = new Vector2(0f, 26f);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
			fieldObject.transform.SetParent(root.transform, false);
			RectTransform fieldRect = fieldObject.GetComponent<RectTransform>();
			fieldRect.sizeDelta = new Vector2(0f, ManifestFieldControlHeight);
			Image fieldImage = fieldObject.GetComponent<Image>();
			fieldImage.color = InputBackground;
			ApplyRoundedSprite(fieldImage, 10);

			Image fieldOutline = CreateRoundedOutline("Outline", fieldRect, OutlineColor, 10, 1f);
			fieldOutline.raycastTarget = false;
			Stretch(fieldOutline.rectTransform);

			RectTransform textArea = CreateRect("Text Area", fieldRect);
			textArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(textArea, 14f, 6f, onClick == null ? 14f : 104f, 6f);

			TextMeshProUGUI text = CreateText("Text", textArea, string.Empty, 20, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(text.rectTransform, 2f, 0f, 2f, 0f);
			text.color = InkDark;
			text.raycastTarget = false;

			TextMeshProUGUI placeholderText = CreateLocalizedText("Placeholder", textArea, wordingKey, 20, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(placeholderText.rectTransform, 2f, 0f, 2f, 0f);
			placeholderText.color = InkSoft;
			placeholderText.raycastTarget = false;

			if (onClick != null)
			{
				GameObject actionObject = new GameObject("SelectButton", typeof(RectTransform), typeof(Image), typeof(Button));
				actionObject.transform.SetParent(fieldRect, false);
				RectTransform actionRect = actionObject.GetComponent<RectTransform>();
				SetAnchor(actionRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-5f, 0f), new Vector2(94f, -10f));

				Image actionImage = actionObject.GetComponent<Image>();
				actionImage.color = ClearButtonFill;
				ApplyRoundedSprite(actionImage, ButtonCornerRadius);
				actionButton = actionObject.GetComponent<Button>();
				actionButton.targetGraphic = actionImage;
				actionButton.transition = Selectable.Transition.ColorTint;
				ColorBlock colors = actionButton.colors;
				colors.normalColor = Color.white;
				colors.highlightedColor = new Color(0.86f, 0.94f, 0.98f, 1f);
				colors.pressedColor = new Color(0.74f, 0.87f, 0.95f, 1f);
				colors.selectedColor = Color.white;
				colors.disabledColor = new Color(0.6f, 0.64f, 0.72f, 0.35f);
				colors.fadeDuration = 0.08f;
				actionButton.colors = colors;
				actionButton.onClick.AddListener(onClick);

				TextMeshProUGUI actionLabel = CreateLocalizedText("Label", actionRect, "WORD_CMS_IMPORT_FILE", 16, FontStyles.Bold, TextAlignmentOptions.Center);
				actionLabel.color = ClearButtonText;
				actionLabel.enableWordWrapping = false;
				actionLabel.overflowMode = TextOverflowModes.Ellipsis;
				Stretch(actionLabel.rectTransform);
			}

			TMP_InputField input = fieldObject.GetComponent<TMP_InputField>();
			input.textViewport = textArea;
			input.textComponent = text;
			input.placeholder = placeholderText;
			input.targetGraphic = fieldImage;
			return input;
		}

		private static Button CreateFormButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
		{
			GameObject root = new GameObject(name + "Cell", typeof(RectTransform), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.GetComponent<LayoutElement>();
			layoutElement.preferredHeight = SecondaryActionHeight + 10f;
			layoutElement.minHeight = SecondaryActionHeight + 10f;

			GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
			buttonObject.transform.SetParent(root.transform, false);
			RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
			SetStretchOffsets(buttonRect, 0f, 5f, 0f, 5f);

			Image image = buttonObject.GetComponent<Image>();
			image.color = CardSurface;
			ApplyRoundedSprite(image, ButtonCornerRadius);
			Button button = buttonObject.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.94f, 0.97f, 1f, 1f);
			colors.pressedColor = new Color(0.86f, 0.92f, 0.98f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(onClick);
			StylePillButton(button, CardSurface, OutlineColor, InkDark);

			TextMeshProUGUI text = CreateText("Label", buttonRect, label, 18, FontStyles.Bold, TextAlignmentOptions.Center);
			text.color = InkDark;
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
			image.color = ClearButtonFill;
			ApplyRoundedSprite(image, ButtonCornerRadius);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
			colors.pressedColor = new Color(0.86f, 0.92f, 0.98f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.76f, 0.77f, 0.84f, 0.6f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			button.onClick.AddListener(onClick);

			TextMeshProUGUI text = CreateText("Label", rect, label, 20, FontStyles.Bold, TextAlignmentOptions.Center);
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			text.raycastTarget = false;
			Stretch(text.rectTransform);

			StylePillButton(button, ClearButtonFill, OutlineColor, ClearButtonText);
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

			Image viewportImage = CreateImage("Viewport", root.transform, Color.clear);
			RectMask2D mask = viewportImage.gameObject.AddComponent<RectMask2D>();
			mask.padding = Vector4.zero;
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
			root.GetComponent<Image>().color = Color.clear;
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

		private static void BuildBackdrop(RectTransform root)
		{
			RectTransform backdrop = CreateRect("Backdrop", root);
			Stretch(backdrop);
			backdrop.SetAsFirstSibling();
			backdrop.gameObject.AddComponent<RectMask2D>();

			Sprite photo = GetBackdropPhotoSprite();
			if (photo != null)
			{
				Image photoImage = CreateImage("BackdropPhoto", backdrop, Color.white);
				photoImage.sprite = photo;
				photoImage.type = Image.Type.Simple;
				photoImage.preserveAspect = false;
				photoImage.raycastTarget = false;
				Stretch(photoImage.rectTransform);
				return;
			}

			Image fallback = CreateImage("Fallback", backdrop, BgLavender);
			fallback.raycastTarget = false;
			Stretch(fallback.rectTransform);
		}

		private static Sprite GetBackdropPhotoSprite()
		{
			if (_backdropPhotoSprite != null)
			{
				return _backdropPhotoSprite;
			}

			Texture2D texture = Resources.Load<Texture2D>("cms_background");
			if (texture == null)
			{
				return null;
			}
			_backdropPhotoSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
			_backdropPhotoSprite.name = "CMSBackground";
			_backdropPhotoSprite.hideFlags = HideFlags.HideAndDontSave;
			return _backdropPhotoSprite;
		}

		private static RectTransform CreateSectionHeader(Transform parent, string key, float rightPadding)
		{
			RectTransform header = CreateRect("SectionHeader", parent);
			header.sizeDelta = new Vector2(0f, 32f);
			LayoutElement layout = header.gameObject.AddComponent<LayoutElement>();
			layout.preferredHeight = 32f;
			layout.minHeight = 32f;
			layout.flexibleWidth = 1f;

			Image bar = CreateRoundedImage("Accent", header, SettingsAccentColor, 2);
			bar.raycastTarget = false;
			SetAnchor(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(8f, 0f), new Vector2(5f, 22f));
			bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);

			TextMeshProUGUI title = CreateLocalizedText("Title", header, key, 21, FontStyles.Bold, TextAlignmentOptions.Left);
			title.color = InkDark;
			title.raycastTarget = false;
			SetStretchOffsets(title.rectTransform, 20f, 0f, rightPadding, 0f);
			return header;
		}

		private static GridLayoutGroup CreateDifficultyGrid(Transform parent)
		{
			RectTransform grid = CreateRect("DifficultyGrid", parent);
			GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
			layout.cellSize = new Vector2(DifficultyCardDefaultWidth, DifficultyCardHeight);
			layout.spacing = new Vector2(DifficultyCardSpacing, DifficultyCardSpacing);
			layout.startAxis = GridLayoutGroup.Axis.Horizontal;
			layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
			layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			layout.constraintCount = 3;
			layout.childAlignment = TextAnchor.UpperLeft;
			ContentSizeFitter fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			return layout;
		}

		private void CreateBestResultPanel(Transform parent)
		{
			_bestResultPanel = CreateRoundedPanel("BestResult", parent, AccentCyanSoft, 8);
			_bestResultPanel.sizeDelta = new Vector2(0f, 114f);
			LayoutElement panelLayout = _bestResultPanel.gameObject.AddComponent<LayoutElement>();
			panelLayout.minHeight = 114f;
			panelLayout.preferredHeight = 114f;
			Image outline = CreateRoundedOutline("Outline", _bestResultPanel, OutlineColor, 8, 1f);
			outline.raycastTarget = false;
			Stretch(outline.rectTransform);
			outline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
			VerticalLayoutGroup layout = _bestResultPanel.gameObject.AddComponent<VerticalLayoutGroup>();
			layout.padding = new RectOffset(16, 16, 10, 12);
			layout.spacing = 4f;
			layout.childControlWidth = true;
			layout.childControlHeight = false;
			layout.childForceExpandWidth = true;
			layout.childForceExpandHeight = false;

			TextMeshProUGUI title = CreateLocalizedText("Title", _bestResultPanel, "WORD_CMS_BEST_RESULT", 17, FontStyles.Bold, TextAlignmentOptions.Left);
			title.color = AccentCyanDark;
			title.raycastTarget = false;
			AddFixedHeight(title.gameObject, 22f);

			RectTransform content = CreateRect("Content", _bestResultPanel);
			AddFixedHeight(content.gameObject, 66f);
			HorizontalLayoutGroup columns = content.gameObject.AddComponent<HorizontalLayoutGroup>();
			columns.spacing = 16f;
			columns.childAlignment = TextAnchor.UpperLeft;
			columns.childControlWidth = true;
			columns.childControlHeight = true;
			columns.childForceExpandWidth = true;
			columns.childForceExpandHeight = true;

			_bestResultLeftText = CreateText("Left", content, string.Empty, 15, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			_bestResultLeftText.color = InkDark;
			_bestResultLeftText.raycastTarget = false;
			_bestResultLeftText.enableWordWrapping = false;
			_bestResultLeftText.overflowMode = TextOverflowModes.Overflow;
			_bestResultRightText = CreateText("Right", content, string.Empty, 15, FontStyles.Normal, TextAlignmentOptions.TopLeft);
			_bestResultRightText.color = InkDark;
			_bestResultRightText.raycastTarget = false;
			_bestResultRightText.enableWordWrapping = false;
			_bestResultRightText.overflowMode = TextOverflowModes.Overflow;
		}

		private void CreateSecondaryActions(Transform parent)
		{
			RectTransform grid = CreateRect("SecondaryActions", parent);
			_secondaryActionsLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
			_secondaryActionsLayout.cellSize = new Vector2(180f, SecondaryActionHeight);
			_secondaryActionsLayout.spacing = new Vector2(10f, 10f);
			_secondaryActionsLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
			_secondaryActionsLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
			_secondaryActionsLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			_secondaryActionsLayout.constraintCount = 2;
			_secondaryActionsLayout.childAlignment = TextAnchor.UpperLeft;
			ContentSizeFitter fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_duplicateButton = CreateLocalizedButton("DuplicateButton", grid, "WORD_CMS_DUPLICATE", DuplicateSelected, 180f, SecondaryActionHeight);
			StylePillButton(_duplicateButton, CardSurface, OutlineColor, InkDark);
			_exportButton = CreateLocalizedButton("ExportButton", grid, "WORD_CMS_EXPORT_ZIP", ExportSelected, 180f, SecondaryActionHeight);
			StylePillButton(_exportButton, CardSurface, OutlineColor, InkDark);
			_exportSusButton = CreateLocalizedButton("ExportSusButton", grid, "WORD_CMS_EXPORT_SUS", ExportSelectedSus, 180f, SecondaryActionHeight);
			StylePillButton(_exportSusButton, CardSurface, OutlineColor, InkDark);
			_deleteButton = CreateLocalizedButton("DeleteButton", grid, "WORD_CMS_DELETE", DeleteSelected, 180f, SecondaryActionHeight);
			StylePillButton(_deleteButton, CardSurface, new Color32(236, 168, 184, 255), DangerColor);
		}

		private static void AddFixedHeight(GameObject target, float height)
		{
			if (target == null)
			{
				return;
			}
			RectTransform rect = target.GetComponent<RectTransform>();
			if (rect != null)
			{
				rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
			}
			LayoutElement layout = target.GetComponent<LayoutElement>() ?? target.AddComponent<LayoutElement>();
			layout.minHeight = height;
			layout.preferredHeight = height;
		}

		private static RectTransform CreateCardSurface(RectTransform holder, Color32 surfaceColor, int radius)
		{
			Image surface = CreateRoundedImage("Surface", holder, surfaceColor, radius);
			Stretch(surface.rectTransform);
			return surface.rectTransform;
		}

		private static Image CreateRoundedImage(string name, Transform parent, Color32 color, int radius, bool roundTop = true, bool roundBottom = true)
		{
			Image image = CreateImage(name, parent, color);
			ApplyRoundedSprite(image, radius, roundTop, roundBottom);
			return image;
		}

		private static Image CreateRoundedOutline(string name, Transform parent, Color32 color, int radius, float thickness, bool roundTop = true, bool roundBottom = true)
		{
			Image image = CreateImage(name, parent, color);
			ApplyRoundedOutlineSprite(image, radius, thickness, roundTop, roundBottom);
			return image;
		}

		private static RectTransform CreateRoundedPanel(string name, Transform parent, Color32 color, int radius, bool roundTop = true, bool roundBottom = true)
		{
			Image image = CreateRoundedImage(name, parent, color, radius, roundTop, roundBottom);
			return image.rectTransform;
		}

		private static void ApplyRoundedSprite(Image image, int radius, bool roundTop = true, bool roundBottom = true)
		{
			if (image == null)
			{
				return;
			}
			image.sprite = GetRoundedSprite(radius, roundTop, roundBottom);
			image.type = Image.Type.Sliced;
			ApplyRoundedPixelsPerUnit(image);
		}

		private static void ApplyRoundedOutlineSprite(Image image, int radius, float thickness, bool roundTop = true, bool roundBottom = true)
		{
			if (image == null)
			{
				return;
			}
			image.sprite = GetRoundedOutlineSprite(radius, Mathf.Max(1, Mathf.RoundToInt(thickness)), roundTop, roundBottom);
			image.type = Image.Type.Sliced;
			ApplyRoundedPixelsPerUnit(image);
		}

		private static void ApplyRoundedPixelsPerUnit(Image image)
		{
			if (image == null)
			{
				return;
			}

			// Generated sprites use 100 pixels per unit. The game canvas uses a different
			// reference value, so sliced corners must be rescaled to keep their pixel size.
			Canvas canvas = image.canvas;
			float referencePixelsPerUnit = canvas != null ? canvas.referencePixelsPerUnit : 100f;
			image.pixelsPerUnitMultiplier = Mathf.Clamp(referencePixelsPerUnit / 100f, 0.01f, 100f);
		}

		private static void StylePillButton(Button button, Color32 fill, Color32 outline, Color32 labelColor)
		{
			if (button == null)
			{
				return;
			}

			// Every standard button is white with 20% opacity. Difficulty cards keep their own colors.
			fill = ClearButtonFill;
			labelColor = ClearButtonText;

			Image image = button.GetComponent<Image>();
			if (image != null)
			{
				image.color = fill;
				ApplyRoundedSprite(image, ButtonCornerRadius);
			}

			// Tint the fill so hover, press and disabled states stay visible without a border.
			button.targetGraphic = image;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(0.86f, 0.94f, 1f, 1f);
			colors.pressedColor = new Color(0.7f, 0.82f, 0.95f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.6f, 0.64f, 0.72f, 0.35f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;

			TextMeshProUGUI[] labels = button.GetComponentsInChildren<TextMeshProUGUI>(true);
			foreach (TextMeshProUGUI label in labels)
			{
				label.color = labelColor;
			}
		}

		internal static Sprite GetRoundedSprite(int radius, bool roundTop = true, bool roundBottom = true)
		{
			radius = Mathf.Max(1, radius);
			string key = "fill_" + radius.ToString(CultureInfo.InvariantCulture) + (roundTop ? "_t" : "_f") + (roundBottom ? "_t" : "_f");
			if (RoundedSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
			{
				return cached;
			}

			int size = radius * 2 + 4;
			int border = radius + 1;
			Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			texture.name = key;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			texture.hideFlags = HideFlags.HideAndDontSave;
			Color32[] pixels = new Color32[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float alpha = ComputeRoundedRectAlpha(x + 0.5f, y + 0.5f, size, size, radius, roundTop, roundBottom);
					pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(false, false);
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
			sprite.name = key;
			sprite.hideFlags = HideFlags.HideAndDontSave;
			RoundedSpriteCache[key] = sprite;
			return sprite;
		}

		private static Sprite GetRoundedOutlineSprite(int radius, int thickness, bool roundTop = true, bool roundBottom = true)
		{
			radius = Mathf.Max(1, radius);
			thickness = Mathf.Max(1, thickness);
			string key = "ring_" + radius.ToString(CultureInfo.InvariantCulture) + "_" + thickness.ToString(CultureInfo.InvariantCulture) + (roundTop ? "_t" : "_f") + (roundBottom ? "_t" : "_f");
			if (RoundedSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
			{
				return cached;
			}

			int size = radius * 2 + 4;
			int border = radius + 1;
			Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			texture.name = key;
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			texture.hideFlags = HideFlags.HideAndDontSave;
			Color32[] pixels = new Color32[size * size];
			float topRadius = roundTop ? radius : 0f;
			float bottomRadius = roundBottom ? radius : 0f;
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float distance = RoundedRectDistance(x + 0.5f, y + 0.5f, size, size, topRadius, topRadius, bottomRadius, bottomRadius);
					float outer = Mathf.Clamp01(distance + 0.5f);
					float inner = Mathf.Clamp01(distance - thickness + 0.5f);
					float alpha = Mathf.Clamp01(outer - inner);
					pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(false, false);
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
			sprite.name = key;
			sprite.hideFlags = HideFlags.HideAndDontSave;
			RoundedSpriteCache[key] = sprite;
			return sprite;
		}

		private static Sprite GetAppendGradientSprite(float width, float height)
		{
			const int scale = 2;
			int pixelWidth = Mathf.Max(8, Mathf.RoundToInt(width * scale));
			int pixelHeight = Mathf.Max(8, Mathf.RoundToInt(height * scale));
			if (AppendGradientSpriteCache.TryGetValue(pixelWidth, out Sprite cached) && cached != null)
			{
				return cached;
			}

			Texture2D texture = new Texture2D(pixelWidth, pixelHeight, TextureFormat.RGBA32, false);
			texture.name = "AppendGradient";
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			texture.hideFlags = HideFlags.HideAndDontSave;
			Color32[] pixels = new Color32[pixelWidth * pixelHeight];
			float cornerRadius = ButtonCornerRadius * scale;
			float gradientDivisor = Mathf.Max(1f, pixelWidth + pixelHeight - 2f);
			for (int y = 0; y < pixelHeight; y++)
			{
				for (int x = 0; x < pixelWidth; x++)
				{
					float t = Mathf.Clamp01((x + (pixelHeight - 1 - y)) / gradientDivisor);
					Color32 color = Color32.Lerp(AppendGradientStart, AppendGradientEnd, t);
					float alpha = ComputeRoundedRectAlpha(x + 0.5f, y + 0.5f, pixelWidth, pixelHeight, cornerRadius, true, true);
					pixels[y * pixelWidth + x] = new Color32(color.r, color.g, color.b, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(false, false);
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, pixelWidth, pixelHeight), new Vector2(0.5f, 0.5f), 100f);
			sprite.name = "AppendGradient";
			sprite.hideFlags = HideFlags.HideAndDontSave;
			AppendGradientSpriteCache[pixelWidth] = sprite;
			return sprite;
		}

		private static Sprite GetCircleSprite()
		{
			if (_circleSprite != null)
			{
				return _circleSprite;
			}

			const int size = 64;
			float center = size * 0.5f;
			Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
			texture.name = "Circle";
			texture.wrapMode = TextureWrapMode.Clamp;
			texture.filterMode = FilterMode.Bilinear;
			texture.hideFlags = HideFlags.HideAndDontSave;
			Color32[] pixels = new Color32[size * size];
			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					float dx = x + 0.5f - center;
					float dy = y + 0.5f - center;
					float alpha = Mathf.Clamp01(center - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
					pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
				}
			}
			texture.SetPixels32(pixels);
			texture.Apply(false, false);
			_circleSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
			_circleSprite.name = "Circle";
			_circleSprite.hideFlags = HideFlags.HideAndDontSave;
			return _circleSprite;
		}

		private static float ComputeRoundedRectAlpha(float x, float y, float width, float height, float radius, bool roundTop, bool roundBottom)
		{
			float topRadius = roundTop ? radius : 0f;
			float bottomRadius = roundBottom ? radius : 0f;
			float distance = RoundedRectDistance(x, y, width, height, topRadius, topRadius, bottomRadius, bottomRadius);
			return Mathf.Clamp01(distance + 0.5f);
		}

		private static float RoundedRectDistance(float x, float y, float width, float height, float topLeftRadius, float topRightRadius, float bottomRightRadius, float bottomLeftRadius)
		{
			float distance = Mathf.Min(Mathf.Min(x, width - x), Mathf.Min(y, height - y));
			if (topLeftRadius > 0f && x < topLeftRadius && y > height - topLeftRadius)
			{
				float dx = topLeftRadius - x;
				float dy = y - (height - topLeftRadius);
				distance = topLeftRadius - Mathf.Sqrt(dx * dx + dy * dy);
			}
			else if (topRightRadius > 0f && x > width - topRightRadius && y > height - topRightRadius)
			{
				float dx = x - (width - topRightRadius);
				float dy = y - (height - topRightRadius);
				distance = topRightRadius - Mathf.Sqrt(dx * dx + dy * dy);
			}
			else if (bottomRightRadius > 0f && x > width - bottomRightRadius && y < bottomRightRadius)
			{
				float dx = x - (width - bottomRightRadius);
				float dy = bottomRightRadius - y;
				distance = bottomRightRadius - Mathf.Sqrt(dx * dx + dy * dy);
			}
			else if (bottomLeftRadius > 0f && x < bottomLeftRadius && y < bottomLeftRadius)
			{
				float dx = bottomLeftRadius - x;
				float dy = bottomLeftRadius - y;
				distance = bottomLeftRadius - Mathf.Sqrt(dx * dx + dy * dy);
			}
			return distance;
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
			tmp.color = InkDark;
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

		private sealed class SettingsColumn
		{
			public RectTransform Root { get; }

			public float Width { get; }

			public float Y { get; private set; }

			public SettingsColumn(RectTransform parent, string name, float x, float width)
			{
				Root = CreateRect(name, parent);
				SetAnchor(Root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(width, 0f));
				Width = width;
				Y = 0f;
			}

			public void Space(float height)
			{
				Y += height;
			}

			public RectTransform Add(string name, float height, float gapAfter = 0f)
			{
				RectTransform rect = CreateRect(name, Root);
				SetAnchor(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -Y), new Vector2(Width, height));
				Y += height + gapAfter;
				return rect;
			}
		}

		private sealed class SettingsNavView
		{
			public Button Button { get; }

			public Image Background { get; }

			public Image Outline { get; }

			public TextMeshProUGUI Label { get; }

			public SettingsNavView(Button button, Image background, Image outline, TextMeshProUGUI label)
			{
				Button = button;
				Background = background;
				Outline = outline;
				Label = label;
			}
		}

		private sealed class SettingsSegmentedView
		{
			public Image[] Fills;

			public TextMeshProUGUI[] Labels;

			public Button[] Buttons;

			public int Selected;
		}

		private sealed class SettingsSwitchView
		{
			public Image Track { get; }

			public RectTransform Knob { get; }

			public bool Value { get; set; }

			public SettingsSwitchView(Image track, RectTransform knob, bool value)
			{
				Track = track;
				Knob = knob;
				Value = value;
			}
		}

		private sealed class SettingsSliderView
		{
			public Slider Slider { get; }

			public TextMeshProUGUI ValueText { get; }

			public float Value { get; set; }

			public SettingsSliderView(Slider slider, TextMeshProUGUI valueText, float value)
			{
				Slider = slider;
				ValueText = valueText;
				Value = value;
			}
		}

		private sealed class RowView
		{
			public GameObject Root { get; }

			public Image Background { get; }

			public CustomMusicScoreManagerItem Item { get; }

			public Sprite JacketSprite { get; }

			public RowView(GameObject root, Image background, CustomMusicScoreManagerItem item, Sprite jacketSprite)
			{
				Root = root;
				Background = background;
				Item = item;
				JacketSprite = jacketSprite;
			}
		}
	}
}
