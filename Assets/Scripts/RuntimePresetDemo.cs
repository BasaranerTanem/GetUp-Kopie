using Synty.SidekickCharacters.API;
using Synty.SidekickCharacters.Database;
using Synty.SidekickCharacters.Database.DTO;
using Synty.SidekickCharacters.Enums;
using Synty.SidekickCharacters.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Random = UnityEngine.Random;

namespace Synty.SidekickCharacters.Demo
{
    /// <summary>
    ///     An example script to show how to interact with the Sidekick API in regards to presets at runtime.
    /// </summary>
    public class RuntimePresetDemo : MonoBehaviour
    {
        private readonly string _OUTPUT_MODEL_NAME = "Sidekick Character";

        private Dictionary<string, SidekickPartPreset> _availableUpperBodyPresetDictionary = new Dictionary<string, SidekickPartPreset>();
        private Dictionary<string, SidekickPartPreset> _availableLowerBodyPresetDictionary = new Dictionary<string, SidekickPartPreset>();
        private List<SidekickColorPreset> _availableColorPresets = new List<SidekickColorPreset>();
        private List<SidekickColorPreset> _availableSkinColorPresets = new List<SidekickColorPreset>();

        private int _currentUpperBodyPresetIndex = 0;
        private int _currentLowerBodyPresetIndex = 0;
        private int _currentColorPresetIndex = 0;
        private int _currentSkinColorPresetIndex = 0;

        private DatabaseManager _dbManager;
        private SidekickRuntime _sidekickRuntime;

        public Vector3 spawnPosition = new Vector3(1f, 0f, 2f);

        public Slider bodySizeSlider;
        public Slider bodyTypeSlider;

        public Slider muscleMassSlider;

        [SerializeField]
        [Tooltip("Exclude backpacks, shoulder attachments, and elbow attachments from upper-body presets.")]
        private bool excludeUpperBodyAttachments = true;

        [Tooltip("Prefab path that will be created when saving the current character.")]
        public string savedCharacterPrefabPath = "Assets/Prefabs/SavedSidekickCharacter.prefab";

        private float _bodySizeHeavyBlendValue;
        private float _bodySizeSkinnyBlendValue;
        private float _bodyTypeBlendValue;
        private float _muscleMassBlendValue;
        private GameObject _currentCharacter;



        private Dictionary<CharacterPartType, Dictionary<string, SidekickPart>> _partLibrary;

        private string headPartName = "";
        private string hairPartName = "";
        private string eyebrowLeftPartName = "";
        private string eyebrowRightPartName = "";
        private string nosePartName = "";
        private string eyeLeftPartName = "";
        private string eyeRightPartName = "";
        private string earLeftPartName = "";
        private string earRightPartName = "";

        private List<string> _headPartNames = new List<string>();
        private List<string> _hairPartNames = new List<string>();
        private List<string> _eyebrowLeftPartNames = new List<string>();
        private List<string> _nosePartNames = new List<string>();
        private List<string> _eyeLeftPartNames = new List<string>();
        private List<string> _earLeftPartNames = new List<string>();

        private int _currentHeadPartIndex = 0;
        private int _currentHairPartIndex = 0;
        private int _currentEyebrowLeftIndex = 0;
        private int _currentNosePartIndex = 0;
        private int _currentEyeLeftIndex = 0;
        private int _currentEarLeftIndex = 0;

        [SerializeField] private string savedCharacterFileName = "SavedSidekickCharacter.json";

        private string SavedCharacterPath =>
            Path.Combine(Application.persistentDataPath, savedCharacterFileName);

        [Serializable]
        private class SavedCharacterData
        {
            public int upperBodyPresetIndex;
            public int lowerBodyPresetIndex;
            public int colorPresetIndex;
            public int skinColorPresetIndex;

            public string headPartName;
            public string hairPartName;
            public string eyebrowLeftPartName;
            public string nosePartName;
            public string eyeLeftPartName;
            public string earLeftPartName;

            public float bodySizeHeavyBlendValue;
            public float bodySizeSkinnyBlendValue;
            public float bodyTypeBlendValue;
            public float muscleMassBlendValue;
        }

        //public TextMeshProUGUI _loadingText;

