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
using Random = UnityEngine.Random;

namespace Synty.SidekickCharacters.Demo
{
    /// <summary>
    ///     An example script to show how to interact with the Sidekick API in regards to presets at runtime.
    /// </summary>
    public class RuntimePresetDemo_lastworkingcopy : MonoBehaviour
    {
        private readonly string _OUTPUT_MODEL_NAME = "Sidekick Character";

        private Dictionary<string, SidekickPartPreset> _availableHeadPresetDictionary = new Dictionary<string, SidekickPartPreset>();
        private Dictionary<string, SidekickPartPreset> _availableUpperBodyPresetDictionary = new Dictionary<string, SidekickPartPreset>();
        private Dictionary<string, SidekickPartPreset> _availableLowerBodyPresetDictionary = new Dictionary<string, SidekickPartPreset>();
        private List<SidekickBodyShapePreset> _availableBodyShapes = new List<SidekickBodyShapePreset>();
        private List<SidekickColorPreset> _availableColorPresets = new List<SidekickColorPreset>();
        private List<SidekickColorPreset> _availableSkinColorPresets = new List<SidekickColorPreset>();

        private int _currentHeadPresetIndex = 0;
        private int _currentUpperBodyPresetIndex = 0;
        private int _currentLowerBodyPresetIndex = 0;
        private int _currentBodyShapePresetIndex = 0;
        private int _currentColorPresetIndex = 0;
        private int _currentSkinColorPresetIndex = 0;

        private DatabaseManager _dbManager;
        private SidekickRuntime _sidekickRuntime;

        public Vector3 spawnPosition = new Vector3(1f, 0f, 2f);

        public Slider bodySizeSlider;
        public Slider bodyTypeSlider;

        public Slider muscleMassSlider;

        private float _bodySizeHeavyBlendValue;
        private float _bodySizeSkinnyBlendValue;
        private float _bodyTypeBlendValue;
        private float _muscleMassBlendValue;
        private GameObject _currentCharacter;



        private Dictionary<CharacterPartType, Dictionary<string, SidekickPart>> _partLibrary;

        //public TextMeshProUGUI _loadingText;

