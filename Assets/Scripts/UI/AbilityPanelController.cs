using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DDD.TNFY.BRAWL
{
    public class AbilityPanelController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Ability Panel")]
        [SerializeField] private Button expandAbilitiesButton;
        [SerializeField] private GameObject abilitiesPanel;
        [SerializeField] private Button[] abilityButtons = new Button[3];
        [SerializeField] private TextMeshProUGUI abilityTooltipText;

        [SerializeField] private TextMeshProUGUI[] abilityCooldownTexts = new TextMeshProUGUI[3];

        [Header("Item")]
        [SerializeField] private Button itemButton;
        [SerializeField] private TextMeshProUGUI itemUsesText;
        [SerializeField] private TextMeshProUGUI itemCooldownText;

        #endregion

        private static readonly Color UnavailableColour = new Color(0.4f, 0.4f, 0.4f, 1f);

        #region Public State

        public bool AreAbilitiesExpanded => abilitiesExpanded;

        #endregion

        #region Private Fields

        private CombatManager combatManager;
        private bool abilitiesExpanded = false;
        
        private System.Func<bool> isUIBlockedForAnimation;
        private System.Func<bool> isUIBlockedForMovement;
        private System.Func<Unit> getCurrentPlayer;

        #endregion

        #region Initialization

        public void Initialize(
            CombatManager combatManager,
            System.Func<bool> isUIBlockedForAnimation,
            System.Func<bool> isUIBlockedForMovement,
            System.Func<Unit> getCurrentPlayer)
        {
            this.combatManager = combatManager;
            this.isUIBlockedForAnimation = isUIBlockedForAnimation;
            this.isUIBlockedForMovement = isUIBlockedForMovement;
            this.getCurrentPlayer = getCurrentPlayer;

            SetupButtonListeners();
            SetAbilitiesExpanded(false);
        }

        void OnDestroy()
        {
            CleanupButtonListeners();
        }

        private void SetupButtonListeners()
        {
            if (expandAbilitiesButton != null)
                expandAbilitiesButton.onClick.AddListener(ExpandAbilities);

            for (int i = 0; i < abilityButtons.Length; i++)
            {
                int slotIndex = i;
                if (abilityButtons[i] != null)
                    abilityButtons[i].onClick.AddListener(() => OnAbilityButtonClicked(slotIndex));
            }

            if (itemButton != null)
                itemButton.onClick.AddListener(OnItemButtonClicked);
        }

        private void CleanupButtonListeners()
        {
            if (expandAbilitiesButton != null)
                expandAbilitiesButton.onClick.RemoveAllListeners();
            foreach (var button in abilityButtons)
                if (button != null) button.onClick.RemoveAllListeners();
            if (itemButton != null)
                itemButton.onClick.RemoveAllListeners();
        }

        #endregion

        #region Public API — called by UIManager

        public void HandleTurnStarted()
        {
            if (abilitiesExpanded)
                SetAbilitiesExpanded(false);
        }

        public void UpdateAbilityDisplay()
        {
            var currentPlayer = getCurrentPlayer?.Invoke();
            if (currentPlayer?.characterData == null) return;

            var abilities = UnitLoadoutManager.GetAbilities(currentPlayer);

            if (expandAbilitiesButton != null)
            {
                bool hasAnyAbilities = System.Array.Exists(abilities, a => a != null);
                expandAbilitiesButton.interactable = hasAnyAbilities &&
                                                     !isUIBlockedForAnimation() &&
                                                     !isUIBlockedForMovement();
            }

            if (!abilitiesExpanded) return;

            bool canUseAbility = combatManager.CanUseAbility &&
                                 !isUIBlockedForAnimation() &&
                                 !isUIBlockedForMovement();

            for (int i = 0; i < abilityButtons.Length; i++)
            {
                if (abilityButtons[i] == null) continue;

                if (i < abilities.Length && abilities[i] != null)
                {
                    var ability = abilities[i];

                    Image buttonImage = abilityButtons[i].GetComponent<Image>();
                    if (buttonImage != null) buttonImage.sprite = ability.image;

                    bool isOnCooldown = currentPlayer.IsAbilityOnCooldown(i);
                    bool isInteractable = canUseAbility && !isOnCooldown;

                    abilityButtons[i].interactable = isInteractable;
                    if (buttonImage != null)
                        buttonImage.color = isOnCooldown ? new Color(0.4f, 0.4f, 0.4f, 1f) : Color.white;

                    abilityButtons[i].gameObject.SetActive(true);
                    
                    if (abilityCooldownTexts != null && i < abilityCooldownTexts.Length &&
                        abilityCooldownTexts[i] != null)
                    {
                        if (isOnCooldown)
                        {
                            abilityCooldownTexts[i].text = currentPlayer.GetAbilityCooldownRemaining(i).ToString();
                            abilityCooldownTexts[i].gameObject.SetActive(true);
                        }
                        else
                        {
                            abilityCooldownTexts[i].text = "";
                            abilityCooldownTexts[i].gameObject.SetActive(false);
                        }
                    }
                }
                else
                {
                    abilityButtons[i].gameObject.SetActive(false);
                }
            }

            HideAbilityTooltip();
        }

        public void UpdateAbilityButtonStates()
        {
            if (combatManager == null) return;
            var currentPlayer = getCurrentPlayer?.Invoke();
            if (currentPlayer?.characterData == null) return;

            bool canUseAbility = combatManager.CanUseAbility &&
                                 !isUIBlockedForAnimation() &&
                                 !isUIBlockedForMovement();

            if (expandAbilitiesButton != null)
                expandAbilitiesButton.interactable = canUseAbility;

            UpdateItemButton(currentPlayer);

            if (!abilitiesExpanded) return;

            var abilities = UnitLoadoutManager.GetAbilities(currentPlayer);
            for (int i = 0; i < abilityButtons.Length; i++)
            {
                if (abilityButtons[i] == null || !abilityButtons[i].gameObject.activeSelf) continue;
                if (i >= abilities.Length || abilities[i] == null) continue;

                bool isOnCooldown = currentPlayer.IsAbilityOnCooldown(i);
                bool isInteractable = canUseAbility && !isOnCooldown;

                abilityButtons[i].interactable = isInteractable;

                Image buttonImage = abilityButtons[i].GetComponent<Image>();
                if (buttonImage != null)
                    buttonImage.color = isOnCooldown ? new Color(0.4f, 0.4f, 0.4f, 1f) : Color.white;

                if (abilityCooldownTexts != null && i < abilityCooldownTexts.Length &&
                    abilityCooldownTexts[i] != null)
                {
                    if (isOnCooldown)
                    {
                        abilityCooldownTexts[i].text = currentPlayer.GetAbilityCooldownRemaining(i).ToString();
                        abilityCooldownTexts[i].gameObject.SetActive(true);
                    }
                    else
                    {
                        abilityCooldownTexts[i].text = "";
                        abilityCooldownTexts[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        private void UpdateItemButton(Unit currentPlayer)
        {
            if (itemButton == null) return;

            var item = currentPlayer.EquippedItem;
            var ability = currentPlayer.GetAbilityInSlot(Unit.ItemSlot);
            if (item == null || ability == null)
            {
                itemButton.gameObject.SetActive(false);
                return;
            }

            itemButton.gameObject.SetActive(true);

            bool isOnCooldown = currentPlayer.IsAbilityOnCooldown(Unit.ItemSlot);
            bool isUnavailable = isOnCooldown || !item.HasUsesLeft;

            itemButton.interactable = combatManager.CanUseItem &&
                                      !isUIBlockedForAnimation() &&
                                      !isUIBlockedForMovement();

            Image buttonImage = itemButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.sprite = ability.image;
                buttonImage.color = isUnavailable ? UnavailableColour : Color.white;
            }

            SetOptionalLabel(itemCooldownText,
                isOnCooldown ? currentPlayer.GetAbilityCooldownRemaining(Unit.ItemSlot).ToString() : null);

            SetOptionalLabel(itemUsesText,
                item.Data.usage == ItemUsage.Unlimited ? null : item.UsesRemaining.ToString());
        }

        private static void SetOptionalLabel(TextMeshProUGUI label, string text)
        {
            if (label == null) return;

            bool show = !string.IsNullOrEmpty(text);
            label.text = show ? text : "";
            label.gameObject.SetActive(show);
        }

        public void CollapseIfExpanded()
        {
            if (abilitiesExpanded) CollapseAbilities();
        }

        public void ToggleAbilities()
        {
            if (isUIBlockedForAnimation() || isUIBlockedForMovement()) return;
            if (abilitiesExpanded) CollapseAbilities();
            else ExpandAbilities();
        }

        #endregion

        #region Expand / Collapse

        private void ExpandAbilities()
        {
            if (!abilitiesExpanded && !isUIBlockedForAnimation() && !isUIBlockedForMovement())
            {
                SetAbilitiesExpanded(true);
                UpdateAbilityDisplay();
                UpdateAbilityButtonStates();
            }
        }

        private void CollapseAbilities()
        {
            if (abilitiesExpanded)
            {
                SetAbilitiesExpanded(false);
                HideAbilityTooltip();
            }
        }

        private void SetAbilitiesExpanded(bool expanded)
        {
            abilitiesExpanded = expanded;
            if (expandAbilitiesButton != null) expandAbilitiesButton.gameObject.SetActive(!expanded);
            if (abilitiesPanel != null) abilitiesPanel.SetActive(expanded);
        }

        #endregion

        #region Button Handlers

        private void OnAbilityButtonClicked(int slotIndex)
        {
            var currentPlayer = getCurrentPlayer?.Invoke();
            if (combatManager == null || currentPlayer == null) return;
            if (!combatManager.CanUseAbility) return;

            var abilities = UnitLoadoutManager.GetAbilities(currentPlayer);
            if (slotIndex < 0 || slotIndex >= abilities.Length) return;
            if (abilities[slotIndex] == null) return;
            
            if (currentPlayer.IsAbilityOnCooldown(slotIndex)) return;

            SetAbilitiesExpanded(false);
            combatManager.EnterAbilityTargeting(slotIndex);
        }

        private void OnItemButtonClicked()
        {
            if (combatManager == null || !combatManager.CanUseItem) return;

            CollapseIfExpanded();
            HideAbilityTooltip();
            combatManager.EnterItemTargeting();
        }

        #endregion

        #region Tooltips

        public void ShowAbilityTooltip(int slotIndex)
        {
            var currentPlayer = getCurrentPlayer?.Invoke();
            if (currentPlayer == null || abilityTooltipText == null) return;

            var ability = currentPlayer.GetAbilityInSlot(slotIndex);
            if (ability == null) return;

            string text = $"{ability.abilityName}\n{ability.description}\nDamage: {ability.damage}\nRange: {ability.range}";

            if (slotIndex == Unit.ItemSlot && currentPlayer.EquippedItem != null)
                text += $"\n{DescribeUses(currentPlayer.EquippedItem)}";

            abilityTooltipText.text = text;
        }

        private static string DescribeUses(ItemInstance item)
        {
            switch (item.Data.usage)
            {
                case ItemUsage.UsesEver:      return $"Uses left: {item.UsesRemaining}/{item.Data.maxUses}";
                case ItemUsage.UsesPerCombat: return $"Uses this combat: {item.UsesRemaining}/{item.Data.maxUses}";
                default:                      return "Unlimited uses";
            }
        }

        public void HideAbilityTooltip()
        {
            if (abilityTooltipText != null)
                abilityTooltipText.text = "";
        }

        #endregion
    }
}