        /// <inheritdoc cref="Start"/>
        async void Start()
        {

            Debug.Log("RuntimePresetDemo Start called.");

            string dbPath = System.IO.Path.Combine(
                Application.persistentDataPath,
                "Side_Kick_Data.db"
            );

            Debug.Log("Persistent path: " + Application.persistentDataPath);

            if (System.IO.File.Exists(dbPath))
            {
                Debug.Log("Sidekick DB exists: " + dbPath);
                Debug.Log("Sidekick DB size: " + new System.IO.FileInfo(dbPath).Length + " bytes");
            }
            else
            {
                Debug.LogWarning("Sidekick DB does not exist at: " + dbPath);
            }

            _dbManager = new DatabaseManager();

            GameObject model = Resources.Load<GameObject>("Meshes/SK_BaseModel");
            Material material = Resources.Load<Material>("Materials/M_BaseMaterial");
            Debug.Log("Base model loaded? " + (model != null));
            Debug.Log("Material loaded? " + (material != null));

            _sidekickRuntime = new SidekickRuntime(model, material, null, _dbManager);
            await SidekickRuntime.PopulateToolData(_sidekickRuntime);
            _partLibrary = _sidekickRuntime.MappedPartDictionary;
            Debug.Log("MappedPartDictionary is null? " + (_partLibrary == null));
            Debug.Log("MappedPartDictionary count: " + (_partLibrary == null ? -1 : _partLibrary.Count));

            // Get the "Modern - civilians" filter
            SidekickPresetFilter filter = SidekickPresetFilter.GetByTerm(_dbManager, "Modern - Civilians");
            List<SidekickPartPreset> filteredPresets = null;
            if (_sidekickRuntime.MappedPresetFilterDictionary.TryGetValue(filter.Term, out List<SidekickPartPreset> fps))
            {
                filteredPresets = fps;
                Debug.Log("Filtered presets count: " + filteredPresets.Count);
            }
            else
            {
                Debug.LogWarning("Filter 'Modern - civilians' not found or no presets associated.");
            }

            foreach (PartGroup partGroup in Enum.GetValues(typeof(PartGroup)))
            {
                // only filter head part presets by species
                List<SidekickPartPreset> presets = SidekickPartPreset.GetAllByGroup(_dbManager, partGroup);
                if (filteredPresets != null)
                {
                    presets = presets.Where(p => filteredPresets.Contains(p)).ToList();
                }
                List<string> presetNames = new List<string>();
                if (presets.Count < 1)
                {
                    Debug.LogWarning("No parts found for " + partGroup + " after filtering. Please add at least 1 Sidekicks content pack or check the filter.");
                    continue;
                }

                foreach (SidekickPartPreset preset in presets)
                {
                    if (preset.HasAllPartsAvailable(_dbManager))
                    {
                        switch (partGroup)
                        {

                            case PartGroup.UpperBody:
                                _availableUpperBodyPresetDictionary.Add(preset.Name, preset);
                                break;

                            case PartGroup.LowerBody:
                                _availableLowerBodyPresetDictionary.Add(preset.Name, preset);
                                break;
                        }
                        presetNames.Add(preset.Name);
                    }
                }
            }


            // An example of how to retrieve color presets from the database. To retrieve presets for other areas of the material, use the ColorGroup
            // enum to retrieve other presets.
            _availableColorPresets = SidekickColorPreset.GetAllByColorGroupAndSpecies(_dbManager, ColorGroup.Outfits, SidekickSpecies.GetByName(_dbManager, "Human"));
            _availableSkinColorPresets = SidekickColorPreset.GetAllByColorGroupAndSpecies(_dbManager, ColorGroup.Species, SidekickSpecies.GetByName(_dbManager, "Human"));

            Debug.Log("===== SIDEKICK DEBUG START =====");

            Debug.Log("UpperBody presets loaded: " + _availableUpperBodyPresetDictionary.Count);
            Debug.Log("LowerBody presets loaded: " + _availableLowerBodyPresetDictionary.Count);
            Debug.Log("Color presets loaded: " + _availableColorPresets.Count);
            Debug.Log("Skin color presets loaded: " + _availableSkinColorPresets.Count);

            LogDict("UpperBody", _availableUpperBodyPresetDictionary);
            LogDict("LowerBody", _availableLowerBodyPresetDictionary);

            Debug.Log("Part library groups:");
            foreach (var group in _partLibrary)
            {
                Debug.Log($"Part type: {group.Key}, count: {group.Value.Count}");
            }

            PopulateHeadPartOptions();

            Debug.Log("===== SIDEKICK DEBUG END =====");

            bool loadedSavedCharacter = TryLoadCharacterFromJson();

            if (!loadedSavedCharacter)
            {
                _currentUpperBodyPresetIndex = Random.Range(0, _availableUpperBodyPresetDictionary.Count);
                _currentLowerBodyPresetIndex = Random.Range(0, _availableLowerBodyPresetDictionary.Count);

                if (_availableColorPresets.Count > 0)
                {
                    _currentColorPresetIndex = Random.Range(0, _availableColorPresets.Count);
                }
                else
                {
                    Debug.LogError("RuntimePresetDemo cannot pick color preset because none were loaded.");
                }

                if (_availableSkinColorPresets.Count > 0)
                {
                    _currentSkinColorPresetIndex = Random.Range(0, _availableSkinColorPresets.Count);
                }
                else
                {
                    Debug.LogError("RuntimePresetDemo cannot pick skin color preset because none were loaded.");
                }
            }

            //Listen for slider changes
            bodySizeSlider.onValueChanged.AddListener(SetBodySize);
            bodyTypeSlider.onValueChanged.AddListener(SetBodyType);
            muscleMassSlider.onValueChanged.AddListener(SetMuscleMass);


            Debug.Log("RuntimePresetDemo calling UpdateModel.");
            UpdateModel();

            // Apply initial blend values
            ApplyBlendValues();


        }

