using Synty.SidekickCharacters.API;
using Synty.SidekickCharacters.Database;
using Synty.SidekickCharacters.Database.DTO;
using Synty.SidekickCharacters.Enums;
using Synty.SidekickCharacters.Utils;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Synty.SidekickCharacters.Demo
{
    /// <summary>
    ///     A full-body character customizer allowing runtime selection of hair, eyebrows, nose, top, bottom, shoes, skin color, and body size.
    /// </summary>
    public class RuntimeFullBodyCustomizer : MonoBehaviour
    {
        private readonly string _OUTPUT_MODEL_NAME = "Sidekick Character";

        // Dictionaries for tracking selected indices and available parts for each category
        private Dictionary<string, int> _selectedIndices = new Dictionary<string, int>();
        private Dictionary<string, Dictionary<string, SidekickPart>> _availableParts = new Dictionary<string, Dictionary<string, SidekickPart>>();

        // Skin color management
        private List<Color> _skinColors = new List<Color>();
        private int _currentSkinColorIndex = 0;
        private List<SidekickColorProperty> _skinColorProperties = new List<SidekickColorProperty>();

        private DatabaseManager _dbManager;
        private SidekickRuntime _sidekickRuntime;
        private Dictionary<CharacterPartType, Dictionary<string, SidekickPart>> _partLibrary;

        public TextMeshProUGUI _loadingText;

        /// <inheritdoc cref="Start"/>
        async void Start()
        {
            // Create a new instance of the database manager to access database content.
            _dbManager = new DatabaseManager();

            // Load the base model and material required to create an instance of the Sidekick Runtime API.
            GameObject model = Resources.Load<GameObject>("Meshes/SK_BaseModel");
            Material material = Resources.Load<Material>("Materials/M_BaseMaterial");

            _sidekickRuntime = new SidekickRuntime(model, material, null, _dbManager);

            // Populate the parts list for easy access.
            await SidekickRuntime.PopulateToolData(_sidekickRuntime);
            _partLibrary = _sidekickRuntime.MappedPartDictionary;

            // Initialize skin color properties from the database
            List<SidekickColorProperty> allProperties = SidekickColorProperty.GetAll(_dbManager);
            _skinColorProperties = allProperties.FindAll(scp => scp.Name.ToLower().Contains("skin"));

            // Initialize available parts for each category
            InitializeParts();

            // Initialize skin colors with some default values
            InitializeSkinColors();

            _loadingText.enabled = false;

            UpdateModel();
        }

        /// <summary>
        ///     Initializes the available parts for each customizable category.
        /// </summary>
        private void InitializeParts()
        {
            // Hair
            _availableParts["Hair"] = _partLibrary[CharacterPartType.Hair];
            _selectedIndices["Hair"] = Random.Range(0, _availableParts["Hair"].Count);

            // Eyebrow (we'll use the same selection for both left and right)
            _availableParts["Eyebrow"] = _partLibrary[CharacterPartType.EyebrowLeft];
            _selectedIndices["Eyebrow"] = Random.Range(0, _availableParts["Eyebrow"].Count);

            // Nose
            _availableParts["Nose"] = _partLibrary[CharacterPartType.Nose];
            _selectedIndices["Nose"] = Random.Range(0, _availableParts["Nose"].Count);

            // Top (Torso)
            _availableParts["Top"] = _partLibrary[CharacterPartType.Torso];
            _selectedIndices["Top"] = Random.Range(0, _availableParts["Top"].Count);

            // Bottom (Hips, LegLeft, LegRight - we'll use the same selection for all)
            _availableParts["Bottom"] = _partLibrary[CharacterPartType.Hips];
            _selectedIndices["Bottom"] = Random.Range(0, _availableParts["Bottom"].Count);

            // Shoes (FootLeft, FootRight - we'll use the same selection for both)
            _availableParts["Shoes"] = _partLibrary[CharacterPartType.FootLeft];
            _selectedIndices["Shoes"] = Random.Range(0, _availableParts["Shoes"].Count);
        }

        /// <summary>
        ///     Initializes the available skin colors.
        /// </summary>
        private void InitializeSkinColors()
        {
            // Add some default skin colors - you can expand this list
            _skinColors.Add(new Color(0.95f, 0.76f, 0.65f)); // Light skin
            _skinColors.Add(new Color(0.87f, 0.67f, 0.53f)); // Medium light skin
            _skinColors.Add(new Color(0.75f, 0.55f, 0.42f)); // Medium skin
            _skinColors.Add(new Color(0.62f, 0.42f, 0.31f)); // Medium dark skin
            _skinColors.Add(new Color(0.48f, 0.32f, 0.24f)); // Dark skin

            _currentSkinColorIndex = Random.Range(0, _skinColors.Count);
        }

        // Navigation methods for each category

        /// <summary>
        ///     Handles the click on the forward button for Hair.
        /// </summary>
        public void ForwardHair()
        {
            _selectedIndices["Hair"] = (_selectedIndices["Hair"] + 1) % _availableParts["Hair"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Hair.
        /// </summary>
        public void BackwardHair()
        {
            _selectedIndices["Hair"] = (_selectedIndices["Hair"] - 1 + _availableParts["Hair"].Count) % _availableParts["Hair"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Eyebrow.
        /// </summary>
        public void ForwardEyebrow()
        {
            _selectedIndices["Eyebrow"] = (_selectedIndices["Eyebrow"] + 1) % _availableParts["Eyebrow"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Eyebrow.
        /// </summary>
        public void BackwardEyebrow()
        {
            _selectedIndices["Eyebrow"] = (_selectedIndices["Eyebrow"] - 1 + _availableParts["Eyebrow"].Count) % _availableParts["Eyebrow"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Nose.
        /// </summary>
        public void ForwardNose()
        {
            _selectedIndices["Nose"] = (_selectedIndices["Nose"] + 1) % _availableParts["Nose"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Nose.
        /// </summary>
        public void BackwardNose()
        {
            _selectedIndices["Nose"] = (_selectedIndices["Nose"] - 1 + _availableParts["Nose"].Count) % _availableParts["Nose"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Top.
        /// </summary>
        public void ForwardTop()
        {
            _selectedIndices["Top"] = (_selectedIndices["Top"] + 1) % _availableParts["Top"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Top.
        /// </summary>
        public void BackwardTop()
        {
            _selectedIndices["Top"] = (_selectedIndices["Top"] - 1 + _availableParts["Top"].Count) % _availableParts["Top"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Bottom.
        /// </summary>
        public void ForwardBottom()
        {
            _selectedIndices["Bottom"] = (_selectedIndices["Bottom"] + 1) % _availableParts["Bottom"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Bottom.
        /// </summary>
        public void BackwardBottom()
        {
            _selectedIndices["Bottom"] = (_selectedIndices["Bottom"] - 1 + _availableParts["Bottom"].Count) % _availableParts["Bottom"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Shoes.
        /// </summary>
        public void ForwardShoes()
        {
            _selectedIndices["Shoes"] = (_selectedIndices["Shoes"] + 1) % _availableParts["Shoes"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Shoes.
        /// </summary>
        public void BackwardShoes()
        {
            _selectedIndices["Shoes"] = (_selectedIndices["Shoes"] - 1 + _availableParts["Shoes"].Count) % _availableParts["Shoes"].Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the forward button for Skin Color.
        /// </summary>
        public void ForwardSkinColor()
        {
            _currentSkinColorIndex = (_currentSkinColorIndex + 1) % _skinColors.Count;
            UpdateModel();
        }

        /// <summary>
        ///     Handles the click on the backward button for Skin Color.
        /// </summary>
        public void BackwardSkinColor()
        {
            _currentSkinColorIndex = (_currentSkinColorIndex - 1 + _skinColors.Count) % _skinColors.Count;
            UpdateModel();
        }

        /// <summary>
        ///     Updates the body size blends based on the slider values.
        /// </summary>
        /// <param name="slider">The UI slider to get the values from.</param>
        public void UpdateBodySize(Slider slider)
        {
            // If the slider is greater than 0, then we update the Heavy blend and zero the Skinny.
            if (slider.value > 0)
            {
                _sidekickRuntime.BodySizeHeavyBlendValue = slider.value;
                _sidekickRuntime.BodySizeSkinnyBlendValue = 0;
            }
            // If the slider is 0 or below, we zero the Heavy blend, then we update the Skinny blend.
            else
            {
                _sidekickRuntime.BodySizeHeavyBlendValue = 0;
                _sidekickRuntime.BodySizeSkinnyBlendValue = -slider.value;
            }

            UpdateModel();
        }

        /// <summary>
        ///     Updates the created character model.
        /// </summary>
        private void UpdateModel()
        {
            // Create and populate the list of parts to use from the parts list.
            List<SkinnedMeshRenderer> partsToUse = new List<SkinnedMeshRenderer>();

            // Add selected parts for each category
            AddPartToList("Hair", CharacterPartType.Hair, partsToUse);
            AddPartToList("Eyebrow", CharacterPartType.EyebrowLeft, partsToUse);
            AddPartToList("Eyebrow", CharacterPartType.EyebrowRight, partsToUse);
            AddPartToList("Nose", CharacterPartType.Nose, partsToUse);
            AddPartToList("Top", CharacterPartType.Torso, partsToUse);
            AddPartToList("Bottom", CharacterPartType.Hips, partsToUse);
            AddPartToList("Bottom", CharacterPartType.LegLeft, partsToUse);
            AddPartToList("Bottom", CharacterPartType.LegRight, partsToUse);
            AddPartToList("Shoes", CharacterPartType.FootLeft, partsToUse);
            AddPartToList("Shoes", CharacterPartType.FootRight, partsToUse);

            // Apply skin color to relevant body parts
            ApplySkinColor();

            // Check for an existing copy of the model, if it exists, delete it so that we don't end up with duplicates.
            GameObject character = GameObject.Find(_OUTPUT_MODEL_NAME);

            if (character != null)
            {
                Destroy(character);
            }

            // Create a new character using the selected parts using the Sidekicks API.
            character = _sidekickRuntime.CreateCharacter(_OUTPUT_MODEL_NAME, partsToUse, false, true);
        }

        /// <summary>
        ///     Adds a part to the parts list based on the category and part type.
        /// </summary>
        /// <param name="category">The category name (e.g., "Hair", "Top").</param>
        /// <param name="partType">The CharacterPartType to add.</param>
        /// <param name="partsToUse">The list to add the part to.</param>
        private void AddPartToList(string category, CharacterPartType partType, List<SkinnedMeshRenderer> partsToUse)
        {
            if (_availableParts[category].Count > 0)
            {
                int index = _selectedIndices[category];
                List<SidekickPart> parts = _availableParts[category].Values.ToList();
                
                if (index < parts.Count)
                {
                    GameObject partContainer = parts[index].GetPartModel();
                    if (partContainer != null)
                    {
                        SkinnedMeshRenderer renderer = partContainer.GetComponentInChildren<SkinnedMeshRenderer>();
                        if (renderer != null)
                        {
                            partsToUse.Add(renderer);
                        }
                    }
                }
            }
        }

        /// <summary>
        ///     Applies the current skin color to relevant body parts (matching RuntimeColorDemo pattern).
        /// </summary>
        private void ApplySkinColor()
        {
            ColorType colorType = ColorType.MainColor;
            Color skinColor = _skinColors[_currentSkinColorIndex];

            // Apply skin color to all skin color properties found in the database
            foreach (SidekickColorProperty property in _skinColorProperties)
            {
                SidekickColorRow row = new SidekickColorRow()
                {
                    ColorProperty = property,
                    MainColor = ColorUtility.ToHtmlStringRGB(skinColor),
                };
                _sidekickRuntime.UpdateColor(colorType, row);
            }
        }
    }
}