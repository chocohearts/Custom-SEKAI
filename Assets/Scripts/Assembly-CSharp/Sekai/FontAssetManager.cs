using System.Collections.Generic;
using CP;
using TMPro;
using UnityEngine;

namespace Sekai
{
	public sealed class FontAssetManager : SingletonMonoBehaviour<FontAssetManager>
	{
		private const string BaseFontEbPath = "font/FOT-RodinNTLGPro-EB SDF_Base";

		private const string DynamicFontEbPath = "font/FOT-RodinNTLGPro-EB SDF_Dynamic";

		private const string BaseFontDbPath = "font/FOT-RodinNTLGPro-DB SDF_Base";

		private const string DynamicFontDbPath = "font/FOT-RodinNTLGPro-DB SDF_Dynamic";

		private const string RodinFontDbPath = "font/rodin/FOT-RodinNTLGPro-DB";

		private const string RodinFontEbPath = "font/rodin/FOT-RodinNTLGPro-EB";

		private const string RodinFontMPath = "font/rodin/FOT-RodinNTLGPro-M";

		private TMP_FontAsset _baseFontEB;

		private TMP_FontAsset _dynamicFontEB;

		private TMP_FontAsset _baseFontDB;

		private TMP_FontAsset _dynamicFontDB;

		private TMP_FontAsset _rodinFontDB;

		private TMP_FontAsset _rodinFontEB;

		private TMP_FontAsset _rodinFontM;

		private bool _isOnDemandFontSetup;

		private readonly List<TMP_FontAsset> _loadedOnDemandAssets = new List<TMP_FontAsset>();

		private bool _isInitialized;

		private bool _isDynamicFontAssetReset;

		protected override void OnInitialize()
		{
			base.OnInitialize();
			if (_isInitialized)
			{
				return;
			}

			_baseFontEB = Resources.Load<TMP_FontAsset>(BaseFontEbPath);
			ClearFallbackFontAsset(_baseFontEB);
			_dynamicFontEB = Resources.Load<TMP_FontAsset>(DynamicFontEbPath);

			_baseFontDB = Resources.Load<TMP_FontAsset>(BaseFontDbPath);
			ClearFallbackFontAsset(_baseFontDB);
			_dynamicFontDB = Resources.Load<TMP_FontAsset>(DynamicFontDbPath);

			_rodinFontDB = CreateRuntimeFontAsset(RodinFontDbPath, _dynamicFontDB);
			_rodinFontEB = CreateRuntimeFontAsset(RodinFontEbPath, _dynamicFontEB);
			_rodinFontM = CreateRuntimeFontAsset(RodinFontMPath, _dynamicFontDB);

			_isInitialized = true;
		}

		public TMP_FontAsset RodinFontAssetDB
		{
			get
			{
				EnsureInitialized();
				return _rodinFontDB;
			}
		}

		public TMP_FontAsset RodinFontAssetEB
		{
			get
			{
				EnsureInitialized();
				return _rodinFontEB;
			}
		}

		public TMP_FontAsset RodinFontAssetM
		{
			get
			{
				EnsureInitialized();
				return _rodinFontM;
			}
		}

		public TMP_FontAsset MediumFontAsset
		{
			get
			{
				EnsureInitialized();
				return _rodinFontM;
			}
		}

		private void EnsureInitialized()
		{
			if (!_isInitialized)
			{
				OnInitialize();
			}
		}

		private TMP_FontAsset CreateRuntimeFontAsset(string path, TMP_FontAsset cjkFallbackFontAsset)
		{
			Font sourceFont = Resources.Load<Font>(path);
			if (sourceFont == null)
			{
				return null;
			}

			// The Rodin weights ship as OTF only, so build dynamic TMP assets from
			// them at runtime and keep a CJK font as fallback for missing glyphs.
			TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont);
			if (fontAsset != null)
			{
				fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
				AddFallbackFontAsset(fontAsset, cjkFallbackFontAsset);
			}