        private void SetMuscleMass(float newValue)
        {
            _muscleMassBlendValue = newValue;
            _sidekickRuntime.MusclesBlendValue = newValue;

            ApplyBlendValues();
        }

        public void SetBodySize(float newValue)
        {
            if (newValue > 0)
            {
                _bodySizeHeavyBlendValue = newValue;
                _bodySizeSkinnyBlendValue = 0;
                _sidekickRuntime.BodySizeHeavyBlendValue = newValue;
                _sidekickRuntime.BodySizeSkinnyBlendValue = 0;
            }
            else if (newValue < 0)
            {
                _bodySizeHeavyBlendValue = 0;
                _bodySizeSkinnyBlendValue = -newValue;
                _sidekickRuntime.BodySizeHeavyBlendValue = 0;
                _sidekickRuntime.BodySizeSkinnyBlendValue = -newValue;
            }
            else
            {
                _bodySizeHeavyBlendValue = 0;
                _bodySizeSkinnyBlendValue = 0;
                _sidekickRuntime.BodySizeHeavyBlendValue = 0;
                _sidekickRuntime.BodySizeSkinnyBlendValue = 0;
            }

            ApplyBlendValues();
        }


        public void SetBodyType(float newValue)
        {
            _bodyTypeBlendValue = newValue;
            _sidekickRuntime.BodyTypeBlendValue = newValue;

            ApplyBlendValues();
        }

        private void ApplyBlendValues()
        {
            if (_currentCharacter == null)
            {
                return;
            }

            _sidekickRuntime.UpdateBlendShapes(_currentCharacter);
            _sidekickRuntime.ProcessRigMovementOnBlendShapeChange(SidekickBlendShapeRigMovement.GetAllForProcessing(_dbManager));
            _sidekickRuntime.ProcessBoneMovement(_currentCharacter);
        }

        private void LogDict(string name, Dictionary<string, SidekickPartPreset> dict)
        {
            Debug.Log($"{name} count: {dict.Count}");

            foreach (string key in dict.Keys)
            {
                Debug.Log($"{name} preset: {key}");
            }
        }

        private void PopulateHeadPartOptions()
        {
            _headPartNames = GetSortedPartNames(CharacterPartType.Head);
            _hairPartNames = GetSortedPartNames(CharacterPartType.Hair);
            _eyebrowLeftPartNames = GetSortedPartNames(CharacterPartType.EyebrowLeft);
            _nosePartNames = GetSortedPartNames(CharacterPartType.Nose);
            _eyeLeftPartNames = GetSortedPartNames(CharacterPartType.EyeLeft);
            _earLeftPartNames = GetSortedPartNames(CharacterPartType.EarLeft);

            if (_headPartNames.Count > 0 && string.IsNullOrEmpty(headPartName))
            {
                headPartName = _headPartNames[0];
            }

            if (_hairPartNames.Count > 0 && string.IsNullOrEmpty(hairPartName))
            {
                hairPartName = _hairPartNames[0];
            }

            if (_eyebrowLeftPartNames.Count > 0 && string.IsNullOrEmpty(eyebrowLeftPartName))
            {
                eyebrowLeftPartName = _eyebrowLeftPartNames[0];
            }

            if (_nosePartNames.Count > 0 && string.IsNullOrEmpty(nosePartName))
            {
                nosePartName = _nosePartNames[0];
            }

            if (_eyeLeftPartNames.Count > 0 && string.IsNullOrEmpty(eyeLeftPartName))
            {
                eyeLeftPartName = _eyeLeftPartNames[0];
            }

            if (_earLeftPartNames.Count > 0 && string.IsNullOrEmpty(earLeftPartName))
            {
                earLeftPartName = _earLeftPartNames[0];
            }

            SyncRightSideFromLeftSelection();
        }

        private List<string> GetSortedPartNames(CharacterPartType partType)
        {
            if (_partLibrary == null || !_partLibrary.TryGetValue(partType, out var partDictionary))
            {
                return new List<string>();
            }

            return partDictionary.Keys.OrderBy(x => x).ToList();
        }

