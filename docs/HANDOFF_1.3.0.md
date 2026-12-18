# Night Café 1.3.0 „nowe życie” — przekazanie sesji (stan na 2026-12-18)

Gałąź `release/1.3.0` (od `master`, tag `v1.2.0`), nic niewypchnięte. Opis zasad w [GDD.md](GDD.md) §2.11.

## Co zrobione

| Etap | Commit | Treść |
| --- | --- | --- |
| 1 | 4304904 | żywa kawiarnia: deszcz / śnieg na szybie, światła aut, mruganie lamp, noc mijająca z poziomami (`NightPhase`, `WindowLifeView`) |
| 2 | 55a31d1 | złoty kubek (od poz. 3), awaria prądu z błyskawicami (od poz. 6), napiwki (od poz. 2) |
| 3 | 645f116, a85dd34 | trzy zadania dnia, seria dni, cztery zestawy kubków w obu trybach, udostępnianie wyniku dnia, prośba o ocenę, 4 osiągnięcia |
| 5 | 188109a | Midjourney: Miro sięga po napiwek, cieszy się ze złotego kubka, kuli się przy błyskawicy; malowana moneta. Prompty w `docs/references/PROMPTS.md` §24–25 |
| 4 | 4eff2c3 | wersja 1.3.0 / versionCode 5, R8 (`Assets/Plugins/Android/proguard-user.txt`), ikony i identyfikatory osiągnięć, GDD, notatki wydania |

Testy EditMode 230/230. Po każdej przebudowie sceny (`NightCafe/Build Scene Setup`) i po
`NightCafe/Apply Play Games Resources` cofnąć `ScreenGlass.mat` i `LiberationSans SDF - Fallback.asset`.

## Midjourney (5 z 40 generacji)

Wersja domyślna na koncie to V9: nie obsługuje `--oref`. Spójną postać daje arkusz 13 podany jako obraz w
prompcie (`--iw 1.5`) i jako `--sref`. Niezrobione z planu: koty spłoszone błyskawicą, trzecia klatka chodu
Sablé, przechodnie z parasolami, złoty kubek z arkusza (zostaje malowany zestaw z poświatą).
Chrome wstrzymuje pobieranie plików na oknie zapisu, więc arkusz 24 jest złożony ze zrzutów karty 1:1.

## Play Console (usługi gier) — opublikowane 2026-12-18

Cztery osiągnięcia z ikonami i polskimi tekstami: Golden cup `…EAIQEg` (10 pkt), Lights out `…EAIQEw` (15),
Regular `…EAIQFA` (20), Full cupboard `…EAIQFQ` (30). Razem 235 z 2000 punktów. Opublikowane 2026-12-18 po teście ze Sklepu.

## Wydanie

- AAB `build/NightCafe.aab` (72 MB) i `build/NightCafe_mapping.txt`, zbudowane w kopii projektu, żeby nie
  zamykać otwartego edytora. R8 zadziałał (jest plik mapowania).
- Build z AAB (bundletool, klucz przesyłania) uruchamia się na Pixelu i nie pada przez pierwsze 30 s.
- Test wewnętrzny 5 (1.3.0) zainstalowany ze Sklepu na Pixelu 2026-12-18 14:21. Z logcat: logowanie do Gier
  Play udane („Successfully authorized”, gra znaleziona), wywołania tabel wyników działają, zero
  `ClassNotFoundException` / `NoSuchMethodError`, czyli reguły R8 wystarczają. Kopii z chmury w logach nie
  widać, ekran był zablokowany: do potwierdzenia wzrokiem (rekord na tytule).
- Notatki wydania EN/PL w `docs/store/LISTING.md`.

## Do zrobienia

1. Test wewnętrzny 5 (1.3.0) opublikowany 2026-12-18 14:18; na Pixelu gra odinstalowana, instalować ze Sklepu. Sprawdzić: logowanie, kopia z chmury, RANKING, TROFEA (15 pozycji),
   `[ UDOSTĘPNIJ ]` po wyzwaniu dnia, prośba o ocenę (po 5 zmianach, przy rekordzie), 59–60 fps.
   Gdy logowanie nie działa: brakuje reguły keep, szukać `ClassNotFoundException` / `NoSuchMethodError` w logcat.
2. Uwagi Michała do etapów 1–3 i 5 (balans napiwków, złotych kubków i awarii; odstęp wierszy MENU 0,68).
3. Wersja produkcyjna 5 (1.3.0) zapisana 2026-12-18 (pełne wdrożenie). Przesłana przez Michała i **opublikowana przez Google
   2026-12-18**; Michał ma ją ze Sklepu na telefonie, wygląda dobrze.
4. PR #4 `release/1.3.0` → master do scalenia; po wydaniu tag `v1.3.0`.
5. Po wydaniu: nowe zrzuty i zwiastun, promocja z planu rundy. Zarabianie odłożone (ok. 500 aktywnych urządzeń).

## Znane braki

- Awaria prądu używa dźwięku pękającego taboretu (brak grzmotu).
- Układ wyzwania dnia różni się między klientami 1.2.0 i 1.3.0, a tabela jest wspólna.
- W trybie B panel zamówienia pokazuje klasyczny kubek niezależnie od wybranego zestawu.
