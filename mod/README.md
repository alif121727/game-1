# Magicraft Mod Menu (BepInEx 5)

Mod menu untuk **Magicraft v1.2.36** (Unity + Mono). Tombol **F1** membuka/menutup menu.

## Fitur
| Toggle | Efek | Implementasi |
|---|---|---|
| God Mode | Pemain kebal damage | `UnitProperty.FinalTakeDamage` diblokir untuk `UnitType.Player` + pemain dijaga `Invincible` (menutup jalur DOTS/Burst) |
| Unlimited Resources | Koin, kunci, ancient blood tidak habis | Nilai di-set tinggi + `ChangeCoin/ChangeKey/ChangeAncientBlood` menolak nilai negatif |
| Infinite Mana | Mana wand selalu penuh | `Wand.get_CurrentMP` mengembalikan `MaxMP` |
| No Cooldown | Wand tidak jeda | `Wand.get_WandCoolDown` & `get_WandShootInterval` = 0 |
| Unlimited Reroll | Reroll gratis | `UIReroll.GetCostFinal` = 0 |
| Unlock All Spells & Relics | Semua spell/relic masuk pool run | `BattleData.InitialPools` postfix mengisi `poolOfSpellID`/`poolOfRelic` |
| Unlock All Characters | Semua set (karakter) + activate-girl terbuka | Mengisi `WorldData.setUnlockedSets`, `FindSet3..12`, `activateGirlActivatedIDs2` |

## Prasyarat
1. **BepInEx 5.4.21+** terpasang di folder game (`BepInEx/core/BepInEx.dll` ada).
2. **.NET SDK 8** (untuk build): https://dotnet.microsoft.com/download

## Build & pasang (Windows)
```powershell
# dari root repo ini
.\build.ps1 -GameDir "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
```
Script akan build lalu menyalin `MagicraftModMenu.dll` ke `<GameDir>\BepInEx\Plugins\`.

Manual:
```powershell
dotnet build .\mod\MagicraftModMenu.csproj -c Release -p:GameDir="D:\...\Magicraft"
copy .\mod\bin\Release\netstandard2.1\MagicraftModMenu.dll "D:\...\Magicraft\BepInEx\Plugins\"
```

## Build di Linux/macOS (lintas compile)
```bash
./build.sh "/path/ke/Magicraft"
```

## Catatan
- Kode ditulis terhadap API hasil dekompilasi. Jika ada method yang tidak ada di v1.2.36,
  plugin tetap memuat dan hanya menulis peringatan `target not found` di `BepInEx/LogOutput.log`;
  fitur tersebut otomatis nonaktif.
- Semua perubahan hanya di memori saat bermain (tidak mengubah file save), kecuali Anda
  memilih untuk save setelah unlock karakter.
- Pakai di game single-player. Tidak untuk multiplayer/online.
