namespace ZoneReborn.World.Characters.Locomotion
{
    public sealed partial class CharacterLocomotion
    {
        public (
            CharacterPose Pose,
            CharacterWeaponController Weapon)
            PrepareAppearance(
                CharacterAsset asset,
                bool preserveWeapon,
                bool requestWeaponInHands)
        {
            ArgumentNullException.ThrowIfNull(asset);

            CharacterWeaponController weapon;

            if (preserveWeapon)
            {
                if (Weapon.Definition?.TypeId !=
                    asset.Weapon?.TypeId)
                {
                    throw new InvalidOperationException(
                        "Нельзя сохранить контроллер другого оружия.");
                }

                weapon = Weapon;
            }
            else
            {
                weapon = new CharacterWeaponController(
                    asset.Weapon,
                    _library,
                    asset.WeaponHolsterNode);

                weapon.Request(
                    requestWeaponInHands &&
                    asset.Weapon != null);
            }

            CharacterPose pose =
                Animator.PrepareAppearancePose(
                    asset,
                    weapon);

            return (pose, weapon);
        }

        public void CommitAppearance(
            CharacterPose pose,
            CharacterWeaponController weapon)
        {
            ArgumentNullException.ThrowIfNull(pose);
            ArgumentNullException.ThrowIfNull(weapon);

            Weapon = weapon;

            Animator.CommitAppearancePose(pose);
        }
    }
}
