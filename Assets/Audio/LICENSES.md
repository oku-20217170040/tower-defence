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
| `tower_fire_mg.wav`, `tower_fire_sniper.wav`, `tower_fire_timewarp.wav` | Ok, ayna, duman |
| `unit_death.wav`, `wave_start.wav`, `tower_build.wav`, `ui_click.wav` | Bocek olumu, koy cani, insa, dugme |
| `thunder.wav`, `collapse.wav`, `horn.wav`, `rain_loop.wav`, `wind_loop.wav` | Gok gurultusu, yikilma, dev bocek borusu, yagmur, ruzgar |
| `victory.wav`, `defeat.wav`, `music_loop.wav` | Sonuc ezgileri ve muzik (kendi bestemiz) |

Yeniden uretmek: `python tools/audio/gen_sfx.py` (numpy gerekir).

## Oyundan cikarilanlar (22 Aralik 2026)

Kaynagi belgelenmemis eski mp3'ler oyundan cikarildi ve silinmeden
`tools/audio/eski_mp3/` altina tasindi; derlemeye girmezler.
`Assets/Audio/SFX`, `Assets/Audio/Music` yalnizca derlemeye girmeyen eski
`MainMenu.unity` sahnesinde referansli; bu yuzden APK'ya girmezler.
Kaynaklari yine belgesizdir: kullanmadan once dogrula.
