namespace ZoneReborn.World.Items.Inventory
{
    public static class EquipmentModuleRules
    {
        public static bool IsHelmet(ItemDefinition definition)
        {
            return definition.Class == ItemClass.Cloth &&
                   definition.GameplayCategoryId == 43 &&
                   EquipmentRules.GetOriginalClothingSlots(definition)
                       .Contains(EquipmentSlot.Helmet);
        }

        public static bool IsMask(ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Cloth ||
                definition.GameplayCategoryId is not (18 or 64) ||
                definition.TypeId == 17995)
            {
                return false;
            }

            var slots = EquipmentRules.GetOriginalClothingSlots(definition);

            return slots.Contains(EquipmentSlot.Mouth) &&
                   slots.All(slot =>
                       slot is EquipmentSlot.Mouth or EquipmentSlot.Eyes);
        }

        public static bool IsHeadDevice(ItemDefinition definition)
        {
            return definition.Class == ItemClass.Cloth &&
                   (definition.TypeId == 14020 ||
                    definition.ReadText("EquipmentModule") == "HeadDevice");
        }

        public static bool IsVisor(ItemDefinition definition)
        {
            return definition.Class == ItemClass.Cloth &&
                   definition.ReadText("EquipmentModule") == "Visor";
        }

        public static bool IsArmorPlate(ItemDefinition definition)
        {
            return definition.Class == ItemClass.Loot &&
                   (definition.TypeId is 802216 or 802217 or 802225 or 802231 ||
                    definition.ReadText("EquipmentModule") == "ArmorPlate");
        }

        public static bool IsBelt(ItemDefinition definition)
        {
            if (definition.Class != ItemClass.Cloth ||
                definition.GameplayCategoryId != 21)
            {
                return false;
            }

            var slots = EquipmentRules.GetOriginalClothingSlots(definition);

            return slots.Contains(EquipmentSlot.Belt) &&
                   slots.All(slot =>
                       slot is EquipmentSlot.Belt or EquipmentSlot.Vest);
        }

        public static bool IsArtifact(ItemDefinition definition)
        {
            return definition.Class == ItemClass.Artifact &&
                   definition.ReadBool("Equipable");
        }

        public static EquipmentSlot[]? GetSlots(ItemDefinition definition)
        {
            if (IsHeadDevice(definition))
                return [EquipmentSlot.HelmetDevice];

            if (IsVisor(definition))
                return [EquipmentSlot.HelmetVisor];

            if (IsArmorPlate(definition))
                return [EquipmentSlot.ArmorPlate];

            if (IsMask(definition))
                return [EquipmentSlot.Mouth];

            if (IsBelt(definition))
                return [EquipmentSlot.Belt];

            if (IsArtifact(definition))
            {
                return
                [
                    EquipmentSlot.Artifact1,
                    EquipmentSlot.Artifact2,
                    EquipmentSlot.Artifact3
                ];
            }

            return null;
        }

        public static bool UsesIndependentSlot(ItemDefinition definition)
        {
            return IsHeadDevice(definition) ||
                   IsVisor(definition) ||
                   IsArmorPlate(definition) ||
                   IsArtifact(definition);
        }

        public static bool IsSlotAvailable(
            EquipmentSlot slot,
            Func<EquipmentSlot, ItemDefinition?> getItem)
        {
            var helmet = getItem(EquipmentSlot.Helmet);
            var armor = getItem(EquipmentSlot.Armor);
            var belt = getItem(EquipmentSlot.Belt);

            bool hasHelmet = helmet != null && IsHelmet(helmet);

            bool hasArmor = armor != null;

            bool hasBelt = belt != null && IsBelt(belt);

            return slot switch
            {
                EquipmentSlot.HelmetDevice =>
                    hasHelmet &&
                    helmet!.ReadBool("SupportsHeadDevice"),

                EquipmentSlot.HelmetVisor =>
                    hasHelmet &&
                    helmet!.ReadBool("SupportsVisor") &&
                    !helmet.ReadBool("HasVisor"),

                EquipmentSlot.ArmorPlate =>
                    hasArmor &&
                    armor!.ReadBool("SupportsArmorPlate"),

                EquipmentSlot.Artifact1 or
                EquipmentSlot.Artifact2 or
                EquipmentSlot.Artifact3 =>
                    hasArmor || hasBelt,

                _ => true
            };
        }
    }
}
