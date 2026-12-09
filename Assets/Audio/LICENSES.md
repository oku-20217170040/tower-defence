# Ses dosyalari ve lisanslari

## Kodla uretilen efektler (CC0)

`Assets/Resources/Audio/` altindaki su dosyalar `tools/audio/gen_sfx.py`
ile SENTEZLENDI (sinus/gurultu/zarf; disaridan ornek, kayit veya paket yok).
Yazarin kendi uretimidir, **CC0 / kamu malı** sayilir; atif gerekmez.
Script sabit seed kullanir, ayni dosyalari yeniden uretir.

| Dosya | Olay |
|---|---|
| `tower_fire_cannon.wav` | Topcu atisi |
| `explosion.wav` | Top mermisi patlamasi |
| `tower_upgrade.wav` | Kule yukseltme |
| `tower_sell.wav` | Kule satisi |
| `base_hit.wav` | Us vuruldu |

Yeniden uretmek: `python tools/audio/gen_sfx.py` (numpy gerekir).

## Onceden var olan dosyalar (kaynak KAYITLI DEGIL)

`Assets/Resources/Audio/*.mp3` (`defeat`, `music_loop`, `tower_build`,
`tower_fire_mg`, `tower_fire_sniper`, `tower_fire_timewarp`, `ui_click`,
`unit_death`, `victory`, `wave_start`) ve `Assets/Audio/SFX/*.wav`,
`Assets/Audio/Music/*` projeye bu oturumdan once girdi. Kaynaklari ve
lisanslari depoda belgelenmemis. **Yayindan once** her birinin kaynagi ve
lisansi dogrulanmali; belgelenemeyen dosya yukaridaki uretici ile degistirilmeli.
