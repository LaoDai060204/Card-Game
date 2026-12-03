# MDPro3 · Battle Spirits CrossOver

Open the project with Unity **6000.0.24f1** on Windows x64, then open `Assets/Scenes/Boot.unity`. In Addressables Play Mode Script select **Use Asset Database** for source prefabs. The native MDPro3 Servants host the CrossOver interface and seven-step Battle Spirits matches.

Read [the Unity wiring guide](CROSSOVER_UNITY.md) for assets, input, card rendering and Inspector references. The deck catalog contains 62 reviewed cards in four example decks. Core, duel presentation, replay and LAN were adapted from the repository's Battle Spirits integration at fbffa9d14. The notes below document the English MDPro3 baseline.

## MDPro3

A new version of YGOPro in Unity with MasterDuel Assets.

Unity version: 6000.0.24f1

The recovered English project is on **`fix/mdpro3-english-repair-20261117`**.
Its source is `backup/2026-11-15-before-card-review-publication` at
`2c7fd2ee7`, the last MDPro3 English commit before
`mdpro3-english` was changed into a Battle Spirits application. This tree keeps
the Yu-Gi-Oh! game and repairs its startup, connection, download and Puzzle paths.
See [recovery and verification](ENGLISH_REPAIR.md) for commands and limitations.

The original English restoration uses the **MDPro3 1.4.7** snapshot
from before Vietnamese localization. UI, card and prerelease languages default
to English. Known URP/texture compatibility settings are retained; optimization
and a new Battle Spirits conversion are deferred. See [restore notes](RESTORE_ENGLISH.md)
for the exact baseline, backup, preserved branches and validation limits.

The deep English migration also converts application comments, Editor menus,
lookup keys and authored prefab text to English. Legacy input keys and original
multilingual card/locale data remain compatible. See [English migration details](ENGLISH_MIGRATION.md).

### Other required folders

* Platforms: https://code.mycard.moe/sherry_chaos/mdpro3-assetbundles
* Picture/Art: https://code.mycard.moe/mycard/hd-arts
* Picture/Closeup: https://code.mycard.moe/mycard/ygopro2-closeup
* Picture/DIY: You can find it from the released MDPro3
* Sound: https://code.moenext.com/mycard/mdpro3-sound

### Tools

* DumpShaders: Used for replacement during built-in assets packaging.
* YGO Classes: Used to compile dependencies from YGOPro in this project.
* Translations: python scripts used to split translation.csv to translation.conf.
* QuickBMS: decrypt IDS\_ITEM.bytes(names of items in Master Duel) and IDS\_ITEMDESC.bytes(descriptions of items in Master Duel);

### For Contributors:

* If you want to edit in-game translations, please visit https://docs.google.com/spreadsheets/d/1BbSTxgobDqLyHL7De6uFSqfGiK9WIH3no5fQPW2Xwls/edit?usp=sharing.
* If you want to edit bot.conf(Windbot), please edit it on YGOMobile(https://github.com/fallenstardust/YGOMobile-cn-ko-en), this project copy these files from it.

### Unity Notes:

Unity 6000.32f1 Crashes when loading the following Assetbundles:
fxp\_HL\_EXdeck\_001 (Material 2020.3.48f1)
PlayableGuide\_C001\_Far
PlayableGuide\_C001\_Far\_Mat13
PlayableGuide\_C001\_Near
PlayableGuide\_C001\_Near\_Mat13


The CID startup-data fix ships `Data/cards_Lite.json`, so opening mates/items
does not require a separately downloaded full `cards.json`. See
[runtime mapping data and verification](Tools/RuntimeData/README.md).

WindBot also fits long names into the existing PlayerInfo field without changing
the selected bot/deck. See [handshake fix and test limits](Tools/RuntimeData/WINDBOT_HANDSHAKE.md).

Optional news/avatar images now fail gracefully: English news keeps its title
and link over a local fallback when the upstream thumbnail is unavailable. See
[remote image diagnostics and validation](Tools/RuntimeData/REMOTE_IMAGES.md).
