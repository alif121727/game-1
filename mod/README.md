# Magicraft Mod Menu (BepInEx 5)

Mod menu untuk **Magicraft v1.2.36** (Unity + Mono). Tombol **F2** membuka/menutup menu.

> **Penting (redistribusi):** repo ini **tidak** berisi file game. Jangan commit
> `Magicraft_Data/`, `BepInEx/`, atau DLL game apa pun. Build dilakukan lokal
> dengan merujuk DLL game di komputer Anda (`.gitignore` sudah mengecualikannya).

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
1. **BepInEx 5.4.21+** terpasang di folder game.
2. **.NET SDK 8** (untuk build): https://dotnet.microsoft.com/download

### Cek BepInEx sudah terpasang
```powershell
$GameDir = "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
Test-Path "$GameDir\BepInEx\core\BepInEx.dll"
```
`True` = sudah terpasang. Tanda lain: ada `winhttp.dll`, `doorstop_config.ini`, dan `BepInEx\LogOutput.log`.

### Pasang BepInEx (kalau belum)
**Otomatis** (unduh rilis resmi, verifikasi SHA-256, lalu ekstrak):
```powershell
.\install-bepinex.ps1 -GameDir "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
```

**Manual:**
1. Unduh **BepInEx_win_x64_5.4.23.2.zip** dari rilis resmi:
   https://github.com/BepInEx/BepInEx/releases
2. Ekstrak isinya ke folder game (samping `Magicraft.exe`).
3. Jalankan game sekali, lalu tutup — folder `BepInEx\` akan dibuat.

## Verifikasi API DLL v1.2.36 (tanpa upload)
Alat `tools/ApiCheck` membaca `Assembly-CSharp.dll` **secara lokal** dan memastikan
semua tipe/method/field yang dipakai plugin masih ada.

```powershell
.\verify.ps1 -GameDir "D:\game\Magicraft.v1.2.36\Magicraft.v1.2.36\Magicraft"
```
Keluaran berakhir dengan `RESULT: ALL CHECKS PASSED` (kode 0) atau daftar `FAIL`.
Kalau ada `FAIL`, tempel keluarannya — nanti source plugin disesuaikan.

## Build & pasang (Windows)
```powershell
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
./verify.sh "/path/ke/Magicraft"
./build.sh  "/path/ke/Magicraft"
```

## Uji fitur
1. Masuk ke run (in-game), tekan **F2**.
2. Aktifkan satu per satu; cek `BepInEx\LogOutput.log` untuk baris `[ModMenu] patched ...`.
3. Bila sebuah fitur tidak berefek, log akan menampilkan `[ModMenu] target not found: ...`
   (berarti nama method beda di v1.2.36 — kirim log-nya).

## Catatan
- Perubahan hanya di memori saat bermain (tidak mengubah file save), kecuali Anda
  menyimpan setelah unlock karakter.
- Hanya untuk game single-player. Jangan dipakai di multiplayer/online.