        /// <inheritdoc cref="Start"/>
        void Start()
        {

            Debug.Log("RuntimePresetDemo Start called.");

            _dbManager = new DatabaseManager();

            GameObject model = Resources.Load<GameObject>("Meshes/SK_BaseModel");
            Material material = Resources.Load<Material>("Materials/M_BaseMaterial");
            Debug.Log("Base model loaded? " + (model != null));
            Debug.Log("Material loaded? " + (material != null));

            _sidekickRuntime = new SidekickRuntime(model, material, null, _dbManager);
            SidekickRuntime.PopulateToolData(_sidekickRuntime);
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
                            case PartGroup.Head:
                                _availableHeadPresetDictionary.Add(preset.Name, preset);
                                break;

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

            _availableBodyShapes = SidekickBodyShapePreset.GetAll(_dbManager);

            // An example of how to retrieve color presets from the database. To retrieve presets for other areas of the material, use the ColorGroup
            // enum to retrieve other presets.
            _availableColorPresets = SidekickColorPreset.GetAllByColorGroupAndSpecies(_dbManager, ColorGroup.Outfits, SidekickSpecies.GetByName(_dbManager, "Human"));
            _availableSkinColorPresets = SidekickColorPreset.GetAllByColorGroupAndSpecies(_dbManager, ColorGroup.Species, SidekickSpecies.GetByName(_dbManager, "Human"));

            Debug.Log("===== SIDEKICK DEBUG START =====");

            Debug.Log("Head presets loaded: " + _availableHeadPresetDictionary.Count);
            Debug.Log("UpperBody presets loaded: " + _availableUpperBodyPresetDictionary.Count);
            Debug.Log("LowerBody presets loaded: " + _availableLowerBodyPresetDictionary.Count);
            Debug.Log("Body shapes loaded: " + _availableBodyShapes.Count);
            Debug.Log("Color presets loaded: " + _availableColorPresets.Count);
            Debug.Log("Skin color presets loaded: " + _availableSkinColorPresets.Count);

            LogDict("Head", _availableHeadPresetDictionary);
            LogDict("UpperBody", _availableUpperBodyPresetDictionary);
            LogDict("LowerBody", _availableLowerBodyPresetDictionary);

            Debug.Log("Part library groups:");
            foreach (var group in _partLibrary)
            {
                Debug.Log($"Part type: {group.Key}, count: {group.Value.Count}");
            }

            Debug.Log("===== SIDEKICK DEBUG END =====");

            _currentHeadPresetIndex = Random.Range(0, _availableHeadPresetDictionary.Count - 1);
            _currentUpperBodyPresetIndex = Random.Range(0, _availableUpperBodyPresetDictionary.Count - 1);
            _currentLowerBodyPresetIndex = Random.Range(0, _availableLowerBodyPresetDictionary.Count - 1);
            if (_availableBodyShapes.Count > 0)
            {
                _currentBodyShapePresetIndex = Random.Range(0, _availableBodyShapes.Count - 1);
            }
            else
            {
                Debug.LogError("RuntimePresetDemo cannot pick body shape preset because none were loaded.");
            }

            if (_availableColorPresets.Count > 0)
            {
                _currentColorPresetIndex = Random.Range(0, _availableColorPresets.Count - 1);
            }
            else
            {
                Debug.LogError("RuntimePresetDemo cannot pick color preset because none were loaded.");
            }
            if (_availableSkinColorPresets.Count > 0)
            {
                _currentSkinColorPresetIndex = Random.Range(0, _availableSkinColorPresets.Count - 1);
            }
            else
            {
                Debug.LogError("RuntimePresetDemo cannot pick skin color preset because none were loaded.");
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

        /// <summary>
        ///     Handles the click on the forward button for the Head Preset.
        /// </summary>
        public void ForwardHeadPreset()
        {
            _currentHeadPresetIndex++;
            if (_currentHeadPresetIndex >= _availableHeadPresetDictionary.Count)
            {
                _currentHeadPresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Head Preset.
        /// </summary>
        public void BackwardHeadPreset()
        {
            _currentHeadPresetIndex--;
            if (_currentHeadPresetIndex < 0)
            {
                _currentHeadPresetIndex = _availableHeadPresetDictionary.Count - 1;
            }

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
        ///     Handles the click on the forward button for the Body Shape Preset.
        /// </summary>
        public void ForwardBodyShapePreset()
        {
            _currentBodyShapePresetIndex++;
            if (_currentBodyShapePresetIndex >= _availableBodyShapes.Count)
            {
                _currentBodyShapePresetIndex = 0;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for the Body Shape Preset.
        /// </summary>
        public void BackwardBodyShapePreset()
        {
            _currentBodyShapePresetIndex--;
            if (_currentBodyShapePresetIndex < 0)
            {
                _currentBodyShapePresetIndex = _availableBodyShapes.Count - 1;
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
        ///     Updates the created character model.
        /// </summary>
        private void UpdateModel()
        {
            Debug.Log("RuntimePresetDemo UpdateModel called.");

            // If there aren't enough presets, stop trying to update the model.
            if (_availableHeadPresetDictionary.Values.Count < 1
                || _availableUpperBodyPresetDictionary.Values.Count < 1
                || _availableLowerBodyPresetDictionary.Values.Count < 1)
            {
                Debug.LogError("Missing required presets. UpperBody or LowerBody not loaded.");

                return;
            }

            if (_availableBodyShapes.Count < 1)
            {
                Debug.LogError("Character load failed: no body shape presets were loaded.");
                return;
            }

            if (_availableColorPresets.Count < 1)
            {
                Debug.LogError("Character load failed: no color presets were loaded.");
                return;
            }
            if (_availableSkinColorPresets.Count < 1)
            {
                Debug.LogError("Character load failed: no skin color presets were loaded.");
                return;
            }

            // Create and populate the list of parts to use from the parts list, and the selected presets.
            List<SidekickPartPreset> presets = new List<SidekickPartPreset>()
            {
                _availableHeadPresetDictionary.Values.ToArray()[_currentHeadPresetIndex],
                _availableUpperBodyPresetDictionary.Values.ToArray()[_currentUpperBodyPresetIndex],
                _availableLowerBodyPresetDictionary.Values.ToArray()[_currentLowerBodyPresetIndex]
            };

            List<SkinnedMeshRenderer> partsToUse = new List<SkinnedMeshRenderer>();

            foreach (SidekickPartPreset preset in presets)
            {
                List<SidekickPartPresetRow> rows = SidekickPartPresetRow.GetAllByPreset(_dbManager, preset);
                foreach (SidekickPartPresetRow row in rows)
                {
                    if (!string.IsNullOrEmpty(row.PartName))
                    {
                        CharacterPartType type = Enum.Parse<CharacterPartType>(CharacterPartTypeUtils.GetTypeNameFromShortcode(row.PartType));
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
            character = _sidekickRuntime.CreateCharacter(_OUTPUT_MODEL_NAME, partsToUse, false, true);

            _currentCharacter = character;

            if (character != null && character.GetComponentsInChildren<SkinnedMeshRenderer>().Length > 0)
            {
                character.transform.position = spawnPosition;
                character.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                Debug.Log($"Character loaded successfully: '{character.name}' with {partsToUse.Count} mesh parts. Spawned at {character.transform.position}");
            }
            else
            {
                Debug.LogError($"Character load failed: CreateCharacter returned {(character == null ? "null" : "a model with no skinned meshes")}.");
            }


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
