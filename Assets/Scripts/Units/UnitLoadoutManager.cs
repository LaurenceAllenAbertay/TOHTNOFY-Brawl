using System.Collections.Generic;
using UnityEngine;

namespace DDD.TNFY.BRAWL
{
    public class UnitLoadoutManager : MonoBehaviour
    {
        public static UnitLoadoutManager Instance { get; private set; }

        private readonly Dictionary<CharacterData, UnitLoadout> _loadouts
            = new Dictionary<CharacterData, UnitLoadout>();

        private readonly List<ItemInstance> _inventory = new List<ItemInstance>();

        public IReadOnlyList<ItemInstance> Inventory => _inventory;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetLoadout(CharacterData characterData, Ability[] abilities, PassiveAbility passive)
        {
            if (characterData == null)
            {
                Debug.LogWarning("[UnitLoadoutManager] SetLoadout called with null CharacterData.");
                return;
            }

            if (!_loadouts.TryGetValue(characterData, out var loadout))
            {
                loadout = new UnitLoadout();
                _loadouts[characterData] = loadout;
            }

            if (abilities != null)
                loadout.abilities = SanitiseAbilityArray(abilities);

            loadout.passive = passive;
        }

        public bool HasLoadout(CharacterData characterData)
            => characterData != null && _loadouts.ContainsKey(characterData);

        public void ClearAllLoadouts()
            => _loadouts.Clear();

        public static Ability[] GetAbilities(Unit unit)
        {
            if (unit == null || unit.characterData == null) return new Ability[3];

            UnitLoadout loadout = null;
            bool found = Instance != null && Instance._loadouts.TryGetValue(unit.characterData, out loadout);

            if (found && loadout.abilities != null)
                return SanitiseAbilityArray(loadout.abilities);

            return SanitiseAbilityArray(unit.characterData.defaultAbilities);
        }

        public static PassiveAbility GetPassive(Unit unit)
        {
            if (unit == null || unit.characterData == null) return null;

            UnitLoadout loadout = null;
            bool found = Instance != null && Instance._loadouts.TryGetValue(unit.characterData, out loadout);

            if (found)
                return loadout.passive;

            return null;
        }

        public static ItemInstance GetItem(Unit unit)
        {
            if (unit == null || unit.characterData == null || Instance == null) return null;

            return Instance._loadouts.TryGetValue(unit.characterData, out var loadout) ? loadout.item : null;
        }

        public ItemInstance AddItem(ItemData data)
        {
            if (data == null) return null;

            var item = new ItemInstance(data);
            _inventory.Add(item);
            return item;
        }

        public void RemoveItem(ItemInstance item)
        {
            if (item == null) return;

            _inventory.Remove(item);
            UnequipEverywhere(item);
        }

        public void ClearInventory()
        {
            foreach (var item in _inventory)
                UnequipEverywhere(item);

            _inventory.Clear();
        }

        public bool EquipItem(CharacterData characterData, ItemInstance item)
        {
            if (characterData == null) return false;

            if (item != null && !_inventory.Contains(item))
            {
                Debug.LogWarning($"[UnitLoadoutManager] Tried to equip '{item.Data?.ItemName}' that is not in the inventory.");
                return false;
            }

            UnequipEverywhere(item);

            if (!_loadouts.TryGetValue(characterData, out var loadout))
            {
                loadout = new UnitLoadout();
                _loadouts[characterData] = loadout;
            }

            loadout.item = item;
            return true;
        }

        public void ConsumeItemUse(ItemInstance item)
        {
            if (item == null) return;

            item.ConsumeUse();

            if (item.IsUsedUp)
                RemoveItem(item);
        }

        private void UnequipEverywhere(ItemInstance item)
        {
            if (item == null) return;

            foreach (var loadout in _loadouts.Values)
            {
                if (loadout.item == item)
                    loadout.item = null;
            }
        }

        private static Ability[] SanitiseAbilityArray(Ability[] source)
        {
            var result = new Ability[3];
            if (source == null) return result;
            for (int i = 0; i < 3 && i < source.Length; i++)
                result[i] = source[i];
            return result;
        }
    }

    [System.Serializable]
    public class UnitLoadout
    {
        public Ability[] abilities;

        public PassiveAbility passive;

        public ItemInstance item;
    }
}