using UnityEngine;

namespace DDD.TNFY.BRAWL
{
    [System.Serializable]
    public class ItemInstance
    {
        [SerializeField] private ItemData data;
        [SerializeField] private int usesRemaining;

        public ItemData Data => data;
        public int UsesRemaining => usesRemaining;

        public bool HasUsesLeft =>
            data != null && (data.usage == ItemUsage.Unlimited || usesRemaining > 0);

        public bool IsUsedUp =>
            data != null && data.usage == ItemUsage.UsesEver && usesRemaining <= 0;

        public ItemInstance(ItemData data)
        {
            this.data = data;
            usesRemaining = data != null ? data.maxUses : 0;
        }

        public void RefreshForNewCombat()
        {
            if (data != null && data.usage == ItemUsage.UsesPerCombat)
                usesRemaining = data.maxUses;
        }

        public void ConsumeUse()
        {
            if (data == null || data.usage == ItemUsage.Unlimited) return;
            usesRemaining = Mathf.Max(0, usesRemaining - 1);
        }
    }
}