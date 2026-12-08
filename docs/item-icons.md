# Item / status / card icon provenance

Personal-use build only. Every PNG below was copied byte-for-byte from the
user-supplied local Workshop download
`reference-mods/3309359288/Texture/` (LoL Equipment, Workshop item
3309359288) into the AIO source tree under a stable slug name. No image was
edited, and these files must not be redistributed or published with the mod;
a public build would need original/replacement art. Hashes are of the
copied file (identical to the source file).

Alias resolutions (per `design-merged-content.md`): Rabadon's Deathcap =
`EQUIP_Banksy_s_Deathcap.png`, Thornmail = `EQUIP_Armor_of_Thorn.png`,
Void Staff = `EQUIP_Abyssal_Scepter.png`, Knight's Vow =
`EQUIP_Knight_s_Sword.png`, Jak'Sho = `EQUIP_Jak_Sho_theProtean.png`,
Black Cleaver/Bloodthirster source files carry the `The_` prefix.

Wiring: item icons via `heroEquipmentIconUrl = "Texture/items/<slug>.png"`
(`EquipmentBlock.cs`); status icons via `statusTextureUrl` on the status
setting objects (`EquipmentSystems.RegisterStatuses`); derived-card covers
via `cardCoverUrl = "Texture/cards/<slug>.png"` (`DerivedCards.cs`).
`mana_cap`, `card_cost_reduction`, and `make_sacrifices` status textures
are copied for completeness but not currently wired to a status.

## Item icons (31 implemented items)

Destination: `src/GodfatherAio/Texture/items/<slug>.png`

| Slug | Source file | Bytes | SHA-256 |
|---|---|---:|---|
| `abyssal_mask` | `EQUIP_Abyssal_Mask.png` | 31996 | `ad10822e31733cc8ad1a8ca24bb3715eb3725a6f533557c2fa0e2176f48b6cf1` |
| `archangels_staff` | `EQUIP_Archangel_s_Staff.png` | 26449 | `68b8652cd398e7389823f7566866c70f3293368b74b3d645140e15f5c7616279` |
| `black_cleaver` | `EQUIP_The_Black_Cleaver.png` | 28291 | `96c9c8d1e16f25cd97e1c75e55e21cf6dcac3d3b4460979666aa9f4446eb3d39` |
| `bloodthirster` | `EQUIP_The_Bloodthirster.png` | 29102 | `54a4f916f1a31caf0c0f4d752113be09a170659e816853dbcd8c5edf52536056` |
| `essence_reaver` | `EQUIP_Essence_Reaver.png` | 29418 | `b086c6d38a3d33b701c7ce861c08b62469eb2601801731a952fca39c0c165146` |
| `guardian_angel` | `EQUIP_Guardian_Angel.png` | 28812 | `f87c562721cd87609a81eafc898fda52dd152e055baef7df6f80b3b54429594c` |
| `heartsteel` | `EQUIP_Heartsteel.png` | 33936 | `3df997efa8edaf68dca29ab5d598c496e0c4d51bc9019dea61622fa995b675f9` |
| `infinity_edge` | `EQUIP_Infinity_Edge.png` | 32822 | `c01876fd145d3a09d8f2aea02fd2ee19130c8b2ed7cd6c06eae2123e580e1fc7` |
| `jaksho_the_protean` | `EQUIP_Jak_Sho_theProtean.png` | 31363 | `8104bc06fe9fd2dd426d753efa5fc3ef3d20fe1a4f0c60dca4644490d399964c` |
| `knights_vow` | `EQUIP_Knight_s_Sword.png` | 30583 | `bad45e69ab5d19241d383d951669030eb8d4bec3c1473c01b852a7e99a82aa16` |
| `liandrys_torment` | `EQUIP_Liandry_s_Torment.png` | 30629 | `03c8c8fb241a697936797388a3835eb85fa40ec9f8881626d06af488174b87f3` |
| `locket_of_the_iron_solari` | `EQUIP_Locket_of_the_Iron_Solari.png` | 33453 | `0ba0713fe8e754de83ee2e9e221d0d9bc43d16d7803bb5701995f9fdc31ec90a` |
| `lord_dominiks_regards` | `EQUIP_Lord_Dominik_s_regards.png` | 33264 | `a7bb8bd7b9fd7d653c4868697dce3e1d7c2d7db2fb07df20674013bc7a430991` |
| `manamune` | `EQUIP_Manamune.png` | 26513 | `9781c3b25e36744951a7f7dee996786b37e42f593591c26370ac38ee3aba244a` |
| `mejais_soulstealer` | `EQUIP_Mejais_Soulstealer.png` | 29508 | `1b1cff2f06060f9474f14f81d97e815698612f375020c1e369d9320da4465dbf` |
| `morellonomicon` | `EQUIP_Morellonomicon.png` | 31718 | `b10fd4e1b4e7cb3f06eeef58412dc9acf88a06db621fb3858f94051ad8a4e1a7` |
| `mortal_reminder` | `EQUIP_Mortal_Reminder.png` | 28471 | `af8d10c43dc341473cae8d267a488b693c7f63e6b295d02e17135e9a910e3bc4` |
| `muramana` | `EQUIP_Muramana.png` | 32386 | `b21dbbbea1a9e08fd4d8a4c6906e07790002ca57ad5e666a0a74a7cf81abb878` |
| `overlords_bloodmail` | `EQUIP_Overlord_s_Bloodmail.png` | 31322 | `e48f10fe08115a27ed24b98ce88b60d8fa5f3f06047da6ed6574675fdbc78d26` |
| `rabadons_deathcap` | `EQUIP_Banksy_s_Deathcap.png` | 31591 | `61c2c7ddc298f6d348f02ce863d06262f8f38346ff6e9418f2a8f2235a4b5e82` |
| `randuins_omen` | `EQUIP_Randuin_s_Omen.png` | 31187 | `2d8bf755b5aebfda3924ba6571801ff848d8a3e36b19654dba61b66c00c6d7ed` |
| `redemption` | `EQUIP_Redemption.png` | 32414 | `f08c07d15ad85d421c5b132171948b68de898cb6fcf527b1d34642f79e22626a` |
| `rod_of_ages` | `EQUIP_Rod_of_Ages.png` | 32851 | `bc44c6e85478c0c6f523bb8307a5dc7787cac235c6d1a96b32b9b0721427d1c7` |
| `seraphs_embrace` | `EQUIP_Seraph_s_Embrace.png` | 30223 | `630e83a0422aa2fee74352d95ab0c6188fdbfc3794bef0c0c9c52526b9cf9f08` |
| `serpents_fang` | `EQUIP_Serpent_s_Fang.png` | 33079 | `4a4fae24ae29e479a0b66281cc6998bc80b70ac60d4c25451e2ecda0b3f74dd6` |
| `shurelyas_battlesong` | `EQUIP_Shurelya_s_Battlesong.png` | 29278 | `08d73e32e874e03164353fae2c5a84362fefcc2bf8f5709ed5d78577351c734a` |
| `spirit_visage` | `EQUIP_Spirit_Visage.png` | 35343 | `0ec7539a80bdc6e43cb01a58cd1a7fa0b071e2cc9a7dac9c3ea216282fa9dca9` |
| `the_collector` | `EQUIP_The_Collector.png` | 30391 | `ceca47ecb2feb9ee17d4842fb8ac83071c0cb720ea8e75e0d54665d34b25d247` |
| `thornmail` | `EQUIP_Armor_of_Thorn.png` | 33540 | `b122c3427bf8fb301842a2de3b22b002272691a2616a829610f438bcfa3e6811` |
| `void_staff` | `EQUIP_Abyssal_Scepter.png` | 29643 | `3f72f4945abddfb42822c73ae384081972f3269076ed6b91559c654947174a69` |
| `warmogs_armor` | `EQUIP_Warmog_s_Armor.png` | 32150 | `b3959a1f3dea0eb4487502e0c2357917d4edf4226f16013740820892d24e6eab` |