        private void SyncRightSideFromLeftSelection()
        {
            eyebrowRightPartName = FindMatchingRightPart(CharacterPartType.EyebrowRight, eyebrowLeftPartName);
            eyeRightPartName = FindMatchingRightPart(CharacterPartType.EyeRight, eyeLeftPartName);
            earRightPartName = FindMatchingRightPart(CharacterPartType.EarRight, earLeftPartName);
        }

        private string FindMatchingRightPart(CharacterPartType rightType, string leftPartName)
        {
            if (string.IsNullOrEmpty(leftPartName) || _partLibrary == null || !_partLibrary.TryGetValue(rightType, out var rightDictionary))
            {
                return string.Empty;
            }

            // If there is only one matching right-side part available,
            // use it as the default choice instead of trying to derive a name.
            if ((rightType == CharacterPartType.EyeRight || rightType == CharacterPartType.EarRight) && rightDictionary.Count == 1)
            {
                return rightDictionary.Keys.First();
            }

            if (rightType == CharacterPartType.EyebrowRight)
            {
                string eyebrowCandidate = FindMatchingEyebrowRightName(leftPartName);
                if (!string.IsNullOrEmpty(eyebrowCandidate) && rightDictionary.ContainsKey(eyebrowCandidate))
                {
                    return eyebrowCandidate;
                }
            }

            if (rightType == CharacterPartType.EarRight)
            {
                string earCandidate = FindMatchingEarRightName(leftPartName);
                if (!string.IsNullOrEmpty(earCandidate) && rightDictionary.ContainsKey(earCandidate))
                {
                    return earCandidate;
                }
            }

            return string.Empty;
        }

        private string FindMatchingEarRightName(string leftPartName)
        {
            if (leftPartName.Contains("_07EARL_") || leftPartName.EndsWith("_07EARL__HU01", StringComparison.OrdinalIgnoreCase))
            {
                return leftPartName.Replace("_07EARL_", "_08EARR_")
                    .Replace("_07EARL_HU01", "_08EARR_HU01");
            }

            return string.Empty;
        }


        private string FindMatchingEyebrowRightName(string leftPartName)
        {
            if (leftPartName.Contains("_03EBRL_") || leftPartName.EndsWith("_03EBRL_HU01", StringComparison.OrdinalIgnoreCase))
            {
                return leftPartName.Replace("_03EBRL_", "_04EBRR_")
                    .Replace("_03EBRL", "_04EBRR");
            }

            return string.Empty;
        }
        private void AddHeadParts(List<SkinnedMeshRenderer> partsToUse)
        {
            AddPartByName(CharacterPartType.Head, headPartName, partsToUse, true);
            AddPartByName(CharacterPartType.Hair, hairPartName, partsToUse);
            AddPartByName(CharacterPartType.EyebrowLeft, eyebrowLeftPartName, partsToUse);
            AddPartByName(CharacterPartType.EyebrowRight, eyebrowRightPartName, partsToUse);
            AddPartByName(CharacterPartType.Nose, nosePartName, partsToUse);
            AddPartByName(CharacterPartType.EyeLeft, eyeLeftPartName, partsToUse);
            AddPartByName(CharacterPartType.EyeRight, eyeRightPartName, partsToUse);
            AddPartByName(CharacterPartType.EarLeft, earLeftPartName, partsToUse);
            AddPartByName(CharacterPartType.EarRight, earRightPartName, partsToUse);
        }

        private void AddPartByName(CharacterPartType partType, string partName, List<SkinnedMeshRenderer> partsToUse, bool required = false)
        {
            if (string.IsNullOrEmpty(partName))
            {
                if (required)
                {
                    Debug.LogError($"Manual head part setup requires a '{partType}' name.");
                }
                return;
            }

            if (_partLibrary == null || !_partLibrary.TryGetValue(partType, out var partDictionary))
            {
                Debug.LogError($"Part library missing type: {partType}");
                return;
            }

            if (!partDictionary.TryGetValue(partName, out SidekickPart part))
            {
                Debug.LogError($"Manual head part not found: {partName} for {partType}");
                return;
            }

            GameObject partModel = part.GetPartModel();
            if (partModel == null)
            {
                Debug.LogError($"Manual head part model could not be loaded: {partName}");
                return;
            }

            SkinnedMeshRenderer renderer = partModel.GetComponentInChildren<SkinnedMeshRenderer>();
            if (renderer == null)
            {
                Debug.LogError($"Manual head part has no SkinnedMeshRenderer: {partName}");
                return;
            }

            partsToUse.Add(renderer);
        }



