# ZoneReborn — полный каталог предметов и категорий

Дата снимка: 26.12.2026. Ветка: `feature/terrain-import`.

Источники: [каталог bin/packs/items](https://github.com/jsvJesus/ZR/tree/feature/terrain-import/bin/packs/items), [manifest.json](https://github.com/jsvJesus/ZR/blob/feature/terrain-import/bin/packs/items/manifest.json), [layout-plan.json](https://github.com/jsvJesus/ZR/blob/feature/terrain-import/bin/packs/items/layout-plan.json).

Версия каталога: `ff752135971decf486999592829423bfd03cde483e23656bb86257e00f91bd25`.

## 1. Общая статистика

| Показатель | Количество |
|---|---:|
| Предметы | 2231 |
| Уникальные TypeID | 2231 |
| Категории и подкатегории | 95 |
| Корневые категории | 17 |
| Категории с собственными предметами | 83 |
| Категории без собственных предметов (родительские) | 12 |

Включены все определения из активного манифеста, в том числе системные шаблоны, тестовые и отключённые записи. Наличие в каталоге не означает доступность предмета игроку.

Названия и идентификаторы категорий прочитаны из всех 95 актуальных `category.json`. Пути и состав предметов сверены с манифестом. Названия и классы существующих предметов получены из плана раскладки; 69 новых или изменённых определений дополнительно проверены по актуальным JSON. При отсутствии русского названия используется английское, если оно есть. Статусы доступности, характеристики и зависимости каждого предмета отдельно не проверялись.

## 2. Корневые категории

| № | CategoryID | Название | Путь | Всего предметов с подкатегориями |
|---:|---:|---|---|---:|
| 1 | 1000 | Боеприпасы | `ammunition` | 101 |
| 2 | 1003 | Артефакты | `artifacts` | 75 |
| 3 | 1006 | Кастомизация | `customization` | 30 |
| 4 | 1021 | Приборы | `devices` | 62 |
| 5 | 1029 | Документы | `documents` | 83 |
| 6 | 1030 | Экипировка | `equipment` | 179 |
| 7 | 1050 | Взрывчатые предметы | `explosives` | 35 |
| 8 | 1051 | Медицина | `medicine` | 67 |
| 9 | 1052 | Разное | `miscellaneous` | 210 |
| 10 | 1053 | Модули | `modules` | 187 |
| 11 | 1061 | Упаковки и наборы | `packages` | 451 |
| 12 | 1062 | Детали | `parts` | 8 |
| 13 | 1064 | Провизия | `provisions` | 64 |
| 14 | 1065 | Ресурсы | `resources` | 584 |
| 15 | 1078 | Системные записи | `system` | 15 |
| 16 | 1080 | Ценности | `valuables` | 6 |
| 17 | 1082 | Оружие | `weapons` | 74 |
| | | **Итого** | | **2231** |

## 3. Все категории и подкатегории

«Прямые» — предметы непосредственно в данной категории; «Всего» — также во всех её подкатегориях.

| CategoryID | ParentID | Название | Путь | Прямые | Всего |
|---:|---:|---|---|---:|---:|
| 1000 | — | Боеприпасы | `ammunition` | 0 | 101 |
| 1001 | 1000 | Патроны | `ammunition/cartridges` | 81 | 81 |
| 1002 | 1000 | Боеприпасы для гранатомётов | `ammunition/launcher_rounds` | 20 | 20 |
| 1003 | — | Артефакты | `artifacts` | 70 | 75 |
| 1004 | 1003 | Контейнеры артефактов | `artifacts/containers` | 3 | 3 |
| 1005 | 1003 | Особые артефакты | `artifacts/special` | 2 | 2 |
| 1006 | — | Кастомизация | `customization` | 0 | 30 |
| 1007 | 1006 | Аксессуары | `customization/accessories` | 0 | 8 |
| 1008 | 1007 | Аксессуары для ушей | `customization/accessories/ears` | 2 | 2 |
| 1009 | 1007 | Аксессуары для глаз | `customization/accessories/eyes` | 4 | 4 |
| 1010 | 1007 | Аксессуары для лица | `customization/accessories/mouth` | 2 | 2 |
| 1011 | 1006 | Бороды | `customization/beards` | 3 | 3 |
| 1012 | 1006 | Одежда | `customization/clothing` | 0 | 4 |
| 1013 | 1012 | Куртки | `customization/clothing/jackets` | 1 | 1 |
| 1014 | 1012 | Брюки | `customization/clothing/pants` | 3 | 3 |
| 1015 | 1006 | Лица | `customization/faces` | 3 | 3 |
| 1016 | 1006 | Обувь | `customization/footwear` | 1 | 1 |
| 1017 | 1006 | Перчатки | `customization/gloves` | 1 | 1 |
| 1018 | 1006 | Волосы | `customization/hair` | 6 | 6 |
| 1019 | 1006 | Головные уборы | `customization/headwear` | 1 | 1 |
| 1020 | 1006 | Усы | `customization/moustaches` | 3 | 3 |
| 1021 | — | Приборы | `devices` | 0 | 62 |
| 1022 | 1021 | Магнитные захваты | `devices/artifact_extractors` | 5 | 5 |
| 1023 | 1021 | Бинокли | `devices/binoculars` | 2 | 2 |
| 1024 | 1021 | Кухонные принадлежности | `devices/cooking` | 7 | 7 |
| 1025 | 1021 | Источники питания | `devices/power_sources` | 7 | 7 |
| 1026 | 1021 | Радиационный контроль | `devices/radiation` | 1 | 1 |
| 1027 | 1021 | Радиостанции | `devices/radios` | 5 | 5 |
| 1028 | 1021 | Инструменты | `devices/tools` | 35 | 35 |
| 1029 | — | Документы | `documents` | 83 | 83 |
| 1030 | — | Экипировка | `equipment` | 0 | 179 |
| 1031 | 1030 | Бронежилеты | `equipment/armor` | 16 | 16 |
| 1032 | 1030 | Рюкзаки | `equipment/backpacks` | 9 | 9 |
| 1033 | 1030 | Пояса | `equipment/belts` | 2 | 2 |
| 1034 | 1030 | Дыхательные системы | `equipment/breathing_systems` | 1 | 1 |
| 1035 | 1030 | Одежда | `equipment/clothing` | 0 | 47 |
| 1036 | 1035 | Куртки | `equipment/clothing/jackets` | 28 | 28 |
| 1037 | 1035 | Брюки | `equipment/clothing/pants` | 19 | 19 |
| 1038 | 1030 | Очки | `equipment/eyewear` | 5 | 5 |
| 1039 | 1030 | Обувь | `equipment/footwear` | 11 | 11 |
| 1040 | 1030 | Фильтры противогазов | `equipment/gas_mask_filters` | 6 | 6 |
| 1041 | 1030 | Противогазы | `equipment/gas_masks` | 8 | 8 |
| 1042 | 1030 | Перчатки | `equipment/gloves` | 6 | 6 |
| 1043 | 1030 | Головные уборы | `equipment/headwear` | 10 | 10 |
| 1044 | 1030 | Чехлы шлемов | `equipment/helmet_covers` | 9 | 9 |
| 1045 | 1030 | Шлемы | `equipment/helmets` | 21 | 21 |
| 1046 | 1030 | Маски | `equipment/masks` | 6 | 6 |
| 1047 | 1030 | Модули | `equipment/modules` | 1 | 1 |
| 1048 | 1030 | Костюмы | `equipment/suits` | 18 | 18 |
| 1049 | 1030 | Жилеты | `equipment/vests` | 3 | 3 |
| 1050 | — | Взрывчатые предметы | `explosives` | 35 | 35 |
| 1051 | — | Медицина | `medicine` | 67 | 67 |
| 1052 | — | Разное | `miscellaneous` | 210 | 210 |
| 1053 | — | Модули | `modules` | 0 | 187 |
| 1054 | 1053 | Детали магазинов | `modules/magazine_parts` | 17 | 17 |
| 1055 | 1053 | Магазины | `modules/magazines` | 94 | 94 |
| 1056 | 1053 | Крепления | `modules/mounts` | 13 | 13 |
| 1057 | 1053 | Дульные устройства | `modules/muzzle_devices` | 32 | 32 |
| 1058 | 1053 | Прицелы | `modules/scopes` | 24 | 24 |
| 1059 | 1053 | Тактические модули | `modules/tactical` | 5 | 5 |
| 1060 | 1053 | Подствольные модули | `modules/underbarrel` | 2 | 2 |
| 1061 | — | Упаковки и наборы | `packages` | 451 | 451 |
| 1062 | — | Детали | `parts` | 0 | 8 |
| 1063 | 1062 | Неклассифицированные | `parts/unclassified` | 8 | 8 |
| 1064 | — | Провизия | `provisions` | 64 | 64 |
| 1065 | — | Ресурсы | `resources` | 0 | 584 |
| 1066 | 1065 | Компоненты патронов | `resources/ammunition_parts` | 6 | 6 |
| 1067 | 1065 | Чертежи | `resources/blueprints` | 119 | 119 |
| 1068 | 1065 | Химическое оборудование | `resources/chemical_equipment` | 13 | 13 |
| 1069 | 1065 | Химические вещества | `resources/chemicals` | 66 | 66 |
| 1070 | 1065 | Электроника | `resources/electronics` | 28 | 28 |
| 1071 | 1065 | Ткани | `resources/fabrics` | 13 | 13 |
| 1072 | 1065 | Компоненты гранат | `resources/grenade_parts` | 7 | 7 |
| 1073 | 1065 | Материалы | `resources/materials` | 54 | 54 |
| 1074 | 1065 | Грибы | `resources/mushrooms` | 18 | 18 |
| 1075 | 1065 | Природные ресурсы | `resources/natural` | 124 | 124 |
| 1076 | 1065 | Растения | `resources/plants` | 29 | 29 |
| 1077 | 1065 | Детали оружия | `resources/weapon_parts` | 107 | 107 |
| 1078 | — | Системные записи | `system` | 8 | 15 |
| 1079 | 1078 | Шаблоны оружия | `system/weapon_templates` | 7 | 7 |
| 1080 | — | Ценности | `valuables` | 0 | 6 |
| 1081 | 1080 | Украшения | `valuables/jewelry` | 6 | 6 |
| 1082 | — | Оружие | `weapons` | 0 | 74 |
| 1083 | 1082 | Автоматы | `weapons/assault_rifles` | 32 | 32 |
| 1084 | 1082 | Боевые винтовки | `weapons/battle_rifles` | 1 | 1 |
| 1085 | 1082 | Гранатомёты | `weapons/grenade_launchers` | 1 | 1 |
| 1086 | 1082 | Пулемёты | `weapons/machine_guns` | 5 | 5 |
| 1087 | 1082 | Пистолеты | `weapons/pistols` | 8 | 8 |
| 1088 | 1082 | Револьверы | `weapons/revolvers` | 1 | 1 |
| 1089 | 1082 | Винтовки | `weapons/rifles` | 3 | 3 |
| 1090 | 1082 | Реактивные гранатомёты | `weapons/rocket_launchers` | 2 | 2 |
| 1091 | 1082 | Дробовики | `weapons/shotguns` | 7 | 7 |
| 1092 | 1082 | Снайперские винтовки | `weapons/sniper_rifles` | 5 | 5 |
| 1093 | 1082 | Распылители | `weapons/sprayers` | 2 | 2 |
| 1094 | 1082 | Пистолеты-пулемёты | `weapons/submachine_guns` | 7 | 7 |

## 4. Распределение по классам

| ItemClass | Количество |
|---|---:|
| `Ammo` | 105 |
| `Artifact` | 70 |
| `Buff` | 820 |
| `Cloth` | 210 |
| `Explosion` | 35 |
| `Gadget` | 37 |
| `Loot` | 671 |
| `Part` | 201 |
| `Weapon` | 82 |

## 5. Полный список предметов

Порядковый номер сквозной; TypeID — постоянный идентификатор предмета. Полный путь файла: `bin/packs/items/definitions/<путь категории>/<имя файла>`. Знак «—» вместо названия означает отсутствие содержательного имени в полученных данных. Одинаковые отображаемые названия с разными TypeID сохранены как отдельные записи.

### Патроны — `ammunition/cartridges`

CategoryID: `1001`. Предметов: **81**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1 | 600 | Патрон 7.62х38R | `Ammo` | `ammo_762x38r_fmj_600.json` |
| 2 | 601 | Патрон 5.45х39 ПС | `Ammo` | `ammo_545x39_fmj_601.json` |
| 3 | 602 | Патрон 9х19 luger | `Ammo` | `ammo_9x19_fmj_602.json` |
| 4 | 603 | Патрон 7.62х51 M59 | `Ammo` | `ammo_762x51_fmj_603.json` |
| 5 | 604 | Патрон 9х39 СП-5 | `Ammo` | `ammo_9x39_fmj_sp5_604.json` |
| 6 | 605 | Патрон 9х18 ПБМ | `Ammo` | `ammo_9x18_ap_605.json` |
| 7 | 606 | Патрон 12х70 картечь 0000 | `Ammo` | `ammo_12x70_hp_8_606.json` |
| 8 | 607 | Патрон 12х76 картечь 0000 | `Ammo` | `ammo_12x76_hp_10_607.json` |
| 9 | 608 | Патрон 5.56х45 М855 | `Ammo` | `ammo_556x45_fmj_ss109_608.json` |
| 10 | 610 | Патрон 9х18 ПСВ с паучьим ядом | `Ammo` | `ammo_9x18_hp_poison_610.json` |
| 11 | 613 | Патрон 7.62х54R ЛПС | `Ammo` | `ammo_762x54r_fmj_613.json` |
| 12 | 614 | Патрон 9х18 ПСВ | `Ammo` | `ammo_9x18_hp_614.json` |
| 13 | 615 | Патрон 9х19 ПБП | `Ammo` | `ammo_9x19_ap_615.json` |
| 14 | 616 | Патрон 9х19 FMJ | `Ammo` | `ammo_9x19_hp_616.json` |
| 15 | 621 | Патрон 7.62х25 TT | `Ammo` | `ammo_762x25_fmj_621.json` |
| 16 | 622 | Патрон 7.62х25 FMJ | `Ammo` | `ammo_762x25_hp_622.json` |
| 17 | 624 | Патрон 9х18 ПМ | `Ammo` | `ammo_9x18_fmj_624.json` |
| 18 | 625 | Патрон 9х39 ПАБ-9 | `Ammo` | `ammo_9x39_ap_pab9_625.json` |
| 19 | 626 | Патрон 9х39 СП-6 | `Ammo` | `ammo_9x39_ap_sp6_626.json` |
| 20 | 627 | Патрон 5.45х39 БП | `Ammo` | `ammo_545x39_ap_627.json` |
| 21 | 628 | Патрон 5.45х39 БС | `Ammo` | `ammo_545x39_ap_wol_628.json` |
| 22 | 630 | Патрон 5.56х45 FMJ | `Ammo` | `ammo_556x45_fmj_rem_630.json` |
| 23 | 631 | Патрон 5.56х45 М995 | `Ammo` | `ammo_556x45_ap_631.json` |
| 24 | 632 | Патрон 7.62х39 ПС | `Ammo` | `ammo_762x39_fmj_632.json` |
| 25 | 633 | Патрон 7.62х39 БП | `Ammo` | `ammo_762x39_ap_633.json` |
| 26 | 635 | Патрон 7.62х51 M61 | `Ammo` | `ammo_762x51_ap_635.json` |
| 27 | 636 | Патрон 7.62х54R БП | `Ammo` | `ammo_762x54r_ap_636.json` |
| 28 | 637 | Патрон 7.62х54R TMS | `Ammo` | `ammo_762x54r_hp_637.json` |
| 29 | 638 | Патрон 12.7x99 М33 | `Ammo` | `ammo_50bmg_fmj_638.json` |
| 30 | 639 | Патрон 12.7x99 М2 (брон.) | `Ammo` | `ammo_50bmg_ap_639.json` |
| 31 | 640 | Патрон 12х70 пуля | `Ammo` | `ammo_12x70_fmj_640.json` |
| 32 | 641 | Патрон 12х70 картечь 00 | `Ammo` | `ammo_12x70_hp_12_641.json` |
| 33 | 642 | Патрон 12х76 пуля | `Ammo` | `ammo_12x76_fmj_642.json` |
| 34 | 643 | Патрон 12х76 картечь 00 | `Ammo` | `ammo_12x76_hp_15_643.json` |
| 35 | 653 | Патрон 7.62х54R TMS_T | `Ammo` | `ammo_762x54r_test_653.json` |
| 36 | 654 | Патрон 7.62х51 FMJ | `Ammo` | `ammo_762x51_hp_654.json` |
| 37 | 655 | Патрон 7.62х51 М993 | `Ammo` | `ammo_762x51_ap_wol_655.json` |
| 38 | 656 | Патрон 7.62х54R БС | `Ammo` | `ammo_762x54r_ap_wol_656.json` |
| 39 | 657 | Патрон 9x18 (трвм.) | `Ammo` | `ammo_9x18_blank_657.json` |
| 40 | 658 | Патрон 9х19 (трвм.) | `Ammo` | `ammo_9x19_blank_658.json` |
| 41 | 659 | Патрон 9x33 (трвм.) | `Ammo` | `ammo_357_magnum_blank_659.json` |
| 42 | 660 | Патрон 7.62х25 (трвм.) | `Ammo` | `ammo_762x25_blank_660.json` |
| 43 | 661 | Патрон 7.62х38 (трвм.) | `Ammo` | `ammo_45_acp_blank_661.json` |
| 44 | 662 | Патрон 9х39 (трвм.) | `Ammo` | `ammo_9x39_blank_662.json` |
| 45 | 663 | Патрон 5.45х39 (трвм.) | `Ammo` | `ammo_545x39_blank_663.json` |
| 46 | 664 | Патрон 5.56х45 (трвм.) | `Ammo` | `ammo_556x45_blank_664.json` |
| 47 | 665 | Патрон 7.62х39 (трвм.) | `Ammo` | `ammo_762x39_blank_665.json` |
| 48 | 666 | Патрон 7.62х51 (трвм.) | `Ammo` | `ammo_762x51_blank_666.json` |
| 49 | 667 | Патрон 7.62х54R (трвм.) | `Ammo` | `ammo_762x54r_blank_667.json` |
| 50 | 669 | Патрон 12х70 (трвм.) | `Ammo` | `ammo_12x70_blank_669.json` |
| 51 | 670 | Патрон 12х76 (трвм.) | `Ammo` | `ammo_12x76_blank_670.json` |
| 52 | 671 | Патрон 9х19 FMJ с паучьим ядом | `Ammo` | `ammo_9x19_hp_poison_671.json` |
| 53 | 672 | Патрон 9х39 с паучьим ядом | `Ammo` | `ammo_9x39_poison_672.json` |
| 54 | 678 | Патрон .45 ACP | `Ammo` | `ammo_45_acp_fmj_678.json` |
| 55 | 680 | Патрон 7.62х39 НР | `Ammo` | `ammo_762x39_hp_680.json` |
| 56 | 602001 | Патрон .243 Winchester | `Ammo` | `ammo_243_winchester_602001.json` |
| 57 | 602002 | Патрон .243 Winchester Hunter | `Ammo` | `ammo_243_winchester_hunter_602002.json` |
| 58 | 602003 | Патрон .50 Action Express | `Ammo` | `ammo_50_action_express_602003.json` |
| 59 | 602004 | Патрон .50 Action Express Hunter | `Ammo` | `ammo_50_action_express_hunter_602004.json` |
| 60 | 602008 | Раствор для ОСА-01 | `Ammo` | `substance_for_osa_01_602008.json` |
| 61 | 602009 | Огнеметное топливо | `Ammo` | `flamethrower_fuel_602009.json` |
| 62 | 610020 | Патрон 7.62х39 Т45М (красный) | `Ammo` | `ammo_762x39_tracer_red_610020.json` |
| 63 | 610021 | Патрон 7.62х39 Т45М (зеленый) | `Ammo` | `ammo_762x39_tracer_green_610021.json` |
| 64 | 610022 | Патрон 7.62х39 Т45М (синий) | `Ammo` | `ammo_762x39_tracer_blue_610022.json` |
| 65 | 610023 | Патрон 7.62х39 Т45М (желтый) | `Ammo` | `ammo_762x39_tracer_orange_610023.json` |
| 66 | 610030 | Патрон 5.45х39 Т (красный) | `Ammo` | `ammo_545x39_fmj_tracer_red_610030.json` |
| 67 | 610031 | Патрон 5.45х39 Т (зеленый) | `Ammo` | `ammo_545x39_fmj_green_610031.json` |
| 68 | 610032 | Патрон 5.45х39 Т (синий) | `Ammo` | `ammo_545x39_fmj_blue_610032.json` |
| 69 | 610033 | Патрон 5.45х39 Т (желтый) | `Ammo` | `ammo_545x39_fmj_orange_610033.json` |
| 70 | 610040 | Патрон 12х70 с трассирующей пулей (кр.) | `Ammo` | `ammo_12x70_fmj_tracer_red_610040.json` |
| 71 | 610041 | Патрон 12х70 с трассирующей пулей (зел.) | `Ammo` | `ammo_12x70_fmj_tracer_green_610041.json` |
| 72 | 610042 | Патрон 12х70 с трассирующей пулей (син.) | `Ammo` | `ammo_12x70_fmj_tracer_blue_610042.json` |
| 73 | 610043 | Патрон 12х70 с трассирующей пулей (жел.) | `Ammo` | `ammo_12x70_fmj_tracer_orange_610043.json` |
| 74 | 610070 | Патрон 12х76 с трассирующей пулей (кр.) | `Ammo` | `ammo_12x76_fmj_tracer_red_610070.json` |
| 75 | 610071 | Патрон 12х76 с трассирующей пулей (зел.) | `Ammo` | `ammo_12x76_fmj_tracer_green_610071.json` |
| 76 | 610072 | Патрон 12х76 с трассирующей пулей (син.) | `Ammo` | `ammo_12x76_fmj_tracer_blue_610072.json` |
| 77 | 610073 | Патрон 12х76 с трассирующей пулей (жел.) | `Ammo` | `ammo_12x76_fmj_tracer_orange_610073.json` |
| 78 | 610080 | Патрон 5.56х45 М856 (красный) | `Ammo` | `ammo_556x45_fmj_ss109_tracer_red_610080.json` |
| 79 | 610081 | Патрон 5.56х45 М856 (зеленый) | `Ammo` | `ammo_556x45_fmj_ss109_tracer_green_610081.json` |
| 80 | 610082 | Патрон 5.56х45 M856 (синий) | `Ammo` | `ammo_556x45_fmj_ss109_tracer_blue_610082.json` |
| 81 | 610083 | Патрон 5.56х45 M856 (желтый) | `Ammo` | `ammo_556x45_fmj_ss109_tracer_orange_610083.json` |

### Боеприпасы для гранатомётов — `ammunition/launcher_rounds`

CategoryID: `1002`. Предметов: **20**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 82 | 612 | Снаряд ОГ-7В "Осколок" | `Ammo` | `ammo_rpg7_og7v_612.json` |
| 83 | 647 | Выстрел ПГ-7ВЛ (брон.) | `Ammo` | `ammo_rpg7_pg7vl_luch_647.json` |
| 84 | 648 | Снаряд ТБГ-7В "Танин" (эксп.) | `Ammo` | `ammo_rpg7_tgb7v_tanin_648.json` |
| 85 | 649 | Снаряд ПГ-7ВМ | `Ammo` | `ammo_rpg7_pg7v_649.json` |
| 86 | 651 | Гранатомётная ракета M74 | `Ammo` | `ammo_m74_hp_651.json` |
| 87 | 602006 | Выстрел M406 | `Ammo` | `m406_shot_602006.json` |
| 88 | 602007 | Выстрел M397 | `Ammo` | `m397_shot_602007.json` |
| 89 | 603600 | Ракета вертолёта | `Ammo` | `ammo_helicopter_rocket_603600.json` |
| 90 | 700500 | Выстрел ВОГ-25 | `Ammo` | `vog_25_700500.json` |
| 91 | 700501 | Выстрел ВОГ-25П | `Ammo` | `vog_25p_700501.json` |
| 92 | 700502 | Выстрел ВОГ-25М | `Ammo` | `vog_25m_700502.json` |
| 93 | 700503 | Выстрел ВОГ-25ПМ | `Ammo` | `vog_25pm_700503.json` |
| 94 | 700504 | Выстрел ВФГ-25 | `Ammo` | `vfg_25_700504.json` |
| 95 | 700505 | Выстрел ВОГ-25ИН | `Ammo` | `vog_25in_700505.json` |
| 96 | 700506 | Выстрел ВУС-25 | `Ammo` | `vus_25_700506.json` |
| 97 | 700507 | Выстрел ВЗГ-25 | `Ammo` | `vzg_25_700507.json` |
| 98 | 700508 | Выстрел ВСГ-25 | `Ammo` | `vsg_25_700508.json` |
| 99 | 700509 | Выстрел АСЗ-40 | `Ammo` | `asz_40_700509.json` |
| 100 | 700510 | Выстрел ГДМ-40 | `Ammo` | `gdm_40_700510.json` |
| 101 | 700511 | Выстрел "Гвоздь" | `Ammo` | `vog_nail_700511.json` |

### Артефакты — `artifacts`

CategoryID: `1003`. Предметов: **70**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 102 | 206 | Артефакт "Разбитый экран" | `Artifact` | `artifact_noob_206.json` |
| 103 | 207 | Артефакт "Везувий" | `Artifact` | `artifact_vezuviy_207.json` |
| 104 | 208 | Артефакт "Марево" | `Artifact` | `artifact_marevo_208.json` |
| 105 | 209 | Артефакт "Проводник" | `Artifact` | `artifact_provodnik_209.json` |
| 106 | 210 | Артефакт "Грелка" | `Artifact` | `artifact_warmer_210.json` |
| 107 | 211 | Артефакт "Метеор" | `Artifact` | `artifact_sphere_211.json` |
| 108 | 212 | Артефакт "Источник" | `Artifact` | `artifact_tutorial_212.json` |
| 109 | 210000 | Артефакт "Экран α" | `Artifact` | `artifact_screen_alpha_210000.json` |
| 110 | 210001 | Артефакт "Экран β" | `Artifact` | `artifact_screen_beta_210001.json` |
| 111 | 210002 | Артефакт "Экран γ" | `Artifact` | `artifact_screen_gamma_210002.json` |
| 112 | 210003 | Артефакт "Экран δ" | `Artifact` | `artifact_screen_delta_210003.json` |
| 113 | 210004 | Артефакт "Экран ε" | `Artifact` | `artifact_screen_epsilon_210004.json` |
| 114 | 210005 | Артефакт "Подушка α" | `Artifact` | `artifact_pillow_alpha_210005.json` |
| 115 | 210006 | Артефакт "Подушка β" | `Artifact` | `artifact_pillow_beta_210006.json` |
| 116 | 210007 | Артефакт "Подушка γ" | `Artifact` | `artifact_pillow_gamma_210007.json` |
| 117 | 210008 | Артефакт "Подушка δ" | `Artifact` | `artifact_pillow_delta_210008.json` |
| 118 | 210009 | Артефакт "Подушка ε" | `Artifact` | `artifact_pillow_epsilon_210009.json` |
| 119 | 210010 | Артефакт "Щит α" | `Artifact` | `artifact_shield_alpha_210010.json` |
| 120 | 210011 | Артефакт "Щит β" | `Artifact` | `artifact_shield_beta_210011.json` |
| 121 | 210012 | Артефакт "Щит γ" | `Artifact` | `artifact_shield_gamma_210012.json` |
| 122 | 210013 | Артефакт "Щит δ" | `Artifact` | `artifact_shield_delta_210013.json` |
| 123 | 210014 | Артефакт "Щит ε" | `Artifact` | `artifact_shield_epsilon_210014.json` |
| 124 | 210015 | Артефакт "Резина α" | `Artifact` | `artifact_rubber_alpha_210015.json` |
| 125 | 210016 | Артефакт "Резина β" | `Artifact` | `artifact_rubber_beta_210016.json` |
| 126 | 210017 | Артефакт "Резина γ" | `Artifact` | `artifact_rubber_gamma_210017.json` |
| 127 | 210018 | Артефакт "Резина δ" | `Artifact` | `artifact_rubber_delta_210018.json` |
| 128 | 210019 | Артефакт "Резина ε" | `Artifact` | `artifact_rubber_epsilon_210019.json` |
| 129 | 210020 | Артефакт "Антиграв α" | `Artifact` | `artifact_antigrav_alpha_210020.json` |
| 130 | 210021 | Артефакт "Антиграв β" | `Artifact` | `artifact_antigrav_beta_210021.json` |
| 131 | 210022 | Артефакт "Антиграв γ" | `Artifact` | `artifact_antigrav_gamma_210022.json` |
| 132 | 210023 | Артефакт "Антиграв δ" | `Artifact` | `artifact_antigrav_delta_210023.json` |
| 133 | 210024 | Артефакт "Антиграв ε" | `Artifact` | `artifact_antigrav_epsilon_210024.json` |
| 134 | 210025 | Артефакт "Разбитый экран" | `Artifact` | `artifact_broken_screen_210025.json` |
| 135 | 210026 | Нижняя часть артефакта "Льдышка" | `Artifact` | `the_down_part_of_the_artifact_ice_210026.json` |
| 136 | 210027 | Верхняя часть артефакта "Льдышка" | `Artifact` | `the_upper_part_of_the_artifact_ice_210027.json` |
| 137 | 210028 | Правая часть артефакта "Льдышка" | `Artifact` | `the_right_part_of_the_artifact_ice_210028.json` |
| 138 | 210029 | Левая часть артефакта "Льдышка" | `Artifact` | `the_left_part_of_the_artifact_ice_210029.json` |
| 139 | 210030 | Артефакт "Льдышка" | `Artifact` | `artifact_ice_210030.json` |
| 140 | 210031 | Артефакт "Сгусток огней" | `Artifact` | `artifact_fireball_210031.json` |
| 141 | 210032 | Артефакт "Тело" | `Artifact` | `artifact_body_210032.json` |
| 142 | 210033 | Правая часть артефакта "Спутник" | `Artifact` | `the_right_part_of_the_artifact_sputnik_210033.json` |
| 143 | 210034 | Левая часть артефакта "Спутник" | `Artifact` | `the_left_part_of_the_artifact_sputnik_210034.json` |
| 144 | 210035 | Артефакт "Спутник" | `Artifact` | `artifact_sputnik_210035.json` |
| 145 | 210036 | Верхняя часть артефакта "Спутник" | `Artifact` | `the_upper_part_of_the_artifact_sputnik_210036.json` |
| 146 | 210037 | Нижняя часть артефакта "Спутник" | `Artifact` | `the_down_part_of_the_artifact_sputnik_210037.json` |
| 147 | 210070 | Артефакт "Стабилизатор α" | `Artifact` | `artifact_stabilizer_alpha_210070.json` |
| 148 | 210071 | Артефакт "Стабилизатор β" | `Artifact` | `artifact_stabilizer_beta_210071.json` |
| 149 | 210072 | Артефакт "Стабилизатор γ" | `Artifact` | `artifact_stabilizer_gamma_210072.json` |
| 150 | 210073 | Артефакт "Стабилизатор δ" | `Artifact` | `artifact_stabilizer_delta_210073.json` |
| 151 | 210074 | Артефакт "Стабилизатор ε" | `Artifact` | `artifact_stabilizer_epsilon_210074.json` |
| 152 | 210100 | Нестабильное ядро артефакта "Метеор" | `Artifact` | `artifact_sphere_core_210100.json` |
| 153 | 210101 | Раскаленный кусок #1 внутреннего радиуса артефакта "Метеор" | `Artifact` | `artifact_sphere_inside_element_1_210101.json` |
| 154 | 210102 | Раскаленный кусок #2 внутреннего радиуса артефакта "Метеор" | `Artifact` | `artifact_sphere_inside_element_2_210102.json` |
| 155 | 210103 | Раскаленный кусок #3 внутреннего радиуса артефакта "Метеор" | `Artifact` | `artifact_sphere_inside_element_3_210103.json` |
| 156 | 210104 | Раскаленный кусок #4 внутреннего радиуса артефакта "Метеор" | `Artifact` | `artifact_sphere_inside_element_4_210104.json` |
| 157 | 210105 | Кусок #1 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_1_210105.json` |
| 158 | 210106 | Кусок #2 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_2_210106.json` |
| 159 | 210107 | Кусок #3 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_3_210107.json` |
| 160 | 210108 | Кусок #4 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_4_210108.json` |
| 161 | 210109 | Кусок #5 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_5_210109.json` |
| 162 | 210110 | Кусок #6 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_6_210110.json` |
| 163 | 210111 | Кусок #7 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_7_210111.json` |
| 164 | 210112 | Кусок #8 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_8_210112.json` |
| 165 | 210113 | Кусок #9 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_9_210113.json` |
| 166 | 210114 | Кусок #10 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_10_210114.json` |
| 167 | 210115 | Кусок #11 оболочки артефакта "Метеор" | `Artifact` | `artifact_sphere_outside_element_11_210115.json` |
| 168 | 210121 | Левая часть кусков артефакта "Метеор" | `Artifact` | `artifact_sphere_quad_element_1_210121.json` |
| 169 | 210122 | Правая часть кусков артефакта "Метеор" | `Artifact` | `artifact_sphere_quad_element_2_210122.json` |
| 170 | 210123 | Верхняя часть кусков артефакта "Метеор" | `Artifact` | `artifact_sphere_quad_element_3_210123.json` |
| 171 | 210124 | Нижняя часть кусков артефакта "Метеор" | `Artifact` | `artifact_sphere_quad_element_4_210124.json` |

### Контейнеры артефактов — `artifacts/containers`

CategoryID: `1004`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 172 | 410250 | Малый контейнер для хранения артефактов | `Buff` | `artefact_container_level1_buff_410250.json` |
| 173 | 410251 | Большой контейнер для хранения артефактов | `Buff` | `artefact_container_level2_buff_410251.json` |
| 174 | 410326 | Большой контейнер для хранения артефактов, увеличенной ёмкости | `Buff` | `artefact_container_donate_buff_410326.json` |

### Особые артефакты — `artifacts/special`

CategoryID: `1005`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 175 | 402502 | Новогодний проводник | `Buff` | `new_year_s_eve_conductor_402502.json` |
| 176 | 402515 | Артефакт "Петля" | `Buff` | `artifact_loop_402515.json` |

### Аксессуары для ушей — `customization/accessories/ears`

CategoryID: `1008`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 177 | 19910 | Наушники "Гамма" | `Cloth` | `headphones_gamma_19910.json` |
| 178 | 19923 | Наушники "ТДС-3" | `Cloth` | `headphones_tds_3_19923.json` |

### Аксессуары для глаз — `customization/accessories/eyes`

CategoryID: `1009`. Предметов: **4**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 179 | 16010 | Очки округлые | `Cloth` | `glasses_circle_1_16010.json` |
| 180 | 16020 | Очки квадратные | `Cloth` | `glasses_rectangular_1_16020.json` |
| 181 | 16030 | Солнцезащитные очки "Авиатор" | `Cloth` | `glasses_sun_1_16030.json` |
| 182 | 16032 | Узкие солнцезащитные очки | `Cloth` | `glasses_sun_2_16032.json` |

### Аксессуары для лица — `customization/accessories/mouth`

CategoryID: `1010`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 183 | 10903 | — | `Cloth` | `beard_4_10903.json` |
| 184 | 17995 | Сигулька | `Cloth` | `mouth_cigarette_1_17995.json` |

### Бороды — `customization/beards`

CategoryID: `1011`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 185 | 10900 | — | `Cloth` | `beard_1_10900.json` |
| 186 | 10901 | — | `Cloth` | `beard_2_10901.json` |
| 187 | 10902 | — | `Cloth` | `beard_3_10902.json` |

### Куртки — `customization/clothing/jackets`

CategoryID: `1013`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 188 | 27520 | Спортивная куртка | `Cloth` | `item_27520_27520.json` |

### Брюки — `customization/clothing/pants`

CategoryID: `1014`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 189 | 27525 | Спортивные штаны | `Cloth` | `pants_sport_adidas_27525.json` |
| 190 | 45510 | Ремень | `Cloth` | `belt_military_ussr_general_45510.json` |
| 191 | 68018 | Костюм маскировочный штаны | `Cloth` | `ghillye_suite_pants_1_68018.json` |

### Лица — `customization/faces`

CategoryID: `1015`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 192 | 10548 | — | `Cloth` | `item_10548.json` |
| 193 | 10566 | Голова ведуна(шрам) | `Cloth` | `head_of_the_sorcerer_scar_10566.json` |
| 194 | 10567 | Голова ведуна | `Cloth` | `head_of_the_sorcerer_10567.json` |

### Обувь — `customization/footwear`

CategoryID: `1016`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 195 | 54810 | Кеды спортивные | `Cloth` | `gumshoes_adidas_54810.json` |

### Перчатки — `customization/gloves`

CategoryID: `1017`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 196 | 10549 | — | `Cloth` | `item_10549.json` |

### Волосы — `customization/hair`

CategoryID: `1018`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 197 | 10600 | — | `Cloth` | `hair_1_10600.json` |
| 198 | 10601 | — | `Cloth` | `hair_2_10601.json` |
| 199 | 10602 | — | `Cloth` | `hair_3_10602.json` |
| 200 | 10603 | — | `Cloth` | `hair_4_10603.json` |
| 201 | 10604 | — | `Cloth` | `hair_5_10604.json` |
| 202 | 10605 | — | `Cloth` | `item_10605.json` |

### Головные уборы — `customization/headwear`

CategoryID: `1019`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 203 | 12510 | Колпак медработника | `Cloth` | `cap_medical_12510.json` |

### Усы — `customization/moustaches`

CategoryID: `1020`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 204 | 10800 | — | `Cloth` | `moustache_1_10800.json` |
| 205 | 10801 | — | `Cloth` | `moustache_2_10801.json` |
| 206 | 10802 | — | `Cloth` | `moustache_3_10802.json` |

### Магнитные захваты — `devices/artifact_extractors`

CategoryID: `1022`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 207 | 302 | Магнитный захват артефактов | `Gadget` | `anomaly_extractor_302.json` |
| 208 | 304 | Магнитный захват артефактов (прототип) | `Gadget` | `anomaly_extractor_prototype_304.json` |
| 209 | 305 | Магнитный захват артефактов (модульный) | `Gadget` | `anomaly_extractor_module_305.json` |
| 210 | 310018 | Особый КПК | `Gadget` | `pda_310018.json` |
| 211 | 310020 | Магнитный захват артефактов (сломанный) | `Gadget` | `magnetic_grip_device_broken_310020.json` |

### Бинокли — `devices/binoculars`

CategoryID: `1023`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 212 | 300 | Бинокль | `Gadget` | `binocular_300.json` |
| 213 | 306 | Бинокль ночного видения | `Gadget` | `binocular_night_vision_306.json` |

### Кухонные принадлежности — `devices/cooking`

CategoryID: `1024`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 214 | 308 | Фляга Солдатская | `Gadget` | `flask_water_308.json` |
| 215 | 1147 | Банка из-под Кофе | `Loot` | `coffee_can_1147.json` |
| 216 | 310003 | Фляга ВДВ | `Gadget` | `airborne_flask_310003.json` |
| 217 | 310009 | Котелок ВДВ | `Gadget` | `airborne_pot_310009.json` |
| 218 | 310010 | Котелок туристический | `Gadget` | `tourist_pot_310010.json` |
| 219 | 310017 | Ложки серебряные | `Gadget` | `silver_spoons_310017.json` |
| 220 | 810189 | Гранёный стакан | `Loot` | `faceted_glass_810189.json` |

### Источники питания — `devices/power_sources`

CategoryID: `1025`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 221 | 644 | Батарейка 1.5В | `Ammo` | `ammo_energy_1v_a_644.json` |
| 222 | 645 | Батарейка 3В | `Ammo` | `ammo_energy_3v_a_645.json` |
| 223 | 646 | Батарейка 12В | `Ammo` | `ammo_energy_12v_a_646.json` |
| 224 | 673 | Солевая батарея 9В | `Ammo` | `ammo_energy_9v_a_673.json` |
| 225 | 310006 | Рабочий автомобильный аккумулятор | `Gadget` | `car_battery_310006.json` |
| 226 | 810192 | Батарейка АА 1,5 вольт | `Loot` | `battery_1_5v_810192.json` |
| 227 | 810193 | Батарейка квадратная 4,5 вольт | `Loot` | `battery_4_5v_810193.json` |

### Радиационный контроль — `devices/radiation`

CategoryID: `1026`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 228 | 310 | Радиометр "Белла" | `Gadget` | `radiometr_bella_i_310.json` |

### Радиостанции — `devices/radios`

CategoryID: `1027`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 229 | 380 | Портативная радиостанция Р-44 | `Gadget` | `radio_portable_r44_380.json` |
| 230 | 385 | Портативная радиостанция РН-18Б | `Gadget` | `radio_portable_rn18b_385.json` |
| 231 | 386 | Выносная тангента РН-18Б | `Gadget` | `radio_portable_rn18b_remote_tangent_386.json` |
| 232 | 390 | Портативная радиостанция РСД-70 | `Gadget` | `radio_portable_rsd70_390.json` |
| 233 | 391 | Выносная тангента РСД-70 | `Gadget` | `radio_portable_rsd70_remote_tangent_391.json` |

### Инструменты — `devices/tools`

CategoryID: `1028`. Предметов: **35**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 234 | 319 | Старый складной нож | `Gadget` | `jackknife_319.json` |
| 235 | 320 | Кухонный нож | `Gadget` | `knife_kitchen_1_320.json` |
| 236 | 330 | Охотничий нож | `Gadget` | `knife_skinning_1_330.json` |
| 237 | 350 | Монтировка | `Gadget` | `crowbar_1_350.json` |
| 238 | 355 | Топор | `Gadget` | `axe_1_355.json` |
| 239 | 360 | Кувалда | `Gadget` | `maul_1_360.json` |
| 240 | 401 | Ремнабор | `Buff` | `repair_kit_401.json` |
| 241 | 1115 | Паяльная лампа | `Loot` | `blowtorch_1115.json` |
| 242 | 1127 | Бензиновая зажигалка | `Loot` | `zippo_1127.json` |
| 243 | 1160 | Заточка из куска железа | `Loot` | `scalpel_rake1_1160.json` |
| 244 | 1161 | Заточка из куска мягкого железа | `Loot` | `scalpel_rake2_1161.json` |
| 245 | 1162 | Стальной скальпель | `Loot` | `scalpel_steel_1162.json` |
| 246 | 1163 | Хирургический скальпель | `Loot` | `scalpel_surgical_1163.json` |
| 247 | 1195 | Кусочек синей изоленты | `Loot` | `repair_kit_blue_ducktape_1195.json` |
| 248 | 1682 | Именной охотничий нож | `Loot` | `kochegarov_friend_knife_1682.json` |
| 249 | 310007 | Простой инструмент | `Gadget` | `simple_instruments_310007.json` |
| 250 | 310008 | Высокоточный инструмент | `Gadget` | `precision_instruments_310008.json` |
| 251 | 310011 | Саперная лопатка | `Gadget` | `sapper_shovel_310011.json` |
| 252 | 310012 | Нож Bayonet М9 | `Gadget` | `bayonet_m9_310012.json` |
| 253 | 310019 | Ржавый нож | `Gadget` | `old_knife_310019.json` |
| 254 | 402259 | Набор для ремонта костюмов и противогазов | `Buff` | `suits_and_gas_masks_sewing_kit_402259.json` |
| 255 | 402288 | Набор инструментов | `Buff` | `instruments_402288.json` |
| 256 | 402289 | Улучшенный набор инструментов | `Buff` | `a_set_of_improved_instruments_402289.json` |
| 257 | 402369 | Набор старых инструментов | `Buff` | `set_of_old_instruments_402369.json` |
| 258 | 402370 | Комплект для ухода за оружием | `Buff` | `weapon_care_kit_402370.json` |
| 259 | 402493 | Набор инструментов для восстановления | `Buff` | `recovery_toolkit_402493.json` |
| 260 | 402507 | Батарея "Витязь" | `Buff` | `vityaz_battery_402507.json` |
| 261 | 402516 | Заряд для Жало | `Buff` | `stinger_installation_402516.json` |
| 262 | 410539 | Точильный камень | `Buff` | `repair_kit_knife_410539.json` |
| 263 | 410540 | Набор для чистки оружия | `Buff` | `repair_kit_weapon_cleaning_410540.json` |
| 264 | 410541 | Набор для подшива одежды | `Buff` | `repair_kit_armor_sewing_410541.json` |
| 265 | 410542 | Моток синей изоленты | `Buff` | `repair_kit_blue_ducktape_big_410542.json` |
| 266 | 802218 | Газовый резак | `Loot` | `gas_cutter_802218.json` |
| 267 | 810005 | Модкомплект экипировки | `Loot` | `modify_rare_kit_810005.json` |
| 268 | 810006 | Модкомплект спец. экипировки | `Loot` | `modify_rare_clan_kit_810006.json` |

### Документы — `documents`

CategoryID: `1029`. Предметов: **83**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 269 | 854 | Пакет | `Loot` | `letter_prison_854.json` |
| 270 | 858 | Сводки погоды | `Loot` | `weather_reports_858.json` |
| 271 | 859 | Секретные документы | `Loot` | `secret_docs_859.json` |
| 272 | 860 | Записка | `Loot` | `vetrichenko_ticket_860.json` |
| 273 | 861 | Письмо для Зинаиды Фадеевны от её сына. | `Loot` | `zina_mail_861.json` |
| 274 | 863 | Записка для пилота в Аэропорту | `Loot` | `zina_ticket_863.json` |
| 275 | 877 | токен | `Loot` | `gold_veksel_1_877.json` |
| 276 | 878 | Вексель номиналом 5 золотых рублей | `Loot` | `gold_veksel_5_878.json` |
| 277 | 879 | Вексель номиналом 10 золотых рублей | `Loot` | `gold_veksel_10_879.json` |
| 278 | 880 | Вексель номиналом 20 золотых рублей | `Loot` | `gold_veksel_20_880.json` |
| 279 | 881 | Вексель номиналом 50 золотых рублей | `Loot` | `gold_veksel_50_881.json` |
| 280 | 882 | Вексель номиналом 100 золотых рублей | `Loot` | `gold_veksel_100_882.json` |
| 281 | 883 | Вексель номиналом 500 золотых рублей | `Loot` | `gold_veksel_500_883.json` |
| 282 | 884 | Вексель номиналом 1 000 золотых рублей | `Loot` | `gold_veksel_1000_884.json` |
| 283 | 885 | Вексель номиналом 5 000 золотых рублей | `Loot` | `gold_veksel_5000_885.json` |
| 284 | 886 | Вексель номиналом 10 000 золотых рублей | `Loot` | `gold_veksel_10000_886.json` |
| 285 | 1164 | Рекомендации доц.Краснова | `Loot` | `recomendation_sci_krasnov_1164.json` |
| 286 | 1165 | Рекомендации Мусорщика | `Loot` | `recomendation_sci_sidorov_1165.json` |
| 287 | 1166 | Рекомендации Шперлинга | `Loot` | `recomendation_sci_shperling_1166.json` |
| 288 | 1167 | Рекомендации доц.Симонова | `Loot` | `recomendation_sci_simonov_1167.json` |
| 289 | 1168 | Рекомендации доц.Селиктевича | `Loot` | `recomendation_sci_seliktevich_1168.json` |
| 290 | 1169 | Рекомендации Гречкина | `Loot` | `recomendation_trade_grechkin_1169.json` |
| 291 | 1170 | Рекомендации Огурцова | `Loot` | `recomendation_trade_ogurcov_1170.json` |
| 292 | 1171 | Рекомендации Отоварова | `Loot` | `recomendation_trade_otovarov_1171.json` |
| 293 | 1172 | Рекомендации Бочкина | `Loot` | `recomendation_trade_bochkin_1172.json` |
| 294 | 1173 | Рекомендации Плюшкина | `Loot` | `recomendation_trade_plyushkin_1173.json` |
| 295 | 1174 | Рекомендации Кривоглазого | `Loot` | `recomendation_bandit_krivoglazov_1174.json` |
| 296 | 1175 | Рекомендации Безликого | `Loot` | `recomendation_bandit_bezlikiy_1175.json` |
| 297 | 1176 | Рекомендации Призрака | `Loot` | `recomendation_bandit_prizrak_1176.json` |
| 298 | 1177 | Рекомендации Хромого | `Loot` | `recomendation_bandit_hromoy_1177.json` |
| 299 | 1178 | Рекомендации Шептуна | `Loot` | `recomendation_bandit_sheptun_1178.json` |
| 300 | 1179 | Рекомендации Сеньки Шустрого | `Loot` | `recomendation_stalker_shustriy_1179.json` |
| 301 | 1180 | Рекомендации Толика Тихого | `Loot` | `recomendation_stalker_tihiy_1180.json` |
| 302 | 1181 | Рекомендации Микитыча | `Loot` | `recomendation_stalker_mikitych_1181.json` |
| 303 | 1182 | Рекомендации Коли Кислого | `Loot` | `recomendation_stalker_kisliy_1182.json` |
| 304 | 1183 | Рекомендации Макса Феникса | `Loot` | `recomendation_stalker_fenix_1183.json` |
| 305 | 1186 | Рекомендации Отставного Полковника | `Loot` | `recomendation_stalker_polkovnik_1186.json` |
| 306 | 1187 | Билет в Тунгуску | `Loot` | `ticket_space_tunguska_1187.json` |
| 307 | 1188 | Рекомендации Кузнеца | `Loot` | `recomendation_stalker_kuznec_1188.json` |
| 308 | 1189 | Записка от Плюща | `Loot` | `recomendation_stalker_plusch_1189.json` |
| 309 | 1680 | Талон для с.Кожемяки | `Loot` | `ticket_prison_1680.json` |
| 310 | 802027 | "Черная гильза" | `Loot` | `black_sleeve_802027.json` |
| 311 | 802028 | Рекомендации "Барыг ДК" | `Loot` | `shtaket_recommendations_802028.json` |
| 312 | 802029 | Рекомендации "Деревни Гурмана" | `Loot` | `gourmet_village_recommendations_802029.json` |
| 313 | 802030 | Рекомендации "Светлого пути" | `Loot` | `recommendations_of_the_village_of_white_802030.json` |
| 314 | 802031 | Рекомендации "Мокруха" | `Loot` | `mokrukh_bandits_recommendations_802031.json` |
| 315 | 802032 | Рекомендации "Лагерь Шлеймовича" | `Loot` | `science_lab_recommendations_802032.json` |
| 316 | 802033 | Рекомендации "Лагеря Эгида" | `Loot` | `recommendations_of_scientists_of_aegis_802033.json` |
| 317 | 802034 | Рекомендации "Чистилища" | `Loot` | `recommendations_of_ivan_hell_802034.json` |
| 318 | 802035 | Рекомендации "Бара у ЛВЗ" | `Loot` | `bar_recommendations_802035.json` |
| 319 | 802036 | Рекомендации "Радиовышки" | `Loot` | `radio_tower_recommendations_802036.json` |
| 320 | 802037 | Рекомендации "Сада Рябинушка" | `Loot` | `recommendations_of_the_ryabinushka_village_802037.json` |
| 321 | 802038 | Рекомендации "Хутора Сибиряка" | `Loot` | `recommendations_of_airport_residents_802038.json` |
| 322 | 802039 | Рекомендации "Поселка Радиус" | `Loot` | `recommendations_of_the_village_radius_802039.json` |
| 323 | 802089 | Папка с кодами | `Loot` | `codes_folder_802089.json` |
| 324 | 802151 | Билет в Усов | `Loot` | `one_ticket_to_usov_802151.json` |
| 325 | 802152 | Замерзшая монета | `Loot` | `frozen_coin_802152.json` |
| 326 | 802162 | Кипа плакатов "Ковчега" | `Loot` | `posters_of_noah_s_ark_802162.json` |
| 327 | 802166 | Кипа плакатов "Чистилища" | `Loot` | `posters_of_purgatory_802166.json` |
| 328 | 802190 | Жетон поставки | `Loot` | `delivery_token_802190.json` |
| 329 | 802191 | Военный жетон | `Loot` | `military_dog_tag_802191.json` |
| 330 | 802192 | Талон СОЮЗа | `Loot` | `union_ticket_802192.json` |
| 331 | 802196 | Фотография | `Loot` | `photograph_802196.json` |
| 332 | 802234 | Рекомендации "Зимовье" | `Loot` | `winter_hut_recommendations_802234.json` |
| 333 | 802235 | Рекомендации "Порт о.Северный" | `Loot` | `northern_is_port_recommendations_802235.json` |
| 334 | 802236 | Рекомендации "Село Красно" | `Loot` | `krasno_village_recommendations_802236.json` |
| 335 | 802237 | Рекомендации "Деревня Усов" | `Loot` | `usov_village_recommendations_802237.json` |
| 336 | 802238 | Рекомендации "Пристанище отряда Атамана" | `Loot` | `recommendations_ataman_squad_shelter_802238.json` |
| 337 | 810522 | Записная книжка со свидетельствами о Мирном | `Loot` | `witness_mirni_810522.json` |
| 338 | 810523 | Записная книжка со свидетельствами о Литовском | `Loot` | `witness_litovski_810523.json` |
| 339 | 810524 | Записная книжка со свидетельствами о Бате | `Loot` | `witness_batya_810524.json` |
| 340 | 810525 | Записная книжка с байкой о Шепоте | `Loot` | `witness_whisper_810525.json` |
| 341 | 810527 | Старый литературный альманах | `Loot` | `journal_810527.json` |
| 342 | 810532 | Письмо Нормана | `Loot` | `latter_norman_810532.json` |
| 343 | 810533 | Письма "Белых" | `Loot` | `latter_rubedo_810533.json` |
| 344 | 810558 | Расписка от проводника | `Loot` | `ticket_raspiska_810558.json` |
| 345 | 810900 | Десять тысяч рублей | `Loot` | `rubl_10000_810900.json` |
| 346 | 810901 | Сто тысяч рублей | `Loot` | `rubl_100000_810901.json` |
| 347 | 810902 | Пятьсот тысяч рублей | `Loot` | `rubl_500000_810902.json` |
| 348 | 810903 | Миллион рублей | `Loot` | `rubl_1000000_810903.json` |
| 349 | 820000 | Ничего | `Loot` | `nothing_820000.json` |
| 350 | 820001 | Какой-то хлам | `Loot` | `trash_820001.json` |
| 351 | 901900 | Талон на модификацию | `Loot` | `event_ticket_901900.json` |

### Бронежилеты — `equipment/armor`

CategoryID: `1031`. Предметов: **16**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 352 | 10505 | Бронежилет 6Б12 серия "Забрало" (закреплен за персонажем) | `Cloth` | `6b12_body_armor_series_zabralo_assigned_to_character_10505.json` |
| 353 | 10556 | Бронежилет "Витязь" (Комплект) | `Cloth` | `vityaz_body_armor_set_10556.json` |
| 354 | 10563 | Бронежилет "Шершень" (Комплект) | `Cloth` | `hornet_body_armor_set_10563.json` |
| 355 | 10569 | Шуба | `Cloth` | `fur_coat_10569.json` |
| 356 | 10590 | Шуба чёрная | `Cloth` | `black_fur_coat_10590.json` |
| 357 | 30019 | Полушубок Бекеша | `Cloth` | `coat_bekesha_30019.json` |
| 358 | 41010 | Бронежилет 6Б1 | `Cloth` | `armor_6b1_41010.json` |
| 359 | 41020 | Бронежилет 6Б2 (Ж-81) | `Cloth` | `armor_6b2_41020.json` |
| 360 | 41030 | Бронежилет 6Б3 | `Cloth` | `armor_6b3_41030.json` |
| 361 | 41040 | Бронежилет 6Б4 | `Cloth` | `armor_6b4_41040.json` |
| 362 | 41050 | Бронежилет 6Б5 (Ж-86) серия "Улей" | `Cloth` | `armor_6b5_41050.json` |
| 363 | 41113 | Бронежилет 6Б11-3 серия "Забрало" | `Cloth` | `armor_6b11_3_41113.json` |
| 364 | 41120 | Бронежилет 6Б12 серия "Забрало" | `Cloth` | `armor_6b12_41120.json` |
| 365 | 41130 | Бронежилет 6Б13 серия "Забрало" | `Cloth` | `armor_6b13_41130.json` |
| 366 | 41200 | Бронежилет M1952 (Т-52-1) | `Cloth` | `armor_m1952_41200.json` |
| 367 | 41210 | Бронежилет PASGT-V (Vest) | `Cloth` | `armor_pasgt_41210.json` |

### Рюкзаки — `equipment/backpacks`

CategoryID: `1032`. Предметов: **9**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 368 | 10541 | Рюкзак Alice Medium с тентом | `Cloth` | `alice_medium_backpack_with_awning_10541.json` |
| 369 | 46010 | Вещмешок | `Cloth` | `backpack_sack_1_46010.json` |
| 370 | 46020 | Рюкзак "Колобок" | `Cloth` | `backpack_kolobok_46020.json` |
| 371 | 46030 | Спортивная сумка | `Cloth` | `backpack_sport_bag_1_46030.json` |
| 372 | 46031 | Спортивная сумка большая | `Cloth` | `backpack_sport_bag_2_46031.json` |
| 373 | 46040 | Рюкзак Ермак | `Cloth` | `backpack_tourist_ermak_46040.json` |
| 374 | 48010 | Рюкзак РД-54 | `Cloth` | `backpack_rd_54_48010.json` |
| 375 | 49010 | Рюкзак Alice Medium | `Cloth` | `backpack_alice_medium_49010.json` |
| 376 | 49020 | Рюкзак BW Combat | `Cloth` | `backpack_bundeswehr_combat_49020.json` |

### Пояса — `equipment/belts`

CategoryID: `1033`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 377 | 42610 | Чиком | `Cloth` | `vest_chicom_42610.json` |
| 378 | 42630 | Пояс Б | `Cloth` | `vest_belt_b_42630.json` |

### Дыхательные системы — `equipment/breathing_systems`

CategoryID: `1034`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 379 | 49900 | Изолированная система КИП-8 | `Cloth` | `backpack_kip_8_49900.json` |

### Куртки — `equipment/clothing/jackets`

CategoryID: `1036`. Предметов: **28**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 380 | 10503 | Футболка | `Cloth` | `t_shirt_10503.json` |
| 381 | 10542 | Куртка Гурмана | `Cloth` | `gurman_jacket_10542.json` |
| 382 | 10543 | Толстовка прошитая | `Cloth` | `hoodie_stitched_10543.json` |
| 383 | 10544 | Куртка "Урал" | `Cloth` | `jacket_ural_10544.json` |
| 384 | 10554 | Куртка "Витязь" (Комплект) | `Cloth` | `vityaz_jacket_set_10554.json` |
| 385 | 10565 | Куртка "Шершень" (Комплект) | `Cloth` | `hornet_jacket_set_10565.json` |
| 386 | 20010 | Майка | `Cloth` | `undershirt_1_20010.json` |
| 387 | 23010 | Терморубашка | `Cloth` | `shirt_thermo_23010.json` |
| 388 | 24020 | Рубашка военного | `Cloth` | `shirt_classic_24020.json` |
| 389 | 24030 | Рубаха "Белуга" | `Cloth` | `shirt_beluga_24030.json` |
| 390 | 24040 | Рубаха "Тельняшка" | `Cloth` | `shirt_telnyashka_24040.json` |
| 391 | 26020 | Свитер с застёжкой | `Cloth` | `sweater_1_26020.json` |
| 392 | 27010 | M65 куртка | `Cloth` | `jacket_65_27010.json` |
| 393 | 30010 | Телогрейка ватная | `Cloth` | `jacket_padded_30010.json` |
| 394 | 30020 | Куртка спецовки | `Cloth` | `jacket_outdoor_stiff_30020.json` |
| 395 | 30030 | Куртка осенняя с капюшоном | `Cloth` | `jacket_outdoor_thick_30030.json` |
| 396 | 30040 | Куртка джинсовая | `Cloth` | `jacket_jeans_30040.json` |
| 397 | 30100 | Лёгкая туристическая куртка | `Cloth` | `jacket_tourist_thin_30100.json` |
| 398 | 31010 | Куртка Штормовка | `Cloth` | `jacket_outdoor_31010.json` |
| 399 | 31020 | Куртка кожаная с воротником | `Cloth` | `jacket_leather_thick_wool_31020.json` |
| 400 | 31030 | Халат медицинский | `Cloth` | `coat_robe_31030.json` |
| 401 | 31032 | Халат Синий | `Cloth` | `coat_robe_1_31032.json` |
| 402 | 35010 | Куртка кожаная | `Cloth` | `jacket_leather_thin_35010.json` |
| 403 | 36010 | Китель военной парадной формы (с рубашкой) | `Cloth` | `coat_officer_36010.json` |
| 404 | 36020 | Куртка полевая утепленная | `Cloth` | `jacket_military_field_ussr_36020.json` |
| 405 | 36030 | Куртка костюма Горка-1 | `Cloth` | `jacket_gorka_1_36030.json` |
| 406 | 36040 | Куртка костюма Горка-4 | `Cloth` | `jacket_gorka_4_36040.json` |
| 407 | 36050 | Куртка B-11 | `Cloth` | `jacket_usa_b11_36050.json` |

### Брюки — `equipment/clothing/pants`

CategoryID: `1037`. Предметов: **19**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 408 | 10545 | Штаны "Урал" | `Cloth` | `ural_pants_10545.json` |
| 409 | 10555 | Штаны "Витязь" (Комплект) | `Cloth` | `vityaz_pants_set_10555.json` |
| 410 | 10564 | Штаны "Шершень" (Комплект) | `Cloth` | `hornet_pants_set_10564.json` |
| 411 | 20510 | Трусы | `Cloth` | `underpants_1_20510.json` |
| 412 | 20810 | Носки | `Cloth` | `socks_1_20810.json` |
| 413 | 23015 | Термоштаны | `Cloth` | `pants_thermo_23015.json` |
| 414 | 24035 | Подштанники "Белуга" | `Cloth` | `pants_beluga_24035.json` |
| 415 | 30015 | Штаны ватные | `Cloth` | `pants_padded_30015.json` |
| 416 | 30050 | Штаны | `Cloth` | `pants_1_30050.json` |
| 417 | 30060 | Штаны джинсовые | `Cloth` | `pants_jeans_30060.json` |
| 418 | 30070 | Штаны рабочие | `Cloth` | `pants_working_30070.json` |
| 419 | 30080 | Штаны с карманами | `Cloth` | `pants_pockets_1_30080.json` |
| 420 | 30090 | Штаны туристические | `Cloth` | `pants_pockets_2_30090.json` |
| 421 | 30105 | Штаны "Мабута" | `Cloth` | `pants_mabuta_30105.json` |
| 422 | 36015 | Брюки | `Cloth` | `pants_classic_1_36015.json` |
| 423 | 36025 | Штаны полевые утепленные | `Cloth` | `pants_military_field_ussr_36025.json` |
| 424 | 36035 | Штаны костюма Горка-1 | `Cloth` | `pants_gorka_1_36035.json` |
| 425 | 36045 | Штаны костюма Горка-4 | `Cloth` | `pants_gorka_4_36045.json` |
| 426 | 50710 | Наколенники | `Cloth` | `knee_protection_1_50710.json` |

### Очки — `equipment/eyewear`

CategoryID: `1038`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 427 | 16000 | Повязка на глаз | `Cloth` | `eye_patch_left_16000.json` |
| 428 | 16035 | Очки защитные НС-1 | `Cloth` | `glasses_protective_ns_1_16035.json` |
| 429 | 16040 | Очки защитные ЗП1-80 | `Cloth` | `glasses_protective_zp1_80_16040.json` |
| 430 | 16041 | Очки защитные ЗП2-80 | `Cloth` | `glasses_protective_zp2_80_16041.json` |
| 431 | 16044 | Очки защитные ОЗ3-7 | `Cloth` | `glasses_protective_oz3_7_16044.json` |

### Обувь — `equipment/footwear`

CategoryID: `1039`. Предметов: **11**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 432 | 10557 | Ботинки "Витязь" (Комплект) | `Cloth` | `vityaz_boots_set_10557.json` |
| 433 | 10562 | Ботинки "Шершень" (Комплект) | `Cloth` | `hornet_boots_set_10562.json` |
| 434 | 52014 | Валенки с калошами | `Cloth` | `boots_felt_52014.json` |
| 435 | 52020 | Туфли | `Cloth` | `shoe_low_52020.json` |
| 436 | 52030 | Кеды советские | `Cloth` | `gymshoes_2_52030.json` |
| 437 | 52040 | Кеды западного образца | `Cloth` | `gymshoes_3_52040.json` |
| 438 | 52200 | Кроссовки | `Cloth` | `gumshoes_sneakers_52200.json` |
| 439 | 54010 | Сапоги болотники | `Cloth` | `boots_bogs_54010.json` |
| 440 | 56010 | Ботинки | `Cloth` | `boots_military_56010.json` |
| 441 | 56020 | Берцы | `Cloth` | `boots_bertsy_56020.json` |
| 442 | 56030 | Сапоги кирзовые | `Cloth` | `boots_kersey_56030.json` |

### Фильтры противогазов — `equipment/gas_mask_filters`

CategoryID: `1040`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 443 | 510069 | Фильтр ФПК-ГП-5 | `Part` | `fpk_gp_5_510069.json` |
| 444 | 510073 | Фильтр ГП-7К | `Part` | `gp_7k_510073.json` |
| 445 | 510074 | Фильтр ФПК ЕО-19Э | `Part` | `fpk_eo_19e_510074.json` |
| 446 | 510075 | Фильтр РПГ-67-А1В1Е1 | `Part` | `rpg_67_a1b1e1_510075.json` |
| 447 | 510113 | Комплект фильтр РП-8 с баллоном кислорода | `Part` | `rp_8_510113.json` |
| 448 | 510158 | Регенеративный патрон РП-4-01 | `Part` | `regenerative_cartridge_rp_4_01_510158.json` |

### Противогазы — `equipment/gas_masks`

CategoryID: `1041`. Предметов: **8**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 449 | 10536 | Противогаз РШ-4 с ШМС | `Cloth` | `gas_mask_rsh_4_10536.json` |
| 450 | 10560 | Противогаз "Шершень" (Комплект) | `Cloth` | `hornet_gas_mask_set_10560.json` |
| 451 | 16510 | Респиратор РПГ-67 | `Cloth` | `gasmask_rpg_67_16510.json` |
| 452 | 16520 | Респиратор У-2К | `Cloth` | `gasmask_u_2k_16520.json` |
| 453 | 16530 | Противогаз ГП-5 | `Cloth` | `gasmask_gp_5_16530.json` |
| 454 | 16540 | Противогаз ПБФ ЕО-19 | `Cloth` | `gasmask_pbf_16540.json` |
| 455 | 16550 | Противогаз ГП-7 | `Cloth` | `gasmask_gp_7_16550.json` |
| 456 | 16555 | Противогаз ГП-7ВМ | `Cloth` | `gasmask_gp_7vm_16555.json` |

### Перчатки — `equipment/gloves`

CategoryID: `1042`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 457 | 10558 | Перчатки "Витязь" (Комплект) | `Cloth` | `vityaz_gloves_set_10558.json` |
| 458 | 10561 | Перчатки "Шершень" (Комплект) | `Cloth` | `hornet_gloves_set_10561.json` |
| 459 | 51010 | ХБ перчатки | `Cloth` | `gloves_hb_51010.json` |
| 460 | 51020 | Полуперчатки кожаные | `Cloth` | `gloves_thick_fingerless_51020.json` |
| 461 | 51210 | Перчатки кожаные утеплённые (для пилотов) | `Cloth` | `gloves_leather_fur_51210.json` |
| 462 | 51610 | Полуперчатки спецназа | `Cloth` | `gloves_spetcnaz_51610.json` |

### Головные уборы — `equipment/headwear`

CategoryID: `1043`. Предметов: **10**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 463 | 10551 | Шапка "Гриб" (лев.) | `Cloth` | `mushroom_cap_left_10551.json` |
| 464 | 10552 | Шапка "Гриб" (прав.) | `Cloth` | `mushroom_cap_rigth_10552.json` |
| 465 | 12040 | Шапка вязаная с отворотом | `Cloth` | `hat_knitted_1_12040.json` |
| 466 | 12041 | Шапка вязаная без отворота | `Cloth` | `hat_knitted_2_12041.json` |
| 467 | 12042 | Шапка вязаная из шерсти без отворота | `Cloth` | `hat_knitted_3_12042.json` |
| 468 | 12043 | Шапка вязаная "Гребешок" | `Cloth` | `hat_knitted_5_12043.json` |
| 469 | 12050 | Шапка вязаная СПОРТ | `Cloth` | `hat_knitted_4_12050.json` |
| 470 | 12060 | Шляпа велюровая | `Cloth` | `cap_hatvelur_12060.json` |
| 471 | 13060 | Бандана | `Cloth` | `cap_bandana_1_13060.json` |
| 472 | 13070 | Шапка спецназа | `Cloth` | `hat_knitted_rolled_up_13070.json` |

### Чехлы шлемов — `equipment/helmet_covers`

CategoryID: `1044`. Предметов: **9**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 473 | 10533 | Чехол для шлемов "Призрак" | `Cloth` | `cover_for_helmet_ghost_10533.json` |
| 474 | 10534 | Чехол для шлемов "Леший" | `Cloth` | `cover_for_helmet_silvan_10534.json` |
| 475 | 10535 | Чехол для шлемов "Кикимора" | `Cloth` | `cover_for_helmet_woodwose_10535.json` |
| 476 | 10546 | Чехол для шлема К6-3 | `Cloth` | `cover_for_helmet_k6_3_10546.json` |
| 477 | 10547 | Чехол для шлема К6-3 (Без забрала) | `Cloth` | `cover_for_helmet_k6_3_without_visor_10547.json` |
| 478 | 15011 | Чехол для шлема СШ-68 | `Cloth` | `ssh_68_helmet_cover_15011.json` |
| 479 | 15081 | Чехол для шлема 6Б7 | `Cloth` | `helmet_6b7_cover_15081.json` |
| 480 | 15101 | Чехол для шлема М1 | `Cloth` | `helmet_m1_cover_15101.json` |
| 481 | 15111 | Чехол для шлема PASGT | `Cloth` | `helmet_pasgt_cover_15111.json` |

### Шлемы — `equipment/helmets`

CategoryID: `1045`. Предметов: **21**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 482 | 10550 | Каска рабочего | `Cloth` | `worker_s_helmet_10550.json` |
| 483 | 12005 | Новогодняя шапка | `Cloth` | `santahat_02_12005.json` |
| 484 | 12010 | Обычная бейсболка | `Cloth` | `cap_baceball_12010.json` |
| 485 | 12030 | Шапка "Ушанка" | `Cloth` | `hat_ear_flaps_1_12030.json` |
| 486 | 12910 | Кепка "Восьмиклинка" | `Cloth` | `cap_leather_thin_octagal_12910.json` |
| 487 | 12920 | Кепка на меху | `Cloth` | `cap_furcap_12920.json` |
| 488 | 12930 | Кепка тканевая | `Cloth` | `cap_fabric_12930.json` |
| 489 | 13010 | Берет | `Cloth` | `cap_beret_1_13010.json` |
| 490 | 13020 | Панама "Афганка" | `Cloth` | `cap_panama_ussr_13020.json` |
| 491 | 13030 | Кепка "Афганка" | `Cloth` | `cap_military_field_ussr_13030.json` |
| 492 | 13040 | Шапка "Ушанка" армейская | `Cloth` | `hat_ear_flaps_military_13040.json` |
| 493 | 13041 | Шапка "Ушанка" ВМФ | `Cloth` | `hat_ear_flaps_military_vmf_13041.json` |
| 494 | 13410 | Фуражка | `Cloth` | `cap_military_forage_13410.json` |
| 495 | 13510 | Панама импортная | `Cloth` | `cap_panama_us_13510.json` |
| 496 | 15010 | Шлем СШ-68 | `Cloth` | `ssh_68_helmet_15010.json` |
| 497 | 15070 | Шлем К6-З (без забрала) | `Cloth` | `helmet_k6_z_novisor_15070.json` |
| 498 | 15074 | Шлем К6-3 | `Cloth` | `helmet_k6_z_15074.json` |
| 499 | 15080 | Шлем 6Б7 | `Cloth` | `helmet_6b7_15080.json` |
| 500 | 15100 | Шлем М1 НАТО | `Cloth` | `helmet_m1_15100.json` |
| 501 | 15110 | Шлем PASGT | `Cloth` | `helmet_pasgt_15110.json` |
| 502 | 15120 | Шлем танкиста | `Cloth` | `helmet_tank_15120.json` |

### Маски — `equipment/masks`

CategoryID: `1046`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 503 | 10510 | Медицинская маска | `Cloth` | `medical_mask_10510.json` |
| 504 | 16410 | Ватно-марлевая повязка | `Cloth` | `mask_gauze_16410.json` |
| 505 | 17010 | Косынка | `Cloth` | `bandana_2_17010.json` |
| 506 | 17020 | Балаклава вязаная | `Cloth` | `balaclava_knitted_1_17020.json` |
| 507 | 17024 | Балаклава синтетическая | `Cloth` | `balaclava_elastic_1_17024.json` |
| 508 | 18011 | Арафатка | `Cloth` | `arafatka_1_18011.json` |

### Модули — `equipment/modules`

CategoryID: `1047`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 509 | 14020 | Фонарь БН-0-010 "Турист" | `Cloth` | `head_flashlight_bn_0_010_tourist_14020.json` |

### Костюмы — `equipment/suits`

CategoryID: `1048`. Предметов: **18**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 510 | 10512 | Накидка маскировочная "Болотник" | `Cloth` | `camouflage_cape_swamp_10512.json` |
| 511 | 10514 | Накидка маскировочная "Призрак" | `Cloth` | `camouflage_cape_ghost_10514.json` |
| 512 | 10518 | Накидка маскировочная "Леший" | `Cloth` | `camouflage_cape_silvan_10518.json` |
| 513 | 10521 | Накидка маскировочная "Кикимора" | `Cloth` | `camouflage_cape_woodwose_10521.json` |
| 514 | 10526 | Накидка маскировочная "Ворон" | `Cloth` | `camouflage_cape_raven_10526.json` |
| 515 | 10530 | Накидка маскировочная "Друид" | `Cloth` | `camouflage_cape_druid_10530.json` |
| 516 | 10531 | Накидка маскировочная "Сеть" | `Cloth` | `camouflage_cape_net_10531.json` |
| 517 | 10540 | Ряса священника | `Cloth` | `cassock_of_the_priest_10540.json` |
| 518 | 10553 | Костюм Л1 "Графит" | `Cloth` | `l1_graphite_suit_10553.json` |
| 519 | 10559 | Шлем "Витязь" (Комплект) | `Cloth` | `vityaz_helmet_set_10559.json` |
| 520 | 60020 | Плащ-дождевик | `Cloth` | `cloak_raincoat_60020.json` |
| 521 | 60025 | Старый дождевик | `Cloth` | `old_rain_coat_60025.json` |
| 522 | 64010 | Костюм ОЗК | `Cloth` | `hev_ozk_64010.json` |
| 523 | 64011 | Костюм Л1 | `Cloth` | `hev_l1_64011.json` |
| 524 | 64020 | Костюм изолирующий КИХ-5 | `Cloth` | `hev_kih_5_64020.json` |
| 525 | 68012 | Костюм маскировочный накидка | `Cloth` | `ghillye_suite_cape_1_68012.json` |
| 526 | 68014 | Костюм маскировочный куртка | `Cloth` | `ghillye_suite_jacket_1_68014.json` |
| 527 | 68016 | Костюм маскировочный плащ | `Cloth` | `ghillye_suite_cloak_1_68016.json` |

### Жилеты — `equipment/vests`

CategoryID: `1049`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 528 | 42011 | Жилет с ватной подкладкой | `Cloth` | `vest_vata_42011.json` |
| 529 | 42012 | Жилет меховой | `Cloth` | `vest_wool_42012.json` |
| 530 | 42650 | Боевая Выкладка Десантника | `Cloth` | `vest_bvd_42650.json` |

### Взрывчатые предметы — `explosives`

CategoryID: `1050`. Предметов: **35**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 531 | 700 | Граната Ф-1 | `Explosion` | `frag_grenade_f1_700.json` |
| 532 | 701 | Самодельная шашка | `Explosion` | `pipe_bomb_701.json` |
| 533 | 702 | Камень | `Explosion` | `stone_grenade_702.json` |
| 534 | 704 | Граната РГД-5 | `Explosion` | `frag_grenade_rgd5_704.json` |
| 535 | 705 | Учебная граната Ф-1 | `Explosion` | `frag_grenade_f1_fake_705.json` |
| 536 | 706 | Граната РГО | `Explosion` | `frag_grenade_rgo_706.json` |
| 537 | 707 | Граната РГН | `Explosion` | `frag_grenade_rgn_707.json` |
| 538 | 714 | Дымовая граната | `Explosion` | `smoke_grenade_714.json` |
| 539 | 715 | Коктейль Молотова | `Explosion` | `molotov_cocktail_715.json` |
| 540 | 716 | Самодельная дымовая граната | `Explosion` | `homemade_smoke_grenade_716.json` |
| 541 | 717 | Самодельная осколочная граната | `Explosion` | `tincan_bomb_717.json` |
| 542 | 718 | Самодельная осколочная граната с паучьим ядом | `Explosion` | `tincan_bomb_poison_718.json` |
| 543 | 719 | Снежок | `Explosion` | `snowball_grenade_719.json` |
| 544 | 720 | Flare w. | `Explosion` | `flare_white_720.json` |
| 545 | 721 | Снежок со льдом | `Explosion` | `snowball_solid_grenade_721.json` |
| 546 | 790 | Граната Студня | `Explosion` | `jelly_spore_grenade_790.json` |
| 547 | 791 | Граната Отверженного | `Explosion` | `outcast_meat_grenade_791.json` |
| 548 | 792 | Граната Печеньки | `Explosion` | `button_ny_event_grenade_792.json` |
| 549 | 793 | Ракетница | `Explosion` | `firework_ny_event_grenade_793.json` |
| 550 | 794 | Петарда | `Explosion` | `petard_ny_event_grenade_794.json` |
| 551 | 710001 | Граната Паука | `Explosion` | `spider_grenade_710001.json` |
| 552 | 710002 | Граната Паукана | `Explosion` | `paukan_grenade_710002.json` |
| 553 | 710003 | Граната Ледяного Студня | `Explosion` | `jelly_spore_grenade1_710003.json` |
| 554 | 710004 | Граната малой Печеньки | `Explosion` | `button_ny_event_grenade_small_710004.json` |
| 555 | 710005 | Граната Грибного Брутора | `Explosion` | `item_710005.json` |
| 556 | 710006 | Огненный снежок | `Explosion` | `fire_snowball_710006.json` |
| 557 | 710007 | Граната Ледяного Паукана | `Explosion` | `paukan_ice_grenade_710007.json` |
| 558 | 710008 | Взрывная бочка | `Explosion` | `explosive_barrel_710008.json` |
| 559 | 710009 | Новогодняя игрушка "Хоровод" | `Explosion` | `new_year_toy_circle_dance_710009.json` |
| 560 | 710010 | Новогодняя игрушка "Сбитень" | `Explosion` | `new_year_toy_sbiten_710010.json` |
| 561 | 710011 | Новогодняя игрушка "Морозко" | `Explosion` | `new_year_toy_morozko_710011.json` |
| 562 | 710012 | Новогодняя игрушка "Схлопушка" | `Explosion` | `new_year_toy_snap_popper_710012.json` |
| 563 | 710013 | Ёлочная ракетница | `Explosion` | `christmas_tree_rocket_launcher_710013.json` |
| 564 | 710014 | Новогодний динамит | `Explosion` | `new_year_s_dynamite_710014.json` |
| 565 | 710015 | Ёлочная петарда | `Explosion` | `christmas_tree_firecracker_710015.json` |

### Медицина — `medicine`

CategoryID: `1051`. Предметов: **67**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 566 | 400 | Автомобильная аптечка | `Buff` | `medkit_small_400.json` |
| 567 | 404 | Аптечка фельдшера | `Buff` | `medkit_medium_404.json` |
| 568 | 405 | Санитарный набор | `Buff` | `medkit_big_405.json` |
| 569 | 474 | Набор противоядия при отравлении ядом мутанта | `Buff` | `antipoison_big_474.json` |
| 570 | 475 | Средство выведения радиации | `Buff` | `health_antiradin_475.json` |
| 571 | 476 | Пачка бинтов | `Buff` | `bandage_476.json` |
| 572 | 484 | Супер аптечка | `Buff` | `medkit_super_484.json` |
| 573 | 1143 | Витамины | `Loot` | `vitamines_1143.json` |
| 574 | 402061 | Бинт с травами | `Buff` | `bandage_with_herbs_402061.json` |
| 575 | 402063 | Бинт охотника | `Buff` | `hunter_bandage_402063.json` |
| 576 | 402065 | Бинт антисептический | `Buff` | `antiseptic_bandage_402065.json` |
| 577 | 402067 | Индивидуальный перевязочный пакет ИПП-1 | `Buff` | `individual_dressing_bag_ipp_1_402067.json` |
| 578 | 402069 | Индивидуальный противохимический пакет ИПП-8 | `Buff` | `individual_dressing_bag_ipp_8_402069.json` |
| 579 | 402071 | Резиновый жгут | `Buff` | `harness_402071.json` |
| 580 | 402073 | Настойка "Аир" | `Buff` | `air_tincture_402073.json` |
| 581 | 402075 | Настойка "Пижма" | `Buff` | `tansy_tincture_402075.json` |
| 582 | 402077 | Настойка "Кокушник" | `Buff` | `kokushnik_tincture_402077.json` |
| 583 | 402079 | Настойка "Ромашка" | `Buff` | `chamomile_tincture_402079.json` |
| 584 | 402081 | Настойка "Травяная" | `Buff` | `herbal_tincture_402081.json` |
| 585 | 402083 | Настойка "Мухомор" | `Buff` | `tincture_amanita_402083.json` |
| 586 | 402085 | Брусничный отвар | `Buff` | `lingonberry_decoction_402085.json` |
| 587 | 402087 | Отвар из сосновых шишек | `Buff` | `decoction_of_pine_cones_402087.json` |
| 588 | 402098 | Антидот Унитол | `Buff` | `antidote_unitol_402098.json` |
| 589 | 402117 | Антидот Пентацин | `Buff` | `antidote_pentacin_402117.json` |
| 590 | 402121 | Антидот Гепарин | `Buff` | `antidote_heparin_402121.json` |
| 591 | 402125 | Антидот Хромоспан | `Buff` | `antidote_chromospan_402125.json` |
| 592 | 402139 | Стимулятор с адреналином | `Buff` | `epinifrin_stimulator_402139.json` |
| 593 | 402148 | Набор медика | `Buff` | `medic_set_402148.json` |
| 594 | 402150 | Набор боевого медика | `Buff` | `combat_medic_set_402150.json` |
| 595 | 402152 | Набор учёного | `Buff` | `scientist_set_402152.json` |
| 596 | 402154 | Набор сталкера | `Buff` | `stalker_set_402154.json` |
| 597 | 402156 | АИ-2 | `Buff` | `ai_2_402156.json` |
| 598 | 410009 | Настойка "Рябиновка" | `Buff` | `health_ryabinovka_410009.json` |
| 599 | 410010 | Настойка "Брусниковка" | `Buff` | `health_brusnikovka_410010.json` |
| 600 | 410011 | Настойка "Чертовка" | `Buff` | `health_chertovka_410011.json` |
| 601 | 410055 | Стимулятор малый (половина) | `Buff` | `stim_pack_lesser_410055.json` |
| 602 | 410056 | Стимулятор большой (полный) | `Buff` | `stim_pack_great_410056.json` |
| 603 | 410057 | Инъектор с очищенной "Чертовкой" | `Buff` | `health_chertovka_injected_410057.json` |
| 604 | 410058 | Инъектор с усиленной "Чертовкой" | `Buff` | `health_chertovka_injected_big_410058.json` |
| 605 | 410059 | Антитоксическое средство ВОФ | `Buff` | `health_antipoison_vof_410059.json` |
| 606 | 410060 | Антирадиационное средство ВОФ | `Buff` | `health_antiradin_vof_410060.json` |
| 607 | 410061 | Инъектор с "Нервным Стимулятором" | `Buff` | `health_antistun_410061.json` |
| 608 | 410062 | Инъектор с "Энергетиком" | `Buff` | `health_energetic_410062.json` |
| 609 | 410063 | Инъектор с очищенной "Рябиновкой" | `Buff` | `health_ryabinovka_injected_410063.json` |
| 610 | 410064 | Инъектор с усиленной "Рябиновкой" | `Buff` | `health_ryabinovka_injected_big_410064.json` |
| 611 | 410065 | Инъектор с очищенной "Брусниковкой" | `Buff` | `health_brusnikovka_injected_410065.json` |
| 612 | 410066 | Инъектор с усиленной "Брусниковкой" | `Buff` | `health_brusnikovka_injected_big_410066.json` |
| 613 | 410323 | Психомоторный стимулятор (кратк. действ.) | `Buff` | `adrenalin_level1_410323.json` |
| 614 | 410324 | Психомоторный стимулятор (сред. действ.) | `Buff` | `adrenalin_level2_410324.json` |
| 615 | 410325 | Психомоторный стимулятор (длит. действ.) | `Buff` | `adrenalin_level3_410325.json` |
| 616 | 802005 | Таблетки "Ортофен" | `Loot` | `pills_ortofen_802005.json` |
| 617 | 802006 | Таблетки "Кетерол" | `Loot` | `pills_keterol_802006.json` |
| 618 | 802010 | Таблетки "Цистамин" | `Loot` | `cystamine_tablets_802010.json` |
| 619 | 802011 | Таблетки "Ферроцин" | `Loot` | `ferrocin_pills_802011.json` |
| 620 | 802013 | Таблетки "Диазепам" | `Loot` | `diazepam_tablets_802013.json` |
| 621 | 810115 | Таблетки "Аспирин" | `Loot` | `med_tablets1_aspirin_810115.json` |
| 622 | 810116 | Таблетки "Анальгин" | `Loot` | `med_tablets1_analgin_810116.json` |
| 623 | 810117 | Таблетки "Колдакт" | `Loot` | `med_tablets2_koldakt_810117.json` |
| 624 | 810118 | Таблетки "Креон" | `Loot` | `med_tablets2_kreon_810118.json` |
| 625 | 810119 | Таблетки "Панангин" | `Loot` | `med_tablets3_panangin_810119.json` |
| 626 | 810120 | Таблетки "Капотен" | `Loot` | `med_tablets4_kapoten_810120.json` |
| 627 | 810121 | Таблетки "Но-шпа" | `Loot` | `med_tablets5_noshpa_810121.json` |
| 628 | 810122 | Таблетки "Левомицетин" | `Loot` | `med_tablets5_levomecitin_810122.json` |
| 629 | 810128 | Баночка таблеток "Но-шпа" | `Loot` | `med_tincture4_noshpa2_810128.json` |
| 630 | 810129 | Таблетки "Кетанов" | `Loot` | `med_tablets4_ketanof_810129.json` |
| 631 | 810147 | Таблетки "Нитроглицерин" | `Loot` | `med_nitroglycerine_810147.json` |
| 632 | 810204 | Упаковка таблеток активированного угля | `Loot` | `med_charcoal_810204.json` |

### Разное — `miscellaneous`

CategoryID: `1052`. Предметов: **210**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 633 | 431 | Набор для розжига костра | `Buff` | `fireplace_431.json` |
| 634 | 470 | Фейерверк из 100 залпов | `Buff` | `fireworks_100_470.json` |
| 635 | 471 | Фейерверк из 1 залпов | `Buff` | `fireworks_1_471.json` |
| 636 | 495 | Фейерверк из 5 залпов | `Buff` | `fireworks_5_495.json` |
| 637 | 497 | Фейерверк из 20 залпов | `Buff` | `fireworks_20_497.json` |
| 638 | 498 | Фейерверк из 50 залпов | `Buff` | `fireworks_50_498.json` |
| 639 | 840 | Броня не надета | `Loot` | `armor_blank_840.json` |
| 640 | 841 | Рюкзак не надет | `Loot` | `backpack_blank_841.json` |
| 641 | 842 | Ботинки не надеты | `Loot` | `boots_blank_842.json` |
| 642 | 843 | Перчатки не надеты | `Loot` | `gloves_blank_843.json` |
| 643 | 844 | Шапка не надета | `Loot` | `hat_blank_844.json` |
| 644 | 845 | Маска не надета | `Loot` | `mask_blank_845.json` |
| 645 | 846 | Штаны, дающие защиту, не надеты | `Loot` | `pants_blank_846.json` |
| 646 | 847 | Особая рубаха не надета | `Loot` | `shirt_blank_847.json` |
| 647 | 848 | Первостепенное оружие не используется | `Loot` | `weaponmain_blank_848.json` |
| 648 | 849 | Второстепенное оружие не используется | `Loot` | `weaponpistol_blank_849.json` |
| 649 | 850 | Патроны не используются | `Loot` | `ammo_add_blank_850.json` |
| 650 | 851 | Устройство не используется | `Loot` | `gadget_add_blank_851.json` |
| 651 | 852 | Гранаты не используются | `Loot` | `grenade_add_blank_852.json` |
| 652 | 853 | Артефакт не используется | `Loot` | `artifact_add_blank_853.json` |
| 653 | 855 | Пакет с товаром | `Loot` | `kanabis_prison_855.json` |
| 654 | 856 | Блок сигарет "Light" | `Loot` | `marlboro_prison_856.json` |
| 655 | 862 | Посылка от Зинаиды Фадеевны для Шепелева. | `Loot` | `zina_package_862.json` |
| 656 | 1128 | Рулон туалетной бумаги | `Loot` | `toilet_paper_1128.json` |
| 657 | 1129 | Блок сигарет | `Loot` | `cigarettes_box_1129.json` |
| 658 | 1137 | Коробка медикаментов | `Loot` | `drugs_box_1137.json` |
| 659 | 1184 | Блок особых папирос | `Loot` | `cigarettes_box_belamor_1184.json` |
| 660 | 1193 | Маслина | `Loot` | `event_olive_srd_1193.json` |
| 661 | 1197 | Какой-то артефакт | `Loot` | `artefact_bublik_1197.json` |
| 662 | 1606 | Радиодетали | `Loot` | `ql_radio_parts_1606.json` |
| 663 | 1607 | Инструменты | `Loot` | `ql_small_tools_1607.json` |
| 664 | 1608 | Запчасти | `Loot` | `ql_bearings_1608.json` |
| 665 | 1609 | Документы | `Loot` | `ql_documents_1609.json` |
| 666 | 1610 | Электродетали | `Loot` | `ql_radio_parts2_1610.json` |
| 667 | 1611 | Микрочип (особый) | `Loot` | `ql_microchip_1611.json` |
| 668 | 1612 | Радиолампа (особая) | `Loot` | `ql_radio_valve_1612.json` |
| 669 | 1613 | Паяльная лампа (особая) | `Loot` | `ql_blowtorch_1613.json` |
| 670 | 1614 | Старая свеча зажигания | `Loot` | `ql_spark_plug_1614.json` |
| 671 | 1616 | Портсигар | `Loot` | `ql_cigaretes_case_1616.json` |
| 672 | 1617 | Микрокомпьютер | `Loot` | `ql_microcomputer_1617.json` |
| 673 | 1618 | Детский мячик | `Loot` | `ql_toy_ball_1618.json` |
| 674 | 1619 | Игрушечный мишка | `Loot` | `ql_toy_bear_1619.json` |
| 675 | 1620 | Кубик Рубика | `Loot` | `ql_rubiks_cube_1620.json` |
| 676 | 1621 | Неваляшка | `Loot` | `ql_roly_poly_1621.json` |
| 677 | 1622 | Детский мячик | `Loot` | `ql_toy_ball2_1622.json` |
| 678 | 1623 | Мягкий мишка | `Loot` | `ql_toy_bear2_1623.json` |
| 679 | 1624 | Кубик Рубика | `Loot` | `ql_rubiks_cube2_1624.json` |
| 680 | 1625 | Неваляшка | `Loot` | `ql_roly_poly2_1625.json` |
| 681 | 1626 | Зелёная бутылка (особая) | `Loot` | `ql_green_bottle_1626.json` |
| 682 | 1627 | Кофейная пара | `Loot` | `ql_coffee_cup_1627.json` |
| 683 | 1628 | Рюкзак | `Loot` | `ql_jurin_backpack_1628.json` |
| 684 | 1632 | Набор специй | `Loot` | `ql_spices_1632.json` |
| 685 | 1634 | Подстаканник | `Loot` | `ql_glass_holder_1634.json` |
| 686 | 1636 | Грязная телогрейка | `Loot` | `ql_padded_jacket_1636.json` |
| 687 | 1648 | Миграционная бирка | `Loot` | `ql_boar_tag_1648.json` |
| 688 | 1659 | Шкура крысы | `Loot` | `ql_rat_skin_1659.json` |
| 689 | 1674 | Филе кабана (для Гурмана) | `Loot` | `ql_boar_leg_cook_1674.json` |
| 690 | 1676 | Дипломат | `Loot` | `ql_diplomat_1676.json` |
| 691 | 1677 | Дед мороз | `Loot` | `ql_new_year_toy_1_1677.json` |
| 692 | 1678 | Стеклянный шар | `Loot` | `ql_new_year_toy_2_1678.json` |
| 693 | 1679 | Стеклянная шишка | `Loot` | `ql_new_year_toy_3_1679.json` |
| 694 | 1681 | Камень | `Loot` | `rock_prison_1681.json` |
| 695 | 1683 | Микрочип Непробиваемого | `Loot` | `ql_impenetrable_chip_1683.json` |
| 696 | 1684 | Целебный бальзам от Зинаиды Фадеевны | `Loot` | `ql_balsam_1684.json` |
| 697 | 402000 | Фейерверк из 5 залпов | `Buff` | `fireworks_5q_402000.json` |
| 698 | 402391 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 4 ДНЯ | `Buff` | `premium_subscription_for_4_days_402391.json` |
| 699 | 402400 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 1 ДЕНЬ | `Buff` | `premium_subscription_for_1_day_402400.json` |
| 700 | 402401 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 3 ДНЯ | `Buff` | `premium_subscription_for_3_day_402401.json` |
| 701 | 402508 | ПЕРЕДАВАЕМАЯ ПРЕМИАЛЬНАЯ ПОДПИСКА НА 30 ДНЕЙ | `Buff` | `transferable_premium_subscription_for_30_days_402508.json` |
| 702 | 402509 | ПЕРЕДАВАЕМАЯ ПРЕМИАЛЬНАЯ ПОДПИСКА НА 90 ДНЕЙ | `Buff` | `transferable_premium_subscription_for_90_days_402509.json` |
| 703 | 402510 | ПЕРЕДАВАЕМАЯ ПРЕМИАЛЬНАЯ ПОДПИСКА НА 180 ДНЕЙ | `Buff` | `transferable_premium_subscription_for_180_days_402510.json` |
| 704 | 402511 | ПЕРЕДАВАЕМАЯ ПРЕМИАЛЬНАЯ ПОДПИСКА НА 360 ДНЕЙ | `Buff` | `transferable_premium_subscription_for_360_days_402511.json` |
| 705 | 410045 | Папиросы "Беломорканал" | `Buff` | `cigarettes_1_410045.json` |
| 706 | 410342 | Набор для нанесения лесного камуфляжа | `Buff` | `dye_camf_wood_410342.json` |
| 707 | 410343 | Набор для нанесения осеннего камуфляжа | `Buff` | `dye_camf_fall_410343.json` |
| 708 | 410344 | Набор для нанесения зимнего камуфляжа | `Buff` | `dye_camf_snow_410344.json` |
| 709 | 410345 | Набор для нанесения городского камуфляжа | `Buff` | `dye_camf_town_410345.json` |
| 710 | 410346 | Набор для нанесения пустынного камуфляжа | `Buff` | `dye_camf_desert_410346.json` |
| 711 | 410347 | Набор для нанесения SIG G камуфляжа | `Buff` | `dye_mask_snipe_410347.json` |
| 712 | 410614 | Бустер О.Т.  2.5 | `Buff` | `boost_rep_item_410614.json` |
| 713 | 410616 | Бустер О.Т.  1.5 | `Buff` | `boost2_rep_item_410616.json` |
| 714 | 411150 | Бенгальский огонь | `Buff` | `fireworks_sparkler_411150.json` |
| 715 | 411151 | Подозрительный бенгальский огонь | `Buff` | `fireworks_sparkler_ornery_411151.json` |
| 716 | 411171 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 30 ДНЕЙ | `Buff` | `premium_1_411171.json` |
| 717 | 411172 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 90 ДНЕЙ | `Buff` | `premium_2_411172.json` |
| 718 | 411173 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 180 ДНЕЙ | `Buff` | `premium_3_411173.json` |
| 719 | 411174 | ПРЕМИАЛЬНАЯ ПОДПИСКА НА 360 ДНЕЙ | `Buff` | `premium_4_411174.json` |
| 720 | 411180 | Премиум х3 на 14 дней | `Buff` | `premium_srd_411180.json` |
| 721 | 411181 | Новогодняя премиальная подписка | `Buff` | `premium_ny_2019_411181.json` |
| 722 | 411182 | ПОДАРОЧНАЯ ПРЕМИАЛЬНАЯ ПОДПИСКА | `Buff` | `promo_premium_1_411182.json` |
| 723 | 411190 | Нашивка участника СРД | `Buff` | `event_badge_srd_411190.json` |
| 724 | 411191 | Ящик Недетского напитка | `Buff` | `event_1_april_2019_411191.json` |
| 725 | 802020 | Динамитный заряд | `Loot` | `dynamite_charge_802020.json` |
| 726 | 802023 | чистая вода | `Loot` | `clean_water_item_802023.json` |
| 727 | 802024 | грязная вода | `Loot` | `dirty_water_item_802024.json` |
| 728 | 802040 | Вставная челюсть | `Loot` | `false_jaw_802040.json` |
| 729 | 802041 | Часть глушилки | `Loot` | `jammer_parts_802041.json` |
| 730 | 802042 | Травяной шар | `Loot` | `grass_ball_802042.json` |
| 731 | 802044 | Черный ящик | `Loot` | `black_box_802044.json` |
| 732 | 802045 | Диктофон | `Loot` | `voice_recorder_802045.json` |
| 733 | 802046 | Картридж | `Loot` | `carteidge_802046.json` |
| 734 | 802105 | Обгоревшие провода | `Loot` | `burnt_wires_802105.json` |
| 735 | 802106 | Пулеметный короб | `Loot` | `machine_gun_box_802106.json` |
| 736 | 802107 | Старая рация | `Loot` | `old_radio_802107.json` |
| 737 | 802108 | Обмотка пластида | `Loot` | `plastid_winding_802108.json` |
| 738 | 802109 | Взрыватель | `Loot` | `fuse_802109.json` |
| 739 | 802110 | Куртка Штормовка сопротивления | `Loot` | `windbreaker_jacket_802110.json` |
| 740 | 802123 | Маска | `Loot` | `mask_802123.json` |
| 741 | 802125 | Многоликая голова куклы | `Loot` | `multi_faced_doll_head_802125.json` |
| 742 | 802126 | Жуткая кукла | `Loot` | `creepy_doll_802126.json` |
| 743 | 802127 | Странное сердце | `Loot` | `strange_heart_802127.json` |
| 744 | 802128 | Левая нога жуткой куклы | `Loot` | `horror_doll_leg_left_802128.json` |
| 745 | 802129 | Правая нога жуткой куклы | `Loot` | `creepy_doll_leg_right_802129.json` |
| 746 | 802130 | Левая рука жуткой куклы | `Loot` | `creepy_doll_arm_left_802130.json` |
| 747 | 802131 | Правая рука жуткой куклы | `Loot` | `creepy_doll_arm_right_802131.json` |
| 748 | 802132 | Туловище жуткой куклы | `Loot` | `creepy_doll_body_802132.json` |
| 749 | 802133 | Гвоздь жуткой куклы | `Loot` | `creepy_doll_nail_802133.json` |
| 750 | 802134 | Осколок каменной плиты #1 | `Loot` | `fragment_of_a_stone_slab_1_802134.json` |
| 751 | 802135 | Осколок каменной плиты #2 | `Loot` | `fragment_of_a_stone_slab_2_802135.json` |
| 752 | 802136 | Осколок каменной плиты #3 | `Loot` | `fragment_of_a_stone_slab_3_802136.json` |
| 753 | 802137 | Кукла | `Loot` | `doll_802137.json` |
| 754 | 802138 | Человеческое ухо | `Loot` | `human_ear_802138.json` |
| 755 | 802139 | Человеческий глаз | `Loot` | `human_eye_802139.json` |
| 756 | 802140 | Банка с кормом | `Loot` | `jar_of_food_802140.json` |
| 757 | 802141 | Семечка | `Loot` | `seed_802141.json` |
| 758 | 802142 | Рог | `Loot` | `horn_802142.json` |
| 759 | 802143 | Клык | `Loot` | `fang_802143.json` |
| 760 | 802144 | Бумеранг | `Loot` | `boomerang_802144.json` |
| 761 | 802145 | Кинжал | `Loot` | `dagger_802145.json` |
| 762 | 802146 | Сфера | `Loot` | `sphere_802146.json` |
| 763 | 802147 | Штырь | `Loot` | `pin_802147.json` |
| 764 | 802154 | Образец неизвестного вещества | `Loot` | `sample_of_an_unknown_substance_802154.json` |
| 765 | 802155 | Порция поддельного стимулятора | `Loot` | `a_portion_of_fake_stimulant_802155.json` |
| 766 | 802156 | Каша для Отверженных | `Loot` | `kasha_for_the_outcasts_802156.json` |
| 767 | 802157 | Мешок зерна | `Loot` | `bag_of_wheat_802157.json` |
| 768 | 802158 | Ящик спирта | `Loot` | `alcohol_box_802158.json` |
| 769 | 802160 | Загадочный металлический кейс | `Loot` | `mysterious_metal_case_802160.json` |
| 770 | 802161 | Аудиокассета | `Loot` | `audio_cassette_802161.json` |
| 771 | 802163 | Посылка (4 кг) | `Loot` | `mailbox_4_kg_802163.json` |
| 772 | 802164 | Посылка (8 кг) | `Loot` | `mailbox_8_kg_802164.json` |
| 773 | 802165 | Посылка (12 кг) | `Loot` | `mailbox_12_kg_802165.json` |
| 774 | 802170 | Оружейный ящик ЧВК "Рэйвенхуд" | `Loot` | `weapon_box_of_ravenhood_pmc_802170.json` |
| 775 | 802171 | Перехватчик сигнала | `Loot` | `signal_interceptor_802171.json` |
| 776 | 802174 | Научная литература | `Loot` | `book_scientific_802174.json` |
| 777 | 802175 | Художественная литература | `Loot` | `book_of_fiction_802175.json` |
| 778 | 802176 | Журнал научный | `Loot` | `journal_scientific_802176.json` |
| 779 | 802177 | Журнал художественный | `Loot` | `journal_of_fiction_802177.json` |
| 780 | 802178 | Газета | `Loot` | `newspaper_802178.json` |
| 781 | 802179 | Ключ дверной | `Loot` | `door_key_802179.json` |
| 782 | 802180 | Ключ дверной | `Loot` | `door_key_802180.json` |
| 783 | 802181 | Ключ дверной | `Loot` | `door_key_802181.json` |
| 784 | 802182 | Книжный лист | `Loot` | `book_leaf_802182.json` |
| 785 | 802183 | Журнальный лист | `Loot` | `journal_sheet_802183.json` |
| 786 | 802184 | Вырезка из газеты | `Loot` | `newspaper_clipping_802184.json` |
| 787 | 802185 | Редкая книга | `Loot` | `rare_book_802185.json` |
| 788 | 802187 | Перфокарта | `Loot` | `punch_card_802187.json` |
| 789 | 802189 | Компакт-диск | `Loot` | `compact_disc_802189.json` |
| 790 | 802193 | Мешок с удобрениями | `Loot` | `bag_fertilizers_802193.json` |
| 791 | 802194 | Фильтр | `Loot` | `filter_802194.json` |
| 792 | 802195 | Чайник | `Loot` | `teapot_802195.json` |
| 793 | 802197 | Рация СОЮЗА Р-44 | `Loot` | `item_802197.json` |
| 794 | 802198 | Тканевый мешок | `Loot` | `fabric_bag_802198.json` |
| 795 | 802201 | Органический стабилизатор | `Loot` | `organic_stabilizer_802201.json` |
| 796 | 802222 | Энерго-нить | `Loot` | `thread_of_the_zone_802222.json` |
| 797 | 802223 | Криопротекторный наполнитель | `Loot` | `cryobiostructural_filler_802223.json` |
| 798 | 802226 | Концентрат атмосферы Черного леса | `Loot` | `black_forest_atmosphere_concentrate_802226.json` |
| 799 | 802228 | Крио-нить | `Loot` | `cryo_thread_802228.json` |
| 800 | 802229 | Биоструктурный наполнитель | `Loot` | `biostructural_filler_802229.json` |
| 801 | 802232 | Руда шахт Полярного | `Loot` | `polar_mine_ore_802232.json` |
| 802 | 802239 | Новогоднее настроение | `Loot` | `christmas_vibes_802239.json` |
| 803 | 810131 | Радиочип | `Loot` | `ql_radiochip_810131.json` |
| 804 | 810510 | Мёд | `Loot` | `honey_pot_810510.json` |
| 805 | 810515 | Букет ромашек на могилу друга | `Loot` | `ql_flower_grave_810515.json` |
| 806 | 810516 | Усилитель | `Loot` | `ql_detal_morse_810516.json` |
| 807 | 810517 | Технический спирт | `Loot` | `ql_spirt_moroz_810517.json` |
| 808 | 810518 | Бензиновая зажигалка | `Loot` | `ql_lighter_moroz_810518.json` |
| 809 | 810519 | Подозрительный камень | `Loot` | `ql_stone_moroz_810519.json` |
| 810 | 810520 | Пакетик с коричневым порошком | `Loot` | `ql_nark_powder_810520.json` |
| 811 | 810521 | Спирт технический | `Loot` | `ql_spirt_beluha_810521.json` |
| 812 | 810528 | 1 копейка | `Loot` | `coin_1_810528.json` |
| 813 | 810529 | 3 копейки | `Loot` | `coin_3_810529.json` |
| 814 | 810530 | Обычный ключ | `Loot` | `key_q_810530.json` |
| 815 | 810531 | Контейнер с артефактами | `Loot` | `fake_kont_810531.json` |
| 816 | 810534 | Контейнер с пробирками | `Loot` | `probirka_sliz_810534.json` |
| 817 | 810535 | Посылка-сверток | `Loot` | `svertok_810535.json` |
| 818 | 810536 | Длинная прочная верёвка | `Loot` | `rope_q_810536.json` |
| 819 | 810537 | Контейнер с био-образцами | `Loot` | `spider_box_810537.json` |
| 820 | 810538 | Расписка Фёдора | `Loot` | `receipt_810538.json` |
| 821 | 810539 | Письмо Курьера | `Loot` | `letter_kurier_810539.json` |
| 822 | 810540 | Посылка с запасами еды | `Loot` | `box_food_nz_810540.json` |
| 823 | 810541 | Человеческая кость | `Loot` | `arh_bones_01_810541.json` |
| 824 | 810542 | Человеческий череп | `Loot` | `arh_bones_02_810542.json` |
| 825 | 810543 | Человеческие ребра | `Loot` | `arh_bones_04_810543.json` |
| 826 | 810544 | Кости руки | `Loot` | `arh_bones_06_810544.json` |
| 827 | 810545 | Бронзовая монета | `Loot` | `arh_coin_bronze_810545.json` |
| 828 | 810546 | Серебряная монета | `Loot` | `arh_coin_silver_810546.json` |
| 829 | 810547 | Золотая монета | `Loot` | `arh_coin_gold_810547.json` |
| 830 | 810548 | Осколок антикварной посуды | `Loot` | `arh_dish_04_810548.json` |
| 831 | 810549 | Антикварная ржавая сковорода | `Loot` | `arh_dish_09_810549.json` |
| 832 | 810550 | Старая корабельная скоба | `Loot` | `arh_nail_01_810550.json` |
| 833 | 810551 | Старый корабельный гвоздь | `Loot` | `arh_nail_03_810551.json` |
| 834 | 810552 | Старинный перстень | `Loot` | `arh_ring_03_810552.json` |
| 835 | 810553 | Старинный перстень с печаткой | `Loot` | `arh_ring_05_810553.json` |
| 836 | 810554 | Часть такелажа старинного судна | `Loot` | `arh_takel_01_810554.json` |
| 837 | 810555 | Блок такелажа старинного судна | `Loot` | `arh_takel_03_810555.json` |
| 838 | 810556 | Билет на самолёт | `Loot` | `ticket_aero_810556.json` |
| 839 | 810557 | Билет на корабль | `Loot` | `ticket_ship_810557.json` |
| 840 | 810559 | Новогодний подарок (4кг) | `Loot` | `box_ng_5_810559.json` |
| 841 | 810560 | Новогодний подарок (8кг) | `Loot` | `box_ng_15_810560.json` |
| 842 | 810561 | Новогодний подарок (12кг) | `Loot` | `box_ng_40_810561.json` |

### Детали магазинов — `modules/magazine_parts`

CategoryID: `1054`. Предметов: **17**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 843 | 510042 | Барабан Наган | `Part` | `nagant_magazine_1_510042.json` |
| 844 | 510066 | Трубчатый магазин Mossberg-500A на 5 патронов 12х76 | `Part` | `mossberg_500a_magazine_1_510066.json` |
| 845 | 510068 | Трубчатый магазин Mossberg-500A на 8 патронов 12х76 | `Part` | `mossberg_500a_magazine_3_510068.json` |
| 846 | 510070 | Трубчатый магазин Franchi SPAS-12 на 5 патронов 12х70 | `Part` | `franchi_spas_12_magazine_1_510070.json` |
| 847 | 510071 | Трубчатый магазин Benelli M4 на 4 патрона 12х76 | `Part` | `benelli_m4_magazine_1_510071.json` |
| 848 | 510072 | Трубчатый магазин Benelli M4 на 6 патронов 12х76 | `Part` | `benelli_m4_magazine_2_510072.json` |
| 849 | 510077 | Встроенный магазин винтовки Мосина | `Part` | `mosin_magazine_1_510077.json` |
| 850 | 510079 | Встроенный магазин СКС | `Part` | `sks_magazine_1_510079.json` |
| 851 | 510137 | Встроенный магазин RPG-7 | `Part` | `rpg_7_magazine_510137.json` |
| 852 | 510139 | Встроенный магазин M79 | `Part` | `m79_magazine_510139.json` |
| 853 | 510140 | Встроенный магазин M202 | `Part` | `m202_magazine_510140.json` |
| 854 | 510201 | Крышка магазина Mossberg-500A | `Part` | `mossberg_500a_magazine_end_cap_510201.json` |
| 855 | 510206 | Крышка магазина Franchi SPAS-12 | `Part` | `franchi_spas_12_end_cap_0_510206.json` |
| 856 | 510207 | Крышка магазина Franchi SPAS-12 с удлинением на 1 патрон | `Part` | `franchi_spas_12_end_cap_1_510207.json` |
| 857 | 510208 | Крышка магазина Franchi SPAS-12 с удлинением на 2 патрона | `Part` | `franchi_spas_12_end_cap_2_510208.json` |
| 858 | 510211 | Крышка магазина Benelli M4 | `Part` | `benelli_m4_magazine_end_cap_510211.json` |
| 859 | 510212 | Крышка магазина Benelli M4 с удлинением на 2 патрона | `Part` | `benelli_m4_magazine_end_cap_2rnd_extend_510212.json` |

### Магазины — `modules/magazines`

CategoryID: `1055`. Предметов: **94**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 860 | 504 | Магазин на 20 патронов 9x39 | `Part` | `as_val_magazine_504.json` |
| 861 | 510043 | Магазин для ТТ на 8 патронов 7.62х25 | `Part` | `tt_magazine_1_510043.json` |
| 862 | 510044 | Магазин для ПМ на 8 патронов 9х18 | `Part` | `pm_magazine_1_510044.json` |
| 863 | 510045 | Магазин Colt M1911 | `Part` | `colt_m1911_magazine_1_510045.json` |
| 864 | 510046 | Магазин для Desert Eagle на 7 патронов .50АЕ | `Part` | `imi_desert_eagle_magazine_1_510046.json` |
| 865 | 510047 | Магазин для  Glock на 17 патронов 9х19 | `Part` | `glock_magazine_1_510047.json` |
| 866 | 510048 | Магазин для Glock на 19 патронов 9х19 | `Part` | `glock_magazine_2_510048.json` |
| 867 | 510049 | Магазин для Glock на 33 патрона 9х19 | `Part` | `glock_magazine_3_510049.json` |
| 868 | 510050 | Магазин для ППШ-41 на 35 патронов 7.62х25 | `Part` | `ppsh_41_magazine_1_510050.json` |
| 869 | 510051 | Магазин для ППШ-41 на 71 патрон 7.62х25 | `Part` | `ppsh_41_magazine_2_510051.json` |
| 870 | 510052 | Магазин для VZ65 на 10 патронов 9х18 | `Part` | `vz65_scorpion_magazine_1_510052.json` |
| 871 | 510053 | Магазин для VZ65 на 20 патронов 9х18 | `Part` | `vz65_scorpion_magazine_2_510053.json` |
| 872 | 510055 | Магазин для MAC-10 на 32 патрона 9х19 | `Part` | `ingram_mac_10_magazine_2_510055.json` |
| 873 | 510056 | Магазин для Sites Spectre M4 на 30 патронов 9х19 | `Part` | `sites_spectre_m4_magazine_1_510056.json` |
| 874 | 510057 | Магазин для Sites Spectre M4 на 50 патронов 9х19 | `Part` | `sites_spectre_m4_magazine_2_510057.json` |
| 875 | 510058 | Магазин для IMI UZI на 25 патронов 9х19 | `Part` | `imi_uzi_magazine_2_510058.json` |
| 876 | 510059 | Магазин для IMI UZI на 32 патрона 9х19 | `Part` | `imi_uzi_magazine_3_510059.json` |
| 877 | 510060 | Магазин для IMI UZI на 40 патронов 9х19 | `Part` | `imi_uzi_magazine_4_510060.json` |
| 878 | 510061 | Магазин для IMI UZI на 50 патронов 9х19 | `Part` | `imi_uzi_magazine_5_510061.json` |
| 879 | 510062 | Магазин для IMI UZI на 62 патрона 9х19 | `Part` | `imi_uzi_magazine_6_510062.json` |
| 880 | 510063 | Магазин для HK MP5 на 30 патронов 9х19 | `Part` | `hk_mp5_magazine_1_510063.json` |
| 881 | 510064 | Магазин для HK MP5 на 40 патронов 9х19 | `Part` | `hk_mp5_magazine_2_510064.json` |
| 882 | 510065 | — | `Part` | `toz_34_magazine_1_510065.json` |
| 883 | 510076 | Магазин для USAS-12 на 10 патронов 12х70 | `Part` | `usas_12_magazine_1_510076.json` |
| 884 | 510078 | Магазин для СВД на 10 патронов 7.62х54R | `Part` | `svd_magazine_3_510078.json` |
| 885 | 510080 | Магазин для Walther WA2000 на 5 патронов 7.62х51 | `Part` | `walther_wa2000_magazine_1_510080.json` |
| 886 | 510081 | Магазин для Walther WA2000 на 6 патронов 7.62х51 | `Part` | `walther_wa2000_magazine_2_510081.json` |
| 887 | 510082 | Бакелитовый магазин для АК на 10 патронов 5.45х39 | `Part` | `ak_magazine_1_510082.json` |
| 888 | 510083 | Пластиковый магазин для АК на 10 патронов 5.45х39 | `Part` | `ak_magazine_2_510083.json` |
| 889 | 510084 | Бакелитовый магазин для АК на 20 патронов 5.45х39 | `Part` | `ak_magazine_3_510084.json` |
| 890 | 510085 | Пластиковый магазин для АК на 20 патронов 5.45х39 | `Part` | `ak_magazine_4_510085.json` |
| 891 | 510086 | Бакелитовый магазин для АК на 30 патронов 5.45х39 | `Part` | `ak_magazine_5_510086.json` |
| 892 | 510087 | Магазин вишнёвого цвета для АК на 30 патронов 5.45х39 | `Part` | `ak_magazine_6_510087.json` |
| 893 | 510088 | Пластиковый магазин для АК на 30 патронов 5.45х39 | `Part` | `ak_magazine_7_510088.json` |
| 894 | 510089 | Бакелитовый магазин для АК на 45 патронов 5.45х39 | `Part` | `ak_magazine_8_510089.json` |
| 895 | 510090 | Магазин вишнёвого цвета для АК на 45 патронов 5.45х39 | `Part` | `ak_magazine_9_510090.json` |
| 896 | 510091 | Пластиковый магазин для АК на 45 патронов 5.45х39 | `Part` | `ak_magazine_10_510091.json` |
| 897 | 510092 | Пластиковый магазин для АК на 60 патронов 5.45х39 | `Part` | `ak_magazine_11_510092.json` |
| 898 | 510093 | Пластиковый магазин для АК на 10 патронов 5.56х45 | `Part` | `ak_magazine_12_510093.json` |
| 899 | 510094 | Пластиковый магазин для АК на 20 патронов 5.56х45 | `Part` | `ak_magazine_13_510094.json` |
| 900 | 510095 | Магазин для АК на 30 патронов 5.56х45 | `Part` | `ak_magazine_14_510095.json` |
| 901 | 510096 | Пластиковый магазин для АК на 45 патронов 5.56х45 | `Part` | `ak_magazine_15_510096.json` |
| 902 | 510097 | Металлический магазин для АК на 10 патронов 7.62х39 | `Part` | `ak_magazine_16_510097.json` |
| 903 | 510098 | Металлический магазин для АК на 20 патронов 7.62х39 | `Part` | `ak_magazine_17_510098.json` |
| 904 | 510099 | Металлический магазин для АК на 30 патронов 7.62х39 | `Part` | `ak_magazine_18_510099.json` |
| 905 | 510100 | Бакелитовый магазин для АК на 30 патронов 7.62х39 | `Part` | `ak_magazine_19_510100.json` |
| 906 | 510101 | Пластиковый магазин для АК на 30 патронов 7.62х39 | `Part` | `ak_magazine_20_510101.json` |
| 907 | 510102 | Металлический магазин для АК на 45 патронов 7.62х39 | `Part` | `ak_magazine_21_510102.json` |
| 908 | 510103 | Бакелитовый магазин для АК на 45 патронов 7.62х39 | `Part` | `ak_magazine_22_510103.json` |
| 909 | 510104 | Пластиковый магазин для АК на 45 патронов 7.62х39 | `Part` | `ak_magazine_23_510104.json` |
| 910 | 510105 | Барабанный пластиковый магазин для АК на 75 патронов 7.62х39 | `Part` | `ak_magazine_24_510105.json` |
| 911 | 510106 | Магазин для Сайга 12К на 4 патрона 12х76 | `Part` | `sayga_magazine_1_510106.json` |
| 912 | 510107 | Магазин для Сайга 12К на 8 патронов 12х76 | `Part` | `sayga_magazine_2_510107.json` |
| 913 | 510108 | Магазин для Сайга 12К на 10 патронов 12х76 | `Part` | `sayga_magazine_3_510108.json` |
| 914 | 510109 | Магазин для AС\ВСС\СР3 на 10 патронов 9х39 | `Part` | `as_vss_sr3_magazine_1_510109.json` |
| 915 | 510110 | Магазин для AС\ВСС\СР3 на 20 патронов 9х39 | `Part` | `as_vss_sr3_magazine_2_510110.json` |
| 916 | 510111 | Магазин для AС\ВСС\СР3 на 20 патронов 9х39 | `Part` | `as_vss_sr3_magazine_3_510111.json` |
| 917 | 510112 | Магазин для FN FAL на 20 патронов 7.62х51 | `Part` | `fn_fal_magazine_1_510112.json` |
| 918 | 510114 | Магазин для HK G36 | `Part` | `hk_g36_magazine_1_510114.json` |
| 919 | 510115 | Магазин для FAMAS на 25 патронов 5.56х45 | `Part` | `famas_f1_magazine_1_510115.json` |
| 920 | 510116 | Магазин для Steyr AUG на 10 патронов 5.56х45 | `Part` | `steyr_aug_magazine_1_510116.json` |
| 921 | 510117 | Магазин для Steyr AUG на 30 патронов 5.56х45 | `Part` | `steyr_aug_magazine_2_510117.json` |
| 922 | 510118 | Магазин для Steyr AUG на 42 патрона 5.56х45 | `Part` | `steyr_aug_magazine_3_510118.json` |
| 923 | 510119 | Магазин STANAG на 10 патронов 5.56х45 | `Part` | `stanag_magazine_1_510119.json` |
| 924 | 510120 | Магазин STANAG на 20 патронов 5.56х45 | `Part` | `stanag_magazine_2_510120.json` |
| 925 | 510121 | Магазин STANAG на 30 патронов 5.56х45 | `Part` | `stanag_magazine_3_510121.json` |
| 926 | 510122 | Магазин STANAG на 60 патронов 5.56х45 | `Part` | `stanag_magazine_4_510122.json` |
| 927 | 510123 | Магазин STANAG на 100 патронов 5.56х45 | `Part` | `stanag_magazine_5_510123.json` |
| 928 | 510124 | Магазин для SIG SAUER SG550 на 10 патронов 5.56х45 | `Part` | `sig_sg550_magazine_1_510124.json` |
| 929 | 510125 | Магазин для SIG SAUER SG550 на 30 патронов 5.56x45 | `Part` | `sig_sg550_magazine_2_510125.json` |
| 930 | 510127 | Короб ПК | `Part` | `pk_gun_belt_510127.json` |
| 931 | 510128 | Короб ПК | `Part` | `pk_magazine_1_510128.json` |
| 932 | 510131 | Пулемётная лента M27 | `Part` | `m27_gun_belt_510131.json` |
| 933 | 510132 | Короб для FN M249 на 100 патронов 5.56х45 | `Part` | `m249_magazine_1_510132.json` |
| 934 | 510133 | Короб для FN M249 на 200 патронов 5.56х45 | `Part` | `m249_magazine_2_510133.json` |
| 935 | 510142 | Ёмкость для ОСА-01 | `Part` | `reservoir_for_pesticides_510142.json` |
| 936 | 510146 | Магазин для Грозы ОЦ-14-4 на 20 патронов 9х39 | `Part` | `ak_magazine_28_510146.json` |
| 937 | 510147 | Магазин для СВД на 3 патрона 7.62х54R | `Part` | `svd_magazine_1_510147.json` |
| 938 | 510148 | Магазин для СВД на 5 патронов 7.62х54R | `Part` | `svd_magazine_2_510148.json` |
| 939 | 510149 | Магазин для СВД на 18 патронов 7.62х54R | `Part` | `svd_magazine_4_510149.json` |
| 940 | 510150 | Магазин для СВД на 20 патронов 7.62х54R | `Part` | `svd_magazine_5_510150.json` |
| 941 | 510151 | — | `Part` | `barrett_m82a1_magazine_1_510151.json` |
| 942 | 510152 | Магазин для Barrett M82A1 | `Part` | `barrett_m82a1_magazine_2_510152.json` |
| 943 | 510153 | Магазин для AС\ВСС\СР3 на 30 патронов 9х39 | `Part` | `as_vss_sr3_magazine_4_510153.json` |
| 944 | 510154 | Барабанный магазин для USAS-12 на 20 патронов 12х70 | `Part` | `usas_12_magazine_2_510154.json` |
| 945 | 510155 | Обойма Винтовки Мосина на 5 патронов | `Part` | `mosin_clip_1_510155.json` |
| 946 | 510156 | Обойма СКС на 10 патронов | `Part` | `sks_clip_1_510156.json` |
| 947 | 510157 | Баллон для огнемета | `Part` | `burner_can_510157.json` |
| 948 | 510159 | — | `Part` | `ptrd_internal_magazine_510159.json` |
| 949 | 510198 | Магазин для AI L96A1 на 5 патронов .243 Winchester | `Part` | `l96a1_magazine_1_510198.json` |
| 950 | 510199 | Магазин для AI L96A1 на 10 патронов .243 Winchester | `Part` | `l96a1_magazine_2_510199.json` |
| 951 | 510200 | — | `Part` | `mossberg_500a_magazine_internal_510200.json` |
| 952 | 510205 | — | `Part` | `franchi_spas_12_magazine_internal_510205.json` |
| 953 | 510210 | — | `Part` | `benelli_m4_magazine_internal_510210.json` |

### Крепления — `modules/mounts`

CategoryID: `1056`. Предметов: **13**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 954 | 550 | Крепление под Пикатинни для SG550 | `Part` | `sig_sg550_picatinny_mount_550.json` |
| 955 | 551 | Крепление под Пикатинни для FN FNC | `Part` | `fnc_picatinny_mount_551.json` |
| 956 | 553 | Рукоять для переноски | `Part` | `barrett_m82a1_carry_handle_553.json` |
| 957 | 510130 | Крепление под Пикатинни для FAMAS | `Part` | `famas_picatini_mount_510130.json` |
| 958 | 510134 | Кронштейн для ПО 4х34 | `Part` | `clamp_for_po_4x34_510134.json` |
| 959 | 510135 | Крепление под Пикатинни для MP5 | `Part` | `mp5_picatinny_mount_510135.json` |
| 960 | 510136 | Тактическая рукоять под Пикатинни | `Part` | `tactical_picatinny_handle_510136.json` |
| 961 | 510143 | Крепление КР-1 | `Part` | `kr_1_mount_510143.json` |
| 962 | 510144 | Крепление КР-7 | `Part` | `kr_7_mount_510144.json` |
| 963 | 520001 | Хомут с 36мм на Пикатинни | `Part` | `clamp_18mm_zenith_2ds_1_520001.json` |
| 964 | 520511 | База Trijicon ACOG TA01 | `Part` | `trijicon_acog_ta01_mount_520511.json` |
| 965 | 520540 | Кольцо 20мм | `Part` | `ring_20mm_520540.json` |
| 966 | 520550 | Кольцо Leapers AccuShot RGWM 25M4 | `Part` | `leapers_accushot_rwgm_25m4_520550.json` |

### Дульные устройства — `modules/muzzle_devices`

CategoryID: `1057`. Предметов: **32**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 967 | 501 | Глушитель СР-3М | `Part` | `sr3m_supressor_501.json` |
| 968 | 503 | Глушитель БраМит | `Part` | `bramit_nagant_revolver_503.json` |
| 969 | 523 | Глушитель БраМит для В.М. | `Part` | `bramit_mosin_nagant_523.json` |
| 970 | 528 | Пистолетный глушитель | `Part` | `pistol_silencer_528.json` |
| 971 | 529 | Глушитель ТГП-А | `Part` | `tgp_a_529.json` |
| 972 | 530 | Глушитель GEMTECH M4-96D | `Part` | `gemtech_m4_96d_old_530.json` |
| 973 | 531 | Глушитель ПБС-1 | `Part` | `pbs_1_531.json` |
| 974 | 532 | Автоматный глушитель 7.62x51 или 7.62x54R | `Part` | `assault_7_silencer_532.json` |
| 975 | 533 | Глушитель GEMTECH M4-02 | `Part` | `gemtech_m4_02_533.json` |
| 976 | 534 | Снайперский глушитель 7.62x51 или 7.62x54R | `Part` | `sniper_7_silencer_534.json` |
| 977 | 535 | Тактический глушитель-пламегаситель для СВД | `Part` | `tgp_v_535.json` |
| 978 | 540 | Прибор Бесшумной Стрельбы 4 | `Part` | `pbs_4_540.json` |
| 979 | 541 | Автоматный тактический глушитель | `Part` | `atg_541.json` |
| 980 | 594 | Глушитель GEMTECH M4-96D | `Part` | `gemtech_m4_96d_594.json` |
| 981 | 510126 | СКС адаптер | `Part` | `sks_adaptor_510126.json` |
| 982 | 510141 | SIG552 пламегаситель | `Part` | `sig552_flashhider_510141.json` |
| 983 | 522104 | Компенсатор для АКМ | `Part` | `ak_762_2_522104.json` |
| 984 | 522120 | ДТК для калибра 5.45 | `Part` | `ak74_545_1_522120.json` |
| 985 | 522121 | ДТК для калибра 5.56 | `Part` | `ak74_556_1_522121.json` |
| 986 | 522122 | ДТК для калибра 7.62 | `Part` | `ak74_762_1_522122.json` |
| 987 | 522125 | Компенсатор с догорателем для калибра 5.45 | `Part` | `ak74_545_2_522125.json` |
| 988 | 522130 | Пламегаситель для калибра 5.45 | `Part` | `ak74_545_3_522130.json` |
| 989 | 522131 | Пламегаситель для калибра 5.56 | `Part` | `ak74_556_3_522131.json` |
| 990 | 522132 | Пламегаситель  для калибра 7.62 | `Part` | `ak74_762_3_522132.json` |
| 991 | 522210 | Муфта резьбы ОЦ-14-4 | `Part` | `oc_14_4_1_522210.json` |
| 992 | 522590 | FN FNC пламегаситель | `Part` | `fn_fnc_flashhider_522590.json` |
| 993 | 522600 | Colt A1 пламегаситель | `Part` | `colt_a1_flashhider_522600.json` |
| 994 | 522650 | FAMAS F1 пламегаситель | `Part` | `famas_f1_flashhider_522650.json` |
| 995 | 522660 | Steyr AUG A2 пламегаситель | `Part` | `aug_a2_flashhider_522660.json` |
| 996 | 525100 | Глушитель от АС, ВСС | `Part` | `as_vss_supressor_525100.json` |
| 997 | 525210 | Глушитель ОЦ-14-4 | `Part` | `oc_14_4_supressor_525210.json` |
| 998 | 525710 | GEMTECH M4-96D адаптер | `Part` | `gemtech_m4_96d_adaptor_525710.json` |

### Прицелы — `modules/scopes`

CategoryID: `1058`. Предметов: **24**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 999 | 502 | Советский прицел ПСО-1 | `Part` | `pso_1_502.json` |
| 1000 | 506 | Коллиматорный прицел ЭКП-8 "Кобра" | `Part` | `ekp_8_cobra_506.json` |
| 1001 | 507 | Коллиматорный прицел Aimpoint Comp-M1 | `Part` | `aimpoint_comp_m1_507.json` |
| 1002 | 509 | Коллиматорный прицел Aimpoint Comp-М3 | `Part` | `aimpoint_comp_m3_509.json` |
| 1003 | 510 | Коллиматорный прицел Aimpoint Comp-М4 | `Part` | `aimpoint_comp_m4_510.json` |
| 1004 | 511 | Оптический прицел Kahles CBX 8x56 | `Part` | `kahles_cbx_8x56_511.json` |
| 1005 | 512 | Сломанный Оптический прицел Kahles CBX 12x | `Part` | `kahles_cbx_12_512.json` |
| 1006 | 513 | Оптический прицел Leupold MARK 4 6x | `Part` | `leupold_mark_4_lrt_6_513.json` |
| 1007 | 514 | Оптический прицел Leupold MARK 4 4x | `Part` | `leupold_mark_4_lrt_old_514.json` |
| 1008 | 515 | Оптический прицел Leupold MARK 4 CQ/T 3х | `Part` | `leupold_mark_4_cqt_3_515.json` |
| 1009 | 519 | Оптический прицел ПО 4х34 | `Part` | `po_4x34_519.json` |
| 1010 | 520 | Оптический прицел ПО 6x36 | `Part` | `po_6x36_520.json` |
| 1011 | 522 | Оптический прицел ПОСП 8x42 | `Part` | `posp_8x42_522.json` |
| 1012 | 536 | Коллиматорный прицел 2-4х "ласточкин хвост" | `Part` | `assault_var_ussr_scope_536.json` |
| 1013 | 537 | Коллиматорный прицел 2-4х НАТО | `Part` | `assault_var_nato_537.json` |
| 1014 | 538 | Оптический прицел 4-6-8х "ласточкин хвост" | `Part` | `sniper_var_ussr_scope_538.json` |
| 1015 | 539 | Оптический прицел 4-6-8х НАТО | `Part` | `sniper_var_nato_539.json` |
| 1016 | 549 | Рукоять для переноски Colt | `Part` | `colt_carry_handle_549.json` |
| 1017 | 558 | Прицел ночного видения НСПУМ | `Part` | `scope_ussr_1pn58_558.json` |
| 1018 | 560 | Прицел ПГО-7В | `Part` | `pgo_7v_560.json` |
| 1019 | 592 | Оптический прицел Leupold MARK 4 6x | `Part` | `leupold_mark_4_lrt_592.json` |
| 1020 | 593 | Коллиматорный прицел Trijicon ACOG TA01 | `Part` | `trijicon_acog_ta01_593.json` |
| 1021 | 510041 | Оптический прицел 4-6-8х НАТО с ПНВ | `Part` | `sniper_nightvision_scope_510041.json` |
| 1022 | 510138 | Коллиматорный прицел Bushnell HOLO Sight Model #50-0021 | `Part` | `collimator_scope_bushnell_holo_sight_model_50_0021_510138.json` |

### Тактические модули — `modules/tactical`

CategoryID: `1059`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1023 | 516 | Тактический фонарь Surefire P6 | `Part` | `surefire_p6_old_516.json` |
| 1024 | 517 | Подствольный фонарь "НАТО М2" | `Part` | `flash2_nato_light_517.json` |
| 1025 | 518 | Сломанный лазерный целеуказатель | `Part` | `reddot_nato_light_518.json` |
| 1026 | 591 | Тактический фонарь Surefire P6 | `Part` | `surefire_p6_591.json` |
| 1027 | 510145 | Тактический фонарь Зенит-2ДС | `Part` | `tactical_light_zenith_510145.json` |

### Подствольные модули — `modules/underbarrel`

CategoryID: `1060`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1028 | 510067 | Подствольный гранатомёт M203A1 | `Part` | `m203a1_underbarrel_grenade_launcher_510067.json` |
| 1029 | 600100 | ГП-25 | `Part` | `gp_25_600100.json` |

### Упаковки и наборы — `packages`

CategoryID: `1061`. Предметов: **451**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1030 | 402009 | Ящик с магазинами СВД  7.62х54R | `Buff` | `box_with_magazine_svd_for_7_6254r_402009.json` |
| 1031 | 402015 | Черная сумка неизвестного наемника | `Buff` | `black_bag_of_an_unknown_mercenary_402015.json` |
| 1032 | 402016 | Зеленая сумка неизвестного наемника | `Buff` | `green_bag_of_the_unknown_mercenary_402016.json` |
| 1033 | 402017 | Набор экипировки десантника | `Buff` | `set_paratrooper_402017.json` |
| 1034 | 402018 | Потертый портфель | `Buff` | `old_shabby_briefcase_402018.json` |
| 1035 | 402019 | Ржавый ящик для инструментов | `Buff` | `old_rusty_box_402019.json` |
| 1036 | 402020 | Синий ящик для инструментов | `Buff` | `old_blue_box_402020.json` |
| 1037 | 402021 | Большой тяжёлый ящик | `Buff` | `big_heavy_box_402021.json` |
| 1038 | 402023 | Сумка с оружием FN | `Buff` | `bag_with_fn_guns_402023.json` |
| 1039 | 402027 | Сумка с логотипом Walther WA-2000 | `Buff` | `bag_with_wa_2000_402027.json` |
| 1040 | 402028 | Кейс  NATO: WA-2000 | `Buff` | `case_with_wa_2000_402028.json` |
| 1041 | 402029 | Пачка патронов 9х39 СП-5 | `Buff` | `pack_of_939_sp_5_rounds_402029.json` |
| 1042 | 402030 | Пачка патронов 9х39 СП-6 | `Buff` | `pack_of_939_sp_6_rounds_402030.json` |
| 1043 | 402031 | "Цинк" патронов 9х39 СП-5 | `Buff` | `metallic_case_of_939_sp_5_rounds_402031.json` |
| 1044 | 402032 | "Цинк" патронов 9х39 СП-6 | `Buff` | `metallic_case_of_939_sp_6_rounds_402032.json` |
| 1045 | 402033 | Ящик патронов 9х39 СП-5 | `Buff` | `box_of_9x39_sp_5_rounds_402033.json` |
| 1046 | 402034 | Ящик патронов 9х39 СП-6 | `Buff` | `box_of_9x39_sp_6_rounds_402034.json` |
| 1047 | 402035 | Пачка патронов 5.56х45 FMJ | `Buff` | `pack_of_5_56x45_223_remington_commercial_rounds_402035.json` |
| 1048 | 402036 | "Цинк" патронов 5.56х45 FMJ | `Buff` | `metallic_case_of_5_56x45_223_remington_commercial_rounds_402036.json` |
| 1049 | 402037 | Ящик патронов 5.56х45 FMJ | `Buff` | `box_of_5_56x45_223_remington_commercial_rounds_402037.json` |
| 1050 | 402038 | Пачка патронов 5.56х45 М995 | `Buff` | `pack_of_5_56x45_m995_armor_piercing_rounds_402038.json` |
| 1051 | 402039 | "Цинк" патронов 5.56х45 М995 | `Buff` | `metallic_case_of_5_56x45_m995_armor_piercing_rounds_402039.json` |
| 1052 | 402040 | Ящик патронов 5.56х45 М995 | `Buff` | `box_of_5_56x45_m995_rounds_402040.json` |
| 1053 | 402041 | Пачка патронов 7.62х39 БП | `Buff` | `pack_of_7_62x39_armor_piercing_rounds_402041.json` |
| 1054 | 402042 | "Цинк" патронов 7.62х39 БП | `Buff` | `metallic_case_of_7_62x39_armor_piercing_rounds_402042.json` |
| 1055 | 402043 | Ящик патронов 7.62х39 (Бронебой.) | `Buff` | `box_of_7_62x39_ap_rounds_402043.json` |
| 1056 | 402044 | Пачка патронов 7.62х39 НР | `Buff` | `pack_of_7_62x39_cartridge_hollow_point_rounds_402044.json` |
| 1057 | 402045 | "Цинк" патронов 7.62х39 НР | `Buff` | `metallic_case_of_7_62x39_cartridge_hollow_point_rounds_402045.json` |
| 1058 | 402046 | Ящик патронов 7.62х39 (Экспанс.) | `Buff` | `box_of_7_62x39_cartridge_hollow_point_rounds_402046.json` |
| 1059 | 402047 | Пачка патронов 7.62х51 М59 | `Buff` | `pack_of_7_62x51_ss71_rounds_402047.json` |
| 1060 | 402048 | "Цинк" патронов 7.62х51 М59 | `Buff` | `metallic_case_of_7_62x51_ss71_rounds_402048.json` |
| 1061 | 402049 | Ящик патронов 7.62х51 М59 | `Buff` | `box_of_7_62x51_ss71_rounds_402049.json` |
| 1062 | 402050 | Пачка патронов 7.62х51 М61 | `Buff` | `pack_of_7_62x51_m993_armor_piercing_rounds_402050.json` |
| 1063 | 402051 | "Цинк" патронов 7.62х51 М61 | `Buff` | `metallic_case_of_7_62x51_m993_armor_piercing_rounds_402051.json` |
| 1064 | 402052 | Ящик патронов 7.62х51 M61 | `Buff` | `box_of_7_62x51_m993_armor_piercing_rounds_402052.json` |
| 1065 | 402053 | Пачка патронов 7.62х51 М993 | `Buff` | `pack_of_7_62x51_m993_tungsen_armor_piercing_rounds_402053.json` |
| 1066 | 402054 | "Цинк" патронов 7.62х51 М993 | `Buff` | `metallic_case_of_7_62x51_m993_tungsen_armor_piercing_402054.json` |
| 1067 | 402055 | Ящик патронов 7.62х51 М933 | `Buff` | `box_of_7_62x51_993_402055.json` |
| 1068 | 402056 | Пачка патронов 7.62х51 FMJ | `Buff` | `pack_of_7_62x51_hollow_point_rounds_402056.json` |
| 1069 | 402057 | "Цинк" патронов 7.62х51 FMJ | `Buff` | `metallic_case_of_7_62x51_fmj_rounds_402057.json` |
| 1070 | 402058 | Ящик патронов 7.62х51 (Экспанс.) | `Buff` | `box_of_7_62x51_hollow_point_rounds_402058.json` |
| 1071 | 402160 | Армейский ящик: ВСС/АС"ВАЛ" | `Buff` | `army_crate_for_vss_val_402160.json` |
| 1072 | 402161 | Армейский ящик: ОЦ Гроза | `Buff` | `army_crate_for_groza_402161.json` |
| 1073 | 402162 | Сумка со штампом ВСС | `Buff` | `bag_with_vss_402162.json` |
| 1074 | 402163 | Сумка со штампом ОЦ- ГРОЗА | `Buff` | `bag_with_groza_402163.json` |
| 1075 | 402164 | Сумка с логотипом COLT | `Buff` | `bag_with_colt_guns_402164.json` |
| 1076 | 402165 | Сумка с оружием SIG SAUER | `Buff` | `bag_with_sig_sauer_guns_402165.json` |
| 1077 | 402167 | Сумка с логотипом FAMAS | `Buff` | `bag_with_famas_guns_402167.json` |
| 1078 | 402168 | Старая армейская сумка под АКМ | `Buff` | `bag_with_akm_402168.json` |
| 1079 | 402169 | Армейская сумка: АК-74 | `Buff` | `bag_with_ak74_402169.json` |
| 1080 | 402170 | Сумка АК сотой серии под патрон 5.45 | `Buff` | `bag_with_ak100_5_45_402170.json` |
| 1081 | 402171 | Сумка АК сотой серии под патрон 7.62 | `Buff` | `bag_with_ak100_7_62_402171.json` |
| 1082 | 402172 | Ящик под РПГ-7 | `Buff` | `bag_with_rpg_7_402172.json` |
| 1083 | 402173 | Ящик с экипировкой ВДВ | `Buff` | `box_with_airborne_forces_equipment_402173.json` |
| 1084 | 402174 | Ящик с бронежилетами | `Buff` | `box_with_bulletproof_jackets_402174.json` |
| 1085 | 402175 | Ящик с рюкзаками | `Buff` | `box_with_backpacks_402175.json` |
| 1086 | 402176 | Набор для особо ценных представителей прессы | `Buff` | `set_for_journalists_and_lovely_streamers_402176.json` |
| 1087 | 402177 | Набор одежды горожанина | `Buff` | `citizen_set_402177.json` |
| 1088 | 402178 | Комплект WA2000 | `Buff` | `set_wa2000_402178.json` |
| 1089 | 402179 | Комплект FN FNC | `Buff` | `set_fn_fnc_402179.json` |
| 1090 | 402180 | Сумка АК сотой серии под патрон 7.62 (награда) | `Buff` | `bag_with_ak100_7_62_reward_402180.json` |
| 1091 | 402181 | Сумка АК сотой серии под патрон 5.45 (награда) | `Buff` | `bag_with_ak100_5_45_reward_402181.json` |
| 1092 | 402182 | Сумка с логотипом COLT (награда) | `Buff` | `bag_with_colt_guns_reward_402182.json` |
| 1093 | 402183 | Сумка с логотипом Walther WA-2000 (награда) | `Buff` | `bag_with_wa_2000_reward_402183.json` |
| 1094 | 402184 | Сумка с FN M249 (награда) | `Buff` | `bag_with_fn_m249_reward_402184.json` |
| 1095 | 402185 | Сумка с оружием FN (награда) | `Buff` | `bag_with_fn_guns_reward_402185.json` |
| 1096 | 402186 | Армейский ящик АК 100-ой серии под патрон 5.45х39 (награда) | `Buff` | `army_crate_for_ak_series_100_for_5_45x39_reward_402186.json` |
| 1097 | 402187 | Армейский ящик АК 100-ой серии под патрон 7.62х39 (награда) | `Buff` | `army_crate_for_ak_series_100_for_7_62x39_reward_402187.json` |
| 1098 | 402188 | Кейс с WA-2000 (награда) | `Buff` | `case_with_wa_2000_reward_402188.json` |
| 1099 | 402189 | Кейс с FN M249 (награда) | `Buff` | `case_with_fn_m249_reward_402189.json` |
| 1100 | 402190 | Комплект COLT M16A4 | `Buff` | `set_colt_m16a4_402190.json` |
| 1101 | 402191 | Нижняя часть кусков артефакта "Метеор" | `Buff` | `the_down_part_of_the_pieces_of_the_artifact_meteor_402191.json` |
| 1102 | 402192 | Верхняя часть кусков артефакта "Метеор" | `Buff` | `the_upper_part_of_the_pieces_of_the_artifact_meteor_402192.json` |
| 1103 | 402193 | Правая часть кусков артефакта "Метеор" | `Buff` | `the_right_part_of_the_pieces_of_the_artifact_meteor_402193.json` |
| 1104 | 402194 | Левая часть кусков артефакта "Метеор" | `Buff` | `the_left_part_of_the_pieces_of_the_artifact_meteor_402194.json` |
| 1105 | 402195 | Кусок #11 оболочки артефакта "Метеор" | `Buff` | `piece_11_of_the_meteor_artifact_shell_402195.json` |
| 1106 | 402196 | Кусок #10 оболочки артефакта "Метеор" | `Buff` | `piece_10_of_the_meteor_artifact_shell_402196.json` |
| 1107 | 402197 | Кусок #9 оболочки артефакта "Метеор" | `Buff` | `piece_9_of_the_meteor_artifact_shell_402197.json` |
| 1108 | 402198 | Кусок #8 оболочки артефакта "Метеор" | `Buff` | `piece_8_of_the_meteor_artifact_shell_402198.json` |
| 1109 | 402199 | Кусок #7 оболочки артефакта "Метеор" | `Buff` | `piece_7_of_the_meteor_artifact_shell_402199.json` |
| 1110 | 402200 | Кусок #6 оболочки артефакта "Метеор" | `Buff` | `piece_6_of_the_meteor_artifact_shell_402200.json` |
| 1111 | 402201 | Кусок #5 оболочки артефакта "Метеор" | `Buff` | `piece_5_of_the_meteor_artifact_shell_402201.json` |
| 1112 | 402202 | Кусок #4 оболочки артефакта "Метеор" | `Buff` | `piece_4_of_the_meteor_artifact_shell_402202.json` |
| 1113 | 402203 | Кусок #3 оболочки артефакта "Метеор" | `Buff` | `piece_3_of_the_meteor_artifact_shell_402203.json` |
| 1114 | 402204 | Кусок #2 оболочки артефакта "Метеор" | `Buff` | `piece_2_of_the_meteor_artifact_shell_402204.json` |
| 1115 | 402205 | Кусок #1 оболочки артефакта "Метеор" | `Buff` | `piece_1_of_the_meteor_artifact_shell_402205.json` |
| 1116 | 402206 | Раскаленный кусок #4 внутреннего радиуса артефакта "Метеор" | `Buff` | `the_hot_piece_4_of_the_inner_radius_of_the_artifact_meteor_402206.json` |
| 1117 | 402207 | Раскаленный кусок #3 внутреннего радиуса артефакта "Метеор" | `Buff` | `the_hot_piece_3_of_the_inner_radius_of_the_artifact_meteor_402207.json` |
| 1118 | 402208 | Раскаленный кусок #2 внутреннего радиуса артефакта "Метеор" | `Buff` | `the_hot_piece_2_of_the_inner_radius_of_the_artifact_meteor_402208.json` |
| 1119 | 402209 | Раскаленный кусок #1 внутреннего радиуса артефакта "Метеор" | `Buff` | `the_hot_piece_1_of_the_inner_radius_of_the_artifact_meteor_402209.json` |
| 1120 | 402210 | Нестабильное ядро артефакта "Метеор" | `Buff` | `unstable_artifact_core_meteor_402210.json` |
| 1121 | 402211 | Артефакт "Стабилизатор ε" | `Buff` | `artifact_stabilizer_402211.json` |
| 1122 | 402212 | Артефакт "Стабилизатор δ" | `Buff` | `artifact_stabilizer_402212.json` |
| 1123 | 402213 | Артефакт "Стабилизатор γ" | `Buff` | `artifact_stabilizer_402213.json` |
| 1124 | 402214 | Артефакт "Стабилизатор β" | `Buff` | `artifact_stabilizer_402214.json` |
| 1125 | 402215 | Артефакт "Стабилизатор α" | `Buff` | `artifact_stabilizer_402215.json` |
| 1126 | 402216 | Артефакт "Антиграв ε" | `Buff` | `artifact_antigrav_402216.json` |
| 1127 | 402217 | Артефакт "Антиграв δ" | `Buff` | `artifact_antigrav_402217.json` |
| 1128 | 402218 | Артефакт "Антиграв γ" | `Buff` | `artifact_antigrav_402218.json` |
| 1129 | 402219 | Артефакт "Антиграв β" | `Buff` | `artifact_antigrav_402219.json` |
| 1130 | 402220 | Артефакт "Антиграв α" | `Buff` | `artifact_antigrav_402220.json` |
| 1131 | 402221 | Артефакт "Резина ε" | `Buff` | `artifact_rubber_402221.json` |
| 1132 | 402222 | Артефакт "Резина δ" | `Buff` | `artifact_rubber_402222.json` |
| 1133 | 402223 | Артефакт "Резина γ" | `Buff` | `artifact_rubber_402223.json` |
| 1134 | 402224 | Артефакт "Резина β" | `Buff` | `artifact_rubber_402224.json` |
| 1135 | 402225 | Артефакт "Резина α" | `Buff` | `artifact_rubber_402225.json` |
| 1136 | 402226 | Артефакт "Щит ε" | `Buff` | `artifact_shield_402226.json` |
| 1137 | 402227 | Артефакт "Щит δ" | `Buff` | `artifact_shield_402227.json` |
| 1138 | 402228 | Артефакт "Щит γ" | `Buff` | `artifact_shield_402228.json` |
| 1139 | 402229 | Артефакт "Щит β" | `Buff` | `artifact_shield_402229.json` |
| 1140 | 402230 | Артефакт "Щит α" | `Buff` | `artifact_shield_402230.json` |
| 1141 | 402231 | Артефакт "Подушка ε" | `Buff` | `artifact_pillow_402231.json` |
| 1142 | 402232 | Артефакт "Подушка δ" | `Buff` | `artifact_pillow_402232.json` |
| 1143 | 402233 | Артефакт "Подушка γ" | `Buff` | `artifact_pillow_402233.json` |
| 1144 | 402234 | Артефакт "Подушка β" | `Buff` | `artifact_pillow_402234.json` |
| 1145 | 402235 | Артефакт "Подушка α" | `Buff` | `artifact_pillow_402235.json` |
| 1146 | 402236 | Артефакт "Экран ε" | `Buff` | `artifact_screen_402236.json` |
| 1147 | 402237 | Артефакт "Экран δ" | `Buff` | `artifact_screen_402237.json` |
| 1148 | 402238 | Артефакт "Экран γ" | `Buff` | `artifact_screen_402238.json` |
| 1149 | 402239 | Артефакт "Экран β" | `Buff` | `artifact_screen_402239.json` |
| 1150 | 402240 | Артефакт "Экран α" | `Buff` | `artifact_screen_402240.json` |
| 1151 | 402241 | Артефакт "Метеор" | `Buff` | `artifact_meteor_402241.json` |
| 1152 | 402242 | Артефакт "Грелка" | `Buff` | `artifact_heater_402242.json` |
| 1153 | 402243 | Артефакт "Проводник" | `Buff` | `artifact_conductor_402243.json` |
| 1154 | 402244 | Артефакт "Марево" | `Buff` | `artifact_mirage_402244.json` |
| 1155 | 402245 | Артефакт "Везувий" | `Buff` | `artifact_vezuvius_402245.json` |
| 1156 | 402246 | Огромный новогодний мешок | `Buff` | `huge_new_year_s_bag_402246.json` |
| 1157 | 402247 | Пачка патронов патронов 5.45х39 БС | `Buff` | `ammo_5_45x39_bs_tungsten_armor_piercing_402247.json` |
| 1158 | 402248 | "Цинк" патронов 5.45х39 БС | `Buff` | `ammo_5_45x39_bs_tungsten_armor_piercing_402248.json` |
| 1159 | 402249 | Ящик патронов 5.45х39 БС | `Buff` | `box_of_5_45x39_bs_402249.json` |
| 1160 | 402250 | Набор одежды снайпера | `Buff` | `a_set_of_clothing_for_sniper_402250.json` |
| 1161 | 402251 | Ящик экипировки Снайпера | `Buff` | `box_with_sniper_s_equipment_402251.json` |
| 1162 | 402252 | НОВОГОДНИЙ ЯЩИК с магазинами АК под 7.62х39 | `Buff` | `new_year_box_with_magazine_ak_for_7_6239_402252.json` |
| 1163 | 402379 | Корзина лесника | `Buff` | `forester_s_basket_402379.json` |
| 1164 | 402380 | Контейнер с органами | `Buff` | `container_with_organs_402380.json` |
| 1165 | 402381 | Сумка ботаника | `Buff` | `botanist_s_bag_402381.json` |
| 1166 | 402382 | Скрутка с ножами | `Buff` | `knives_roll_up_bag_402382.json` |
| 1167 | 402385 | Ящик заводских деталей | `Buff` | `crate_with_factory_parts_402385.json` |
| 1168 | 402386 | Ящик списанных деталей | `Buff` | `crate_with_decommissioned_parts_402386.json` |
| 1169 | 402387 | Ящик кустарных деталей | `Buff` | `crate_with_handicraft_parts_402387.json` |
| 1170 | 402390 | Набор поддержки | `Buff` | `sorry_box_402390.json` |
| 1171 | 402392 | Награда за задание | `Buff` | `quest_reward_402392.json` |
| 1172 | 402393 | Награда за задание | `Buff` | `quest_reward_402393.json` |
| 1173 | 402395 | Награда за задание | `Buff` | `quest_reward_402395.json` |
| 1174 | 402396 | Награда за задание | `Buff` | `quest_reward_402396.json` |
| 1175 | 402398 | Выстрел М406 (10шт.) | `Buff` | `underbarrel_m406_5_pcs_402398.json` |
| 1176 | 402399 | Выстрел М397 (10шт.) | `Buff` | `underbarrel_m397_5_pcs_402399.json` |
| 1177 | 402402 | Маленький новогодний мешок | `Buff` | `small_new_year_s_bag_402402.json` |
| 1178 | 402403 | Маленький новогодний мешок | `Buff` | `small_new_year_s_bag_402403.json` |
| 1179 | 402404 | Маленький новогодний мешок | `Buff` | `small_new_year_s_bag_402404.json` |
| 1180 | 402405 | Маленький новогодний мешок | `Buff` | `small_new_year_s_bag_402405.json` |
| 1181 | 402406 | Маленький новогодний мешок | `Buff` | `small_new_year_s_bag_402406.json` |
| 1182 | 402407 | Ящик патронов 7.62х25 TT | `Buff` | `box_of_7_62x25_tt_rounds_402407.json` |
| 1183 | 402408 | Ящик патронов 7.62х25 FMJ | `Buff` | `box_of_7_6225_fmj_rounds_402408.json` |
| 1184 | 402409 | Ящик патронов 9х19 luger | `Buff` | `box_of_919_luger_rounds_402409.json` |
| 1185 | 402410 | Ящик патронов 9x19 ПБП | `Buff` | `box_of_9x19_ap_rounds_402410.json` |
| 1186 | 402411 | Ящик патронов 9х19 FMJ | `Buff` | `box_of_919_fmj_rounds_402411.json` |
| 1187 | 402412 | Ящик патронов 9х18 ПМ | `Buff` | `box_of_9x18_pm_rounds_402412.json` |
| 1188 | 402413 | Ящик патронов 9х18 ПСВ | `Buff` | `box_of_9x18_psv_rounds_402413.json` |
| 1189 | 402414 | Ящик патронов 9х18 ПБМ | `Buff` | `box_of_9x18_pbm_rounds_402414.json` |
| 1190 | 402415 | Забытый армейский ящик | `Buff` | `forgotten_army_box_402415.json` |
| 1191 | 402416 | Ящик под пистолет-пулеметы | `Buff` | `box_for_submachine_guns_402416.json` |
| 1192 | 402417 | Большая поставка припасов (награда) | `Buff` | `large_supplies_delivery_reward_402417.json` |
| 1193 | 402418 | Средняя поставка припасов (награда) | `Buff` | `average_supplies_delivery_reward_402418.json` |
| 1194 | 402419 | Поставка припасов (награда) | `Buff` | `supplies_delivery_reward_402419.json` |
| 1195 | 402420 | Поставка медикаментов (награда) | `Buff` | `supply_of_medicines_reward_402420.json` |
| 1196 | 402421 | Поставка артефактов (награда) | `Buff` | `supply_of_artifacts_reward_402421.json` |
| 1197 | 402422 | Поставка деталей (награда) | `Buff` | `supply_of_parts_reward_402422.json` |
| 1198 | 402423 | Бонусная поставка (награда) | `Buff` | `bonus_supply_reward_402423.json` |
| 1199 | 402424 | Награда за задание | `Buff` | `quest_reward_402424.json` |
| 1200 | 402425 | Комплект SIG SG552 | `Buff` | `set_sig_sg552_402425.json` |
| 1201 | 402426 | Комплект СР3М | `Buff` | `set_sr3m_402426.json` |
| 1202 | 402427 | Комплект СР3 "Вихрь" | `Buff` | `set_sr3_vihr_402427.json` |
| 1203 | 402428 | Загадочный мешок | `Buff` | `mysterious_bag_402428.json` |
| 1204 | 402429 | Приветственный набор | `Buff` | `welcome_package_402429.json` |
| 1205 | 402430 | Ящик с АК103 | `Buff` | `box_with_weapon_ak103_402430.json` |
| 1206 | 402431 | Ящик с АК104 | `Buff` | `box_with_weapon_ak104_402431.json` |
| 1207 | 402432 | Ящик с АК105 | `Buff` | `box_with_weapon_ak105_402432.json` |
| 1208 | 402433 | Ящик с АК107 | `Buff` | `box_with_weapon_ak107_402433.json` |
| 1209 | 402434 | Ящик с АК109 | `Buff` | `box_with_weapon_ak109_402434.json` |
| 1210 | 402435 | Ящик с АК74 | `Buff` | `box_with_weapon_ak74_402435.json` |
| 1211 | 402436 | Ящик с АК74М | `Buff` | `box_with_weapon_ak74m_402436.json` |
| 1212 | 402437 | Ящик с АКМ | `Buff` | `box_with_weapon_akm_402437.json` |
| 1213 | 402438 | Ящик с АКМС | `Buff` | `box_with_weapon_akms_402438.json` |
| 1214 | 402439 | Ящик с АКС74У | `Buff` | `box_with_weapon_aks74u_402439.json` |
| 1215 | 402440 | Ящик с АКС74 | `Buff` | `box_with_weapon_aks74_402440.json` |
| 1216 | 402441 | Ящик с Винтовкой Мосина | `Buff` | `box_with_weapon_mosin_402441.json` |
| 1217 | 402442 | Ящик с ремонтным набором для одежды | `Buff` | `box_with_repair_kit_for_clothes_402442.json` |
| 1218 | 402443 | Ящик с ремонтным набором для оружия | `Buff` | `box_with_repair_kit_for_weapon_402443.json` |
| 1219 | 402444 | Ящик с Сайгой 12К | `Buff` | `box_with_saiga12k_402444.json` |
| 1220 | 402445 | Ящик с СКС | `Buff` | `box_with_sks_402445.json` |
| 1221 | 402446 | Ящик с СВД | `Buff` | `box_with_svd_402446.json` |
| 1222 | 402447 | Ящик с VZ65 | `Buff` | `box_with_weapon_vz65_402447.json` |
| 1223 | 402448 | Ящик с VZ65 | `Buff` | `box_with_weapon_vz65_402448.json` |
| 1224 | 402449 | Ящик с UZI | `Buff` | `box_with_weapon_uzi_402449.json` |
| 1225 | 402450 | Ящик с UZI | `Buff` | `box_with_weapon_uzi_402450.json` |
| 1226 | 402451 | Ящик с Spectre M4 | `Buff` | `box_with_weapon_spectre_m4_402451.json` |
| 1227 | 402452 | Ящик с SIG 552 | `Buff` | `box_with_weapon_sig_552_402452.json` |
| 1228 | 402453 | Ящик с SIG 550 | `Buff` | `box_with_weapon_sig_550_402453.json` |
| 1229 | 402454 | Ящик с ППШ 41 | `Buff` | `box_with_weapon_ppsh_41_402454.json` |
| 1230 | 402455 | Ящик с ППШ 41 | `Buff` | `box_with_weapon_ppsh_41_402455.json` |
| 1231 | 402456 | Ящик с MP5 SD | `Buff` | `box_with_weapon_mp5_sd_402456.json` |
| 1232 | 402457 | Ящик с MP5 A2 | `Buff` | `box_with_weapon_mp5_a2_402457.json` |
| 1233 | 402458 | Ящик с M4A1 | `Buff` | `box_with_weapon_m4a1_402458.json` |
| 1234 | 402459 | Ящик с M16A4 | `Buff` | `box_with_weapon_m16a4_402459.json` |
| 1235 | 402460 | Ящик с M16A3 | `Buff` | `box_with_weapon_m16a3_402460.json` |
| 1236 | 402461 | Ящик с M16A2 | `Buff` | `box_with_weapon_m16a2_402461.json` |
| 1237 | 402462 | Ящик с M16A1 | `Buff` | `box_with_weapon_m16a1_402462.json` |
| 1238 | 402463 | Ящик с FAMAS G2 | `Buff` | `box_with_weapon_famas_g2_402463.json` |
| 1239 | 402464 | Ящик с FAMAS F1 | `Buff` | `box_with_weapon_famas_f1_402464.json` |
| 1240 | 402465 | Ящик с FN FNC | `Buff` | `box_with_weapon_fn_fnc_402465.json` |
| 1241 | 402466 | Ящик с FN FAL 50.00 | `Buff` | `box_with_weapon_fn_fal_50_00_402466.json` |
| 1242 | 402467 | Ящик с Антигравами из сломанного контейнера | `Buff` | `box_with_antigrav_402467.json` |
| 1243 | 402468 | Ящик с Щитами из сломанного контейнера | `Buff` | `box_with_shield_402468.json` |
| 1244 | 402469 | Ящик с Резиной из сломанного контейнера | `Buff` | `box_with_ruber_402469.json` |
| 1245 | 402470 | Ящик с Подушками из сломанного контейнера | `Buff` | `box_with_pillow_402470.json` |
| 1246 | 402471 | Ящик с Экранами из сломанного контейнера | `Buff` | `box_with_screen_402471.json` |
| 1247 | 402472 | Ящик со Стабилизаторами из сломанного контейнера | `Buff` | `box_with_stabil_402472.json` |
| 1248 | 402473 | Ящик с Антигравами | `Buff` | `box_with_antigrav_402473.json` |
| 1249 | 402474 | Ящик со Стабилизаторами | `Buff` | `box_with_stabil_402474.json` |
| 1250 | 402475 | Ящик с Щитами | `Buff` | `box_with_shield_402475.json` |
| 1251 | 402476 | Ящик с Резинами | `Buff` | `box_with_ruber_402476.json` |
| 1252 | 402477 | Ящик с Подушками | `Buff` | `box_with_pillow_402477.json` |
| 1253 | 402478 | Ящик с Экранами | `Buff` | `box_with_screen_402478.json` |
| 1254 | 402479 | Поставка боеприпасов (награда) | `Buff` | `supply_of_ammunition_reward_402479.json` |
| 1255 | 402480 | Item 402480 | `Buff` | `item_402480_402480.json` |
| 1256 | 402481 | Item 402481 | `Buff` | `item_402481_402481.json` |
| 1257 | 402482 | Маленькая поставка припасов (награда) | `Buff` | `small_supplies_delivery_reward_402482.json` |
| 1258 | 402483 | Поставка припасов (награда) | `Buff` | `supplies_delivery_reward_402483.json` |
| 1259 | 402484 | Средняя поставка припасов (награда) | `Buff` | `average_supplies_delivery_reward_402484.json` |
| 1260 | 402485 | Улучшенная поставка припасов (награда) | `Buff` | `improved_supplies_delivery_reward_402485.json` |
| 1261 | 402486 | Большая поставка припасов (награда) | `Buff` | `large_supplies_delivery_reward_402486.json` |
| 1262 | 402487 | Вещи пропавшего сталкера | `Buff` | `belongings_of_a_missing_stalker_402487.json` |
| 1263 | 402488 | Мешок с ремонтным набором для ТТ | `Buff` | `bag_with_a_tt_repair_kit_402488.json` |
| 1264 | 402490 | Транспортировочный контейнер Павлова | `Buff` | `pavlov_transport_container_402490.json` |
| 1265 | 402491 | Переносной контейнер с КИХ-5 | `Buff` | `portable_container_with_kih_5_402491.json` |
| 1266 | 402492 | Набор КИХ-5 | `Buff` | `kih_5_kit_402492.json` |
| 1267 | 402501 | Загадочный мешок | `Buff` | `mysterious_bag_402501.json` |
| 1268 | 402503 | Награда за Логово Паукана | `Buff` | `reward_for_the_lair_of_paukhan_402503.json` |
| 1269 | 402504 | Награда за Улей | `Buff` | `reward_for_the_hive_402504.json` |
| 1270 | 402505 | Награда за Забытые льды | `Buff` | `reward_for_the_forgotten_ice_402505.json` |
| 1271 | 402506 | Награда за Колодное | `Buff` | `reward_for_the_kolodnoe_402506.json` |
| 1272 | 402512 | Награда за задание | `Buff` | `quest_reward_402512.json` |
| 1273 | 402513 | Награда за задание | `Buff` | `quest_reward_402513.json` |
| 1274 | 402523 | Клетчатая сумка | `Buff` | `heckered_bag_402523.json` |
| 1275 | 402524 | Рюкзак мертвого сталкера | `Buff` | `dead_stalker_s_backpack_402524.json` |
| 1276 | 402533 | Контейнер для транспортировки Льдышек | `Buff` | `ice_container_402533.json` |
| 1277 | 410021 | Награда за задание | `Buff` | `old_quest_reward_1_410021.json` |
| 1278 | 410022 | Награда за задание | `Buff` | `old_quest_reward_2_410022.json` |
| 1279 | 410023 | Награда за задание | `Buff` | `old_quest_reward_7437_410023.json` |
| 1280 | 410024 | Награда за задание | `Buff` | `old_q769reward_410024.json` |
| 1281 | 410025 | Награда за задание | `Buff` | `old_q777reward_410025.json` |
| 1282 | 410026 | Новогодний подарок | `Buff` | `old_ny_2014_2015_410026.json` |
| 1283 | 410116 | Мешок с результатами работы Карла | `Buff` | `q1723reward_410116.json` |
| 1284 | 410339 | Рюкзак пропавшего сталкера | `Buff` | `black_box_410339.json` |
| 1285 | 410340 | Рюкзак пропавшего сталкера с Тунгуски | `Buff` | `black_box_2_410340.json` |
| 1286 | 410349 | Рюкзак лесника | `Buff` | `black_box_3_410349.json` |
| 1287 | 410350 | Рюкзак черного сталкера | `Buff` | `black_box_4_410350.json` |
| 1288 | 410351 | Рюкзак пропавшего офицера | `Buff` | `black_box_5_410351.json` |
| 1289 | 410352 | Заколоченный ящик с военного склада | `Buff` | `black_ammobox1_410352.json` |
| 1290 | 410354 | Мешок с вещами | `Buff` | `black_armor_01_2017_410354.json` |
| 1291 | 410355 | Рюкзак наёмника | `Buff` | `black_box_9_410355.json` |
| 1292 | 410356 | Сломанная военная радиостанция | `Buff` | `black_electronics_1_01_2017_410356.json` |
| 1293 | 410357 | Упаковка АК105 с чертежом | `Buff` | `ak105_pack_410357.json` |
| 1294 | 410358 | Упаковка M4A1 с чертежом | `Buff` | `m4a1_pack_410358.json` |
| 1295 | 410359 | Ящик винтовочный с военного склада | `Buff` | `black_weapon_rifle_size_01_2017_410359.json` |
| 1296 | 410364 | Сумка противогазная | `Buff` | `black_eas_mask_11_2018_410364.json` |
| 1297 | 410365 | Свёрток | `Buff` | `black_weapon_small_size_01_2017_410365.json` |
| 1298 | 410366 | Военный медицинский контейнер | `Buff` | `black_medicine_01_2017_410366.json` |
| 1299 | 410367 | Мешок охотника | `Buff` | `black_loot_01_2017_410367.json` |
| 1300 | 410368 | Неисправный контейнер артефактов | `Buff` | `black_art_container_06_2017_410368.json` |
| 1301 | 410369 | Котелок Гурмана | `Buff` | `black_buffs_02_2018_410369.json` |
| 1302 | 410370 | Свёрток на 25 патрон 12х70 картечь 00 | `Buff` | `buckshot_small_12x70_410370.json` |
| 1303 | 410371 | Ящик на 100 патрон 12х70 картечь 00 | `Buff` | `buckshot_average_12x70_410371.json` |
| 1304 | 410372 | Ящик на 250 патрон 12х70 картечь 00 | `Buff` | `buckshot_big_12x70_410372.json` |
| 1305 | 410373 | Свёрток на 25 патрон 12х70 пуля | `Buff` | `bullet_small_12x70_410373.json` |
| 1306 | 410374 | Ящик на 100 патрон 12х70 пуля | `Buff` | `bullet_average_12x70_410374.json` |
| 1307 | 410375 | Ящик на 250 патрон 12х70 пуля | `Buff` | `bullet_big_12x70_410375.json` |
| 1308 | 410376 | Свёрток на 25 патрон 12х76 картечь 00 | `Buff` | `buckshot_small_12x76_410376.json` |
| 1309 | 410377 | Ящик на 100 патрон 12х76 картечь 00 | `Buff` | `buckshot_average_12x76_410377.json` |
| 1310 | 410378 | Ящик на 250 патрон 12х76 картечь 00 | `Buff` | `buckshot_big_12x76_410378.json` |
| 1311 | 410379 | Свёрток на 25 патрон 12х76 пуля | `Buff` | `bullet_small_12x76_410379.json` |
| 1312 | 410380 | Ящик на 100 патрон 12х76 пуля | `Buff` | `bullet_average_12x76_410380.json` |
| 1313 | 410381 | Ящик на 250 патрон 12х76 пуля | `Buff` | `bullet_big_12x76_410381.json` |
| 1314 | 410382 | Набор выживания | `Buff` | `new_stalker_set_410382.json` |
| 1315 | 410383 | Ящик для хранения ОЗК | `Buff` | `box_ozk_410383.json` |
| 1316 | 410384 | Подарочный ящик для участников СРД | `Buff` | `black_present_eas_410384.json` |
| 1317 | 410385 | Футляр с очками | `Buff` | `black_glass_04_2019_410385.json` |
| 1318 | 410386 | Малый набор | `Buff` | `set_start1_06_2019_410386.json` |
| 1319 | 410387 | Средний набор | `Buff` | `set_mid1_06_2019_410387.json` |
| 1320 | 410388 | Большой набор | `Buff` | `set_high1_06_2019_410388.json` |
| 1321 | 410390 | Пачка патронов 7.62х39 ПС | `Buff` | `small_20_762x39_410390.json` |
| 1322 | 410391 | "Цинк" патронов 7.62х39 ПС | `Buff` | `average_700_762x39_410391.json` |
| 1323 | 410392 | Ящик патронов 7.62х39 | `Buff` | `big_1400_762x39_410392.json` |
| 1324 | 410393 | Пачка патронов 5.45х39 ПС | `Buff` | `small_20_545x39_410393.json` |
| 1325 | 410394 | "Цинк" патронов 5.45х39 ПС | `Buff` | `average_700_545x39_410394.json` |
| 1326 | 410395 | Ящик патронов 5.45х39 ПС | `Buff` | `big_1400_545x39_410395.json` |
| 1327 | 410396 | Пачка патронов 5.56х45 M855 | `Buff` | `small_20_556x45_410396.json` |
| 1328 | 410397 | "Цинк" патронов 5.56х45 М855 | `Buff` | `average_700_556x45_410397.json` |
| 1329 | 410398 | Ящик патронов 5.56х45 М855 | `Buff` | `big_1400_556x45_410398.json` |
| 1330 | 410400 | Пистолетный ящик | `Buff` | `black_pistol_04_2019_410400.json` |
| 1331 | 410401 | Ружейный кейс | `Buff` | `black_smoothbore_07_2018_410401.json` |
| 1332 | 410402 | Кейс для пистолет-пулемётов | `Buff` | `black_submachinegun_09_2018_410402.json` |
| 1333 | 410403 | Золотой кейс для пистолет-пулемётов | `Buff` | `black_submachinegun_08_2018_gold_410403.json` |
| 1334 | 410404 | Золотой ружейный кейс | `Buff` | `black_smoothbore_07_2018_gold_410404.json` |
| 1335 | 410405 | Армейский ящик: АК серии образца 1974 | `Buff` | `black_ak74_09_2018_410405.json` |
| 1336 | 410406 | Армейский ящик: АК 100 под 7.62х39 | `Buff` | `black_ak_762x39_10_2018_410406.json` |
| 1337 | 410407 | Армейский ящик: АК 100 под 5.45х39 | `Buff` | `black_ak_545x39_10_2018_410407.json` |
| 1338 | 410408 | Армейский ящик: АКМ, АКМС, СКС | `Buff` | `black_akm_10_2018_410408.json` |
| 1339 | 410409 | Сумка-чехол для винтовки | `Buff` | `black_sniper_10_2018_410409.json` |
| 1340 | 410410 | Сломанный контейнер | `Buff` | `black_small_container_bad_10_2018_410410.json` |
| 1341 | 410411 | Большой сломанный контейнер | `Buff` | `black_big_container_bad_10_2018_410411.json` |
| 1342 | 410412 | Сломанный контейнер увеличенной емкости | `Buff` | `black_gold_container_bad_10_2018_410412.json` |
| 1343 | 410413 | Контейнер с артефактами | `Buff` | `black_small_container_perfect_10_2018_410413.json` |
| 1344 | 410414 | Большой контейнер с артефактами | `Buff` | `black_big_container_perfect_10_2018_410414.json` |
| 1345 | 410415 | Увелич. контейнер с артефактами | `Buff` | `black_gold_container_perfect_10_2018_410415.json` |
| 1346 | 410416 | Кейс NATO: FN | `Buff` | `fn_nato_01_2019_410416.json` |
| 1347 | 410417 | Кейс NATO: Colt's Manufacturing Company | `Buff` | `m16m4_nato_01_2019_410417.json` |
| 1348 | 410418 | Кейс NATO: GIAT Industries. | `Buff` | `famas_nato_01_2019_410418.json` |
| 1349 | 410419 | Кейс NATO: SIG SAUER | `Buff` | `sig_nato_01_2019_410419.json` |
| 1350 | 410420 | Комплект ВСС "Винторез" | `Buff` | `vss_weapon_box_410420.json` |
| 1351 | 410421 | Комплект АС "Вал" | `Buff` | `val_weapon_box_410421.json` |
| 1352 | 410422 | Комплект СВД | `Buff` | `svd_weapon_box_410422.json` |
| 1353 | 410423 | Комплект АК109 | `Buff` | `ak109_weapon_box_410423.json` |
| 1354 | 410424 | Комплект АК107 | `Buff` | `ak107_weapon_box_410424.json` |
| 1355 | 410425 | Комплект SIG SG550 | `Buff` | `sig550_weapon_box_410425.json` |
| 1356 | 410426 | Комплект Steyr AUG A2 | `Buff` | `aug_a2_weapon_box_410426.json` |
| 1357 | 410427 | Комплект IMI Desert Eagle .50 | `Buff` | `desert_weapon_box_410427.json` |
| 1358 | 410428 | Комплект Glock 18 Gen 2 | `Buff` | `glock18_weapon_box_410428.json` |
| 1359 | 410430 | Кейс  NATO: USAS12 | `Buff` | `usas12_nato_05_2019_410430.json` |
| 1360 | 410431 | Кейс  NATO: Benelli M4 | `Buff` | `benellim4_nato_05_2019_410431.json` |
| 1361 | 410432 | Кейс  NATO: SPAS12 | `Buff` | `spas12_nato_05_2019_410432.json` |
| 1362 | 410433 | Кейс  NATO: Mossberg 500A Cruiser | `Buff` | `mossberg500_nato_05_2019_410433.json` |
| 1363 | 410434 | Армейский кейс: Сайга 12К | `Buff` | `saiga12k_05_2019_410434.json` |
| 1364 | 410435 | Кейс  NATO: FN M249 | `Buff` | `fn_m249_06_2019_410435.json` |
| 1365 | 410436 | Сумка с FN M249 | `Buff` | `fn_m249_2_06_2019_410436.json` |
| 1366 | 410437 | Чехол с USAS12 | `Buff` | `usas12_nato_2_06_2019_410437.json` |
| 1367 | 410438 | Чехол с Benelli M4 | `Buff` | `benellim4_nato_2_06_2019_410438.json` |
| 1368 | 410439 | Чехол с SPAS12 | `Buff` | `spas12_nato_2_06_2019_410439.json` |
| 1369 | 410440 | Чехол с Mossberg 500A Cruiser | `Buff` | `mossberg500_nato_2_06_2019_410440.json` |
| 1370 | 410441 | Чехол с Сайгой 12К | `Buff` | `saiga12k_2_06_2019_410441.json` |
| 1371 | 410500 | Ящик со шлемом СШ-68 | `Buff` | `helmet_sh68_05_2019_410500.json` |
| 1372 | 410501 | Ящик со шлемом К6-3 (без забрала) | `Buff` | `helmet_k63_notz_05_2019_410501.json` |
| 1373 | 410502 | Ящик со шлемом К6-3 | `Buff` | `helmet_k63_05_2019_410502.json` |
| 1374 | 410503 | Ящик со шлемом 6Б7 | `Buff` | `helmet_6b7_05_2019_410503.json` |
| 1375 | 410600 | Набор спортивной одежды | `Buff` | `sport_set_02_2019_410600.json` |
| 1376 | 410601 | Набор одежды бойца спец. отряда | `Buff` | `spec_set_02_2019_410601.json` |
| 1377 | 410602 | Набор солдатской экипировки | `Buff` | `dedvoeval_set_02_2019_410602.json` |
| 1378 | 410603 | Набор термобелья | `Buff` | `winter1_set_02_2019_410603.json` |
| 1379 | 410604 | Набор ватной спецодежды | `Buff` | `winter2_set_02_2019_410604.json` |
| 1380 | 410605 | Набор армейской утепленной одежды | `Buff` | `winter3_set_02_2019_410605.json` |
| 1381 | 410606 | Выстрел ВОГ-25 (10шт.) | `Buff` | `underbarrel_vog25_pack_410606.json` |
| 1382 | 410607 | Выстрел ВОГ-25П (10шт.) | `Buff` | `underbarrel_vog25p_pack_410607.json` |
| 1383 | 410608 | Снаряд ПГ-7ВМ (10шт.) | `Buff` | `shell_pg7vm_pack_410608.json` |
| 1384 | 410609 | Снаряд ОГ-7В (10шт.) | `Buff` | `shell_og7v_pack_410609.json` |
| 1385 | 410610 | Граната Ф-1 (10шт.) | `Buff` | `grenade_f1_pack_410610.json` |
| 1386 | 410611 | Граната РГД-5 (10шт.) | `Buff` | `grenade_rgd5_pack_410611.json` |
| 1387 | 410612 | Граната РГО (10шт.) | `Buff` | `grenade_rgo_pack_410612.json` |
| 1388 | 410613 | Граната РГН (10шт.) | `Buff` | `grenade_rgn_pack_410613.json` |
| 1389 | 410615 | Набор теплой одежды | `Buff` | `winter4_set_12_2019_410615.json` |
| 1390 | 410617 | Новогодний мешок с подарками | `Buff` | `ny_gingerbread_2020_410617.json` |
| 1391 | 410618 | Малый набор сталкера-новичка | `Buff` | `soft_starter_pack_410618.json` |
| 1392 | 410619 | Средний набор сталкера-новичка | `Buff` | `mid_starter_pack_410619.json` |
| 1393 | 410620 | Большой набор сталкера-новичка | `Buff` | `high_starter_pack_410620.json` |
| 1394 | 410700 | Ящик с магазинами АК под 7.62х39 | `Buff` | `magazin_762x39_ak_410700.json` |
| 1395 | 410701 | Ящик с магазинами АК под 5.45х39 | `Buff` | `magazin_545x39_ak_410701.json` |
| 1396 | 410702 | Ящик с магазинами STANAG 5.56х45 | `Buff` | `magazin_556x45_stanag_410702.json` |
| 1397 | 410703 | Ящик с магазинами FAMAS F1 под 5.56х45 | `Buff` | `magazin_556x45_famas_410703.json` |
| 1398 | 410704 | Ящик с магазинами AUG под 5.56х45 | `Buff` | `magazin_556x45_aug_410704.json` |
| 1399 | 410705 | Ящик с магазинами SIG SAUER | `Buff` | `magazin_556x45_sg_410705.json` |
| 1400 | 410706 | Ящик с магазинами Гроза-4 под 9х39 | `Buff` | `magazin_9x39_groza4_410706.json` |
| 1401 | 410707 | Ящик с магазинами АС\ВСС\СР3 9х39 | `Buff` | `magazin_9x39_asvsssr3_410707.json` |
| 1402 | 410708 | Ящик с магазинами ППШ-41 7.62х25 | `Buff` | `magazin_762x25_ppsh_410708.json` |
| 1403 | 410709 | Ящик с магазинами IMI UZI 9х19 | `Buff` | `magazin_9x19_uzi_410709.json` |
| 1404 | 410710 | Ящик с магазинами VZ65 Scorpion под 9х18 | `Buff` | `magazin_9x18_vz65_410710.json` |
| 1405 | 410711 | Ящик с магазинами Ingram MAC-10 под 9х19 | `Buff` | `magazin_9x19_mac10_410711.json` |
| 1406 | 410712 | Ящик с магазинами HK MP5 SD\A2 9х19 | `Buff` | `magazin_9x19_mp5_410712.json` |
| 1407 | 410713 | Ящик с магазинами Spectre M4 9х19 | `Buff` | `magazin_9x19_spectrem4_410713.json` |
| 1408 | 410714 | Армейский ящик: ГП-25 | `Buff` | `atach_gp_25_410714.json` |
| 1409 | 410715 | Ящик с магазинами FN FAL 50.00 | `Buff` | `magazin_762x51_fnfal_410715.json` |
| 1410 | 410800 | Пачка патронов 5.45х39 Т (красный) | `Buff` | `small_20_545x39_trace_red_410800.json` |
| 1411 | 410801 | "Цинк" патронов 5.45х39 Т (красный) | `Buff` | `average_700_545x39_trace_red_410801.json` |
| 1412 | 410802 | Ящик патронов 5.45х39 (красный) | `Buff` | `big_1400_545x39_trace_red_410802.json` |
| 1413 | 410803 | Пачка патронов 5.45х39 Т (зеленый) | `Buff` | `small_20_545x39_trace_green_410803.json` |
| 1414 | 410804 | "Цинк" патронов 5.45х39 Т (зеленый) | `Buff` | `average_700_545x39_trace_green_410804.json` |
| 1415 | 410805 | Ящик патронов 5.45х39 (зеленый) | `Buff` | `big_1400_545x39_trace_green_410805.json` |
| 1416 | 410806 | Пачка патронов 5.45х39 Т (синий) | `Buff` | `small_20_545x39_trace_blue_410806.json` |
| 1417 | 410807 | "Цинк" патронов 5.45х39 Т (синий) | `Buff` | `average_700_545x39_trace_blue_410807.json` |
| 1418 | 410808 | Ящик патронов 5.45х39 (синий) | `Buff` | `big_1400_545x39_trace_blue_410808.json` |
| 1419 | 410809 | Пачка патронов 5.45х39 Т (желтый) | `Buff` | `small_20_545x39_trace_orange_410809.json` |
| 1420 | 410810 | "Цинк" патронов 5.45х39 Т (желтый) | `Buff` | `average_700_545x39_trace_orange_410810.json` |
| 1421 | 410811 | Ящик патронов 5.45х39 (желтый) | `Buff` | `big_1400_545x39_trace_orange_410811.json` |
| 1422 | 410812 | Пачка патронов 7.62х39 Т45М (красный) | `Buff` | `small_20_762x39_trace_red_410812.json` |
| 1423 | 410813 | "Цинк" патронов 7.62х39 Т45М (красный) | `Buff` | `average_700_762x39_trace_red_410813.json` |
| 1424 | 410814 | Ящик патронов 7.62х39 Т45М (красный) | `Buff` | `big_1400_762x39_trace_red_410814.json` |
| 1425 | 410815 | Пачка патронов 7.62х39 Т45М (зеленый) | `Buff` | `small_20_762x39_trace_green_410815.json` |
| 1426 | 410816 | "Цинк" патронов 7.62х39 Т45М (зеленый) | `Buff` | `average_700_762x39_trace_green_410816.json` |
| 1427 | 410817 | Ящик патронов 7.62х39 Т45М (зеленый) | `Buff` | `big_1400_762x39_trace_green_410817.json` |
| 1428 | 410818 | Пачка патронов 7.62х39 Т45М (синий) | `Buff` | `small_20_762x39_trace_blue_410818.json` |
| 1429 | 410819 | "Цинк" патронов 7.62х39 Т45М (синий) | `Buff` | `average_700_762x39_trace_blue_410819.json` |
| 1430 | 410820 | Ящик патронов 7.62х39 Т45М (синий) | `Buff` | `big_1400_762x39_trace_blue_410820.json` |
| 1431 | 410821 | Пачка патронов  7.62х39 Т45М (желтый) | `Buff` | `small_20_762x39_trace_orange_410821.json` |
| 1432 | 410822 | "Цинк" патронов 7.62х39 Т45М (желтый) | `Buff` | `average_700_762x39_trace_orange_410822.json` |
| 1433 | 410823 | Ящик патронов 7.62х39 Т45М (желтый) | `Buff` | `big_1400_762x39_trace_orange_410823.json` |
| 1434 | 410824 | Ящик патронов 12х70 (красный) | `Buff` | `big_bullet_12x70_trace_red_410824.json` |
| 1435 | 410825 | Ящик патронов 12х70 (зеленый) | `Buff` | `big_bullet_12x70_trace_green_410825.json` |
| 1436 | 410826 | Ящик патронов 12х70 (синий) | `Buff` | `big_bullet_12x70_trace_blue_410826.json` |
| 1437 | 410827 | Ящик патронов 12х70 (желтый) | `Buff` | `big_bullet_12x70_trace_orange_410827.json` |
| 1438 | 410828 | Ящик патронов 12х76 (красный) | `Buff` | `big_bullet_12x76_trace_red_410828.json` |
| 1439 | 410829 | Ящик патронов 12х76 (зеленый) | `Buff` | `big_bullet_12x76_trace_green_410829.json` |
| 1440 | 410830 | Ящик патронов 12х76 (синий) | `Buff` | `big_bullet_12x76_trace_blue_410830.json` |
| 1441 | 410831 | Ящик патронов 12х76 (желтый) | `Buff` | `big_bullet_12x76_trace_orange_410831.json` |
| 1442 | 410832 | Ящик патронов 12х70 (травм.) | `Buff` | `big_bullet_12x70_rb_410832.json` |
| 1443 | 410833 | Ящик патронов 12х76 (травм.) | `Buff` | `big_bullet_12x76_rb_410833.json` |
| 1444 | 410834 | Пачка патронов 5.56х45 M856 (красный) | `Buff` | `small_20_556x45_trace_red_410834.json` |
| 1445 | 410835 | "Цинк" патронов 5.56х45 M856 (красный) | `Buff` | `average_700_556x45_trace_red_410835.json` |
| 1446 | 410836 | Ящик патронов 5.56х45 М856 (красный) | `Buff` | `big_1400_556x45_trace_red_410836.json` |
| 1447 | 410837 | Пачка патронов 5.56х45 M856 (зеленый) | `Buff` | `small_20_556x45_trace_green_410837.json` |
| 1448 | 410838 | "Цинк" патронов 5.56х45 M856 (зеленый) | `Buff` | `average_700_556x45_trace_green_410838.json` |
| 1449 | 410839 | Ящик патронов 5.56х45 M856 (зеленый) | `Buff` | `big_1400_556x45_trace_green_410839.json` |
| 1450 | 410840 | Пачка патронов 5.56х45 M856 (синий) | `Buff` | `small_20_556x45_trace_blue_410840.json` |
| 1451 | 410841 | "Цинк" патронов 5.56х45 M856 (синий) | `Buff` | `average_700_556x45_trace_blue_410841.json` |
| 1452 | 410842 | Ящик патронов 5.56х45 M856 (синий) | `Buff` | `big_1400_556x45_trace_blue_410842.json` |
| 1453 | 410843 | Пачка патронов 5.56х45 M856 (желтый) | `Buff` | `small_20_556x45_trace_orange_410843.json` |
| 1454 | 410844 | "Цинк" патронов 5.56х45 M856 (желтый) | `Buff` | `average_700_556x45_trace_orange_410844.json` |
| 1455 | 410845 | Ящик патронов 5.56х45 M856 (желтый) | `Buff` | `big_1400_556x45_trace_orange_410845.json` |
| 1456 | 411144 | Новогодний мешок с "Белочками" | `Buff` | `ny_shance_2019_411144.json` |
| 1457 | 411145 | Загадочный новогодний мешок | `Buff` | `ny_2019_2_411145.json` |
| 1458 | 411146 | Новогодний подарок от Деда Мороза | `Buff` | `ny_2019_411146.json` |
| 1459 | 411147 | Маленький новогодний мешок | `Buff` | `ny_small_2019_411147.json` |
| 1460 | 411148 | Новогодний мешок | `Buff` | `ny_aver_2019_411148.json` |
| 1461 | 411149 | Большой новогодний мешок | `Buff` | `ny_big_2019_411149.json` |
| 1462 | 411152 | Малый набор экипировки | `Buff` | `quest_486_vitek_nz_411152.json` |
| 1463 | 411153 | Упакованная броня | `Buff` | `quest_armor_box_411153.json` |
| 1464 | 411154 | Подарок от учёных | `Buff` | `quest_473_box_411154.json` |
| 1465 | 411155 | Случайный мусор | `Buff` | `quest_2752_box_411155.json` |
| 1466 | 411156 | Случайные патроны | `Buff` | `quest_2824_box_411156.json` |
| 1467 | 411157 | Случайные медицинские препараты | `Buff` | `quest_3006_box_411157.json` |
| 1468 | 411158 | Случайные детали оружия | `Buff` | `quest_sliz_box_411158.json` |
| 1469 | 411159 | Случайная игрушка | `Buff` | `mystic_411159.json` |
| 1470 | 411160 | Хлам | `Buff` | `postbox_411160.json` |
| 1471 | 411161 | Большой новогодний подарок | `Buff` | `ny_big_2018_411161.json` |
| 1472 | 411162 | Награда за задание | `Buff` | `quest_reward_2_411162.json` |
| 1473 | 411163 | Награда за задание | `Buff` | `quest_reward_7437_411163.json` |
| 1474 | 411164 | Награда за задание | `Buff` | `q769reward_411164.json` |
| 1475 | 411165 | Награда за задание | `Buff` | `q777reward_411165.json` |
| 1476 | 411166 | Новогодний подарок | `Buff` | `ny_2014_2015_411166.json` |
| 1477 | 411167 | Награда за задание | `Buff` | `quest_reward_1_411167.json` |
| 1478 | 411168 | Награда за задание | `Buff` | `bandit_ny_18_411168.json` |
| 1479 | 411169 | Мешок с результатами работы Карла | `Buff` | `bagg_411169.json` |
| 1480 | 411176 | Дерсу | `Buff` | `quest_reward_221_411176.json` |

### Неклассифицированные — `parts/unclassified`

CategoryID: `1063`. Предметов: **8**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1481 | 546 | Наглазник ПСО-1 40мм | `Part` | `pso_1_sun_filter_40mm_546.json` |
| 1482 | 520002 | Штык 6Х2 | `Part` | `bayonett_ak_6h2_520002.json` |
| 1483 | 520003 | Штык-нож 6Х3 | `Part` | `bayonett_ak_6h3_520003.json` |
| 1484 | 520004 | Штык-нож 6Х4 | `Part` | `bayonett_ak_6h4_520004.json` |
| 1485 | 520005 | Штык-нож 6Х5 | `Part` | `bayonett_ak_6h5_520005.json` |
| 1486 | 520006 | Штык СКС | `Part` | `bayonett_sks_520006.json` |
| 1487 | 520905 | Затыльник АК от ГП-25 | `Part` | `buttpad_gp_25_520905.json` |
| 1488 | 520906 | Затыльник АК от ГП-34 | `Part` | `buttpad_gp_34_520906.json` |

### Провизия — `provisions`

CategoryID: `1064`. Предметов: **64**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1489 | 473 | Ящик консервов | `Buff` | `preserves_food_473.json` |
| 1490 | 1148 | Набор специй | `Loot` | `spices_1148.json` |
| 1491 | 1149 | Пачка чая | `Loot` | `tea_box_1149.json` |
| 1492 | 402166 | Каша "Здоровяк" | `Buff` | `kasha_healthy_402166.json` |
| 1493 | 402263 | Отвар "Лекарь" | `Buff` | `decoction_healer_402263.json` |
| 1494 | 402264 | Рагу "Второй шанс" | `Buff` | `ragout_second_chance_402264.json` |
| 1495 | 402265 | Каша "Тонизирующая" | `Buff` | `kasha_tonic_402265.json` |
| 1496 | 402266 | Бульон "Марафонец" | `Buff` | `bouillon_marathon_402266.json` |
| 1497 | 402267 | Рагу "Тяжеловес" | `Buff` | `ragout_heavyweight_402267.json` |
| 1498 | 402268 | "Жаркое" | `Buff` | `roast_402268.json` |
| 1499 | 402269 | Бульон "Очищающий" | `Buff` | `bouillon_purifying_402269.json` |
| 1500 | 402270 | Отвар "Укрепляющий" | `Buff` | `decoction_strengthening_402270.json` |
| 1501 | 402271 | "Вареное противоядие" | `Buff` | `cooked_antidote_402271.json` |
| 1502 | 402272 | Отвар "Заживляющий" | `Buff` | `decoction_healing_402272.json` |
| 1503 | 402273 | Рагу "Лучевое" | `Buff` | `ragout_ray_402273.json` |
| 1504 | 402274 | Суп "Второе дыхание" | `Buff` | `soup_second_breath_402274.json` |
| 1505 | 402275 | Каша "Здоровяк" с ядом | `Buff` | `kasha_healthy_with_poison_402275.json` |
| 1506 | 402276 | Отвар "Лекарь" с ядом | `Buff` | `decoction_healer_with_poison_402276.json` |
| 1507 | 402277 | Рагу "Второй шанс" с ядом | `Buff` | `ragout_second_chance_with_poison_402277.json` |
| 1508 | 402278 | Каша "Тонизирующая" с ядом | `Buff` | `kasha_tonic_with_poison_402278.json` |
| 1509 | 402279 | Бульон "Марафонец" с ядом | `Buff` | `bouillon_marathon_with_poison_402279.json` |
| 1510 | 402280 | Суп "Второе дыхание" с ядом | `Buff` | `soup_second_breath_with_poison_402280.json` |
| 1511 | 402281 | Рагу "Тяжеловес" с ядом | `Buff` | `ragout_heavyweight_with_poison_402281.json` |
| 1512 | 402282 | "Жаркое" с ядом | `Buff` | `roast_with_poison_402282.json` |
| 1513 | 402283 | Бульон "Очищающий" с ядом | `Buff` | `bouillon_purifying_with_poison_402283.json` |
| 1514 | 402284 | Отвар "Укрепляющий" с ядом | `Buff` | `decoction_strengthening_with_poison_402284.json` |
| 1515 | 402285 | "Вареное противоядие" с ядом | `Buff` | `cooked_antidote_with_poison_402285.json` |
| 1516 | 402286 | Отвар "Заживляющий" с ядом | `Buff` | `decoction_healing_with_poison_402286.json` |
| 1517 | 402287 | Рагу "Лучевое" с ядом | `Buff` | `ragout_ray_with_poison_402287.json` |
| 1518 | 402296 | Ядовитая еда | `Buff` | `poison_food_402296.json` |
| 1519 | 410017 | Малый сухой паёк | `Buff` | `small_ration_food_410017.json` |
| 1520 | 410018 | Средний сухой паёк | `Buff` | `medium_ration_food_410018.json` |
| 1521 | 410019 | Большой сухой паёк | `Buff` | `large_ration_food_410019.json` |
| 1522 | 410075 | Банка тушенки | `Buff` | `stew_410075.json` |
| 1523 | 410076 | Буханка ржаного хлеба | `Buff` | `bread_410076.json` |
| 1524 | 410077 | Пшеничные сухари | `Buff` | `bread_crackers_410077.json` |
| 1525 | 410078 | Колбаса сырокопченая "Любительская" | `Buff` | `smoked_sausage_410078.json` |
| 1526 | 410079 | Колбаса полукопченая "Минская" | `Buff` | `half_smoked_sausage_410079.json` |
| 1527 | 410080 | Колбаса вареная "Любительская" | `Buff` | `boiled_sausage_410080.json` |
| 1528 | 410081 | Колбаса вареная "Диетическая" | `Buff` | `boiled_sausage_diet_410081.json` |
| 1529 | 410087 | Кедровые орехи | `Buff` | `kedr_nuts_410087.json` |
| 1530 | 802000 | Самогон | `Loot` | `moonshine_802000.json` |
| 1531 | 802067 | Картофель | `Loot` | `potato_802067.json` |
| 1532 | 802068 | Лук репчатый | `Loot` | `onion_802068.json` |
| 1533 | 802069 | Морковь | `Loot` | `carrot_802069.json` |
| 1534 | 802095 | Жареный картофель | `Loot` | `potato_802095.json` |
| 1535 | 810171 | Жареный гриб | `Loot` | `mushroom_roast_810171.json` |
| 1536 | 810172 | Несъедобный жареный гриб | `Loot` | `mushroom_roast_poison_810172.json` |
| 1537 | 810174 | Жареное мясо | `Loot` | `roast_meat_810174.json` |
| 1538 | 810195 | Сало | `Loot` | `food_salo_810195.json` |
| 1539 | 810196 | Бекон | `Loot` | `food_bacon_810196.json` |
| 1540 | 810201 | Бутылка питьевой воды объёмом 0,5л | `Loot` | `water_bottle_500ml_810201.json` |
| 1541 | 810500 | Икра красная | `Loot` | `caviar_red_810500.json` |
| 1542 | 810501 | Икра чёрная | `Loot` | `caviar_black_810501.json` |
| 1543 | 810502 | Мандарины | `Loot` | `mandarine_810502.json` |
| 1544 | 810503 | Шоколад | `Loot` | `chocolate_810503.json` |
| 1545 | 810504 | Водка | `Loot` | `vodka_810504.json` |
| 1546 | 810505 | Шампанское | `Loot` | `champagne_810505.json` |
| 1547 | 810506 | Конфета трость | `Loot` | `candy_stripes_810506.json` |
| 1548 | 810507 | Конфета Трюфель | `Loot` | `candy_truffle_810507.json` |
| 1549 | 810508 | Конфета Белочка | `Loot` | `candy_squirrel_810508.json` |
| 1550 | 810509 | Конфета Ананас | `Loot` | `candy_ananas_810509.json` |
| 1551 | 820002 | Недетский напиток | `Loot` | `vodka_non_child_820002.json` |
| 1552 | 820003 | Недетский напиток | `Loot` | `champagne_non_child_820003.json` |

### Компоненты патронов — `resources/ammunition_parts`

CategoryID: `1066`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1553 | 810175 | Порох | `Loot` | `powder_810175.json` |
| 1554 | 810176 | Пистолетный капсюль | `Loot` | `capsule_pistol_810176.json` |
| 1555 | 810177 | Пустые пистолетные гильзы | `Loot` | `shells_pistol_810177.json` |
| 1556 | 810181 | Оружейный капсюль | `Loot` | `capsule_12_caliber_810181.json` |
| 1557 | 810182 | Пустая гильза 12 калибра | `Loot` | `shell_12_caliber_810182.json` |
| 1558 | 810183 | Пустая оружейная гильза | `Loot` | `shell_rifle_810183.json` |

### Чертежи — `resources/blueprints`

CategoryID: `1067`. Предметов: **119**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1559 | 406 | Чертёж изготовления самодельной шашки | `Buff` | `pipe_bomb_recipe_406.json` |
| 1560 | 407 | Рецепт диперекиси ацетона | `Buff` | `dipericis_acetone_recipe_407.json` |
| 1561 | 402022 | Рецепт очистки воды Солдатской фляги | `Buff` | `the_recipe_for_water_purification_soldier_flask_402022.json` |
| 1562 | 402062 | Рецепт бинта с травами | `Buff` | `herbal_bandage_recipe_402062.json` |
| 1563 | 402064 | Рецепт бинта охотника | `Buff` | `hunter_bandage_recipe_402064.json` |
| 1564 | 402066 | Рецепт бинта антисептического | `Buff` | `antiseptic_bandage_recipe_402066.json` |
| 1565 | 402068 | Рецепт сборки ИПП-1 | `Buff` | `individual_dressing_bag_recipe_ipp_1_402068.json` |
| 1566 | 402070 | Рецепт сборки ИПП-8 | `Buff` | `individual_dressing_bag_recipe_ipp_8_402070.json` |
| 1567 | 402072 | Рецепт жгута | `Buff` | `harness_recipe_402072.json` |
| 1568 | 402074 | Рецепт настойки "Аир" | `Buff` | `air_tincture_recipe_402074.json` |
| 1569 | 402076 | Рецепт настойки "Пижма" | `Buff` | `tansy_tincture_recipe_402076.json` |
| 1570 | 402078 | Рецепт настойки "Кокушник" | `Buff` | `kokushnik_tincture_recipe_402078.json` |
| 1571 | 402080 | Рецепт настойки "Ромашка" | `Buff` | `chamomile_tincture_recipe_402080.json` |
| 1572 | 402082 | Рецепт настойки "Травяной" | `Buff` | `herbal_tincture_recipe_402082.json` |
| 1573 | 402084 | Рецепт настойки "Мухомор" | `Buff` | `tincture_amanita_recipe_402084.json` |
| 1574 | 402086 | Рецепт брусничного отвара | `Buff` | `lingonberry_decoction_recipe_402086.json` |
| 1575 | 402088 | Рецепт отвара из сосновых шишек | `Buff` | `decoction_of_pine_cones_recipe_402088.json` |
| 1576 | 402089 | Рецепт настойки "Рябиновка" | `Buff` | `ryabinovka_tincture_recipe_402089.json` |
| 1577 | 402090 | Рецепт настойки "Чертовка" | `Buff` | `chertovka_tincture_recipe_402090.json` |
| 1578 | 402091 | Рецепт настойки "Брусниковка" | `Buff` | `brusnikovka_tincture_recipe_402091.json` |
| 1579 | 402092 | Рецепт мази из медвежьего жира | `Buff` | `bear_fat_ointment_recipe_402092.json` |
| 1580 | 402094 | Рецепт антитоксического средства ВОФ | `Buff` | `recipe_antitoxin_vof_402094.json` |
| 1581 | 402095 | Рецепт антирадина ВОФ | `Buff` | `vof_antiradine_recipe_402095.json` |
| 1582 | 402097 | Рецепт средства выведения радиации | `Buff` | `mild_antirad_recipe_402097.json` |
| 1583 | 402099 | Заправка антидота Унитол | `Buff` | `unitol_antidote_recipe_402099.json` |
| 1584 | 402118 | Заправка антидота Пентацин | `Buff` | `pentacin_antidote_recipe_402118.json` |
| 1585 | 402122 | Заправка антидота Гепарин | `Buff` | `heparin_antidote_recipe_402122.json` |
| 1586 | 402126 | Заправка антидота Хромоспан | `Buff` | `chromospan_antidote_recipe_402126.json` |
| 1587 | 402132 | Рецепт противоядия от отравления ядом мутанта | `Buff` | `poison_antidote_recipe_402132.json` |
| 1588 | 402140 | Заправка стимулятора с адреналином | `Buff` | `epinifrin_stimulator_recipie_402140.json` |
| 1589 | 402145 | Рецепт стимулятора (половина) | `Buff` | `stimulator_recipe_half_402145.json` |
| 1590 | 402146 | Рецепт стимулятора (полный) | `Buff` | `stimulator_recipe_full_402146.json` |
| 1591 | 402147 | Рецепт автомобильной аптечки | `Buff` | `first_aid_kit_recipe_402147.json` |
| 1592 | 402149 | Рецепт набора медика | `Buff` | `medic_recipe_402149.json` |
| 1593 | 402151 | Рецепт набора боевого медика | `Buff` | `combat_medic_set_recipe_402151.json` |
| 1594 | 402153 | Рецепт набора учёного | `Buff` | `scientist_recipe_402153.json` |
| 1595 | 402155 | Рецепт набора сталкера | `Buff` | `stalker_recipe_402155.json` |
| 1596 | 402157 | Рецепт АИ-2 | `Buff` | `ai_2_recipe_402157.json` |
| 1597 | 402253 | Рецепт стерильной ткани | `Buff` | `sterile_bandage_recipe_402253.json` |
| 1598 | 402254 | Рецепт раствора марганцовки | `Buff` | `condy_s_crystals_recipe_402254.json` |
| 1599 | 402255 | Рецепт аптечки фельдшера | `Buff` | `medium_medkit_recipe_402255.json` |
| 1600 | 402256 | Заправка аккумулятора | `Buff` | `car_battery_recipe_402256.json` |
| 1601 | 402257 | Чертёж свинцовой пластины | `Buff` | `lead_plate_recipe_402257.json` |
| 1602 | 402258 | Рецепт электролита | `Buff` | `electrolyte_recipe_402258.json` |
| 1603 | 402260 | Рецепт набора для подшива одежды | `Buff` | `clothes_sewing_kit_recipe_402260.json` |
| 1604 | 402261 | Рецепт набора для чистки оружия | `Buff` | `weapon_cleaning_kit_recipe_402261.json` |
| 1605 | 402262 | Рецепт набора для подшива костюмов и противогазов | `Buff` | `suits_and_gas_masks_sewing_kit_recipe_402262.json` |
| 1606 | 402291 | Чертёж сборки МЗА (прототип) | `Buff` | `magnetic_grip_device_prototype_assemble_manual_402291.json` |
| 1607 | 402292 | Чертёж сборки МЗА | `Buff` | `magnetic_grip_device_assemble_manual_402292.json` |
| 1608 | 402293 | Схема печатной платы | `Buff` | `pcb_recipe_402293.json` |
| 1609 | 402294 | Чертёж микросхемы | `Buff` | `chip_recipe_402294.json` |
| 1610 | 402295 | Рецепт медного купороса | `Buff` | `crystals_of_copper_sulfate_recipe_402295.json` |
| 1611 | 402297 | Рецепт санитарного набора | `Buff` | `paramedic_medkit_recipe_402297.json` |
| 1612 | 402298 | Рецепт концентрированного яда студня | `Buff` | `concentrated_jelly_venom_recipe_402298.json` |
| 1613 | 402299 | Рецепт крови брутора | `Buff` | `brutor_blood_recipe_402299.json` |
| 1614 | 402300 | Рецепт крови бляка | `Buff` | `blyak_blood_recipe_402300.json` |
| 1615 | 402301 | Рецепт крови беса | `Buff` | `fiend_blood_recipe_402301.json` |
| 1616 | 402302 | Рецепт крови отверженного | `Buff` | `forsaken_blood_recipe_402302.json` |
| 1617 | 402303 | Рецепт яда репья | `Buff` | `repey_venom_recipe_402303.json` |
| 1618 | 402304 | Рецепт слизи драуга | `Buff` | `blood_recipe_402304.json` |
| 1619 | 402305 | Рецепт крови мутировавшей крысы | `Buff` | `mutant_rat_blood_recipe_402305.json` |
| 1620 | 402306 | Рецепт крови медведя | `Buff` | `bear_blood_recipe_402306.json` |
| 1621 | 402307 | Рецепт крови верлиоки | `Buff` | `verliock_blood_recipe_402307.json` |
| 1622 | 402371 | Рецепт бутылочки этилового спирта | `Buff` | `absolute_alcohol_bottle_recipe_402371.json` |
| 1623 | 402372 | Чертёж корпуса МЗА | `Buff` | `mgd_case_recipe_402372.json` |
| 1624 | 402373 | Рецепт дегазирующей жидкости | `Buff` | `degassing_liquid_recipe_402373.json` |
| 1625 | 402374 | Рецепт жидкости для травления платы | `Buff` | `etching_fluid_recipe_402374.json` |
| 1626 | 402375 | Рецепт пачки бинтов | `Buff` | `bandage_pack_recipe_402375.json` |
| 1627 | 402376 | Рецепт пробирки с адреналином | `Buff` | `epinifrin_stimulator_recipie_402376.json` |
| 1628 | 402377 | Рецепт пробирки с "Энергетиком" | `Buff` | `energetic_402377.json` |
| 1629 | 402378 | Рецепт пробирки с нервным стимулятором | `Buff` | `recipe_of_nerve_stimulant_402378.json` |
| 1630 | 402388 | Рецепт малого нестабильного раствора | `Buff` | `small_unstable_solution_recipe_402388.json` |
| 1631 | 402389 | Рецепт крови борова мутанта | `Buff` | `hog_mutant_blood_recipe_402389.json` |
| 1632 | 402394 | Рецепт крови и яда мутировавших существ | `Buff` | `blood_and_venom_of_mutated_creatures_recipe_402394.json` |
| 1633 | 402397 | Схема сборки целого артефакта "Льдышка" | `Buff` | `whole_ice_assembling_drawing_402397.json` |
| 1634 | 402494 | Схема усиленной рамы | `Buff` | `enhanced_frame_blueprint_402494.json` |
| 1635 | 402495 | Схема динамического узла стабилизации | `Buff` | `dynamic_stabilization_node_blueprint_402495.json` |
| 1636 | 402496 | Схема противокоррозионной оболочки | `Buff` | `anti_corrosion_shell_blueprint_402496.json` |
| 1637 | 402497 | Схема защитной оболочки | `Buff` | `protective_shell_blueprint_402497.json` |
| 1638 | 402498 | Схема подсистемы питания | `Buff` | `power_subsystem_blueprint_402498.json` |
| 1639 | 402499 | Схема интегрального блока управления | `Buff` | `integrated_control_module_blueprint_402499.json` |
| 1640 | 402500 | Схема Технокаркаса ОБР.1 | `Buff` | `techno_frame_obr_1_blueprint_402500.json` |
| 1641 | 402514 | Свободная Схема | `Buff` | `whole_comet_assembling_drawing_402514.json` |
| 1642 | 410001 | Инструкция по созданию патрона 12x70 с пулей | `Buff` | `ammo_12x70_fmj_recipe_410001.json` |
| 1643 | 410002 | Инструкция по созданию патрона 12x70 с картечью | `Buff` | `ammo_12x70_hp_12_recipe_410002.json` |
| 1644 | 410003 | Инструкция по созданию патрона 12x76 с пулей | `Buff` | `ammo_12x76_fmj_recipe_410003.json` |
| 1645 | 410004 | Инструкция по созданию патрона 12x76 с картечью | `Buff` | `ammo_12x76_hp_15_recipe_410004.json` |
| 1646 | 410042 | Чертёж сборки гранаты Ф-1 | `Buff` | `assembly_f1_grenade_recipe_410042.json` |
| 1647 | 410043 | Чертёж сборки гранаты РГД-5 | `Buff` | `assembly_rgd_grenade_recipe_410043.json` |
| 1648 | 410044 | Чертёж сборки учебной гранаты Ф-1 | `Buff` | `assembly_f1_fake_grenade_recipe_410044.json` |
| 1649 | 410067 | Заправка инъектора очищенной "Чертовкой" | `Buff` | `health_chertovka_injected_big_recipe_410067.json` |
| 1650 | 410068 | Заправка инъектора очищенной "Рябиновкой" | `Buff` | `health_ryabinovka_injected_big_recipe_410068.json` |
| 1651 | 410069 | Заправка инъектора очищенной "Брусниковкой" | `Buff` | `health_brusnikovka_injected_big_recipe_410069.json` |
| 1652 | 410070 | Заправка инъектора "Энергетиком" | `Buff` | `health_energetic_injected_big_recipe_410070.json` |
| 1653 | 410071 | Заправка инъектора нервным стимулятором | `Buff` | `health_antistun_injected_big_recipe_410071.json` |
| 1654 | 410072 | Чертёж сборки гранаты РГО | `Buff` | `assembly_rgo_grenade_recipe_410072.json` |
| 1655 | 410073 | Чертёж сборки гранаты РГН | `Buff` | `assembly_rgn_grenade_recipe_410073.json` |
| 1656 | 410082 | Рецепт набора для розжига костра | `Buff` | `fireplace_recipe_410082.json` |
| 1657 | 410083 | Инструкция по созданию патрона 9x18 ПСВ | `Buff` | `ammo_9x18_recipe_410083.json` |
| 1658 | 410084 | Инструкция по созданию патрона 9x18 ПСВ с паучьим ядом | `Buff` | `ammo_9x18_poison_recipe_410084.json` |
| 1659 | 410085 | Рецепт концентрированного паучьего яда | `Buff` | `test_poison_bottle_recipe_410085.json` |
| 1660 | 410088 | Инструкция по созданию патрона 9x19 luger | `Buff` | `ammo_9x19_fmj_recipe_410088.json` |
| 1661 | 410090 | Рецепт коктейля молотова | `Buff` | `molotov_grenade_recipe_410090.json` |
| 1662 | 410091 | Чертёж самодельной дымовой гранаты | `Buff` | `homemade_smoke_grenade_recipe_410091.json` |
| 1663 | 410092 | Чертёж самодельной осколочной гранаты | `Buff` | `tincan_bomb_recipe_410092.json` |
| 1664 | 410093 | Чертёж самодельной осколочной гранаты с ядом | `Buff` | `tincan_bomb_poison_recipe_410093.json` |
| 1665 | 410096 | Инструкция по созданию патрона 9x19 FMJ с паучьим ядом | `Buff` | `ammo_9x19_fmj_poison_recipe_410096.json` |
| 1666 | 410121 | Рецепт большого нестабильного раствора | `Buff` | `unstable_solute_recipe_410121.json` |
| 1667 | 410122 | Чертёж малого контейнера | `Buff` | `artefact_container_level1_recipe_410122.json` |
| 1668 | 410128 | Рецепт очистки воды фляги ВДВ | `Buff` | `frash_water_recipe_410128.json` |
| 1669 | 410327 | Чертёж большого контейнера | `Buff` | `artefact_container_level2_recipe_410327.json` |
| 1670 | 410328 | Рецепт кр.психомоторного стимулятора | `Buff` | `adrenalin_level1_recipe_410328.json` |
| 1671 | 410329 | Рецепт ср.психомоторного стимулятора | `Buff` | `adrenalin_level2_recipe_410329.json` |
| 1672 | 410330 | Рецепт си.психомоторного стимулятора | `Buff` | `adrenalin_level3_recipe_410330.json` |
| 1673 | 410900 | Схема сборки целого артефакта "Метеор" | `Buff` | `recipe_artifact_sphere_410900.json` |
| 1674 | 410901 | Схема сборки левой части артефакта "Метеор" | `Buff` | `recipe_artifact_sphere_quad_element_1_410901.json` |
| 1675 | 410902 | Схема сборки правой части артефакта "Метеор" | `Buff` | `recipe_artifact_sphere_quad_element_2_410902.json` |
| 1676 | 410903 | Схема сборки верхней части артефакта "Метеор" | `Buff` | `recipe_artifact_sphere_quad_element_3_410903.json` |
| 1677 | 410904 | Схема сборки нижней части артефакта "Метеор" | `Buff` | `recipe_artifact_sphere_quad_element_4_410904.json` |

### Химическое оборудование — `resources/chemical_equipment`

CategoryID: `1068`. Предметов: **13**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1678 | 1100 | Пустая бутылочка | `Loot` | `empty_vial_1100.json` |
| 1679 | 1146 | Пустая бутылка | `Loot` | `empty_bottle_1146.json` |
| 1680 | 1196 | Пластиковая канистра | `Loot` | `jerrycan_1196.json` |
| 1681 | 802004 | Пустая стеклянная банка | `Loot` | `empty_jar_802004.json` |
| 1682 | 802043 | Колба с субстратом | `Loot` | `flask_with_substrate_802043.json` |
| 1683 | 810113 | Шприц пустой | `Loot` | `med_injector_empty_810113.json` |
| 1684 | 810114 | Шприц сломанный | `Loot` | `med_injector_full_810114.json` |
| 1685 | 810144 | Инъектор пустой | `Loot` | `med_multyinjector_810144.json` |
| 1686 | 810180 | Пустая пробирка | `Loot` | `flask_empty_810180.json` |
| 1687 | 810194 | Корпус от старой криогенной камеры охладителя инсулина | `Loot` | `old_cryogen_box_810194.json` |
| 1688 | 810198 | Одноразовый шприц объёмом 5мл | `Loot` | `syringe_5ml_810198.json` |
| 1689 | 810199 | Одноразовый шприц объёмом 10мл | `Loot` | `syringe_10ml_810199.json` |
| 1690 | 810200 | Одноразовый шприц объёмом 20мл | `Loot` | `syringe_20ml_810200.json` |

### Химические вещества — `resources/chemicals`

CategoryID: `1069`. Предметов: **66**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1691 | 1130 | Марганец | `Loot` | `red_salt_1130.json` |
| 1692 | 1131 | Зелёная соль | `Loot` | `green_salt_1131.json` |
| 1693 | 1132 | Коричневый порошок | `Loot` | `brown_bottle_1132.json` |
| 1694 | 1133 | Серый порошок | `Loot` | `grey_bottle_1133.json` |
| 1695 | 1134 | Перекись водорода | `Loot` | `hydrogen_peroxide_h2o2_1134.json` |
| 1696 | 1135 | Химикат 2 | `Loot` | `redcap_bottle_1135.json` |
| 1697 | 1136 | Диперекись ацетона | `Loot` | `dipericis_acetone_1136.json` |
| 1698 | 1138 | Пробирка с медным купоросом | `Loot` | `flask_blue_1138.json` |
| 1699 | 1139 | Пробирка с паучьим ядом | `Loot` | `flask_green_1139.json` |
| 1700 | 1140 | Пробирка с кровью верлиоки | `Loot` | `flask_orange_1140.json` |
| 1701 | 1141 | Пробирка с кровью медведя | `Loot` | `flask_red_1141.json` |
| 1702 | 1142 | Пробирка с раствором марганцовки | `Loot` | `flask_violet_1142.json` |
| 1703 | 1144 | Банка солидола | `Loot` | `grease_1144.json` |
| 1704 | 1145 | Растворитель - 646 | `Loot` | `solvent_646_1145.json` |
| 1705 | 1151 | Ацетон | `Loot` | `acetone_1151.json` |
| 1706 | 1192 | Электролит | `Loot` | `car_accumulator_acid_1192.json` |
| 1707 | 410510 | Стабилизированный раствор (10 мл) | `Buff` | `stable_solute_10_410510.json` |
| 1708 | 410525 | Стабилизированный раствор (25 мл) | `Buff` | `stable_solute_25_410525.json` |
| 1709 | 410527 | Стабилизированный раствор (50 мл) | `Buff` | `stable_solute_50_410527.json` |
| 1710 | 410528 | Стабилизированный раствор (100 мл) | `Buff` | `stable_solute_100_410528.json` |
| 1711 | 802002 | Гидроксид натрия | `Loot` | `sodium_hydroxide_802002.json` |
| 1712 | 802003 | Ампула с Эпинефрином | `Loot` | `ampules_with_epinifrin_802003.json` |
| 1713 | 802007 | Мазь "Озокерит" | `Loot` | `ozokerite_ointment_802007.json` |
| 1714 | 802009 | Ампула с Унитолом | `Loot` | `ampoules_with_unitol_802009.json` |
| 1715 | 802012 | Раствор Пентацина | `Loot` | `pentacin_solution_802012.json` |
| 1716 | 802014 | Раствор Гепарина | `Loot` | `heparin_s_solution_802014.json` |
| 1717 | 802016 | Ампула с Хромоспаном | `Loot` | `ampoules_with_chromospan_802016.json` |
| 1718 | 802058 | Серная кислота | `Loot` | `sulfuric_acid_802058.json` |
| 1719 | 802060 | Пробирка с кровью мутировавшей крысы | `Loot` | `mutated_rat_tube_802060.json` |
| 1720 | 802061 | Пробирка со слизью драуга | `Loot` | `draug_slime_tube_802061.json` |
| 1721 | 802062 | Пробирка с ядом репья | `Loot` | `scout_poison_tube_802062.json` |
| 1722 | 802063 | Пробирка с кровью отверженного | `Loot` | `forsaken_blood_tube_802063.json` |
| 1723 | 802064 | Пробирка с кровью беса | `Loot` | `fiend_blood_tube_802064.json` |
| 1724 | 802065 | Пробирка с кровью бляка | `Loot` | `blyak_blood_tube_802065.json` |
| 1725 | 802066 | Пробирка с кровью брутора | `Loot` | `blood_tube_802066.json` |
| 1726 | 802085 | Лак по дереву | `Loot` | `lacquer_on_wood_802085.json` |
| 1727 | 802087 | Пробирка с ядом студня | `Loot` | `jelly_venom_tube_802087.json` |
| 1728 | 802093 | Бутылочка этилового спирта | `Loot` | `absolute_alcohol_bottle_802093.json` |
| 1729 | 802096 | Дегазирующая жидкость | `Loot` | `degassing_liquid_802096.json` |
| 1730 | 802097 | Жидкость для травления платы | `Loot` | `etching_fluid_802097.json` |
| 1731 | 802101 | Колба с плазмой | `Loot` | `plasma_tube_802101.json` |
| 1732 | 802102 | Пробирка с адреналином | `Loot` | `epinifrin_bottle_802102.json` |
| 1733 | 802112 | Пробирка с кровью борова-мутанта | `Loot` | `mutated_boar_tube_802112.json` |
| 1734 | 802113 | Пробирка с концентрированным ядом репья | `Loot` | `scout_concentrated_poison_tube_802113.json` |
| 1735 | 802114 | Пробирка | `Loot` | `mutated_boar_concentrated_blood_tube_802114.json` |
| 1736 | 802115 | Пробирка с концентрированной слизью драуга | `Loot` | `draug_concentrated_slime_tube_802115.json` |
| 1737 | 802116 | Пробирка с кровью и ядом мутировавших существ | `Loot` | `test_tube_with_blood_and_poison_of_mutated_creatures_802116.json` |
| 1738 | 802119 | Пыль зараженного растения | `Loot` | `infested_flower_dust_802119.json` |
| 1739 | 802148 | Малый нестабильный раствор | `Loot` | `unstable_solution_802148.json` |
| 1740 | 802186 | Бутылка с бензином | `Loot` | `bottle_of_gasoline_802186.json` |
| 1741 | 810004 | Бутылка этилового спирта | `Loot` | `alcohol_810004.json` |
| 1742 | 810074 | Тюбик крема | `Loot` | `cream_tube_810074.json` |
| 1743 | 810075 | Банка с вазелином | `Loot` | `cream_can_white_810075.json` |
| 1744 | 810109 | Ампулы с Йодом | `Loot` | `med_ampules_yod_810109.json` |
| 1745 | 810110 | Ампула с Новокаином | `Loot` | `med_ampules_novokain_810110.json` |
| 1746 | 810111 | Баллончик сжатого кислорода | `Loot` | `med_inhaler_oxigen_810111.json` |
| 1747 | 810112 | Бронхолитическое средство | `Loot` | `med_inhaler_astmopen_810112.json` |
| 1748 | 810123 | Наружное средство "Люголь" | `Loot` | `med_tincture1_lyugol_810123.json` |
| 1749 | 810124 | Наружное средство "Левомицетин" | `Loot` | `med_tincture1_levomecitin_810124.json` |
| 1750 | 810125 | Наружное средство "Муравьиная кислота" | `Loot` | `med_tincture1_ant_acid_810125.json` |
| 1751 | 810126 | Ихтиоловая мазь | `Loot` | `med_tincture2_ihtiolovaya_810126.json` |
| 1752 | 810127 | Мазь "Оксид цинка" | `Loot` | `med_tincture3_zinc_oxide_810127.json` |
| 1753 | 810145 | Пробирка с "Энергетиком" | `Loot` | `med_energetic_810145.json` |
| 1754 | 810146 | Пробирка с "Нервным стимулятором" | `Loot` | `med_stimulator_810146.json` |
| 1755 | 810186 | Бутылка со скипидаром | `Loot` | `skipidar_810186.json` |
| 1756 | 810187 | Большой нестабильный раствор | `Loot` | `unstable_solute_810187.json` |

### Электроника — `resources/electronics`

CategoryID: `1070`. Предметов: **28**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1757 | 301 | Неработающий прибор | `Gadget` | `anomaly_detector_301.json` |
| 1758 | 857 | Кабель | `Loot` | `cable_857.json` |
| 1759 | 1102 | Автомобильная свеча | `Loot` | `spark_plug_1102.json` |
| 1760 | 1109 | Трансформатор | `Loot` | `transformator_1109.json` |
| 1761 | 1110 | Обрезки проводков | `Loot` | `wires_color_1110.json` |
| 1762 | 1111 | Медная проволока | `Loot` | `wires_cuprum_1111.json` |
| 1763 | 1112 | Провод в изоляции | `Loot` | `wires_insulated_1112.json` |
| 1764 | 1113 | Корпус автомобильного аккумулятора | `Loot` | `car_accumulator_1113.json` |
| 1765 | 1150 | Сломанный фонарь | `Loot` | `broken_flashlight_1150.json` |
| 1766 | 1153 | Радиодетали | `Loot` | `radio_parts_1153.json` |
| 1767 | 1154 | Электродетали (набор) | `Loot` | `radio_parts2_1154.json` |
| 1768 | 1155 | Микрочип | `Loot` | `microchip_1155.json` |
| 1769 | 1156 | Радиолампа | `Loot` | `radio_valve_1156.json` |
| 1770 | 1191 | Клемма | `Loot` | `car_accumulator_cleat_1191.json` |
| 1771 | 802019 | Огнепроводный кабель | `Loot` | `flame_retardant_cable_802019.json` |
| 1772 | 802026 | Автомобильный компрессор (особый) | `Loot` | `car_compressor_802026.json` |
| 1773 | 802080 | Катушка медной проволоки | `Loot` | `the_coil_of_copper_wire_802080.json` |
| 1774 | 802084 | Печатная плата | `Loot` | `pcb_802084.json` |
| 1775 | 802086 | Микросхема | `Loot` | `chip_802086.json` |
| 1776 | 802091 | Катушка медной проволоки (особая) | `Loot` | `the_coil_of_copper_wire_802091.json` |
| 1777 | 802098 | Предохранитель для датчика (особый) | `Loot` | `sensor_pcb_802098.json` |
| 1778 | 802100 | Медная проволока (особая) | `Loot` | `coil_of_copper_wire_802100.json` |
| 1779 | 802103 | Предохранитель для глушилки (особый) | `Loot` | `sensor_pcb_802103.json` |
| 1780 | 802153 | Трансформатор | `Loot` | `transformer_802153.json` |
| 1781 | 802219 | Высоковольтный провод | `Loot` | `high_voltage_wire_802219.json` |
| 1782 | 802221 | Кабельные жгуты | `Loot` | `cable_harnesses_802221.json` |
| 1783 | 802233 | Армированный кабель | `Loot` | `reinforced_cable_802233.json` |
| 1784 | 810132 | Транзистор | `Loot` | `ql_transistor_810132.json` |

### Ткани — `resources/fabrics`

CategoryID: `1071`. Предметов: **13**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1785 | 900 | Ватин | `Loot` | `cloth_piece_vatin_900.json` |
| 1786 | 925 | Капрон | `Loot` | `cloth_piece_caprone_925.json` |
| 1787 | 930 | Арамид ТСВМ-ДЖ | `Loot` | `cloth_piece_aramid_tsvm_dj_930.json` |
| 1788 | 935 | Арамид Кевлар | `Loot` | `cloth_piece_aramid_kevlar_935.json` |
| 1789 | 940 | Тварон | `Loot` | `cloth_piece_aramid_twaron_940.json` |
| 1790 | 950 | Кожа | `Loot` | `cloth_piece_leather_950.json` |
| 1791 | 951 | Дублёная кожа | `Loot` | `cloth_piece_leather_tanned_951.json` |
| 1792 | 1157 | Брезент | `Loot` | `cloth_piece_tarpaulin_1157.json` |
| 1793 | 1158 | Прорезиненная ткань | `Loot` | `cloth_piece_ruberized_1158.json` |
| 1794 | 802001 | Стерильная ткань | `Loot` | `sterile_tissue_802001.json` |
| 1795 | 802224 | Уплотнённая адаптивная ткань | `Loot` | `thickened_adaptive_fabric_802224.json` |
| 1796 | 802230 | Композитная стабилизированная ткань | `Loot` | `composite_stabilized_fabric_802230.json` |
| 1797 | 810185 | Лоскут ткани | `Loot` | `cloth_piece_cotton_810185.json` |

### Компоненты гранат — `resources/grenade_parts`

CategoryID: `1072`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1798 | 810009 | Корпус гранаты Ф-1 | `Loot` | `grenade_part_f1_body_810009.json` |
| 1799 | 810010 | Муляж корпуса гранаты Ф-1 | `Loot` | `grenade_part_f1_fake_body_810010.json` |
| 1800 | 810011 | Запал УЗРГМ | `Loot` | `grenade_part_fuse_810011.json` |
| 1801 | 810012 | Корпус гранаты РГД-5 | `Loot` | `grenade_part_rgd5_body_810012.json` |
| 1802 | 810150 | Корпус гранаты РГН с ВВ | `Loot` | `grenade_part_rgn_body_810150.json` |
| 1803 | 810151 | Корпус гранаты РГО с ВВ | `Loot` | `grenade_part_rgo_body_810151.json` |
| 1804 | 810152 | Запал гранаты УДЗ | `Loot` | `grenade_part_fuse2_810152.json` |

### Материалы — `resources/materials`

CategoryID: `1073`. Предметов: **54**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1805 | 1103 | Длинная трубка | `Loot` | `pipe_long_1103.json` |
| 1806 | 1104 | Короткая труба | `Loot` | `pipe_short_1104.json` |
| 1807 | 1105 | Короткая труба с резьбой | `Loot` | `pipe_thread_1105.json` |
| 1808 | 1106 | Крупные шайбы | `Loot` | `shim_1106.json` |
| 1809 | 1107 | Пружинка | `Loot` | `spring_slim_1107.json` |
| 1810 | 1108 | Сильная пружина | `Loot` | `spring_1108.json` |
| 1811 | 1114 | Шарики от подшипника | `Loot` | `bearings_ball_1114.json` |
| 1812 | 1116 | Пластина композитного материала | `Loot` | `compositemat1_1116.json` |
| 1813 | 1117 | Испорченная пластина композитного материала | `Loot` | `compositemat2_1117.json` |
| 1814 | 1118 | Испорченная пластина композитного материала | `Loot` | `compositemat3_1118.json` |
| 1815 | 1119 | Изоляционная лента | `Loot` | `insulating_tape_1119.json` |
| 1816 | 1120 | Металлическая пластина | `Loot` | `metalplate1_1120.json` |
| 1817 | 1121 | Пластина мягкого металла | `Loot` | `metalplate2_1121.json` |
| 1818 | 1122 | Стальная пластина | `Loot` | `metalplate3_1122.json` |
| 1819 | 1123 | Биметаллическая пластина | `Loot` | `metalplate4_1123.json` |
| 1820 | 1124 | Старые швейные нитки | `Loot` | `threads_1124.json` |
| 1821 | 1125 | Крупная гайка | `Loot` | `nut_1125.json` |
| 1822 | 1190 | Свинцовая пластина | `Loot` | `car_accumulator_lead_plate_1190.json` |
| 1823 | 802083 | Пластина стеклотекстолита | `Loot` | `fiberglass_plate_802083.json` |
| 1824 | 802094 | Корпус МЗА | `Loot` | `case_mgd_802094.json` |
| 1825 | 802199 | Композит для экранировки | `Loot` | `shielding_composite_802199.json` |
| 1826 | 802200 | Обработанный элемент корпуса | `Loot` | `processed_hull_element_802200.json` |
| 1827 | 802202 | Крепёжный узел | `Loot` | `fastening_assembly_802202.json` |
| 1828 | 802203 | Модуль сопряжения | `Loot` | `interface_module_802203.json` |
| 1829 | 802204 | Силовой привод поворота | `Loot` | `rotational_power_drive_802204.json` |
| 1830 | 802205 | Блок полевого управления | `Loot` | `field_control_block_802205.json` |
| 1831 | 802206 | Стабилизированное основание | `Loot` | `stabilized_base_802206.json` |
| 1832 | 802207 | ЭТ-3 «Тесла» | `Loot` | `et_3_tesla_802207.json` |
| 1833 | 802208 | Энергокассета повышенной ёмкости | `Loot` | `high_capacity_energy_cartridge_802208.json` |
| 1834 | 802209 | Усиленная рама | `Loot` | `enhanced_frame_802209.json` |
| 1835 | 802210 | Динамический узел стабилизации | `Loot` | `dynamic_stabilization_node_802210.json` |
| 1836 | 802211 | Противокоррозионная оболочка | `Loot` | `anti_corrosion_shell_802211.json` |
| 1837 | 802212 | Защитная оболочка | `Loot` | `protective_shell_802212.json` |
| 1838 | 802213 | Подсистема питания | `Loot` | `power_subsystem_802213.json` |
| 1839 | 802214 | Интегральный блок управления | `Loot` | `integrated_control_module_802214.json` |
| 1840 | 802215 | Технокаркас ОБР.1 | `Loot` | `techno_frame_obr_1_802215.json` |
| 1841 | 802216 | Броневая пластина | `Loot` | `armor_plate_802216.json` |
| 1842 | 802217 | Закалённая плита | `Loot` | `hardened_plate_802217.json` |
| 1843 | 802220 | Стальной крепёжный хомут | `Loot` | `steel_fastening_clamp_802220.json` |
| 1844 | 802225 | Карбоновая пластина | `Loot` | `carbon_plate_802225.json` |
| 1845 | 802231 | Полимерно-карбидная плита | `Loot` | `polymer_carbide_plate_802231.json` |
| 1846 | 810068 | Экстрактор биологических материалов | `Loot` | `bio_extractor_810068.json` |
| 1847 | 810073 | Тюбик универсального клея | `Loot` | `glue_tube_810073.json` |
| 1848 | 810076 | Банка с гуталином | `Loot` | `cream_can_black_810076.json` |
| 1849 | 810077 | Большая маслёнка | `Loot` | `oiler_big_810077.json` |
| 1850 | 810079 | Кусок мела | `Loot` | `materials_chalk_810079.json` |
| 1851 | 810080 | Шмат серой глины | `Loot` | `materials_clay_810080.json` |
| 1852 | 810081 | Кусок древесного угля | `Loot` | `materials_wood_coal_810081.json` |
| 1853 | 810082 | Кусок каменного угля | `Loot` | `materials_stone_coal_810082.json` |
| 1854 | 810083 | Кусок торфа | `Loot` | `materials_peat_810083.json` |
| 1855 | 810084 | Кусок каменной соли | `Loot` | `materials_salt_white_810084.json` |
| 1856 | 810163 | Спички | `Loot` | `matches_810163.json` |
| 1857 | 810178 | Свинец | `Loot` | `lead_810178.json` |
| 1858 | 810190 | Пустая банка из-под краски | `Loot` | `paint_tin_810190.json` |

### Грибы — `resources/mushrooms`

CategoryID: `1074`. Предметов: **18**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1859 | 802021 | Светящийся гриб | `Loot` | `luminous_mushroom_802021.json` |
| 1860 | 802167 | Лепесток малого вулканического гриба | `Loot` | `petal_of_a_small_volcanic_mushroom_802167.json` |
| 1861 | 802168 | Ножка среднего вулканического гриба | `Loot` | `stipe_of_a_medium_volcanic_mushroom_802168.json` |
| 1862 | 802169 | Споровый мешок большого вулканического гриба | `Loot` | `sporangium_of_a_large_volcanic_mushroom_802169.json` |
| 1863 | 802172 | Грибной нарост | `Loot` | `mushroom_outgrowth_802172.json` |
| 1864 | 810098 | Гриб Мухомор | `Loot` | `mushroom_muhomor_810098.json` |
| 1865 | 810099 | Гриб Бледная поганка | `Loot` | `mushroom_poganka_810099.json` |
| 1866 | 810100 | Древесный гриб | `Loot` | `mushroom_inonotus_810100.json` |
| 1867 | 810101 | Головач продолговатый | `Loot` | `mushroom_lycoperdon_big_810101.json` |
| 1868 | 810102 | Дождевик грушевидный | `Loot` | `mushroom_lycoperdon_small_810102.json` |
| 1869 | 810103 | Рогатик дудчатый | `Loot` | `mushroom_ramaria_810103.json` |
| 1870 | 810104 | Звездовик тройной | `Loot` | `mushroom_star_810104.json` |
| 1871 | 810157 | Гриб сыроежка | `Loot` | `mushroom_syroezhka_810157.json` |
| 1872 | 810158 | Белый гриб | `Loot` | `mushroom_beliy_810158.json` |
| 1873 | 810159 | Грибы опята | `Loot` | `mushroom_opyata_810159.json` |
| 1874 | 810160 | Грибы лисички | `Loot` | `mushroom_lisichki_810160.json` |
| 1875 | 810161 | Подосиновик | `Loot` | `mushroom_krasnogolovik_810161.json` |
| 1876 | 810162 | Гриб масленок | `Loot` | `mushroom_maslyonok_810162.json` |

### Природные ресурсы — `resources/natural`

CategoryID: `1075`. Предметов: **124**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 1877 | 800 | Небольшая паучья лапка | `Loot` | `spider_leg_800.json` |
| 1878 | 801 | Голова бурого медведя | `Loot` | `bear_head_801.json` |
| 1879 | 802 | Лапа молодой верлиоки | `Loot` | `verliok_hand_802.json` |
| 1880 | 803 | Голова собаки | `Loot` | `dog_head_803.json` |
| 1881 | 804 | Клык молодого кабана | `Loot` | `boar_tusk_804.json` |
| 1882 | 805 | Нога молодого кабана | `Loot` | `boar_leg_805.json` |
| 1883 | 806 | Клык кабана | `Loot` | `boar_tusk_big_806.json` |
| 1884 | 807 | Нога кабана | `Loot` | `boar_leg_big_807.json` |
| 1885 | 808 | Клык борова | `Loot` | `boar_tusk_giant_808.json` |
| 1886 | 809 | Колено борова-мутанта | `Loot` | `boar_leg_giant_809.json` |
| 1887 | 810 | Голова дикой собаки | `Loot` | `dog_head_big_810.json` |
| 1888 | 811 | Челюсть полярного волка | `Loot` | `dog_tuths_big_811.json` |
| 1889 | 812 | Лапа верлиоки | `Loot` | `verliok_hand_big_812.json` |
| 1890 | 813 | Лапа панцирной верлиоки | `Loot` | `verliok_hand_giant_813.json` |
| 1891 | 814 | Голова рыжего медведя | `Loot` | `bear_head_big_814.json` |
| 1892 | 815 | Голова полярного медведя | `Loot` | `bear_head_giant_815.json` |
| 1893 | 816 | Лапа паука | `Loot` | `spider_leg_big_816.json` |
| 1894 | 817 | Лапа большого паука | `Loot` | `spider_leg_giant_817.json` |
| 1895 | 818 | Лапа торфяного паука | `Loot` | `spider_leg_beastly_818.json` |
| 1896 | 819 | Хвост большой крысы | `Loot` | `rat_tail_giant_819.json` |
| 1897 | 820 | Хвост гигантской крысы | `Loot` | `rat_tail_beastly_820.json` |
| 1898 | 821 | Коготь пещерного бляка | `Loot` | `blyak_claw_821.json` |
| 1899 | 822 | Коготь подвального бляка | `Loot` | `blyak_claw_big_822.json` |
| 1900 | 823 | Коготь умного бляка | `Loot` | `blyak_claw_giant_823.json` |
| 1901 | 824 | Язык пещерного бляка | `Loot` | `blyak_tongue_824.json` |
| 1902 | 825 | Язык подвального бляка | `Loot` | `blyak_tongue_big_825.json` |
| 1903 | 826 | Язык умного бляка | `Loot` | `blyak_tongue_giant_826.json` |
| 1904 | 827 | Рука медленного беса | `Loot` | `imp_hand_827.json` |
| 1905 | 828 | Рука беса | `Loot` | `imp_hand_big_828.json` |
| 1906 | 829 | Кость ослабленного брутора | `Loot` | `brutor_bone_829.json` |
| 1907 | 830 | Кость брутора | `Loot` | `brutor_bone_big_830.json` |
| 1908 | 831 | Мускул ослабленного брутора | `Loot` | `brutor_muscle_831.json` |
| 1909 | 832 | Мускул брутора | `Loot` | `brutor_muscle_big_832.json` |
| 1910 | 833 | Голова щенка собаки | `Loot` | `dog_head_small_833.json` |
| 1911 | 834 | Рука быстрого беса | `Loot` | `imp_hand_fast_834.json` |
| 1912 | 835 | Хвост мутировавшей крысы | `Loot` | `rat_tail_835.json` |
| 1913 | 836 | Мозг Паукана | `Loot` | `boss_paukan_hand_836.json` |
| 1914 | 837 | Медальон слепого ведуна | `Loot` | `vedun_medallion_837.json` |
| 1915 | 838 | Медальон ведуна | `Loot` | `vedun_medallion_big_838.json` |
| 1916 | 839 | Медальон зрячего ведуна | `Loot` | `vedun_medallion_giant_839.json` |
| 1917 | 864 | Поврежденная голова Хранителя Вулкана | `Loot` | `impenetrable_head_864.json` |
| 1918 | 865 | Хвост Собаки (особый) | `Loot` | `dog_tail_865.json` |
| 1919 | 1637 | Медвежья желчь (особая) | `Loot` | `ql_bear_bile_1637.json` |
| 1920 | 1638 | Мазь из медвежьего жира (особая) | `Loot` | `ql_bear_ointment_1638.json` |
| 1921 | 1639 | Когти медведя (особые) | `Loot` | `ql_bear_claws_1639.json` |
| 1922 | 1640 | Голова медведя (для Гурмана) | `Loot` | `ql_bear_head_cook_1640.json` |
| 1923 | 1641 | Шкура бурого медведя | `Loot` | `bear_hide_brown_1641.json` |
| 1924 | 1642 | Рука беса (особая) | `Loot` | `ql_imp_arms_1642.json` |
| 1925 | 1643 | Коготь Бляка (особый) | `Loot` | `ql_blyak_claws_1643.json` |
| 1926 | 1644 | Жир Бляка (особый) | `Loot` | `ql_blyak_bile_1644.json` |
| 1927 | 1645 | Зуб Бляка (особый) | `Loot` | `ql_blyak_tongue_1645.json` |
| 1928 | 1646 | Кабанье ухо (особое) | `Loot` | `ql_boar_ear_1646.json` |
| 1929 | 1647 | Копыто кабана (особое) | `Loot` | `ql_boar_hoof_1647.json` |
| 1930 | 1649 | Кость брутора (особая) | `Loot` | `ql_brutor_bone_1649.json` |
| 1931 | 1650 | Мускул брутора (особый) | `Loot` | `ql_brutor_muscle_1650.json` |
| 1932 | 1651 | Собачий ошейник (особый) | `Loot` | `ql_dog_collar_1651.json` |
| 1933 | 1652 | Ухо собаки (особое) | `Loot` | `ql_dog_ear_1652.json` |
| 1934 | 1653 | Шкура собаки | `Loot` | `dog_hide_1653.json` |
| 1935 | 1654 | Лапа собаки (особая) | `Loot` | `ql_dog_paw_1654.json` |
| 1936 | 1655 | Челюсть собаки (особая) | `Loot` | `ql_dog_tooths_1655.json` |
| 1937 | 1656 | Мозг Студня (особый) | `Loot` | `ql_jelly_brain_1656.json` |
| 1938 | 1657 | Слизь Студня (особая) | `Loot` | `ql_jelly_mucus_1657.json` |
| 1939 | 1658 | Потроха Студня (особые) | `Loot` | `ql_jelly_offal_1658.json` |
| 1940 | 1660 | Крысиный череп (особый) | `Loot` | `ql_rat_skull_1660.json` |
| 1941 | 1661 | Крысиный хвост (особый) | `Loot` | `ql_rat_tail_1661.json` |
| 1942 | 1662 | Волос лешего (особый) | `Loot` | `ql_silvan_hair_1662.json` |
| 1943 | 1663 | Кожа лешего (особая) | `Loot` | `ql_silvan_skin_1663.json` |
| 1944 | 1664 | Паучий кокон (особый) | `Loot` | `ql_spider_cocoon_1664.json` |
| 1945 | 1665 | Ядовитая паучья железа (особая) | `Loot` | `ql_spider_gland_1665.json` |
| 1946 | 1666 | Паутинная паучья железа (особая) | `Loot` | `ql_spider_glandweb_1666.json` |
| 1947 | 1667 | Жвалы паука (особые) | `Loot` | `ql_spider_mandibles_1667.json` |
| 1948 | 1668 | Глаз верлиоки (особый) | `Loot` | `ql_verlioka_eye_1668.json` |
| 1949 | 1669 | Коготь Верлиоки (особый) | `Loot` | `ql_verlioka_sting_1669.json` |
| 1950 | 1670 | Крыло Верлиоки (особое) | `Loot` | `ql_verlioka_wing_1670.json` |
| 1951 | 1671 | Тушка крысы (для Гурмана) | `Loot` | `ql_rat_carcase_cook_1671.json` |
| 1952 | 1672 | Лапа паука (для Гурмана) | `Loot` | `ql_spider_leg_cook_1672.json` |
| 1953 | 1675 | Крыло Верлиоки (для Гурмана) | `Loot` | `ql_verlioka_wing_cook_1675.json` |
| 1954 | 1685 | Шкура кабана | `Loot` | `boar_hide_1685.json` |
| 1955 | 1686 | Хитиновая пластина верлиоки | `Loot` | `verliok_chitinous_plate_1686.json` |
| 1956 | 1687 | Шкура рыжего медведя | `Loot` | `bear_hide_red_1687.json` |
| 1957 | 1688 | Шкура полярного медведя | `Loot` | `bear_hide_polar_1688.json` |
| 1958 | 1689 | Куски собачьей шкуры | `Loot` | `dog_hide_parts_1689.json` |
| 1959 | 802022 | Восстановленная голова Хранителя Вулкана | `Loot` | `the_restored_volcano_keeper_s_head_802022.json` |
| 1960 | 802025 | Хелицеры паука (особые) | `Loot` | `spider_helicerae_802025.json` |
| 1961 | 802047 | Сердце собаки | `Loot` | `dog_heart_802047.json` |
| 1962 | 802048 | Печень медведя | `Loot` | `bear_liver_802048.json` |
| 1963 | 802049 | Ухо кабана | `Loot` | `boar_ear_802049.json` |
| 1964 | 802050 | Жабры верлиоки | `Loot` | `verliock_gills_802050.json` |
| 1965 | 802051 | Жир бляка | `Loot` | `blyak_fat_802051.json` |
| 1966 | 802052 | Жвалы паука | `Loot` | `spider_mandibles_802052.json` |
| 1967 | 802053 | Глаз верлиоки | `Loot` | `verliock_eye_802053.json` |
| 1968 | 802054 | Крыло верлиоки | `Loot` | `verliok_wing_802054.json` |
| 1969 | 802055 | Шкура репья | `Loot` | `repey_hide_802055.json` |
| 1970 | 802056 | Игла репья | `Loot` | `repey_niddle_802056.json` |
| 1971 | 802057 | Сердце кабана | `Loot` | `boar_heart_802057.json` |
| 1972 | 802059 | Хитиновая пластина паука | `Loot` | `spider_chitin_plate_802059.json` |
| 1973 | 802072 | Слизь студня | `Loot` | `jelly_mucus_802072.json` |
| 1974 | 802073 | Шкура волка | `Loot` | `wolf_hide_802073.json` |
| 1975 | 802074 | Шкура полярного волка | `Loot` | `polar_wolf_hide_802074.json` |
| 1976 | 802075 | Слизь с пузыря драуга | `Loot` | `draug_bubble_slime_802075.json` |
| 1977 | 802076 | Зуб драуга | `Loot` | `draug_claws_802076.json` |
| 1978 | 802077 | Ядовитая железа студня | `Loot` | `poisoned_jelly_gland_802077.json` |
| 1979 | 802079 | Жир медведя | `Loot` | `bear_fat_802079.json` |
| 1980 | 802081 | Малый образец тканей тела (особый) | `Loot` | `small_sample_of_body_tissue_802081.json` |
| 1981 | 802082 | Большой образец тканей тела (особый) | `Loot` | `large_sample_of_body_tissue_802082.json` |
| 1982 | 802088 | Паутинная железа (боевая) | `Loot` | `spider_gland_combat_802088.json` |
| 1983 | 802090 | Перо вороны | `Loot` | `raven_feather_802090.json` |
| 1984 | 802099 | Яйцо верлиоки | `Loot` | `verliok_egg_802099.json` |
| 1985 | 802104 | Лапа черной верлиоки | `Loot` | `black_verliock_leg_802104.json` |
| 1986 | 802117 | Сердце репья | `Loot` | `repey_heart_802117.json` |
| 1987 | 802120 | Сердце черного драуга | `Loot` | `black_draugs_heart_802120.json` |
| 1988 | 802121 | Разряженный медальон ведуна | `Loot` | `discharged_sage_s_medallion_802121.json` |
| 1989 | 802122 | Заряженный медальон ведуна | `Loot` | `charged_sage_s_medallion_802122.json` |
| 1990 | 802149 | Сердце волка | `Loot` | `wolf_heart_802149.json` |
| 1991 | 802150 | Мертвое яблоко | `Loot` | `dead_apple_802150.json` |
| 1992 | 802159 | Взрывной нарост верлиоки | `Loot` | `verliok_explosive_growth_802159.json` |
| 1993 | 802173 | Сердце Стража | `Loot` | `heart_of_the_guardian_802173.json` |
| 1994 | 802188 | Треснувший амулет Ведуна | `Loot` | `c_amulet_802188.json` |
| 1995 | 802227 | Сердце полярного медведя | `Loot` | `polar_bear_heart_802227.json` |
| 1996 | 810153 | Череп крысы (особый) | `Loot` | `rat_skull_810153.json` |
| 1997 | 810154 | Хвост лысой крысы | `Loot` | `rat_corpse_810154.json` |
| 1998 | 810155 | Волосы лешего | `Loot` | `silvan_hair_810155.json` |
| 1999 | 810173 | Сырое мясо | `Loot` | `meat_810173.json` |
| 2000 | 810179 | Ядовитая железа паука | `Loot` | `spider_gland_810179.json` |

### Растения — `resources/plants`

CategoryID: `1076`. Предметов: **29**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2001 | 802070 | Пшеница | `Loot` | `wheat_802070.json` |
| 2002 | 802071 | Мята | `Loot` | `mint_802071.json` |
| 2003 | 802111 | Аномальный подснежник | `Loot` | `anomalous_snowdrop_802111.json` |
| 2004 | 802118 | Заражённое растение | `Loot` | `infected_flower_802118.json` |
| 2005 | 802124 | Дурман обыкновенный | `Loot` | `datura_vulgaris_802124.json` |
| 2006 | 810001 | Аир болотный | `Loot` | `herb_acorus_calamus_810001.json` |
| 2007 | 810002 | Пижма | `Loot` | `herb_tanacetum_810002.json` |
| 2008 | 810003 | Кокушник | `Loot` | `herb_gymnadenia_conopsea_810003.json` |
| 2009 | 810078 | Древесная кора | `Loot` | `materials_bark_oak_810078.json` |
| 2010 | 810085 | Березовые почки | `Loot` | `herb_birch_catkins_810085.json` |
| 2011 | 810086 | Ягоды голубики | `Loot` | `herb_blueberries_810086.json` |
| 2012 | 810087 | Плоды Шиповника | `Loot` | `herb_briar_810087.json` |
| 2013 | 810088 | Соцветия Шиповника | `Loot` | `herb_briar_herbs_810088.json` |
| 2014 | 810089 | Ягоды Черемухи | `Loot` | `herb_cowberry_blue_810089.json` |
| 2015 | 810090 | Сосновые шишки | `Loot` | `herb_sprue_cones_810090.json` |
| 2016 | 810091 | Ягоды Земляники | `Loot` | `herb_strawberry_810091.json` |
| 2017 | 810092 | Соцветия Ромашки | `Loot` | `herb_chamomile_810092.json` |
| 2018 | 810094 | Мох сфагнум | `Loot` | `herb_moss_810094.json` |
| 2019 | 810095 | Лист Подорожника | `Loot` | `herb_plantago_810095.json` |
| 2020 | 810096 | Соцветия Зверобоя | `Loot` | `herb_tutsan_810096.json` |
| 2021 | 810097 | Соцветия Валерианы | `Loot` | `herb_valeria_810097.json` |
| 2022 | 810105 | Корень одуванчика | `Loot` | `herb_roots_medium_810105.json` |
| 2023 | 810106 | Корень солодки | `Loot` | `herb_roots_small_810106.json` |
| 2024 | 810107 | Корень Аира | `Loot` | `herb_roots_big_810107.json` |
| 2025 | 810156 | Ягоды черники | `Loot` | `herb_chernika_810156.json` |
| 2026 | 810165 | Ягоды морошки | `Loot` | `herb_coldberry_810165.json` |
| 2027 | 810166 | Ягоды клюквы | `Loot` | `herb_klykva_810166.json` |
| 2028 | 810167 | Ягоды брусники | `Loot` | `herb_brusnika_810167.json` |
| 2029 | 810170 | Древесина | `Loot` | `fireplace_wood_810170.json` |

### Детали оружия — `resources/weapon_parts`

CategoryID: `1077`. Предметов: **107**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2030 | 402024 | Ремонтный набор для СР3 "Вихрь" | `Buff` | `repair_kit_for_sr3_vihr_402024.json` |
| 2031 | 402025 | Ремонтный набор для СР3М | `Buff` | `repair_kit_for_sr3m_402025.json` |
| 2032 | 402026 | Ремонтный набор для L96A1 | `Buff` | `repair_kit_for_l96a1_402026.json` |
| 2033 | 402290 | Ремонтный набор для Наганов | `Buff` | `spare_parts_for_nagant_revolver_402290.json` |
| 2034 | 402308 | Запчасти для револьвера Нагана | `Buff` | `spare_partst_for_revolver_nagant_402308.json` |
| 2035 | 402309 | Запчасти для револьвера Нагана Пограничного | `Buff` | `spare_parts_for_revolver_nagant_frontier_402309.json` |
| 2036 | 402310 | Запчасти для револьвера Нагана Охотничьего | `Buff` | `spare_parts_for_revolver_nagant_hunting_402310.json` |
| 2037 | 402311 | Запчасти для ТТ | `Buff` | `spare_parts_for_tt_pistol_402311.json` |
| 2038 | 402312 | Запчасти для ПМ | `Buff` | `spare_parts_for_makarov_pistol_402312.json` |
| 2039 | 402313 | Запчасти для Glock 17 | `Buff` | `spare_parts_for_glock_17_402313.json` |
| 2040 | 402314 | Запчасти для Glock 18 | `Buff` | `spare_parts_for_glock_18_402314.json` |
| 2041 | 402315 | Запчасти для Desert Eagle | `Buff` | `spare_parts_for_desert_eagle_402315.json` |
| 2042 | 402316 | Запчасти для ППШ-41 | `Buff` | `spare_parts_for_ppsh_41_402316.json` |
| 2043 | 402317 | Запчасти для UZI | `Buff` | `spare_parts_for_uzi_402317.json` |
| 2044 | 402318 | Запчасти для VZ65 | `Buff` | `spare_parts_for_vz65_402318.json` |
| 2045 | 402319 | Запчасти для MAC-10 | `Buff` | `spare_parts_for_mac_10_402319.json` |
| 2046 | 402320 | Запчасти для H&K MP5 SD | `Buff` | `spare_parts_for_h_k_mp5_sd_402320.json` |
| 2047 | 402321 | Запчасти для H&K MP5 A2 | `Buff` | `spare_parts_for_h_k_mp5_a2_402321.json` |
| 2048 | 402322 | Запчасти для Spectre M4 | `Buff` | `spare_parts_for_spectre_m4_402322.json` |
| 2049 | 402323 | Запчасти для ТОЗ-34 | `Buff` | `spare_parts_for_toz_34_402323.json` |
| 2050 | 402324 | Запчасти для ТОЗ-34 обрез | `Buff` | `spare_parts_toz_34_shortened_402324.json` |
| 2051 | 402325 | Запчасти для Сайга 12К | `Buff` | `spare_parts_for_sayga_12k_402325.json` |
| 2052 | 402326 | Запчасти для Mossberg 500 | `Buff` | `spare_parts_for_mossberg_500_402326.json` |
| 2053 | 402327 | Запчасти для USAS 12 | `Buff` | `spare_parts_for_usas_12_402327.json` |
| 2054 | 402328 | Запчасти для SPAS-12 | `Buff` | `spare_parts_for_spas_12_402328.json` |
| 2055 | 402329 | Запчасти для Benelli M4 | `Buff` | `spare_parts_for_benelli_m4_402329.json` |
| 2056 | 402330 | Запчасти для В.Мосина | `Buff` | `spare_parts_for_mosin_nagant_402330.json` |
| 2057 | 402331 | Запчасти для СКС | `Buff` | `spare_parts_for_sks_402331.json` |
| 2058 | 402332 | Запчасти для АКМ | `Buff` | `spare_parts_for_akm_402332.json` |
| 2059 | 402333 | Запчасти для АКМС | `Buff` | `spare_parts_for_akms_402333.json` |
| 2060 | 402334 | Запчасти для АК74 | `Buff` | `spare_parts_for_ak74_402334.json` |
| 2061 | 402335 | Запчасти для АКС74 | `Buff` | `spare_parts_for_aks74_402335.json` |
| 2062 | 402336 | Запчасти для АКС74У | `Buff` | `spare_parts_for_aks74u_402336.json` |
| 2063 | 402337 | Запчасти для АК74М | `Buff` | `spare_parts_for_ak74m_402337.json` |
| 2064 | 402338 | Запчасти для АК101 | `Buff` | `spare_parts_for_ak101_402338.json` |
| 2065 | 402339 | Запчасти для АК102 | `Buff` | `spare_parts_for_ak102_402339.json` |
| 2066 | 402340 | Запчасти для АК103 | `Buff` | `spare_parts_for_ak103_402340.json` |
| 2067 | 402341 | Запчасти для АК104 | `Buff` | `spare_parts_for_ak104_402341.json` |
| 2068 | 402342 | Запчасти для АК105 | `Buff` | `spare_parts_for_ak105_402342.json` |
| 2069 | 402343 | Запчасти для АК107 | `Buff` | `spare_parts_for_ak107_402343.json` |
| 2070 | 402344 | Запчасти для АК108 | `Buff` | `spare_parts_for_ak108_402344.json` |
| 2071 | 402345 | Запчасти для АК109 | `Buff` | `spare_parts_for_ak109_402345.json` |
| 2072 | 402346 | Запчасти для СВД | `Buff` | `spare_parts_for_svd_402346.json` |
| 2073 | 402347 | Запчасти для ОЦ-14-1 "Гроза-1" | `Buff` | `spare_parts_for_ots_14_1_402347.json` |
| 2074 | 402348 | Запчасти для ОЦ-14-4 "Гроза-4" | `Buff` | `spare_parts_for_ots_14_4_402348.json` |
| 2075 | 402349 | Запчасти для АС "Вал" | `Buff` | `spare_parts_for_as_val_402349.json` |
| 2076 | 402350 | Запчасти для ВСС "Винторез" | `Buff` | `spare_parts_for_vss_vintorez_402350.json` |
| 2077 | 402351 | Запчасти для СР3 "Вихрь" | `Buff` | `spare_parts_for_sr3_vihr_402351.json` |
| 2078 | 402352 | Запчасти для СР3М | `Buff` | `spare_parts_for_sr3m_402352.json` |
| 2079 | 402353 | Запчасти для FN FAL 50.00 | `Buff` | `spare_parts_for_fn_fal_50_00_402353.json` |
| 2080 | 402354 | Запчасти для FN FNC | `Buff` | `spare_parts_for_fn_fnc_402354.json` |
| 2081 | 402355 | Запчасти для M16A1 | `Buff` | `spare_parts_for_m16a1_402355.json` |
| 2082 | 402356 | Запчасти для M16A2 | `Buff` | `spare_parts_for_m16a2_402356.json` |
| 2083 | 402357 | Запчасти для M16A3 | `Buff` | `spare_parts_for_m16a3_402357.json` |
| 2084 | 402358 | Запчасти для M16A4 | `Buff` | `spare_parts_for_m16a4_402358.json` |
| 2085 | 402359 | Запчасти для M4A1 | `Buff` | `spare_parts_for_m4a1_402359.json` |
| 2086 | 402360 | Запчасти для FAMAS F1 | `Buff` | `spare_parts_for_famas_f1_402360.json` |
| 2087 | 402361 | Запчасти для FAMAS G2 | `Buff` | `spare_parts_for_famas_g2_402361.json` |
| 2088 | 402362 | Запчасти для AUG A2 | `Buff` | `spare_parts_for_aug_a2_402362.json` |
| 2089 | 402363 | Запчасти для SIG SG550 | `Buff` | `spare_parts_for_sig_sg550_402363.json` |
| 2090 | 402364 | Запчасти для SIG SG552 "Commando" | `Buff` | `spare_parts_for_sg552_commando_402364.json` |
| 2091 | 402365 | Запчасти для WA-2000 | `Buff` | `spare_parts_for_wa_2000_402365.json` |
| 2092 | 402366 | Запчасти для L96A1 | `Buff` | `spare_parts_for_l96a1_402366.json` |
| 2093 | 402367 | Запчасти для FN M249 "SAW" | `Buff` | `spare_parts_for_fn_m249_saw_402367.json` |
| 2094 | 402383 | Запчасти для РПГ-7 | `Buff` | `spare_parts_for_rpg_7_402383.json` |
| 2095 | 402384 | Ремонтный набор для РПГ-7 | `Buff` | `repair_kit_for_rpg_7_402384.json` |
| 2096 | 410099 | Spare parts for SIG SG 55x | `Buff` | `repair_kit_sig_550_410099.json` |
| 2097 | 410123 | Ремонтный набор для FN M249 "SAW" | `Buff` | `repair_kit_fn_m249_saw_410123.json` |
| 2098 | 410124 | Ремонтный набор для Сайга 12К | `Buff` | `repair_kit_saiga_410124.json` |
| 2099 | 410126 | Ремонтный набор для USAS 12 | `Buff` | `repair_kit_daewoo_usas_12_410126.json` |
| 2100 | 410127 | Ремонтный набор для СВД | `Buff` | `repair_kit_svd_410127.json` |
| 2101 | 410129 | Ремонтный набор для WA-2000 | `Buff` | `repair_kit_wa2000_410129.json` |
| 2102 | 410130 | Ремонтный набор для FN FAL 50.00 | `Buff` | `repair_kit_fn_fal_410130.json` |
| 2103 | 410132 | Ремонтный набор для АС "Вал" | `Buff` | `repair_kit_as_val_410132.json` |
| 2104 | 410134 | Ремонтный набор для ВСС | `Buff` | `repair_kit_vss_vintorez_410134.json` |
| 2105 | 410136 | Ремонтный набор для АКМ/АКМС | `Buff` | `repair_kit_akms_410136.json` |
| 2106 | 410139 | Ремонтный набор для АК-74/АКС-74/АКС-74У | `Buff` | `repair_kit_aks74u_410139.json` |
| 2107 | 410140 | Ремонтный набор для H&K MP5 A2 | `Buff` | `repair_kit_mp5_k_410140.json` |
| 2108 | 410141 | Ремонтный набор для ТОЗ-34 | `Buff` | `repair_kit_toz_34_410141.json` |
| 2109 | 410142 | Ремонтный набор для СКС | `Buff` | `repair_kit_sks_410142.json` |
| 2110 | 410143 | Ремонтный набор для Desert Eagle | `Buff` | `repair_kit_imi_desert_eagle_357_410143.json` |
| 2111 | 410144 | Ремонтный набор для FAMAS | `Buff` | `repair_kit_famas_410144.json` |
| 2112 | 410145 | Ремонтный набор для Colt M16 | `Buff` | `repair_kit_colt_m16a1_410145.json` |
| 2113 | 410146 | Ремонтный набор для FN FNC | `Buff` | `repair_kit_fn_fnc_410146.json` |
| 2114 | 410147 | Ремонтный набор для ПМ | `Buff` | `repair_kit_pm_410147.json` |
| 2115 | 410148 | Ремонтный набор для ППШ-41 | `Buff` | `repair_kit_ppsh_41_410148.json` |
| 2116 | 410149 | Ремонтный набор для Scorpion VZ65 | `Buff` | `repair_kit_scorpion_vz65_410149.json` |
| 2117 | 410150 | Ремонтный набор для Mossberg 500 | `Buff` | `repair_kit_mossberg_500_410150.json` |
| 2118 | 410151 | Ремонтный набор для ТТ | `Buff` | `repair_kit_tt_410151.json` |
| 2119 | 410152 | Ремонтный набор для Glock 17 | `Buff` | `repair_kit_glock_17_410152.json` |
| 2120 | 410153 | Ремонтный набор для MAC-10 | `Buff` | `repair_kit_mac_10_410153.json` |
| 2121 | 410154 | Ремонтный набор для Spectre M4 | `Buff` | `repair_kit_sites_spectre_m4_410154.json` |
| 2122 | 410155 | Ремонтный набор для UZI | `Buff` | `repair_kit_imi_uzi_410155.json` |
| 2123 | 410156 | Ремонтный набор для SPAS-12 | `Buff` | `repair_kit_franchi_spas_12_410156.json` |
| 2124 | 410157 | Ремонтный набор для Benelli M4 | `Buff` | `repair_kit_benelli_m4_410157.json` |
| 2125 | 410158 | Ремонтный набор для АК-103/АК74М | `Buff` | `repair_kit_ak100_410158.json` |
| 2126 | 410159 | Ремонтный набор для АК-104/АК-105 | `Buff` | `repair_kit_ak100u_410159.json` |
| 2127 | 410160 | Ремонтный набор для АК-107/АК-109 | `Buff` | `repair_kit_ak100sa_410160.json` |
| 2128 | 410161 | Ремонтный набор для AUG A2 | `Buff` | `repair_kit_aug_a3_410161.json` |
| 2129 | 410163 | Ремонтный набор для Colt M4A1 | `Buff` | `repair_kit_colt_m4a1_410163.json` |
| 2130 | 410164 | Ремонтный набор для ОЦ-14-4 "Гроза-4" | `Buff` | `repair_kit_oc_14_4_410164.json` |
| 2131 | 410165 | Ремонтный набор для SIG SG 55х | `Buff` | `repair_kit_sig_552_commando_410165.json` |
| 2132 | 410166 | Ремонтный набор для Винтовки Мосина | `Buff` | `repair_kit_mosin_410166.json` |
| 2133 | 410167 | Ремонтный набор для Glock 18 | `Buff` | `repair_kit_glock_18_410167.json` |
| 2134 | 410168 | Ремонтный набор для ОЦ-14-1 "Гроза-1" | `Buff` | `repair_kit_oc_14_1_410168.json` |
| 2135 | 410307 | Ремонтный набор для H&K MP5 SD | `Buff` | `repair_kit_mp5_sd3_410307.json` |
| 2136 | 810007 | Оружейная маслёнка | `Loot` | `weapon_oiler_small_810007.json` |

### Системные записи — `system`

CategoryID: `1078`. Предметов: **8**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2137 | 0 | нет | `Weapon` | `no_object_0.json` |
| 2138 | 11010 | — | `Cloth` | `np_head_11010.json` |
| 2139 | 11020 | — | `Cloth` | `np_torso_11020.json` |
| 2140 | 11021 | — | `Cloth` | `np_body_error_11021.json` |
| 2141 | 11025 | — | `Cloth` | `np_hands_11025.json` |
| 2142 | 11030 | — | `Cloth` | `np_legs_11030.json` |
| 2143 | 11031 | — | `Cloth` | `np_legs_error_11031.json` |
| 2144 | 11035 | — | `Cloth` | `np_feet_11035.json` |

### Шаблоны оружия — `system/weapon_templates`

CategoryID: `1079`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2145 | 2001 | для трекеров с M-203 | `Weapon` | `for_fixtures_with_m_203_2001.json` |
| 2146 | 2002 | для трекеров Рукоятки | `Weapon` | `for_fixtures_handle_2002.json` |
| 2147 | 8100 | ПТРД | `Weapon` | `ptrd_8100.json` |
| 2148 | 8450 | Barrett M82A1 | `Weapon` | `barrett_m82a1_8450.json` |
| 2149 | 9999 | Видеокамера | `Weapon` | `videocamera_9999.json` |
| 2150 | 10025 | для трекеров GP-25 | `Weapon` | `for_fixtures_with_gp_25_10025.json` |
| 2151 | 10326 | для трекеров НГ салюта | `Weapon` | `item_10326.json` |

### Украшения — `valuables/jewelry`

CategoryID: `1081`. Предметов: **6**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2152 | 310013 | Часы наручные | `Gadget` | `wristwatch_310013.json` |
| 2153 | 310014 | Цепочка серебряная | `Gadget` | `silver_chain_310014.json` |
| 2154 | 310015 | Цепочка золотая | `Gadget` | `golden_chain_310015.json` |
| 2155 | 310016 | Бусы янтарные | `Gadget` | `amber_beads_310016.json` |
| 2156 | 310500 | Серебряное кольцо | `Gadget` | `ring_silver_310500.json` |
| 2157 | 310501 | Золотое кольцо | `Gadget` | `ring_gold_310501.json` |

### Автоматы — `weapons/assault_rifles`

CategoryID: `1083`. Предметов: **32**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2158 | 5190 | АКМ | `Weapon` | `akm_5190.json` |
| 2159 | 5192 | АКМС | `Weapon` | `akms_5192.json` |
| 2160 | 5210 | АК-74 | `Weapon` | `ak_74_5210.json` |
| 2161 | 5212 | АКС-74 | `Weapon` | `aks_74_5212.json` |
| 2162 | 5220 | АКС-74У | `Weapon` | `aks_74u_5220.json` |
| 2163 | 5250 | АК-74М | `Weapon` | `ak_74m_5250.json` |
| 2164 | 5280 | АК101 | `Weapon` | `ak101_5280.json` |
| 2165 | 5281 | АК102 | `Weapon` | `ak102_5281.json` |
| 2166 | 5282 | АК-103 | `Weapon` | `ak_103_5282.json` |
| 2167 | 5283 | АК-104 | `Weapon` | `ak_104_5283.json` |
| 2168 | 5284 | АК-105 | `Weapon` | `ak_105_5284.json` |
| 2169 | 5300 | АК-107 | `Weapon` | `ak_107_5300.json` |
| 2170 | 5301 | АК-108 | `Weapon` | `ak108_5301.json` |
| 2171 | 5302 | АК-109 | `Weapon` | `ak_109_5302.json` |
| 2172 | 5441 | ОЦ-14-1 "Гроза-1" | `Weapon` | `ots_14_1_5441.json` |
| 2173 | 5444 | ОЦ-14-4 "Гроза-4" | `Weapon` | `ots_14_4_5444.json` |
| 2174 | 5500 | АС "Вал" | `Weapon` | `as_val_5500.json` |
| 2175 | 5510 | СР3 "Вихрь" | `Weapon` | `sr3_vihr_5510.json` |
| 2176 | 5515 | СР3М | `Weapon` | `sr3m_5515.json` |
| 2177 | 6200 | FN FNC | `Weapon` | `fn_fnc_6200.json` |
| 2178 | 6300 | Colt M16A1 | `Weapon` | `colt_m16a1_6300.json` |
| 2179 | 6305 | Colt M16A2 | `Weapon` | `colt_m16a2_6305.json` |
| 2180 | 6310 | Colt M16A3 | `Weapon` | `colt_m16a3_6310.json` |
| 2181 | 6312 | Colt M16A4 | `Weapon` | `colt_m16a4_6312.json` |
| 2182 | 6325 | Colt M4A1 | `Weapon` | `colt_m4a1_6325.json` |
| 2183 | 6400 | FAMAS F1 | `Weapon` | `famas_f1_6400.json` |
| 2184 | 6411 | FAMAS G2 | `Weapon` | `famas_g2_6411.json` |
| 2185 | 6445 | Steyr AUG A2 | `Weapon` | `steyr_aug_a2_6445.json` |
| 2186 | 6500 | SIG SG550 | `Weapon` | `sig_sg550_6500.json` |
| 2187 | 6510 | SIG SG552 "Commando" | `Weapon` | `sig_sg552_commando_6510.json` |
| 2188 | 1000002 | АК101 | `Weapon` | `ak12_bas_1000002.json` |
| 2189 | 1000003 | АК-104 | `Weapon` | `wpn_ak104_alfa_so_1000003.json` |

### Боевые винтовки — `weapons/battle_rifles`

CategoryID: `1084`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2190 | 6110 | FN FAL 50.00 | `Weapon` | `fn_fal_50_00_6110.json` |

### Гранатомёты — `weapons/grenade_launchers`

CategoryID: `1085`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2191 | 8918 | М79 | `Weapon` | `m79_8918.json` |

### Пулемёты — `weapons/machine_guns`

CategoryID: `1086`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2192 | 7200 | ПК | `Weapon` | `pk_7200.json` |
| 2193 | 7205 | ПКМ | `Weapon` | `pkm_7205.json` |
| 2194 | 7210 | ПКП "Печенег" | `Weapon` | `pkp_pecheneg_7210.json` |
| 2195 | 7220 | ПКП "Печенег" | `Weapon` | `pkp_pecheneg_7220.json` |
| 2196 | 7715 | FN M249 "SAW" | `Weapon` | `fn_m249_saw_7715.json` |

### Пистолеты — `weapons/pistols`

CategoryID: `1087`. Предметов: **8**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2197 | 2074 | Тульский Токарев | `Weapon` | `tulski_tokarev_2074.json` |
| 2198 | 2094 | Пистолет Макарова | `Weapon` | `makarov_pistol_2094.json` |
| 2199 | 2450 | Colt M1911 | `Weapon` | `colt_m1911_2450.json` |
| 2200 | 2870 | Glock 17 Gen 2 | `Weapon` | `glock_17_gen_2_2870.json` |
| 2201 | 2874 | Glock 18 Gen 2 | `Weapon` | `glock_18_gen_2_2874.json` |
| 2202 | 2920 | IMI Desert Eagle .50AE | `Weapon` | `imi_desert_eagle_50ae_2920.json` |
| 2203 | 1000000 | New item 1000000 | `Weapon` | `custom_1000000_1000000.json` |
| 2204 | 1000001 | New item 1000001 | `Weapon` | `custom_1000001_1000001.json` |

### Револьверы — `weapons/revolvers`

CategoryID: `1088`. Предметов: **1**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2205 | 2050 | Револьвер Нагана | `Weapon` | `nagant_revolver_2050.json` |

### Винтовки — `weapons/rifles`

CategoryID: `1089`. Предметов: **3**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2206 | 2051 | Револьвер Нагана Пограничный | `Weapon` | `frontier_nagant_carbine_2051.json` |
| 2207 | 2053 | Револьвер Нагана Охотничий | `Weapon` | `nagant_hunting_carbine_2053.json` |
| 2208 | 5100 | СКС | `Weapon` | `sks_5100.json` |

### Реактивные гранатомёты — `weapons/rocket_launchers`

CategoryID: `1090`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2209 | 8657 | РПГ-7 | `Weapon` | `rpg_7_8657.json` |
| 2210 | 8919 | М202 | `Weapon` | `m202_8919.json` |

### Дробовики — `weapons/shotguns`

CategoryID: `1091`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2211 | 4030 | ТОЗ-34 | `Weapon` | `toz_34_4030.json` |
| 2212 | 4031 | Обрез ТОЗ-34 | `Weapon` | `toz_34_shortened_4031.json` |
| 2213 | 4200 | Сайга 12К | `Weapon` | `sayga_12k_4200.json` |
| 2214 | 4651 | Mossberg 500A "Cruiser" | `Weapon` | `mossberg_500a_cruiser_4651.json` |
| 2215 | 4705 | Daewoo USAS 12 | `Weapon` | `daewoo_usas_12_4705.json` |
| 2216 | 4720 | Franchi SPAS-12 | `Weapon` | `franchi_spas_12_4720.json` |
| 2217 | 4809 | Benelli M4 Tactical | `Weapon` | `benelli_m4_tactical_4809.json` |

### Снайперские винтовки — `weapons/sniper_rifles`

CategoryID: `1092`. Предметов: **5**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2218 | 5070 | Винтовка Мосина | `Weapon` | `mosin_nagant_5070.json` |
| 2219 | 5350 | Снайперская Винтовка Драгунова | `Weapon` | `svd_5350.json` |
| 2220 | 5501 | ВСС "Винторез" | `Weapon` | `vss_vintorez_5501.json` |
| 2221 | 6700 | Walther WA2000 | `Weapon` | `walther_wa2000_6700.json` |
| 2222 | 6710 | Accuracy international L96A1 | `Weapon` | `accuracy_international_l96a1_6710.json` |

### Распылители — `weapons/sprayers`

CategoryID: `1093`. Предметов: **2**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2223 | 6800 | Опрыскиватель специальный адаптированный-01 | `Weapon` | `personal_sprayer_01_6800.json` |
| 2224 | 6900 | Ручной Огнемет "Коротыш" | `Weapon` | `portable_flamethrower_shorty_6900.json` |

### Пистолеты-пулемёты — `weapons/submachine_guns`

CategoryID: `1094`. Предметов: **7**.

| № | TypeID | Название предмета | ItemClass | Файл JSON |
|---:|---:|---|---|---|
| 2225 | 3270 | Пистолет-пулемёт Шпагина 41 | `Weapon` | `ppsh_41_submachine_gun_3270.json` |
| 2226 | 3620 | IMI UZI | `Weapon` | `imi_uzi_3620.json` |
| 2227 | 3660 | CZUB VZ65 "Scorpion" | `Weapon` | `czub_vz65_scorpion_3660.json` |
| 2228 | 3680 | Ingram MAC-10 | `Weapon` | `ingram_mac_10_3680.json` |
| 2229 | 3713 | H&K MP5 SD | `Weapon` | `h_k_mp5_sd_3713.json` |
| 2230 | 3721 | H&K MP5 A2 | `Weapon` | `h_k_mp5_a2_3721.json` |
| 2231 | 3760 | SITES Spectre M4 | `Weapon` | `sites_spectre_m4_3760.json` |

## 6. Контроль полноты

- Все 2231 записи манифеста включены, без повторяющихся TypeID.
- Все 95 категорий включены, даже если в них нет собственных предметов.
- Число предметов по каждому ItemClass совпадает с манифестом.
- Категории сохранены без перегруппировки; исходные файлы проекта не изменялись.