## Status textures

Destination: `src/GodfatherAio/Texture/status/<slug>.png`

| Slug | Source file | Bytes | SHA-256 |
|---|---|---:|---|
| `ability_haste` | `Skill_Rapid_Buff.png` | 10079 | `cf30c51daf56ef40c7243f3d4493356c683c1ba7c989d22b554fc00a672c8f2d` |
| `armor_shred` | `Add_Armor_Penetration_Buff.png` | 5074 | `fe3e8334d1ff18cb48ff6bcf5fadb312143eb9abe92c6a7823678a29e7f95624` |
| `burn` | `Liandry_s_Torment_Buff_1.png` | 3405 | `07f5c6a9f006d37c9d51272e35d5ecde41e90df5af9545ca42758a762a5b82e7` |
| `card_cost_reduction` | `Card_Cost_Reduction_Buff.png` | 5739 | `a83425db93ecc00129981ec24b323c9a50af74f7d6a73338ca5440dc3791bf3a` |
| `grievous_wounds` | `Serious_injury_Buff.png` | 8025 | `bd484699135c561512d3cf2fa4c404f2f5522ed17e19aeec3d3c617baab63237` |
| `make_sacrifices` | `Make_Sacrifices_Buff.png` | 30583 | `bad45e69ab5d19241d383d951669030eb8d4bec3c1473c01b852a7e99a82aa16` |
| `mana` | `Current_Mana_Value_Buff.png` | 7448 | `aceef700995939c634aa013c98a625f29ff6fdbaaa8d3f17eec8e469fa4f1fd8` |
| `mana_cap` | `Maximum_Mana_Value_Buff.png` | 7448 | `aceef700995939c634aa013c98a625f29ff6fdbaaa8d3f17eec8e469fa4f1fd8` |
| `move_speed` | `Move_Speed_Buff.png` | 9355 | `3799e3b97136b9885f9552ddcb7092aa0d81eddea654a5cab79370fbc556797d` |
| `revive_stack` | `Revive_Buff.png` | 6083 | `ebdf05045d221fad26e730e24546c0658de53604f7f45c9c2aa336aab926c2ce` |

## Derived-card covers

Destination: `src/GodfatherAio/Texture/cards/<slug>.png`

| Slug | Source file | Bytes | SHA-256 |
|---|---|---:|---|
| `devout` | `CARD_Devout.png` | 135946 | `bfeeca61c34af8931b8b978d208232187acb76983c1f34d0017c77e30a576f02` |
| `inspiring_speech` | `CARD_Inspiring_Speech.png` | 109868 | `165bbb4d8d90509c54e23ece1d17698e6abf6376727bda897056b9ad3d255348` |
| `interfere` | `CARD_Interfere.png` | 74107 | `bcdf7fe7e4392e5b48ff2f98fdb7924d1e46bdf492096265da7dcc5bf819b54c` |
| `make_sacrifices` | `CARD_Make_Sacrifices.png` | 119547 | `928b3a6f70d8d2571e41f28eb85557b097cb37493399a5a4d123527305efbcff` |
| `speed_bonus` | `CARD_Speed_Bonus.png` | 126618 | `cc363a6e2b2dc7cdd67c7996a72ea9d2095dbaeb7f5718b541eedb636b5561d6` |
