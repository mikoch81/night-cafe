# Night Café 1.3.1 — przekazanie sesji (stan na 2026-12-18)

1.3.0 jest w produkcji od 2026-12-18 (PR #4 scalony, tag `v1.3.0`); szczegóły w [HANDOFF_1.3.0.md](HANDOFF_1.3.0.md).
Gałąź `release/1.3.1` od `master`, **lokalna, niewypchnięta**, wersja 1.3.1 / versionCode 6 (da106de).

## Co zrobione na gałęzi

| Commit | Treść |
| --- | --- |
| 9ea7b4a | grzmot przy awarii prądu (`GameSfx.Thunder`, ElevenLabs v3), Sablé przebiega przy uderzeniu (`CatCrossingView.Bolt`), panel zamówienia w trybie B pokazuje wybrany zestaw kubków |
| d6a0920 | dymek wisi pod węższym paskiem odliczania (`SpeechBubbleView.banner`), ten sam dźwięk nie nakłada się na siebie (0,15 s), cichsze arpeggio premii (−3 dB) i grzmot |
| fcd33ea | wejście przy uruchomieniu: ciemna kawiarnia, neon mruga 3 razy, po 1 s klik i światła wracają w 0,6 s (`GameLoopController.UpdateIntro`); dotknięcie zaczyna zmianę jak zwykle. Bez opadającego szyldu i dżingla. Sprawdzone w trybie gry edytora (kadr ciemny i jasny) |
| e68492b … 6378a24 | pięć zrzutów ekranu z 1.3.0 w `docs/store/shots/`, wgrane do domyślnych informacji o aplikacji |

Testy EditMode 230/230. Żadnej z tych zmian nikt nie widział ani nie słyszał na telefonie.

## Ustalenia Michała (2026-12-18)

- **Balans 1.3.0 jest w porządku**: trudniej już od drugiego poziomu, jest wyzwanie. Liczb nie ruszać.
- Zrzuty w Sklepie: zapisane, czekają na „Prześlij 1 zmianę do sprawdzenia” (klika Michał). Deklaracji zasobów
  z AI w informacjach o aplikacji nie zmieniałem.
- Przyczyna „za głośno przy dymkach” wskazana z kodu (podwójne arpeggio przy złotym kubku), nie ze słuchu:
  do potwierdzenia po wydaniu 1.3.1.

## Następna sesja

1. **Zwiastun na YouTube.** Obecny film w Sklepie jest z wersji 1.0. Potrzebne nagranie prawdziwej gry:
   Michał gra na odblokowanym Pixelu (najlepiej do poziomu 6, żeby złapać awarię), nagrywanie przez
   `adb shell screenrecord` (ścieżka `//sdcard/...` z Git Bash, limit 3 min na plik), montaż
   `tools/make_trailer.py`. Wgranie na YouTube i podmiana linku w Sklepie wymagają zgody Michała.
2. **Coś przy uruchamianiu gry**: zrobione w najprostszej postaci (fcd33ea), czeka na ocenę Michała na telefonie.
3. Wydanie 1.3.1: versionCode 6, AAB w kopii projektu (jak w 1.3.0), test wewnętrzny, produkcja.
4. Treści promocyjne w Console na zimowy motyw, po zwiastunie.

## Stan po sesji wieczornej 2026-12-18

- AAB 1.3.1 (6) w `build/NightCafe.aab`, zainstalowany na Pixelu przez bundletool (podpis klucza przesyłania:
  przed instalacją ze Sklepu odinstalować). **Test wewnętrzny 6 (1.3.1) opublikowany 2026-12-18 19:12**
  (przesłanie jak w 1.2.0: plik z lokalnego serwera 127.0.0.1), opis wydania EN/PL z `docs/store/LISTING.md`.
- Zwiastun zmontowany na nowo z sesji Michała na 1.3.1: `docs/store/trailer_16x9.mp4` i `trailer_9x16.mp4` (44 s,
  polskie napisy, plansza końcowa z linkiem do Sklepu). Surowe nagrania w `build/trailer/raw131/`.
  W materiale nie ma awarii prądu (zmiana skończyła się przy wejściu na poziom 6), zimowych kubków ani wejścia
  przy uruchomieniu w pełnej rozdzielczości (pierwszy plik nagrał się pionowo). **Na YouTube od 2026-12-18: https://youtu.be/-B2tFHoZ1lI (publiczny), podmieniony w domyślnych informacjach o aplikacji.**
- **Produkcja 6 (1.3.1), pełne wdrożenie, i zmiana filmu przesłane do sprawdzenia 2026-12-18 i tego samego dnia opublikowane przez Google** (potwierdził Michał).
  Po publikacji: scalić `release/1.3.1` do master i tag `v1.3.1` (gałąź dalej tylko lokalna).

## Znane braki

- Gdy Miro stoi na taborecie, dwuwierszowy dymek pod paskiem na 2–3 s zasłania koniec górnej półki po jego stronie.
- W edytorze karta końca zmiany wracała do tytułu po ok. 2,5 s przy scenie ustawianej refleksją (niezbadane).
- Układ wyzwania dnia różni się między klientami 1.2.0 i 1.3.0, a tabela jest wspólna.
