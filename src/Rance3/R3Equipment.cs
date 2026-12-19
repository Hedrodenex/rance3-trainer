using System;
using System.Collections.Generic;

namespace R3Trainer.Rance3
{
    public sealed class R3EquipmentOption
    {
        public int Id { get; private set; }
        public string Name { get; private set; }
        public int Power { get; private set; }
        public int SpCost { get; private set; }

        public bool HasSpCost
        {
            get { return SpCost >= 0; }
        }

        internal R3EquipmentOption(int id, string name, int power, int spCost)
        {
            Id = id;
            Name = name;
            Power = power;
            SpCost = spCost;
        }
    }

    public sealed class R3CharacterEquipmentCatalog
    {
        public R3CharacterId CharacterId { get; private set; }
        public IList<R3EquipmentOption> Weapons { get; private set; }
        public IList<R3EquipmentOption> Armors { get; private set; }
        public bool CharacterHasWeaponSpCost { get; private set; }

        internal R3CharacterEquipmentCatalog(
            R3CharacterId characterId,
            bool characterHasWeaponSpCost,
            R3EquipmentOption[] weapons,
            R3EquipmentOption[] armors)
        {
            CharacterId = characterId;
            CharacterHasWeaponSpCost = characterHasWeaponSpCost;
            Weapons = Array.AsReadOnly(weapons);
            Armors = Array.AsReadOnly(armors);
        }

        public R3EquipmentOption FindWeapon(int id)
        {
            return FindById(Weapons, id);
        }

        public R3EquipmentOption FindArmor(int id)
        {
            return FindById(Armors, id);
        }

        public R3EquipmentOption GetHighestPowerWeapon()
        {
            return GetHighestPower(Weapons);
        }

        public R3EquipmentOption GetHighestDefenseArmor()
        {
            return GetHighestPower(Armors);
        }

        private static R3EquipmentOption FindById(IList<R3EquipmentOption> options, int id)
        {
            for (int index = 0; index < options.Count; index++)
            {
                if (options[index].Id == id)
                    return options[index];
            }
            return null;
        }

        private static R3EquipmentOption GetHighestPower(IList<R3EquipmentOption> options)
        {
            R3EquipmentOption best = null;
            for (int index = 0; index < options.Count; index++)
            {
                if (best == null || options[index].Power > best.Power)
                    best = options[index];
            }
            return best;
        }
    }

    public static class R3EquipmentCatalog
    {
        private static readonly R3CharacterEquipmentCatalog[] catalogs =
        {
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Rance, true,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "长剑", 5, 10),
                    new R3EquipmentOption(2, "长剑２", 9, 12),
                    new R3EquipmentOption(3, "闪电之剑", 15, 15),
                    new R3EquipmentOption(4, "日本刀", 22, 8),
                    new R3EquipmentOption(5, "村正", 30, 8),
                    new R3EquipmentOption(6, "破坏之剑", 48, 40),
                    new R3EquipmentOption(7, "圣剑", 50, 10),
                    new R3EquipmentOption(8, "魔剑卡奥斯", 200, 20)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "板甲", 5, -1),
                    new R3EquipmentOption(2, "板甲２", 8, -1),
                    new R3EquipmentOption(3, "血红之铠", 10, -1),
                    new R3EquipmentOption(4, "界阵之铠", 15, -1),
                    new R3EquipmentOption(5, "钢铁之铠", 22, -1),
                    new R3EquipmentOption(6, "圣铠", 50, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Cielle, false,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "海耶斯之杖", 5, -1),
                    new R3EquipmentOption(2, "西尔芙之杖", 10, -1),
                    new R3EquipmentOption(3, "盖亚之杖", 20, -1),
                    new R3EquipmentOption(4, "水晶之杖", 50, -1)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "定制服", 10, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Kanami, true,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "短剑", 3, 5),
                    new R3EquipmentOption(2, "忍剑", 10, 5),
                    new R3EquipmentOption(3, "虎彻", 20, 5),
                    new R3EquipmentOption(4, "风之忍刀", 42, 10)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "忍服", 7, -1),
                    new R3EquipmentOption(2, "风之忍服", 25, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Shizuka, false,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "海耶斯之杖", 5, -1),
                    new R3EquipmentOption(2, "西尔芙之杖", 10, -1),
                    new R3EquipmentOption(3, "盖亚之杖", 20, -1),
                    new R3EquipmentOption(4, "水晶之杖", 50, -1)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "魔法使之服", 7, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Sel, false,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "海耶斯之杖", 5, -1),
                    new R3EquipmentOption(2, "西尔芙之杖", 10, -1),
                    new R3EquipmentOption(3, "盖亚之杖", 20, -1),
                    new R3EquipmentOption(4, "水晶之杖", 50, -1)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "神官之服", 7, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Lia, true,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "短剑", 3, 5),
                    new R3EquipmentOption(2, "女王之鞭", 100, -1)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "高级礼服", 7, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Maris, true,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "短剑", 5, 5),
                    new R3EquipmentOption(5, "村正", 30, 8),
                    new R3EquipmentOption(6, "破坏之剑", 48, 40)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(1, "神官之服", 7, -1),
                    new R3EquipmentOption(4, "界阵之铠", 15, -1),
                    new R3EquipmentOption(5, "钢铁之铠", 22, -1)
                }),
            new R3CharacterEquipmentCatalog(
                R3CharacterId.Mili, true,
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(4, "日本刀", 22, 15)
                },
                new R3EquipmentOption[]
                {
                    new R3EquipmentOption(4, "界阵之铠", 15, -1)
                })
        };

        public static IList<R3CharacterEquipmentCatalog> Catalogs
        {
            get { return Array.AsReadOnly(catalogs); }
        }

        public static R3CharacterEquipmentCatalog Get(R3CharacterId id)
        {
            int index = (int)id;
            if (index < 0 || index >= catalogs.Length)
                throw new ArgumentOutOfRangeException("id");
            return catalogs[index];
        }

        public static string GetShieldName(int shieldId)
        {
            if (shieldId == 1)
                return "圣盾";
            if (shieldId == 2)
                return "普通的盾";
            return null;
        }

        public static bool IsStorySensitiveGear(R3CharacterId id, int weaponId, int armorId)
        {
            if (id != R3CharacterId.Rance)
                return false;
            return weaponId == 7 || weaponId == 8 || armorId == 6;
        }
    }
}