        public void ForwardHeadPart()
        {
            if (_headPartNames.Count == 0)
            {
                return;
            }
            Debug.Log("forwarding head part. Current index: " + _currentHeadPartIndex);

            _currentHeadPartIndex = (_currentHeadPartIndex + 1) % _headPartNames.Count;
            headPartName = _headPartNames[_currentHeadPartIndex];
            UpdateModel();
        }

        public void BackwardHeadPart()
        {
            if (_headPartNames.Count == 0)
            {
                return;
            }

            _currentHeadPartIndex--;
            if (_currentHeadPartIndex < 0)
            {
                _currentHeadPartIndex = _headPartNames.Count - 1;
            }

            headPartName = _headPartNames[_currentHeadPartIndex];
            UpdateModel();
        }

        public void ForwardHairPart()
        {
            if (_hairPartNames.Count == 0)
            {
                return;
            }

            _currentHairPartIndex = (_currentHairPartIndex + 1) % _hairPartNames.Count;
            hairPartName = _hairPartNames[_currentHairPartIndex];
            UpdateModel();
        }

        public void BackwardHairPart()
        {
            if (_hairPartNames.Count == 0)
            {
                return;
            }

            _currentHairPartIndex--;
            if (_currentHairPartIndex < 0)
            {
                _currentHairPartIndex = _hairPartNames.Count - 1;
            }

            hairPartName = _hairPartNames[_currentHairPartIndex];
            UpdateModel();
        }

