using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace DDD.TNFY.BRAWL
{
    public class DebugLobbyController : MonoBehaviour
    {

        [Header("Asset Lists (drag from Project window)")]
        [SerializeField] private CharacterData[] allCharacters;
        
        [SerializeField] private CharacterData[] allEnemyCharacters;

        [SerializeField] private ItemData[] allItems;

        [Header("Left Panel — Character Cards")]
        [SerializeField] private Transform characterCardContainer;
        [SerializeField] private GameObject characterCardPrefab;

        [Header("Right Panel — Detail View")]
        [SerializeField] private GameObject detailPanel;
        [SerializeField] private Image detailPortrait;
        [SerializeField] private TextMeshProUGUI detailNameText;
        [SerializeField] private Toggle includeToggle;
        [SerializeField] private TextMeshProUGUI includeLabel;

        [Header("Right Panel — Ability Slots")]
        [SerializeField] private TMP_Dropdown abilityDropdown0;
        [SerializeField] private TMP_Dropdown abilityDropdown1;
        [SerializeField] private TMP_Dropdown abilityDropdown2;

        [Header("Right Panel — Ability Descriptions")]
        [SerializeField] private TextMeshProUGUI abilityDescription0;
        [SerializeField] private TextMeshProUGUI abilityDescription1;
        [SerializeField] private TextMeshProUGUI abilityDescription2;

        [Header("Right Panel — Passive Slot")]
        [SerializeField] private TMP_Dropdown passiveDropdown;
        [SerializeField] private TextMeshProUGUI passiveDescription;

        [Header("Right Panel — Item Slot")]
        [SerializeField] private TMP_Dropdown itemDropdown;
        [SerializeField] private TextMeshProUGUI itemDescription;

        [Header("Enemy Section")]
        [SerializeField] private TextMeshProUGUI enemyCountLabel;
        [SerializeField] private Button enemyCountDecButton;
        [SerializeField] private Button enemyCountIncButton;
        [SerializeField] private Transform enemyRowContainer;
        [SerializeField] private GameObject enemyRowPrefab;
        [SerializeField] private int maxEnemies = 6;

        [Header("Footer")]
        [SerializeField] private Button startBattleButton;
        [SerializeField] private TextMeshProUGUI validationLabel;

        [Header("Scene")]
        [SerializeField] private string overworldSceneName = "DebugOverworld";

        private readonly List<int> _selectionQueue = new List<int>();

        private Ability[][]      _abilities; 
        private PassiveAbility[] _passives;
        private ItemData[]       _items;

        private List<TMP_Dropdown.OptionData> _itemOptions;

        private int _selectedCharIndex = -1;
        private int _enemyCount = 1;
        
        private readonly List<int> _enemyPrefabIndices = new List<int>();
        
        private readonly List<Button> _characterCardButtons = new List<Button>();
        private readonly List<Image>  _characterCardImages  = new List<Image>();
        
        private readonly List<TMP_Dropdown> _enemyDropdowns = new List<TMP_Dropdown>();

        private List<TMP_Dropdown.OptionData> _enemyPrefabOptions;

        private void Awake()
        {
            LoadingScreenController.Instance?.Hide();

            if (allCharacters == null || allCharacters.Length == 0)
            {
                Debug.LogError("[DebugLobby] allCharacters is empty — assign CharacterData assets in the Inspector.");
                return;
            }

            InitialiseState();
            BuildSharedDropdownOptions();
            BuildCharacterCards();
            SetupEnemySection();
            SetupFooter();

            detailPanel?.SetActive(false);
            RefreshEnemyRows();
            ValidateAndRefreshStartButton();
        }

        private void InitialiseState()
        {
            int count = allCharacters.Length;
            _abilities = new Ability[count][];
            _passives  = new PassiveAbility[count];
            _items     = new ItemData[count];

            _selectionQueue.Clear();

            for (int i = 0; i < count; i++)
            {
                var cd = allCharacters[i];
                
                _abilities[i] = new Ability[3];
                if (cd?.availableAbilities != null)
                {
                    for (int s = 0; s < 3 && s < cd.availableAbilities.Length; s++)
                        _abilities[i][s] = cd.availableAbilities[s];
                }
                
                _passives[i] = null;
            }

            _enemyCount = 1;
            _enemyPrefabIndices.Clear();
            _enemyPrefabIndices.Add(0);
        }


        private void BuildSharedDropdownOptions()
        {
            _enemyPrefabOptions = new List<TMP_Dropdown.OptionData>();
            if (allEnemyCharacters != null)
            {
                foreach (var cd in allEnemyCharacters)
                    if (cd != null)
                        _enemyPrefabOptions.Add(new TMP_Dropdown.OptionData(cd.characterName));
            }

            if (_enemyPrefabOptions.Count == 0)
                Debug.LogWarning("[DebugLobby] allEnemyCharacters is empty — enemy rows will have no options.");

            _itemOptions = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData("— None —")
            };

            if (allItems != null)
            {
                foreach (var item in allItems)
                    _itemOptions.Add(new TMP_Dropdown.OptionData(item != null ? item.ItemName : "— Missing —"));
            }
        }

        private List<TMP_Dropdown.OptionData> BuildAbilityOptionsForCharacter(int charIndex)
        {
            var options = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData("— None —")
            };

            var cd = allCharacters[charIndex];
            if (cd?.availableAbilities != null)
            {
                foreach (var a in cd.availableAbilities)
                    if (a != null)
                        options.Add(new TMP_Dropdown.OptionData(a.abilityName));
            }

            return options;
        }
        
        private List<TMP_Dropdown.OptionData> BuildPassiveOptionsForCharacter(int charIndex)
        {
            var options = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData("— None —")
            };

            var cd = allCharacters[charIndex];
            if (cd?.availablePassives != null)
            {
                foreach (var p in cd.availablePassives)
                    if (p != null)
                        options.Add(new TMP_Dropdown.OptionData(p.passiveName));
            }

            return options;
        }

        private void BuildCharacterCards()
        {
            if (characterCardContainer == null || characterCardPrefab == null) return;

            for (int i = 0; i < allCharacters.Length; i++)
            {
                int capturedIndex = i;
                var cd = allCharacters[i];

                var cardGO = Instantiate(characterCardPrefab, characterCardContainer);
                cardGO.name = $"Card_{cd?.characterName ?? i.ToString()}";

                var nameLabel = cardGO.GetComponentInChildren<TextMeshProUGUI>();
                if (nameLabel != null)
                    nameLabel.text = cd?.characterName ?? "Unknown";
                
                var portraits = cardGO.GetComponentsInChildren<Image>();
                if (portraits.Length > 1 && cd?.portrait != null)
                {
                    portraits[1].sprite = cd.portrait;
                    portraits[1].SetNativeSize();
                }

                var btn = cardGO.GetComponent<Button>();
                if (btn != null)
                    btn.onClick.AddListener(() => OnCharacterCardClicked(capturedIndex));

                _characterCardButtons.Add(btn);
                _characterCardImages.Add(portraits.Length > 0 ? portraits[0] : null);
            }
        }

        private void OnCharacterCardClicked(int charIndex)
        {
            _selectedCharIndex = charIndex;
            RefreshDetailPanel();
            HighlightSelectedCard();
        }

        private void HighlightSelectedCard()
        {
            for (int i = 0; i < _characterCardImages.Count; i++)
            {
                var img = _characterCardImages[i];
                if (img == null) continue;
                img.color = (i == _selectedCharIndex)
                    ? new Color(0.35f, 0.75f, 1f)
                    : Color.white;
            }
        }

        private void RefreshDetailPanel()
        {
            if (_selectedCharIndex < 0 || _selectedCharIndex >= allCharacters.Length) return;
            detailPanel?.SetActive(true);

            var cd = allCharacters[_selectedCharIndex];

            if (detailPortrait != null && cd?.portrait != null)
                detailPortrait.sprite = cd.portrait;
            if (detailNameText != null)
                detailNameText.text = cd?.characterName ?? "Unknown";

            if (includeToggle != null)
            {
                includeToggle.onValueChanged.RemoveAllListeners();
                includeToggle.isOn = _selectionQueue.Contains(_selectedCharIndex);
                includeToggle.onValueChanged.AddListener(OnIncludeToggleChanged);
                if (includeLabel != null)
                    includeLabel.text = _selectionQueue.Contains(_selectedCharIndex) ? "In Team" : "Benched";
            }
            
            var abilityOptions = BuildAbilityOptionsForCharacter(_selectedCharIndex);
            RefreshAbilityDropdown(abilityDropdown0, 0, abilityOptions);
            RefreshAbilityDropdown(abilityDropdown1, 1, abilityOptions);
            RefreshAbilityDropdown(abilityDropdown2, 2, abilityOptions);
            
            RefreshAbilityDescription(abilityDescription0, _abilities[_selectedCharIndex][0]);
            RefreshAbilityDescription(abilityDescription1, _abilities[_selectedCharIndex][1]);
            RefreshAbilityDescription(abilityDescription2, _abilities[_selectedCharIndex][2]);
            
            var passiveOptions = BuildPassiveOptionsForCharacter(_selectedCharIndex);
            RefreshPassiveDropdown(passiveOptions);
            RefreshPassiveDescription(_passives[_selectedCharIndex]);

            RefreshItemDropdown();
            RefreshItemDescription(_items[_selectedCharIndex]);
        }

        private void RefreshItemDropdown()
        {
            if (itemDropdown == null) return;

            itemDropdown.onValueChanged.RemoveAllListeners();
            itemDropdown.ClearOptions();
            itemDropdown.AddOptions(_itemOptions);

            var current = _items[_selectedCharIndex];
            int ddIndex = current != null && allItems != null
                ? System.Array.IndexOf(allItems, current) + 1
                : 0;

            itemDropdown.value = ddIndex;
            itemDropdown.RefreshShownValue();
            itemDropdown.onValueChanged.AddListener(OnItemDropdownChanged);
        }

        private void OnItemDropdownChanged(int dropdownValue)
        {
            if (_selectedCharIndex < 0) return;

            var selected = (dropdownValue == 0 || allItems == null) ? null : allItems[dropdownValue - 1];
            _items[_selectedCharIndex] = selected;
            RefreshItemDescription(selected);
        }

        private void RefreshItemDescription(ItemData item)
        {
            if (itemDescription == null) return;
            itemDescription.text = item != null ? item.Description : "";
        }

        private void RefreshAbilityDropdown(TMP_Dropdown dropdown, int slot,
            List<TMP_Dropdown.OptionData> options)
        {
            if (dropdown == null) return;

            dropdown.onValueChanged.RemoveAllListeners();
            dropdown.ClearOptions();
            dropdown.AddOptions(options);

            var current = _abilities[_selectedCharIndex][slot];
            int ddIndex = 0;
            var pool = allCharacters[_selectedCharIndex]?.availableAbilities;
            if (current != null && pool != null)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    if (pool[i] == current)
                    {
                        ddIndex = i + 1;
                        break;
                    }
                }
            }

            dropdown.value = ddIndex;
            dropdown.RefreshShownValue();

            int capturedSlot = slot;
            dropdown.onValueChanged.AddListener(val => OnAbilityDropdownChanged(capturedSlot, val));
        }

        private void RefreshPassiveDropdown(List<TMP_Dropdown.OptionData> options)
        {
            if (passiveDropdown == null) return;

            passiveDropdown.onValueChanged.RemoveAllListeners();
            passiveDropdown.ClearOptions();
            passiveDropdown.AddOptions(options);
            
            var current = _passives[_selectedCharIndex];
            int ddIndex = 0;
            var pool = allCharacters[_selectedCharIndex]?.availablePassives;
            if (current != null && pool != null)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    if (pool[i] == current)
                    {
                        ddIndex = i + 1;
                        break;
                    }
                }
            }

            passiveDropdown.value = ddIndex;
            passiveDropdown.RefreshShownValue();
            passiveDropdown.onValueChanged.AddListener(OnPassiveDropdownChanged);
        }
        
        private void OnIncludeToggleChanged(bool isOn)
        {
            if (_selectedCharIndex < 0) return;

            if (isOn)
            {
                if (!_selectionQueue.Contains(_selectedCharIndex))
                    _selectionQueue.Add(_selectedCharIndex);
            }
            else
            {
                _selectionQueue.Remove(_selectedCharIndex);
            }

            if (includeLabel != null)
                includeLabel.text = isOn ? "In Team" : "Benched";
            ValidateAndRefreshStartButton();
        }

        private void OnAbilityDropdownChanged(int slot, int dropdownValue)
        {
            if (_selectedCharIndex < 0) return;

            var pool = allCharacters[_selectedCharIndex]?.availableAbilities;
            var selected = (dropdownValue == 0 || pool == null) ? null : pool[dropdownValue - 1];
            _abilities[_selectedCharIndex][slot] = selected;
            
            var descriptionLabel = slot == 0 ? abilityDescription0
                                 : slot == 1 ? abilityDescription1
                                 : abilityDescription2;
            RefreshAbilityDescription(descriptionLabel, selected);
        }

        private void OnPassiveDropdownChanged(int dropdownValue)
        {
            if (_selectedCharIndex < 0) return;
            var pool = allCharacters[_selectedCharIndex]?.availablePassives;
            var selected = (dropdownValue == 0 || pool == null) ? null : pool[dropdownValue - 1];
            _passives[_selectedCharIndex] = selected;
            RefreshPassiveDescription(selected);
        }

        private void RefreshAbilityDescription(TextMeshProUGUI label, Ability ability)
        {
            if (label == null) return;
            label.text = ability != null ? ability.description : "";
        }

        private void RefreshPassiveDescription(PassiveAbility passive)
        {
            if (passiveDescription == null) return;
            passiveDescription.text = passive != null ? passive.description : "";
        }
        
        private void SetupEnemySection()
        {
            if (enemyCountDecButton != null)
                enemyCountDecButton.onClick.AddListener(OnEnemyCountDec);
            if (enemyCountIncButton != null)
                enemyCountIncButton.onClick.AddListener(OnEnemyCountInc);
        }

        private void OnEnemyCountDec()
        {
            if (_enemyCount <= 0) return;
            _enemyCount--;
            _enemyPrefabIndices.RemoveAt(_enemyPrefabIndices.Count - 1);
            RefreshEnemyRows();
            ValidateAndRefreshStartButton();
        }

        private void OnEnemyCountInc()
        {
            if (_enemyCount >= maxEnemies) return;
            _enemyCount++;
            _enemyPrefabIndices.Add(0);
            RefreshEnemyRows();
            ValidateAndRefreshStartButton();
        }

        private void RefreshEnemyRows()
        {
            if (enemyRowContainer == null || enemyRowPrefab == null) return;

            foreach (var dd in _enemyDropdowns)
                if (dd != null) Destroy(dd.transform.parent.gameObject);
            _enemyDropdowns.Clear();

            for (int i = 0; i < _enemyCount; i++)
            {
                int capturedIndex = i;
                var rowGO = Instantiate(enemyRowPrefab, enemyRowContainer);
                rowGO.name = $"EnemyRow_{i}";

                var labels = rowGO.GetComponentsInChildren<TextMeshProUGUI>();
                if (labels.Length > 0)
                    labels[0].text = $"Enemy {i + 1}";

                var dd = rowGO.GetComponentInChildren<TMP_Dropdown>();
                if (dd != null)
                {
                    dd.ClearOptions();
                    dd.AddOptions(_enemyPrefabOptions);
                    dd.value = _enemyPrefabIndices[i];
                    dd.RefreshShownValue();
                    dd.onValueChanged.AddListener(val => OnEnemyPrefabChanged(capturedIndex, val));
                }

                _enemyDropdowns.Add(dd);
            }

            if (enemyCountLabel != null)
                enemyCountLabel.text = _enemyCount.ToString();
        }

        private void OnEnemyPrefabChanged(int enemyIndex, int prefabIndex)
        {
            if (enemyIndex < _enemyPrefabIndices.Count)
                _enemyPrefabIndices[enemyIndex] = prefabIndex;
        }
        
        private void SetupFooter()
        {
            if (startBattleButton != null)
                startBattleButton.onClick.AddListener(OnStartBattleClicked);
        }

        private void ValidateAndRefreshStartButton()
        {
            bool anyPlayerIncluded = _selectionQueue.Count > 0;

            bool valid = anyPlayerIncluded;

            if (startBattleButton != null)
                startBattleButton.interactable = valid;

            if (validationLabel != null)
            {
                validationLabel.text = valid
                    ? ""
                    : (!anyPlayerIncluded
                        ? "Select at least one player character."
                        : "Add at least one enemy.");
                validationLabel.gameObject.SetActive(!valid);
            }
        }

        private void OnStartBattleClicked()
        {
            if (startBattleButton != null)
                startBattleButton.interactable = false;

            if (UnitLoadoutManager.Instance == null)
            {
                Debug.LogError("[DebugLobby] UnitLoadoutManager not found in scene. " +
                               "Add a GameObject with UnitLoadoutManager to a persistent scene.");
                return;
            }

            DebugSessionConfig.Clear();
            UnitLoadoutManager.Instance.ClearInventory();

            foreach (int charIndex in _selectionQueue)
            {
                var cd = allCharacters[charIndex];
                if (cd == null) continue;

                UnitLoadoutManager.Instance.SetLoadout(
                    cd,
                    (Ability[])_abilities[charIndex].Clone(),
                    _passives[charIndex]);

                var item = UnitLoadoutManager.Instance.AddItem(_items[charIndex]);
                UnitLoadoutManager.Instance.EquipItem(cd, item);

                DebugSessionConfig.PlayerSpawns.Add(new PlayerSpawnConfig
                {
                    characterData = cd
                });
            }
            
            foreach (int charIndex in _enemyPrefabIndices)
            {
                if (allEnemyCharacters == null || charIndex >= allEnemyCharacters.Length) continue;

                var cd = allEnemyCharacters[charIndex];
                if (cd == null) continue;

                DebugSessionConfig.EnemySpawns.Add(new EnemySpawnConfig
                {
                    characterData = cd
                });
            }

            if (LoadingScreenController.Instance != null)
                LoadingScreenController.Instance.LoadScene(overworldSceneName);
            else
                SceneManager.LoadScene(overworldSceneName);
        }
    }
}