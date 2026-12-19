using UnityEngine;

namespace DDD.TNFY.BRAWL
{
    public enum ItemUsage
    {
        Unlimited,
        UsesEver,
        UsesPerCombat
    }

    [CreateAssetMenu(menuName = "TNFY Brawl/Item")]
    public class ItemData : ScriptableObject
    {
        public Ability activeAbility;

        public ItemUsage usage = ItemUsage.Unlimited;

        [Min(1)] public int maxUses = 1;

        public string ItemName => activeAbility != null ? activeAbility.abilityName : name;
        public string Description => activeAbility != null ? activeAbility.description : "";
        public Sprite Icon => activeAbility != null ? activeAbility.image : null;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (activeAbility == null)
            {
                Debug.LogWarning($"[ItemData] '{name}' has no Active Ability. The item cannot be used.", this);
                return;
            }

            if (activeAbility.endTurnOnCast)
            {
                Debug.LogWarning(
                    $"[ItemData] '{name}' uses '{activeAbility.abilityName}', which has End Turn On Cast ticked. " +
                    $"Items are free actions, so this is ignored when the ability is used from an item.", this);
            }
        }
#endif
    }
}