			return fontAsset;
		}

		public override void OnFinalize()
		{
			UnloadOnDemandFontAsset();
			UnloadDynamicFontAsset();
			UnloadBaseFontAsset();
			_isInitialized = false;
			_isDynamicFontAssetReset = false;
		}

		public void SetupBuiltinFontAsset()
		{
			if (!_isInitialized)
			{
				OnInitialize();
			}

			UnloadOnDemandFontAsset();
			ResetDynamicFontAssets();

			// Rodin comes first so Latin and Japanese use the real font. The CJK
			// font stays behind it for glyphs Rodin does not have.
			ClearPrimaryFontAssetData(_baseFontEB);
			ClearFallbackFontAsset(_baseFontEB);
			AddFallbackFontAsset(_baseFontEB, _rodinFontEB);
			AddFallbackFontAsset(_baseFontEB, _dynamicFontEB);

			ClearPrimaryFontAssetData(_baseFontDB);
			ClearFallbackFontAsset(_baseFontDB);
			AddFallbackFontAsset(_baseFontDB, _rodinFontDB);
			AddFallbackFontAsset(_baseFontDB, _dynamicFontDB);

			_isOnDemandFontSetup = false;
		}

		public void SetupOnDemandFontAsset()
		{
			// The original swaps in AssetBundle-loaded on-demand fonts here.
			// OpenSekai currently ships the builtin font atlases locally, so this
			// keeps the same fallback shape until the on-demand font bundle path is restored.
			SetupBuiltinFontAsset();
		}

		private void ResetDynamicFontAssets()
		{
			if (_isDynamicFontAssetReset)
			{
				return;
			}

			// Dynamic TMP font assets can retain runtime character tables while their
			// atlas texture still points at the copied project PNG. Clear them before
			// fallback setup so TMP regenerates glyphs for local text.
			ClearDynamicFontAssetData(_dynamicFontEB);
			ClearDynamicFontAssetData(_dynamicFontDB);
			_isDynamicFontAssetReset = true;
		}

		private void ClearPrimaryFontAssetData(TMP_FontAsset fontAsset)
		{
			if (fontAsset == null)
			{
				return;
			}

			// Keep the original prefab/font references intact, but make the base
			// Rodin assets act as empty shells so text resolves through the
			// dynamic fallback chain instead of the baked atlas.
			fontAsset.ClearFontAssetData(false);
		}

		private void ClearDynamicFontAssetData(TMP_FontAsset fontAsset)
		{
			if (fontAsset == null)
			{
				return;
			}

			fontAsset.ClearFontAssetData(false);
		}

		private void ClearFallbackFontAsset(TMP_FontAsset fontAsset)
		{
			if (fontAsset == null)
			{
				return;
			}

			if (fontAsset.fallbackFontAssetTable == null)
			{
				fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
				return;
			}

			fontAsset.fallbackFontAssetTable.Clear();
		}

		private void AddFallbackFontAsset(TMP_FontAsset fontAsset, TMP_FontAsset fallbackFontAsset)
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

		private void UnloadBaseFontAsset()
		{
			ClearFallbackFontAsset(_baseFontEB);
			ClearFallbackFontAsset(_baseFontDB);
			_baseFontEB = null;
			_baseFontDB = null;
		}

		private void UnloadDynamicFontAsset()
		{
			_dynamicFontEB = null;
			_dynamicFontDB = null;
			_rodinFontDB = null;
			_rodinFontEB = null;
			_rodinFontM = null;
		}

		private void UnloadOnDemandFontAsset()
		{
			foreach (TMP_FontAsset fontAsset in _loadedOnDemandAssets)
			{
				if (fontAsset != null)
				{
					Resources.UnloadAsset(fontAsset);
				}
			}

			_loadedOnDemandAssets.Clear();
			_isOnDemandFontSetup = false;
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
		}

		public FontAssetManager()
		{
		}
	}
}
