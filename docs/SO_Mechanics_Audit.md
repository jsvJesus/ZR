# SO Mechanics Audit — ZoneReborn

Дата: 26.12.2026. Источник: [jsvJesus/ZR, feature/terrain-import, sdk/scripts](https://github.com/jsvJesus/ZR/tree/feature/terrain-import/sdk/scripts).

## Объём и ограничения

Это предварительный реестр игровых компонентов, а не завершённый построчный аудит всех файлов. Повторно получены рекурсивные деревья client, common, db, entity_defs и user_data_object_defs. В client — 3543 записи дерева, в common — 5420, в entity_defs — 340, в user_data_object_defs — 88, в db — 2. После исключения Lib и визуальных данных найдено 1382 клиентских и 446 общих файлов .pyc_dis/.pyc_dis_failed, 338 определений сущностей, 87 определений UDO и один декомпилированный файл db. Это не число механик. В таблице ниже отобраны игровые компоненты; вспомогательные файлы, дубликаты байткода, сторонние библиотеки и основная масса конфигураций не расписаны индивидуально.

**К** — прочитан фрагмент декомпилированного кода; **Н** — назначение предварительно определено по имени/пути, требуется чтение содержимого. Даже К не доказывает наличие полной серверной реализации. Файлы .def — контракты, а не сами серверные реализации. В предыдущей попытке чтения .def обнаружена проблема кодировки. Полное сопоставление с C# не выполнено, поэтому отсутствие механики в ZoneReborn не утверждается. Локальный Roadmap использован для предварительной сверки ниже.

Все пути в таблицах относительны `sdk/scripts/`. Номер — порядковый номер записи, а не TypeID.

## Что проверить прежде всего перед очисткой каталога

| Механика | Предварительная сверка с Roadmap | Почему важно |
|---|---|---|
| Разделка и скорость обыска | Обыск предусмотрен; отдельные множители ножа, состояния и перков требуют сверки | Не удалить ножи и связанные параметры |
| Качество и история ремонта | Требует отдельной проверки | Один TypeID может иметь различные состояния экземпляров |
| Жидкости и переливание | Требует отдельной проверки | Не смешивать определение предмета и содержимое экземпляра |
| Амулеты | Требует отдельной проверки | Связи материалов, артефактов, слотов и эффектов |
| QTE извлечения артефактов | Требует отдельной проверки | Батареи, износ, интерфейс и действия устройства |
| Крафт с инструментами и шансом | Требует отдельной проверки | Зависимости рецептов и инструментов от TypeID |
| Отмена действий | Уже предусмотрена Roadmap (анимации расходников, обыск и сбор) | Общий механизм отмены и блокировок стоит сверить |
| Знания, перки и способности | Уже предусмотрены Roadmap | Проверить конкретные зависимости от предметов |
| Улучшения и расцветки экземпляров | Требует отдельной проверки | Не создавать новый TypeID для каждого цвета без необходимости |
| Условные и зависимые эффекты | Требует сверки с существующим движком эффектов | Единая система расходников, аномалий и экипировки |

Не удалять предметы без проверки ссылок в рецептах, эффектах, квестах, спавне, торговле, совместимости и стартовой экипировке. PvP-статистику в Equipment не добавлять. Приоритеты здесь — предложения, не изменения Roadmap.

## Реестр файлов


### Подтверждено чтением кода

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 1 | `common/Butchering.pyc_dis` | Расчёт времени разделки и обыска | Нож, его состояние и перки изменяют скорость разделки; отдельные множители обыска контейнера и поиска (К) |
| 2 | `common/QualityDistribution.pyc_dis` | Распределения качества товара | Случайная исходная прочность и число ремонтов для разных классов качества (К) |
| 3 | `common/DrawWellUtil.pyc_dis` | Конфигурация источников жидкости | Чистая и грязная вода, яд, топливо; время питья и переливания (К) |
| 4 | `common/cooking_item_by_effect.pyc_dis` | Выбор результата приготовления | Тип результата определяется основным эффектом и признаком отравления (К) |
| 5 | `common/EffectsFormulas.pyc_dis` | Формулы эффектов | Стаки, длительность, сопротивления зон тела, условное взаимодействие эффектов и убывающая отдача (К) |
| 6 | `common/Respawn.pyc_dis` | Таймеры возрождения | Отдельные таймеры ожидания, выбора, лежачего состояния и захвата базы; правила целиком не проверены (К) |
| 7 | `common/amulets_utils.pyc_dis` | Обёртка экземпляра амулета | Слоты материалов и артефактов, суммарная мощность; дополнительные свойства экземпляра (К) |
| 8 | `common/WorkbenchUtil.pyc_dis` | Типы верстаков и расчёт шанса крафта | Механический, паяльный, лабораторный и амулетный верстаки; инструменты и перки влияют на шанс (К) |
| 9 | `common/complex_item_serialize.pyc_dis` | Кодирование изменяемых параметров предмета | Улучшения оружия, исходные улучшения, два цвета, эмблема; не полная сериализация инвентаря (К) |
| 10 | `client/ArtefactExtractor.pyc_dis` | Клиентская мини-игра извлечения | QTE, подготовка, батарея, периодический износ устройства, звуки (К) |
| 11 | `client/PlayerActionCanceler.pyc_dis` | Управление прерыванием действий | Отмена текущего действия, теги, уведомления, блокировки отмены (К) |
| 12 | `client/thermal_trap.pyc_dis` | Визуальный эффект вертолёта | Частицы тепловой ловушки; не доказательство механики ловушки для игрока (К) |

### Персонаж и выживание

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 13 | `client/Bleeding.pyc_dis` | Кровотечение | Состояние кровопотери (Н) |
| 14 | `client/BurnInterface.pyc_dis` | Горение | Огненные состояния персонажа (Н) |
| 15 | `client/Woundable.pyc_dis` | Ранения | Обработка повреждений и ран (Н) |
| 16 | `client/health_danger.pyc_dis` | Индикация опасности для здоровья | Предупреждения игроку (Н) |
| 17 | `client/Characteristics.pyc_dis` | Характеристики | Параметры персонажа (Н) |
| 18 | `client/Character.pyc_dis` | Персонаж | Состояние и поведение (Н) |
| 19 | `client/Radiometer.pyc_dis` | Радиометр | Измерение радиации (Н) |
| 20 | `client/RadioGadget.pyc_dis` | Радиоустройство | Использование радио (Н) |
| 21 | `client/BinocularDevice.pyc_dis` | Бинокль | Наблюдение через оптику (Н) |
| 22 | `client/GadgetDevice.pyc_dis` | Гаджеты | Работа активных устройств (Н) |
| 23 | `client/DressInterface.pyc_dis` | Одежда | Экипирование и внешний вид (Н) |
| 24 | `client/Soakable.pyc_dis` | Намокание | Состояние намокания (Н) |
| 25 | `client/Gestures.pyc_dis` | Жесты | Социальные анимации (Н) |
| 26 | `client/UsingItemAnimation.pyc_dis` | Анимации предметов | Использование расходников и устройств (Н) |
| 27 | `client/player_movement.pyc_dis` | Движение | Управление перемещением (Н) |
| 28 | `client/player_speed_settings.pyc_dis` | Скорость | Настройки движения (Н) |
| 29 | `client/avatar_jump.pyc_dis` | Прыжок | Прыжки персонажа (Н) |
| 30 | `client/climb.pyc_dis` | Лазание | Преодоление препятствий (Н) |
| 31 | `client/climb_watcher.pyc_dis` | Контроль лазания | Отслеживание состояния лазания (Н) |
| 32 | `client/VerticalLadder.pyc_dis` | Лестница | Вертикальное перемещение (Н) |
| 33 | `client/autorunner.pyc_dis` | Автобег | Автоматическое движение (Н) |
| 34 | `client/hand_control.pyc_dis` | Управление руками | Состояния рук и взаимодействия (Н) |
| 35 | `client/candle_user.pyc_dis` | Свеча | Использование источника света (Н) |
| 36 | `client/Headlight.pyc_dis` | Налобный фонарь | Персональное освещение (Н) |
| 37 | `client/user_fire_place.pyc_dis` | Костёр | Взаимодействие с огнём (Н) |
| 38 | `client/UserFire.pyc_dis` | Огонь игрока | Игровой источник огня (Н) |
| 39 | `client/DrawWell.pyc_dis` | Источник жидкости | Питьё и переливание (Н) |
| 40 | `client/FootPrinter.pyc_dis` | Следы | Визуальные следы перемещения (Н) |
| 41 | `client/EntityHealthBar.pyc_dis` | Полоса здоровья сущности | Индикация здоровья (Н) |
| 42 | `client/AvatarTrackers.pyc_dis` | Трекеры персонажей | Отслеживание сущностей (Н) |

### Предметы, крафт и баланс

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 43 | `common/Items.pyc_dis` | Каталог предметов | Определения типов предметов (Н) |
| 44 | `common/ItemsUtils.pyc_dis_failed` | Утилиты предметов | Операции с предметами; декомпиляция неуспешна (Н) |
| 45 | `common/ItemCategories.pyc_dis` | Категории | Классификация предметов (Н) |
| 46 | `common/ItemMaterialsData.pyc_dis` | Материалы | Состав и материалы предметов (Н) |
| 47 | `common/ItemHolderCommon.pyc_dis` | Держатель предметов | Общие правила хранения (Н) |
| 48 | `common/EquipSlotsConfigs.pyc_dis` | Слоты экипировки | Ограничения слотов (Н) |
| 49 | `common/ClothAttachSlotsConfig.pyc_dis` | Крепления одежды | Дополнительные слоты одежды (Н) |
| 50 | `common/RandomItems.pyc_dis` | Случайные предметы | Генерация предметов (Н) |
| 51 | `common/grades_utils.pyc_dis` | Улучшения | Градации улучшений предметов (Н) |
| 52 | `common/cloth_paint_utils.pyc_dis` | Покраска | Изменение расцветки (Н) |
| 53 | `common/ColouriseColors.pyc_dis` | Цвета | Палитра расцветок (Н) |
| 54 | `common/DyeConstant.pyc_dis_failed` | Красители | Константы покраски; декомпиляция неуспешна (Н) |
| 55 | `common/WeaponWorkbenchUtils.pyc_dis` | Оружейный верстак | Настройка и улучшения оружия (Н) |
| 56 | `common/water_types.pyc_dis` | Типы жидкости | Классификация жидкостей (Н) |
| 57 | `common/TransformDroppedConst.pyc_dis` | Преобразование выброшенных предметов | Конфигурация преобразований (Н) |
| 58 | `common/Balance.pyc_dis` | Баланс | Общие параметры баланса (Н) |
| 59 | `common/RestrictionsUtils.pyc_dis` | Ограничения | Проверки доступности действий (Н) |
| 60 | `common/Durations.pyc_dis` | Длительности | Временные параметры (Н) |
| 61 | `common/Possibility.pyc_dis` | Допустимость | Проверки возможностей (Н) |
| 62 | `common/BoosterConfigParser.pyc_dis` | Бустеры | Разбор конфигурации бонусов (Н) |
| 63 | `common/game_items/game_catalog_reader.pyc_dis` | Чтение каталога | Загрузка определений предметов (Н) |
| 64 | `common/game_items/item_constants.pyc_dis` | Константы каталога | Типы и параметры предметов (Н) |

### Инвентарь и взаимодействие

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 65 | `client/Inventory.pyc_dis_failed` | Инвентарь | Основной клиентский модуль; декомпиляция неуспешна (Н) |
| 66 | `client/InventoryPositions.pyc_dis` | Позиции предметов | Размещение в инвентаре (Н) |
| 67 | `client/InventoryNames.pyc_dis` | Имена инвентарей | Типы и названия хранилищ (Н) |
| 68 | `client/AvatarItemHolder.pyc_dis` | Предметы персонажа | Инвентарь персонажа (Н) |
| 69 | `client/ItemHolder.pyc_dis` | Держатель предметов | Работа с содержимым (Н) |
| 70 | `client/Lootable.pyc_dis` | Обыскиваемая сущность | Получение лута (Н) |
| 71 | `client/DroppedItem.pyc_dis` | Выброшенный предмет | Предметы в мире (Н) |
| 72 | `client/Container.pyc_dis` | Контейнер | Обыск и содержимое (Н) |
| 73 | `client/ContainerSpawnerArea.pyc_dis` | Область контейнеров | Размещение контейнеров (Н) |
| 74 | `client/ContainerTrap.pyc_dis` | Контейнер-ловушка | Опасный контейнер (Н) |
| 75 | `client/TransformDroppedBox.pyc_dis` | Преобразуемый ящик | Изменение выброшенного объекта (Н) |
| 76 | `client/MovableBox.pyc_dis` | Перемещаемый ящик | Манипуляция объектом (Н) |
| 77 | `client/BoxMover.pyc_dis` | Перемещение ящиков | Управление перемещением (Н) |
| 78 | `client/InteractiveObject.pyc_dis` | Интерактивный объект | Общие действия с миром (Н) |
| 79 | `client/interactor_user.pyc_dis` | Пользователь взаимодействия | Обработка интеракций (Н) |
| 80 | `client/ItemsTrigger.pyc_dis` | Триггер предметов | Условия по предметам (Н) |
| 81 | `client/UseFakeItemTrigger.pyc_dis` | Триггер условного предмета | Сценарное использование (Н) |
| 82 | `client/craft_user.pyc_dis` | Крафт игрока | Клиентское взаимодействие с изготовлением (Н) |
| 83 | `client/Workbench.pyc_dis` | Верстак | Изготовление предметов (Н) |
| 84 | `client/WeaponWorkbench.pyc_dis` | Оружейный верстак | Работа с оружием (Н) |
| 85 | `client/item_info_text_generator.pyc_dis` | Описание предмета | Формирование текста характеристик (Н) |
| 86 | `client/StoreHouse.pyc_dis_failed` | Хранилище | Клиентский склад; декомпиляция неуспешна (Н) |

### Бой

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 87 | `common/weapon.pyc_dis` | Общие правила оружия | Оружейная система (Н) |
| 88 | `common/weapon_attachment.pyc_dis` | Модули оружия | Крепления и модификации (Н) |
| 89 | `common/FiringDefs.pyc_dis` | Определения стрельбы | Типы урона и зоны тела (Н) |
| 90 | `common/Config/Damage.pyc_dis` | Конфигурация урона | Параметры повреждений (Н) |
| 91 | `common/Config/Throwing.pyc_dis` | Конфигурация бросков | Метательные действия (Н) |
| 92 | `common/recoil_and_spread_table.pyc_dis` | Отдача и разброс | Настройки точности (Н) |
| 93 | `common/scope_reticle_settings.pyc_dis` | Прицельные сетки | Настройка оптики (Н) |
| 94 | `common/melee_avatar_skill/melee_conf.pyc_dis` | Настройки ближнего боя | Параметры атак (Н) |
| 95 | `common/melee_avatar_skill/melee_skill.pyc_dis` | Навык ближнего боя | Логика ближнего боя (Н) |
| 96 | `common/validate_shells.pyc_dis` | Проверка снарядов | Валидация боеприпасов (Н) |
| 97 | `client/ArmorCollider.pyc_dis` | Коллайдер брони | Зоны попаданий (Н) |
| 98 | `client/collision_weapon_detect.pyc_dis` | Коллизия оружия | Взаимодействие оружия с окружением (Н) |
| 99 | `client/clweapon.pyc_dis` | Клиентское оружие | Оружейное поведение (Н) |
| 100 | `client/edit_weapon.pyc_dis` | Редактирование оружия | Настройка модулей (Н) |
| 101 | `client/transform_weapon.pyc_dis` | Трансформация оружия | Изменение состояния модели (Н) |
| 102 | `client/effect_weapon_control.pyc_dis` | Эффекты оружия | Визуальные эффекты (Н) |
| 103 | `client/avatar_melee.pyc_dis` | Ближний бой аватара | Атаки персонажа (Н) |
| 104 | `client/player_melee.pyc_dis` | Ближний бой игрока | Управление атаками (Н) |
| 105 | `client/Damager.pyc_dis` | Наносящая урон сущность | Взаимодействие с повреждениями (Н) |
| 106 | `client/Victim.pyc_dis` | Получатель урона | Обработка попаданий (Н) |
| 107 | `client/Grenade.pyc_dis` | Граната | Метательный игровой предмет (Н) |
| 108 | `client/Throwable.pyc_dis` | Метательный объект | Общий интерфейс броска (Н) |
| 109 | `client/Thrower.pyc_dis` | Бросающий персонаж | Управление броском (Н) |
| 110 | `client/GunPoint.pyc_dis` | Огневая точка | Стационарное оружие (Н) |
| 111 | `client/Turret.pyc_dis` | Турель | Игровая огневая установка (Н) |

### Эффекты, прогрессия и знания

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 112 | `common/EffectData.pyc_dis` | Данные эффектов | Определения состояний (Н) |
| 113 | `common/EffectUtils.pyc_dis` | Утилиты эффектов | Операции с эффектами (Н) |
| 114 | `common/EffectsReader.pyc_dis` | Чтение эффектов | Загрузка конфигурации (Н) |
| 115 | `common/Config/Effects.pyc_dis` | Настройки эффектов | Правила эффектов (Н) |
| 116 | `common/data/effects.pyson` | Каталог эффектов | Набор определений эффектов (Н) |
| 117 | `common/data/effects_deleted.pyson` | Удалённые эффекты | Исторические данные; не считать активными (Н) |
| 118 | `common/Stats.pyc_dis` | Статистики | Параметры персонажа (Н) |
| 119 | `common/StatChanges.pyc_dis` | Изменения параметров | Модификация характеристик (Н) |
| 120 | `common/Config/Skills.pyc_dis` | Настройки навыков | Параметры прогрессии (Н) |
| 121 | `common/Knowledges.pyson` | Каталог знаний | Знания персонажа (Н) |
| 122 | `common/knowledge/knowledge_parser.pyc_dis` | Разбор знаний | Загрузка знаний (Н) |
| 123 | `common/knowledge/knowledge_mask_updater.pyc_dis` | Маска знаний | Обновление изученных знаний (Н) |
| 124 | `common/perks_system/perks.pyson` | Каталог перков | Дерево навыков (Н) |
| 125 | `common/perks_system/clan_perks.pyson` | Клановые перки | Коллективные навыки (Н) |
| 126 | `common/perks_system/actions_utils.pyc_dis` | Действия перков | Модификаторы механик (Н) |
| 127 | `common/perks_system/common_perk_user.pyc_dis` | Пользователь перков | Общая логика навыков (Н) |
| 128 | `common/perks_system/perks_parser.pyc_dis` | Разбор перков | Чтение дерева (Н) |
| 129 | `common/rep_utils.pyc_dis` | Репутация | Операции с репутацией (Н) |
| 130 | `common/RolePlay.pyc_dis` | Ролевые правила | Ролевое взаимодействие (Н) |

### Мир, аномалии и NPC

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 131 | `entity_defs/Anomaly.def` | Аномалия | Игровая опасность (Н) |
| 132 | `entity_defs/AnomalyField.def` | Поле аномалий | Область аномалий (Н) |
| 133 | `entity_defs/AnomalySpawner.def` | Генератор аномалий | Появление аномалий (Н) |
| 134 | `entity_defs/AnomalySpawnerArea.def` | Область генерации | Размещение аномалий (Н) |
| 135 | `entity_defs/DamageZone.def` | Зона урона | Территориальное воздействие (Н) |
| 136 | `entity_defs/ZoneEffects.def` | Зональные эффекты | Эффекты при нахождении в зоне (Н) |
| 137 | `entity_defs/ZoneWeather.def` | Погода зоны | Локальные погодные настройки (Н) |
| 138 | `entity_defs/ZonePVPRules.def` | Правила PvP зоны | Безопасные и боевые территории (Н) |
| 139 | `entity_defs/GuardedZone.def` | Охраняемая зона | Охрана территории (Н) |
| 140 | `entity_defs/NoRespawnArea.def` | Запрет возрождения | Ограничения территории (Н) |
| 141 | `entity_defs/MushroomGrowth.def` | Рост грибов | Возобновляемый сбор ресурсов (Н) |
| 142 | `entity_defs/ItemSpawner.def` | Генератор предметов | Появление лута (Н) |
| 143 | `entity_defs/ItemSpawnerArea.def` | Область генерации предметов | Распределение лута (Н) |
| 144 | `entity_defs/ContainerSpawnerArea.def` | Генератор контейнеров | Появление контейнеров (Н) |
| 145 | `entity_defs/LootTrapSpawner.def` | Генератор ловушек лута | Опасности при поиске лута (Н) |
| 146 | `entity_defs/MobTrap.def` | Ловушка существ | Ловушки для мутантов (Н) |
| 147 | `entity_defs/MobTrapSpawner.def` | Генератор ловушек | Размещение ловушек (Н) |
| 148 | `entity_defs/HunterManager.def` | Управление охотой | Охотничья система (Н) |
| 149 | `entity_defs/Creature.def` | Существо | Мутанты и животные (Н) |
| 150 | `entity_defs/CreatureBoss.def` | Босс | Особые противники (Н) |
| 151 | `entity_defs/MobSpawnArea.def` | Зона появления существ | Спавн мутантов (Н) |
| 152 | `entity_defs/MobSpawnPoint.def` | Точка появления | Спавн существа (Н) |
| 153 | `entity_defs/MortalMobSpawner.def` | Генератор смертных существ | Появление противников (Н) |
| 154 | `entity_defs/NPC.def` | NPC | Неигровой персонаж (Н) |
| 155 | `entity_defs/NPCPoint.def` | Точка NPC | Размещение NPC (Н) |
| 156 | `entity_defs/NPCReinforcement.def` | Подкрепление NPC | Появление подкреплений (Н) |
| 157 | `entity_defs/MobAttackEvent.def` | Нападение существ | Мировое событие (Н) |
| 158 | `entity_defs/OpenWorldEventManager.def` | Менеджер мировых событий | Динамические события (Н) |
| 159 | `entity_defs/OpenWorldEventPlace.def` | Место мирового события | Точки событий (Н) |
| 160 | `entity_defs/SeasonEventManager.def` | Сезонные события | Временные активности (Н) |
| 161 | `entity_defs/SeasonEventScenario.def` | Сценарий сезона | Условия и фазы событий (Н) |
| 162 | `entity_defs/TimeEntity.def` | Временная сущность | Объекты по времени (Н) |
| 163 | `entity_defs/Door.def` | Дверь | Интерактивные двери (Н) |
| 164 | `entity_defs/PortalEntity.def` | Портал | Переходы (Н) |
| 165 | `entity_defs/Teleport.def` | Телепорт | Перемещение между точками (Н) |
| 166 | `entity_defs/SpaceBuildManager.def` | Менеджер строительства пространства | Строительство; назначение требует проверки (Н) |
| 167 | `entity_defs/SpaceBuildRoom.def` | Комната строительства | Строительство в отдельном пространстве; требует проверки (Н) |
| 168 | `entity_defs/Sandbag.def` | Мешки с песком | Объекты укрытий (Н) |
| 169 | `entity_defs/VerminSpawner.def` | Генератор мелких существ | Фауна (Н) |
| 170 | `entity_defs/interfaces/Brain_AggressiveInterface.def` | Агрессивное поведение | AI атаки (Н) |
| 171 | `entity_defs/interfaces/Brain_FearInterface.def` | Страх | AI избегания (Н) |
| 172 | `entity_defs/interfaces/Brain_FollowerInterface.def` | Следование | AI сопровождения (Н) |
| 173 | `entity_defs/interfaces/Brain_PromenadeInterface.def` | Прогулка | AI свободного движения (Н) |
| 174 | `entity_defs/interfaces/Brain_ShooterInterface.def` | Стрелковое поведение | AI боя (Н) |
| 175 | `entity_defs/interfaces/Brain_ShooterInterface2.def` | Стрелковое поведение 2 | Вариант AI боя (Н) |
| 176 | `entity_defs/interfaces/Brain_ShooterInterface3.def` | Стрелковое поведение 3 | Вариант AI боя (Н) |
| 177 | `entity_defs/interfaces/Brain_TargeterInterface.def` | Выбор цели | AI поиска цели (Н) |
| 178 | `entity_defs/interfaces/Brain_ThinkerInterface.def` | Принятие решений | AI логика (Н) |
| 179 | `entity_defs/interfaces/Brain_WaypointInterface.def` | Маршрут | AI патрулирования (Н) |
| 180 | `entity_defs/interfaces/AttackRing.def` | Кольцо атаки | Позиционирование атакующих; требует проверки (Н) |
| 181 | `entity_defs/interfaces/NPCGroup.def` | Группа NPC | Групповое поведение (Н) |
| 182 | `entity_defs/interfaces/SpawnerLivePeriod.def` | Период жизни генератора | Временные ограничения спавна (Н) |
| 183 | `entity_defs/interfaces/GunCooler.def` | Охлаждение оружия | Температурная механика; формулы не проверены (Н) |

### Социальные системы и экономика

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 184 | `entity_defs/Party.def` | Группа | Объединение игроков (Н) |
| 185 | `entity_defs/BarterManager.def` | Обмен | Передача предметов между игроками (Н) |
| 186 | `entity_defs/BulletinBoard.def` | Доска объявлений | Публикация объявлений (Н) |
| 187 | `entity_defs/ClanBulletinBoard.def` | Клановые объявления | Набор и объявления кланов (Н) |
| 188 | `entity_defs/ClanManager.def` | Кланы | Управление объединениями (Н) |
| 189 | `entity_defs/ClanDecoration.def` | Декор клана | Оформление территории (Н) |
| 190 | `entity_defs/GiftManager.def` | Подарки | Передача подарков (Н) |
| 191 | `entity_defs/MessageManager.def` | Сообщения | Обмен сообщениями (Н) |
| 192 | `entity_defs/MegaphoneManager.def` | Мегафон | Широковещательные сообщения (Н) |
| 193 | `entity_defs/Shop.def` | Магазин | Торговля (Н) |
| 194 | `entity_defs/BaseToCapture.def` | Захватываемая база | Контроль территории (Н) |
| 195 | `entity_defs/BaseFlagToCapture.def` | Флаг базы | Захват флага (Н) |
| 196 | `entity_defs/BaseToCaptureAmmoExit.def` | Объект снабжения базы | Боеприпасы базы; требуется проверка (Н) |
| 197 | `entity_defs/BaseToCaptureAttackSpawner.def` | Спавн атакующих | Нападение на базу (Н) |
| 198 | `entity_defs/interfaces/ClanWarehouse.def` | Склад клана | Общее хранилище (Н) |
| 199 | `entity_defs/interfaces/ClanReward.def` | Клановые награды | Награды кланов (Н) |
| 200 | `entity_defs/interfaces/GlobalWareHouse.def` | Глобальный склад | Хранилище между территориями (Н) |
| 201 | `entity_defs/interfaces/StoreHouse.def` | Склад | Хранение предметов (Н) |
| 202 | `entity_defs/interfaces/Mailable.def` | Почта | Почтовые операции (Н) |
| 203 | `entity_defs/interfaces/Friend.def` | Друзья | Социальные связи (Н) |
| 204 | `entity_defs/interfaces/Buyer.def` | Покупатель | Покупка предметов (Н) |
| 205 | `entity_defs/interfaces/Seller.def` | Продавец | Продажа предметов (Н) |
| 206 | `entity_defs/interfaces/Trader.def` | Торговец | Торговые операции (Н) |
| 207 | `entity_defs/interfaces/ClothPaintInterface.def` | Покраска одежды | Кастомизация предметов (Н) |
| 208 | `entity_defs/interfaces/MapNotesHolder.def` | Заметки карты | Пользовательские отметки (Н) |
| 209 | `entity_defs/interfaces/ReturnHomelandInterface.def` | Возвращение домой | Перемещение; условия не проверены (Н) |
| 210 | `entity_defs/interfaces/RolePlayer.def` | Ролевой интерфейс | Ролевые действия (Н) |
| 211 | `entity_defs/interfaces/RepUser.def` | Репутация | Репутация игрока (Н) |
| 212 | `entity_defs/interfaces/PerkUser.def` | Перки | Навыки игрока (Н) |
| 213 | `entity_defs/interfaces/KnowledgeUser.def` | Знания | Изученные знания (Н) |
| 214 | `entity_defs/AchivsController.def` | Достижения | Управление достижениями (Н) |
| 215 | `entity_defs/AbilTrenEntity.def` | Тренер способностей | Обучение (Н) |
| 216 | `entity_defs/School.def` | Школа | Обучение игрока (Н) |

### Квесты и подземелья

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 217 | `entity_defs/QuestEntity.def` | Квестовая сущность | Объект задания (Н) |
| 218 | `entity_defs/QuestObject.def` | Квестовый объект | Взаимодействие с заданием (Н) |
| 219 | `entity_defs/QuestScenario.def` | Квестовый сценарий | Сценарная логика (Н) |
| 220 | `entity_defs/CompoundQuestHost.def` | Составной квест | Координация частей задания (Н) |
| 221 | `entity_defs/CompoundQuestStarter.def` | Старт составного квеста | Запуск задания (Н) |
| 222 | `entity_defs/MassQuestObject.def` | Массовый квест | Объект коллективного задания (Н) |
| 223 | `entity_defs/MassQuestsManager.def` | Массовые задания | Координация заданий (Н) |
| 224 | `entity_defs/InstanceEntrance.def` | Вход в инстанс | Отдельная игровая область (Н) |
| 225 | `entity_defs/InstanceSpace.def` | Инстанс | Экземпляр пространства (Н) |
| 226 | `entity_defs/InstanceSpaceManager.def` | Менеджер инстансов | Управление экземплярами (Н) |
| 227 | `entity_defs/DungeonsManager.def` | Подземелья | Управление сценариями (Н) |
| 228 | `entity_defs/DungeonsSpace.def` | Пространство подземелья | Отдельная локация (Н) |
| 229 | `entity_defs/DungeonEntrance.def` | Вход | Доступ в подземелье (Н) |
| 230 | `entity_defs/DungeonHub.def` | Хаб подземелья | Связующая область (Н) |
| 231 | `entity_defs/DungeonPhase.def` | Фаза | Этап прохождения (Н) |
| 232 | `entity_defs/DungeonCheckpoint.def` | Контрольная точка | Прогресс прохождения (Н) |
| 233 | `entity_defs/DungeonStateSave.def` | Сохранение состояния | Сохранение сценария (Н) |
| 234 | `entity_defs/DungeonFail.def` | Провал | Условие неудачи (Н) |
| 235 | `entity_defs/DungeonBossCommander.def` | Управление боссом | Сценарий босса (Н) |
| 236 | `entity_defs/DungeonButton.def` | Кнопка | Сценарное взаимодействие (Н) |
| 237 | `entity_defs/DungeonDoor.def` | Дверь | Сценарная дверь (Н) |
| 238 | `entity_defs/DungeonCounter.def` | Счётчик | Условия прогресса (Н) |
| 239 | `entity_defs/DungeonTimer.def` | Таймер | Ограничение по времени (Н) |
| 240 | `entity_defs/DungeonRandomTimer.def` | Случайный таймер | Вариативность времени (Н) |
| 241 | `entity_defs/DungeonRandomiser.def` | Рандомизатор | Вариативность сценария (Н) |
| 242 | `entity_defs/DungeonItemSpawner.def` | Спавн предметов | Сценарный лут (Н) |
| 243 | `entity_defs/DungeonNPCSpawner.def` | Спавн NPC | Сценарные противники (Н) |
| 244 | `entity_defs/DungeonNPCWayChanger.def` | Смена маршрута NPC | Сценарное управление AI (Н) |
| 245 | `entity_defs/DungeonMessage.def` | Сообщение | Сценарные уведомления (Н) |
| 246 | `entity_defs/DungeonSoundNode.def` | Звук | Сценарное аудио (Н) |
| 247 | `entity_defs/DungeonModelSFX.def` | Эффект модели | Сценарные визуальные эффекты (Н) |
| 248 | `entity_defs/StoriesEntity.def` | История | Сюжетные объекты (Н) |
| 249 | `entity_defs/interfaces/StoriesListener.def` | Слушатель историй | Сюжетные события (Н) |

### Транспорт

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 250 | `entity_defs/Transport.def` | Транспорт | Перевозки (Н) |
| 251 | `entity_defs/TransportManager.def` | Менеджер транспорта | Управление перевозками (Н) |
| 252 | `entity_defs/TransportBell.def` | Звонок транспорта | Вызов или сигнал; требуется проверка (Н) |
| 253 | `entity_defs/Draisine.def` | Дрезина | Рельсовый транспорт (Н) |
| 254 | `entity_defs/Cabman.def` | Перевозчик | Услуги перевозки (Н) |
| 255 | `entity_defs/Cabmancar.def` | Машина перевозчика | Транспортная сущность (Н) |
| 256 | `entity_defs/Helicopter.def` | Вертолёт | Воздушный транспорт (Н) |
| 257 | `entity_defs/BattleHeli.def` | Боевой вертолёт | Игровая боевая сущность (Н) |
| 258 | `entity_defs/PhysicTransport.def` | Физический транспорт | Физическое перемещение (Н) |
| 259 | `entity_defs/BorderCheckpoint.def` | КПП | Контроль переходов (Н) |
| 260 | `entity_defs/CrossingControl.def` | Контроль переезда | Управление переходом (Н) |
| 261 | `entity_defs/CrossingCarriage.def` | Транспорт переезда | Перевозка (Н) |
| 262 | `entity_defs/Airport.def` | Аэропорт | Транспортная инфраструктура (Н) |
| 263 | `entity_defs/AirportManager.def` | Менеджер аэропорта | Управление транспортом (Н) |
| 264 | `entity_defs/CargoZone.def` | Грузовая зона | Грузовые взаимодействия (Н) |
| 265 | `entity_defs/interfaces/Timetable.def` | Расписание | Временные маршруты (Н) |
| 266 | `entity_defs/interfaces/Vehicle.def` | Транспортное средство | Общие свойства транспорта (Н) |

### Редактор мира и объекты

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 267 | `user_data_object_defs/AnomalyTeleportPoint.def` | Точка аномального телепорта | Телепортация аномалией (Н) |
| 268 | `user_data_object_defs/AnomalyPoint.def` | Точка аномалии | Размещение аномалий (Н) |
| 269 | `user_data_object_defs/BreakableUDO.def` | Разрушаемый объект | Разрушение декораций (Н) |
| 270 | `user_data_object_defs/BaseSafeZonePoint.def` | Точка безопасной зоны | Настройка безопасной территории (Н) |
| 271 | `user_data_object_defs/BaseTraderPoint.def` | Точка торговца базы | Размещение торговли (Н) |
| 272 | `user_data_object_defs/BaseNPCPoint.def` | Точка NPC базы | Размещение NPC (Н) |
| 273 | `user_data_object_defs/BaseToCaptureGuardZonePoint.def` | Точка зоны охраны | Настройка охраны (Н) |
| 274 | `user_data_object_defs/DoorStateManipulator.def` | Манипулятор двери | Сценарная смена состояния (Н) |
| 275 | `user_data_object_defs/DrawWellUDO.def` | Источник воды | Размещение источника (Н) |
| 276 | `user_data_object_defs/DungeonStart.def` | Старт подземелья | Настройка сценария (Н) |
| 277 | `user_data_object_defs/DungeonObjectUDO.def` | Объект подземелья | Сценарное размещение (Н) |
| 278 | `user_data_object_defs/MobTrapUDO.def` | Ловушка существ | Размещение ловушек (Н) |
| 279 | `user_data_object_defs/NPCSpawnerUDO.def` | Спавнер NPC | Настройка спавна (Н) |
| 280 | `user_data_object_defs/NavMeshUDO.def` | Навигационная сетка | Навигация AI (Н) |
| 281 | `user_data_object_defs/ScriptScene.def` | Сценарная сцена | Постановочные события (Н) |
| 282 | `user_data_object_defs/TriggerLogic.def` | Логика триггера | Связь событий и условий (Н) |
| 283 | `user_data_object_defs/TriggerUDO.def` | Триггер | Зона активации (Н) |
| 284 | `user_data_object_defs/WaypointUDO.def` | Маршрутная точка | Маршруты AI (Н) |
| 285 | `user_data_object_defs/RoadManipulator.def` | Манипулятор дороги | Настройка маршрута (Н) |
| 286 | `user_data_object_defs/CableManipulator.def` | Манипулятор кабеля | Настройка связанного объекта (Н) |
| 287 | `user_data_object_defs/ZoneEffectsUDO.def` | Зона эффектов | Размещение воздействий (Н) |
| 288 | `user_data_object_defs/ZoneWeatherUDO.def` | Погодная зона | Размещение погодных условий (Н) |
| 289 | `user_data_object_defs/WorkbenchUDO.def` | Верстак | Размещение точки крафта (Н) |
| 290 | `user_data_object_defs/SoundNodeUDO.def` | Звуковой узел | Пространственное аудио (Н) |

### Дополнительные интерфейсы

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 291 | `client/soGUI/StorehouseGUI/ItemsPendWin.pyc_dis` | Окно ожидающих предметов | Интерфейс склада; точная логика не проверена (Н) |
| 292 | `client/soGUI/TradeGUI/TradeHint.pyc_dis` | Подсказка торговли | Информация о сделке (Н) |
| 293 | `client/soGUI/TradeGUI/TradePaintScreen.pyc_dis` | Экран покраски | Покраска в интерфейсе торговли (Н) |
| 294 | `client/barter/tradeblock.pyc_dis` | Блок обмена | Интерфейс обмена (Н) |
| 295 | `client/barter/tradeview.pyc_dis` | Представление обмена | Окно обмена (Н) |
| 296 | `client/clanboard_gui/recruit/respond_win.pyc_dis` | Ответ на набор | Отклик в клан (Н) |
| 297 | `client/perks_gui/reset_controller.pyc_dis` | Контроллер сброса перков | Сброс навыков (Н) |
| 298 | `client/perks_gui/workplace/node.pyc_dis` | Узел дерева перков | Визуальное дерево (Н) |
| 299 | `client/journal/dung_tab/hunt_block.pyc_dis` | Блок охоты в журнале | Отображение охоты (Н) |
| 300 | `client/journal/rep_tab/events_group.pyc_dis` | Группа событий репутации | Отображение событий репутации (Н) |
| 301 | `client/Tutorial/EatDrinkPhase.pyc_dis` | Этап еды и питья | Обучение выживанию (Н) |
| 302 | `client/Tutorial/ThrowAnomalyPhase.pyc_dis` | Этап броска в аномалию | Обучение взаимодействию с аномалиями (Н) |

### Системные и исключаемые компоненты

| № | Название файла | За что отвечает | Механика |
|---:|---|---|---|
| 303 | `entity_defs/interfaces/AntiSpeedHack.def` | Интерфейс античита | Контроль скорости; реализация не проверена (Н) |
| 304 | `entity_defs/Account.def` | Аккаунт | Сетевой контракт аккаунта (Н) |
| 305 | `entity_defs/AccountManager.def` | Менеджер аккаунтов | Управление аккаунтами (Н) |
| 306 | `entity_defs/ActionManager.def` | Менеджер действий | Координация действий (Н) |
| 307 | `entity_defs/EventLogManager.def` | Журнал событий | Логирование (Н) |
| 308 | `entity_defs/OnlineManager.def` | Онлайн | Учёт подключений (Н) |
| 309 | `entity_defs/UniqueNameRegistry.def` | Реестр имён | Уникальность имён (Н) |
| 310 | `entity_defs/PvpInstBase.def` | PvP-инстанс | Отдельный режим; не переносить автоматически (Н) |
| 311 | `entity_defs/interfaces/RatingPVPAvatars.def` | PvP-рейтинг | Не добавлять в Equipment (Н) |
| 312 | `entity_defs/interfaces/StatisticAvatar.def` | Статистика персонажа | Не означает необходимость вкладки PvP (Н) |
| 313 | `entity_defs/SteamShopManager.def` | Магазин Steam | Монетизация; вне текущего объёма (Н) |
| 314 | `entity_defs/DonatBaseManager.def` | Донатная система | Не переносить автоматически (Н) |

## Итог
В реестре 314 записей, из них 12 с чтением фрагмента кода. Остальные — предварительная классификация по дереву. Для полного аудита необходимо прочитать все уникальные игровые скрипты, декодировать .def, разобрать конфигурации и сопоставить каждый механизм с актуальными src/ и server/. Репозиторий и Roadmap не изменены.