        public void ForwardEyebrowLeftPart()
        {
            if (_eyebrowLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEyebrowLeftIndex = (_currentEyebrowLeftIndex + 1) % _eyebrowLeftPartNames.Count;
            eyebrowLeftPartName = _eyebrowLeftPartNames[_currentEyebrowLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        public void BackwardEyebrowLeftPart()
        {
            if (_eyebrowLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEyebrowLeftIndex--;
            if (_currentEyebrowLeftIndex < 0)
            {
                _currentEyebrowLeftIndex = _eyebrowLeftPartNames.Count - 1;
            }

            eyebrowLeftPartName = _eyebrowLeftPartNames[_currentEyebrowLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        public void ForwardNosePart()
        {
            if (_nosePartNames.Count == 0)
            {
                return;
            }

            _currentNosePartIndex = (_currentNosePartIndex + 1) % _nosePartNames.Count;
            nosePartName = _nosePartNames[_currentNosePartIndex];
            UpdateModel();
        }

        public void BackwardNosePart()
        {
            if (_nosePartNames.Count == 0)
            {
                return;
            }

            _currentNosePartIndex--;
            if (_currentNosePartIndex < 0)
            {
                _currentNosePartIndex = _nosePartNames.Count - 1;
            }

            nosePartName = _nosePartNames[_currentNosePartIndex];
            UpdateModel();
        }

        public void ForwardEyeLeftPart()
        {
            if (_eyeLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEyeLeftIndex = (_currentEyeLeftIndex + 1) % _eyeLeftPartNames.Count;
            eyeLeftPartName = _eyeLeftPartNames[_currentEyeLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        public void BackwardEyeLeftPart()
        {
            if (_eyeLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEyeLeftIndex--;
            if (_currentEyeLeftIndex < 0)
            {
                _currentEyeLeftIndex = _eyeLeftPartNames.Count - 1;
            }

            eyeLeftPartName = _eyeLeftPartNames[_currentEyeLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        public void ForwardEarLeftPart()
        {
            if (_earLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEarLeftIndex = (_currentEarLeftIndex + 1) % _earLeftPartNames.Count;
            earLeftPartName = _earLeftPartNames[_currentEarLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        public void BackwardEarLeftPart()
        {
            if (_earLeftPartNames.Count == 0)
            {
                return;
            }

            _currentEarLeftIndex--;
            if (_currentEarLeftIndex < 0)
            {
                _currentEarLeftIndex = _earLeftPartNames.Count - 1;
            }

            earLeftPartName = _earLeftPartNames[_currentEarLeftIndex];
            SyncRightSideFromLeftSelection();
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for the Upper Body Preset.
        /// </summary>
        public void ForwardUpperBodyPreset()
        {
            _currentUpperBodyPresetIndex++;
            if (_currentUpperBodyPresetIndex >= _availableUpperBodyPresetDictionary.Count)
            {
                _currentUpperBodyPresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Upper Body Preset.
        /// </summary>
        public void BackwardUpperBodyPreset()
        {
            _currentUpperBodyPresetIndex--;
            if (_currentUpperBodyPresetIndex < 0)
            {
                _currentUpperBodyPresetIndex = _availableUpperBodyPresetDictionary.Count - 1;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for the Lower Body Preset.
        /// </summary>
        public void ForwardLowerBodyPreset()
        {
            _currentLowerBodyPresetIndex++;
            if (_currentLowerBodyPresetIndex >= _availableLowerBodyPresetDictionary.Count)
            {
                _currentLowerBodyPresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Lower Body Preset.
        /// </summary>
        public void BackwardLowerBodyPreset()
        {
            _currentLowerBodyPresetIndex--;
            if (_currentLowerBodyPresetIndex < 0)
            {
                _currentLowerBodyPresetIndex = _availableLowerBodyPresetDictionary.Count - 1;
            }

            UpdateModel();
        }



        /// <summary>
        ///     Handles the click on the forward button for the Color Preset.
        /// </summary>
        public void ForwardColorPreset()
        {
            _currentColorPresetIndex++;
            if (_currentColorPresetIndex >= _availableColorPresets.Count)
            {
                _currentColorPresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Color Preset.
        /// </summary>
        public void BackwardColorPreset()
        {
            _currentColorPresetIndex--;
            if (_currentColorPresetIndex < 0)
            {
                _currentColorPresetIndex = _availableColorPresets.Count - 1;
            }

            UpdateModel();
        }
        /// <summary>
        ///    Handles the click on the forward button for the Skin Color Preset.
        /// </summary>

        public void ForwardSkinColorPreset()
        {
            _currentSkinColorPresetIndex++;
            if (_currentSkinColorPresetIndex >= _availableSkinColorPresets.Count)
            {
                _currentSkinColorPresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Skin Color Preset.
        /// </summary>
        public void BackwardSkinColorPreset()
        {
            _currentSkinColorPresetIndex--;
            if (_currentSkinColorPresetIndex < 0)
            {
                _currentSkinColorPresetIndex = _availableSkinColorPresets.Count - 1;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Rotates the character to the left by 45 degrees.
        /// </summary>
        public void RotateCharacterLeft()
        {
            if (_currentCharacter != null)
            {
                Debug.Log("Rotating character left.");
                _currentCharacter.transform.Rotate(0, 45, 0);
            }
            else
            {
                Debug.LogWarning("Cannot rotate character left because current character is null.");
            }
        }

        /// <summary>
        ///     Rotates the character to the right by 45 degrees.
        /// </summary>
        public void RotateCharacterRight()
        {
            if (_currentCharacter != null)
            {
                Debug.Log("Rotating character right.");
                _currentCharacter.transform.Rotate(0, -45, 0);
            }
            else
            {
                Debug.LogWarning("Cannot rotate character right because current character is null.");
            }
        }


        /// <summary>
        ///     Updates the created character model.
        /// </summary>
        public void UpdateModel()
        {
            Debug.Log("RuntimePresetDemo UpdateModel called.");

            // Only validate if we have parts to work with
            if (_headPartNames.Count == 0)
            {
                Debug.LogWarning("No head parts available - skipping character update.");
                return;
            }

            // Bugfixing: Ensure head part is set to first available if still empty
            if (string.IsNullOrEmpty(headPartName) && _headPartNames.Count > 0)
            {
                headPartName = _headPartNames[0];
            }
            if (string.IsNullOrEmpty(hairPartName) && _hairPartNames.Count > 0)
            {
                hairPartName = _hairPartNames[0];
            }
            if (string.IsNullOrEmpty(eyebrowLeftPartName) && _eyebrowLeftPartNames.Count > 0)
            {
                eyebrowLeftPartName = _eyebrowLeftPartNames[0];
            }
            if (string.IsNullOrEmpty(nosePartName) && _nosePartNames.Count > 0)
            {
                nosePartName = _nosePartNames[0];
            }
            if (string.IsNullOrEmpty(eyeLeftPartName) && _eyeLeftPartNames.Count > 0)
            {
                eyeLeftPartName = _eyeLeftPartNames[0];
            }
            if (string.IsNullOrEmpty(earLeftPartName) && _earLeftPartNames.Count > 0)
            {
                earLeftPartName = _earLeftPartNames[0];
            }

            // Sync right-side parts AFTER left defaults are set
            SyncRightSideFromLeftSelection();

            List<SkinnedMeshRenderer> partsToUse = new List<SkinnedMeshRenderer>();


            AddHeadParts(partsToUse);


            List<SidekickPartPreset> bodyPresets = new List<SidekickPartPreset>()
            {
                _availableUpperBodyPresetDictionary.Values.ToArray()[_currentUpperBodyPresetIndex],
                _availableLowerBodyPresetDictionary.Values.ToArray()[_currentLowerBodyPresetIndex]
            };



            foreach (SidekickPartPreset preset in bodyPresets)
            {
                List<SidekickPartPresetRow> rows = SidekickPartPresetRow.GetAllByPreset(_dbManager, preset);
                foreach (SidekickPartPresetRow row in rows)
                {
                    if (!string.IsNullOrEmpty(row.PartName))
                    {
                        CharacterPartType type = Enum.Parse<CharacterPartType>(CharacterPartTypeUtils.GetTypeNameFromShortcode(row.PartType));
                        if (excludeUpperBodyAttachments && IsUpperBodyAttachment(type))
                        {
                            continue;
                        }

                        if (_partLibrary == null || !_partLibrary.ContainsKey(type))
                        {
                            Debug.LogError("Part library missing type: " + type);
                            Debug.LogError("Available part types: " +
                                (_partLibrary == null ? "NULL" : string.Join(", ", _partLibrary.Keys)));
                            continue;
                        }

                        Dictionary<string, SidekickPart> partLocationDictionary = _partLibrary[type];
                        if (!partLocationDictionary.ContainsKey(row.PartName))
                        {
                            Debug.LogError($"Character load failed: part '{row.PartName}' is missing from part library type '{type}'.");
                            continue;
                        }

                        GameObject selectedPart = partLocationDictionary[row.PartName].GetPartModel();
                        if (selectedPart == null)
                        {
                            Debug.LogError($"Character load failed: Resources.Load returned null for part '{row.PartName}'.");
                            continue;
                        }

                        SkinnedMeshRenderer selectedMesh = selectedPart.GetComponentInChildren<SkinnedMeshRenderer>();
                        if (selectedMesh == null)
                        {
                            Debug.LogError($"Character load failed: part '{row.PartName}' has no SkinnedMeshRenderer.");
                            continue;
                        }

                        partsToUse.Add(selectedMesh);
                    }
                }
            }

            if (partsToUse.Count < 1)
            {
                Debug.LogError("Character load failed: no valid mesh parts were selected.");
                return;
            }

            List<SidekickColorPresetRow> colorRows = SidekickColorPresetRow.GetAllByPreset(_dbManager, _availableColorPresets[_currentColorPresetIndex]);
            foreach (SidekickColorPresetRow row in colorRows)
            {
                SidekickColorRow colorRow = SidekickColorRow.CreateFromPresetColorRow(row);
                foreach (ColorType property in Enum.GetValues(typeof(ColorType)))
                {
                    try
                    {
                        _sidekickRuntime.UpdateColor(property, colorRow);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError($"Color update failed for '{property}': {exception.Message}");
                    }
                }
            }
            List<SidekickColorPresetRow> skinColorRows = SidekickColorPresetRow.GetAllByPreset(_dbManager, _availableSkinColorPresets[_currentSkinColorPresetIndex]);
            foreach (SidekickColorPresetRow row in skinColorRows)
            {
                SidekickColorRow colorRow = SidekickColorRow.CreateFromPresetColorRow(row);

                foreach (ColorType property in Enum.GetValues(typeof(ColorType)))
                {
                    try
                    {
                        _sidekickRuntime.UpdateColor(property, colorRow);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError($"Skin color update failed for '{property}': {exception.Message}");
                    }
                }
            }

            // Check for an existing copy of the model, if it exists, delete it so that we don't end up with duplicates.
            GameObject character = GameObject.Find(_OUTPUT_MODEL_NAME);

            if (character != null)
            {
                Destroy(character);
            }

            // Create a new character using the selected parts using the Sidekicks API.
            character = _sidekickRuntime.CreateCharacter(_OUTPUT_MODEL_NAME, partsToUse, true, true);

            _currentCharacter = character;

            if (SidekickCharacterManager.Instance != null)
            {
                SidekickCharacterManager.Instance.SetCurrentCharacter(character);
            }
            else
            {
                Debug.LogWarning("SidekickCharacterManager instance not found.");
            }


            if (character != null && character.GetComponentsInChildren<SkinnedMeshRenderer>().Length > 0)
            {
                character.transform.position = spawnPosition;
                character.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                DontDestroyOnLoad(character);
                Debug.Log($"Character loaded successfully: '{character.name}' with {partsToUse.Count} mesh parts. Spawned at {character.transform.position}");
            }
            else
            {
                Debug.LogError($"Character load failed: CreateCharacter returned {(character == null ? "null" : "a model with no skinned meshes")}.");
            }


        }

        private static bool IsUpperBodyAttachment(CharacterPartType type)
        {
            return type == CharacterPartType.AttachmentBack
                || type == CharacterPartType.AttachmentShoulderLeft
                || type == CharacterPartType.AttachmentShoulderRight
                || type == CharacterPartType.AttachmentElbowLeft
                || type == CharacterPartType.AttachmentElbowRight;
        }

        public void SaveCurrentCharacterToJson()
        {
            SavedCharacterData data = new SavedCharacterData
            {
                upperBodyPresetIndex = _currentUpperBodyPresetIndex,
                lowerBodyPresetIndex = _currentLowerBodyPresetIndex,
                colorPresetIndex = _currentColorPresetIndex,
                skinColorPresetIndex = _currentSkinColorPresetIndex,

                headPartName = headPartName,
                hairPartName = hairPartName,
                eyebrowLeftPartName = eyebrowLeftPartName,
                nosePartName = nosePartName,
                eyeLeftPartName = eyeLeftPartName,
                earLeftPartName = earLeftPartName,

                bodySizeHeavyBlendValue = _bodySizeHeavyBlendValue,
                bodySizeSkinnyBlendValue = _bodySizeSkinnyBlendValue,
                bodyTypeBlendValue = _bodyTypeBlendValue,
                muscleMassBlendValue = _muscleMassBlendValue
            };

            string json = JsonUtility.ToJson(data, true);

            // Creates once, then replaces the same file every time
            File.WriteAllText(SavedCharacterPath, json);

            Debug.Log("Character save file created/replaced at: " + SavedCharacterPath);
        }
        private bool TryLoadCharacterFromJson()
        {
            if (!File.Exists(SavedCharacterPath))
            {
                Debug.Log("No saved character JSON found at: " + SavedCharacterPath);
                return false;
            }

            string json = File.ReadAllText(SavedCharacterPath);
            SavedCharacterData data = JsonUtility.FromJson<SavedCharacterData>(json);

            _currentUpperBodyPresetIndex = Mathf.Clamp(data.upperBodyPresetIndex, 0, _availableUpperBodyPresetDictionary.Count - 1);
            _currentLowerBodyPresetIndex = Mathf.Clamp(data.lowerBodyPresetIndex, 0, _availableLowerBodyPresetDictionary.Count - 1);
            _currentColorPresetIndex = Mathf.Clamp(data.colorPresetIndex, 0, _availableColorPresets.Count - 1);
            _currentSkinColorPresetIndex = Mathf.Clamp(data.skinColorPresetIndex, 0, _availableSkinColorPresets.Count - 1);

            headPartName = data.headPartName;
            hairPartName = data.hairPartName;
            eyebrowLeftPartName = data.eyebrowLeftPartName;
            nosePartName = data.nosePartName;
            eyeLeftPartName = data.eyeLeftPartName;
            earLeftPartName = data.earLeftPartName;

            _bodySizeHeavyBlendValue = data.bodySizeHeavyBlendValue;
            _bodySizeSkinnyBlendValue = data.bodySizeSkinnyBlendValue;
            _bodyTypeBlendValue = data.bodyTypeBlendValue;
            _muscleMassBlendValue = data.muscleMassBlendValue;

            _sidekickRuntime.BodySizeHeavyBlendValue = _bodySizeHeavyBlendValue;
            _sidekickRuntime.BodySizeSkinnyBlendValue = _bodySizeSkinnyBlendValue;
            _sidekickRuntime.BodyTypeBlendValue = _bodyTypeBlendValue;
            _sidekickRuntime.MusclesBlendValue = _muscleMassBlendValue;

            if (bodySizeSlider != null)
            {
                bodySizeSlider.SetValueWithoutNotify(_bodySizeHeavyBlendValue > 0 ? _bodySizeHeavyBlendValue : -_bodySizeSkinnyBlendValue);
            }

            if (bodyTypeSlider != null)
            {
                bodyTypeSlider.SetValueWithoutNotify(_bodyTypeBlendValue);
            }

            if (muscleMassSlider != null)
            {
                muscleMassSlider.SetValueWithoutNotify(_muscleMassBlendValue);
            }

            SyncRightSideFromLeftSelection();

            Debug.Log("Loaded saved character JSON from: " + SavedCharacterPath);
            return true;
        }

        public bool LoadSavedCharacter()
        {
            bool loaded = TryLoadCharacterFromJson();
            if (loaded)
            {
                UpdateModel();
            }

            return loaded;
        }



        /// <summary>
        ///     Gets a resource path for using with Resources.Load() from a full path.
        /// </summary>
        /// <param name="fullPath">The full path to get the resource path from.</param>
        /// <returns>The resource path.</returns>
        private string GetResourcePath(string fullPath)
        {
            string directory = Path.GetDirectoryName(fullPath);
            int startIndex = directory.IndexOf("Resources") + 10;
            directory = directory.Substring(startIndex, directory.Length - startIndex);
            return Path.Combine(directory, Path.GetFileNameWithoutExtension(fullPath));
        }
    }
}
