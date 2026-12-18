# Google Play listing — Night Café

Category: **Games → Arcade**. Contains ads: **no**. In-app purchases: **no**.
Content rating (IARC questionnaire): no violence, no user interaction, no data sharing → expected
**PEGI 3 / Everyone**. Data safety: **no data collected, no data shared** (1.0.0); privacy policy URL →
`docs/privacy.md` published on GitHub Pages (see below). Target audience: 13+ (not designed for children).
**From 1.1.0** the optional online top 10 runs on Google Play Games Services: update Data safety as
Google's PGS guidance says (player id and scores processed by Play Games) and re-check the IARC answers
(players see each other's Play Games names on the leaderboard) before publishing — see
`docs/store/PLAY_GAMES_SETUP.md`.

## Assets

| Asset | Spec | Source |
|---|---|---|
| App icon | 512×512 PNG, no alpha needed | `Assets/Art/icon/icon_legacy.png` |
| Feature graphic | 1024×500 PNG/JPG | Midjourney prompt 05 (`docs/references/PROMPTS.md`) + the wordmark from `splash_logo.png` |
| Phone screenshots | 4–8, 16:9 landscape, min 1080 px | `adb exec-out screencap -p > shot.png` on the Pixel: title, mode A mid-round, mode B with an order, end of shift with NEW BEST, the MENU card |
| 7" / 10" tablet screenshots | optional | same captures |

## Short description (max 80 characters)

- EN: `Catch the cups, keep the night shift going. A cosy lo-fi LCD-style arcade.`
- PL: `Łap kubki, dotrwaj do końca nocnej zmiany. Ciepła arcade w stylu handheldów LCD.`

## Full description

### EN

Night Café is a one-screen arcade game in the spirit of the classic LCD handhelds — played on a
virtual one, the Bréve Deck, a walnut-and-aluminium pocket console whose screen is a window onto a
rainy night café.

You are Miro, the barista. Cups slide down four counters from the espresso machines; catch them on
your tray before they reach the edge. Miss three and the shift is over. Sablé the cat mops up the
mess — and every so often takes pity on you.

- Two modes: **A** — catch everything; **B** — serve only the colour on the order card.
- The tempo climbs with every catch, the way it did on the old handhelds. Breathers every hundred.
- Roll the counter past 999 and the neon does something special — then keep going for four digits.
- A real wall clock on the title screen, and a brew timer for your actual coffee.
- Unlock console finishes — ash, onyx, neon. Your ten best shifts per mode, kept on the phone.
- Hand-painted diorama, a lo-fi record on loop, rain on the window. Haptics you can turn off.
- No ads, no purchases. Plays offline, forever - with an optional online top 10 on Google Play Games.

### PL

Night Café to jednoekranowa gra arcade w duchu klasycznych handheldów LCD — grana na wirtualnym
Bréve Decku, kieszonkowej konsoli z orzecha i aluminium, której ekran jest oknem na deszczową
nocną kawiarnię.

Jesteś Miro, baristą. Kubki zjeżdżają z czterech lad spod ekspresów; łap je na tacę, zanim spadną z
krawędzi. Trzy stłuczki i zmiana skończona. Kot Sablé sprząta — i czasem się nad Tobą lituje.

- Dwa tryby: **A** — łap wszystko; **B** — podawaj tylko kolor z karty zamówienia.
- Tempo rośnie z każdym złapaniem, jak na starych handheldach. Oddech co setkę.
- Przekręć licznik za 999, a neon zrobi coś specjalnego — i graj dalej na czterech cyfrach.
- Prawdziwy zegar na ekranie tytułowym i minutnik parzenia do Twojej własnej kawy.
- Odblokuj wykończenia konsoli — jesion, onyks, neon. Dziesięć najlepszych zmian w każdym trybie, zapisanych w telefonie.
- Malowana diorama, lo-fi na pętli, deszcz za szybą. Wibracje do wyłączenia.
- Bez reklam i zakupów. Działa offline, zawsze - a ranking online w Grach Google Play jest opcjonalny.

## Release notes 1.0.0

- EN: `First shift. Modes A and B, four console finishes, the Neo-LCD skin, a brew timer.`
- PL: `Pierwsza zmiana. Tryby A i B, cztery wykończenia konsoli, skin Neo-LCD, minutnik parzenia.`

## Release notes 1.1.0 (draft)

- EN: `Levels, and a café that fights back: Paprika naps on the stools, Noir knocks them over, rush hours, and from level 5 the terrible ten seconds. Miro talks you through it. A MENU/PAUSE button, your top 10, cups that fall to the floor, a counter past 999 - and the game now speaks Polish too.`
- PL: `Poziomy i kawiarnia, która się broni: Paprika wyleguje się na stołkach, Noir je przewraca, godziny szczytu, a od poziomu 5 straszna dziesiątka. Miro podpowiada, co robić. Przycisk MENU/PAUZA, Twoje top 10, kubki spadające na podłogę, licznik po 999 - i gra mówi teraz po polsku.`

## Release notes 1.1.1 (draft)

- EN: `Your records, top 10 and skins are now kept in Google Play Games: sign in and they come back after a reinstall or on a new phone. Plus library updates.`
- PL: `Rekordy, top 10 i skiny są teraz zapisywane w Grach Google Play: zaloguj się, a wrócą po ponownej instalacji albo na nowym telefonie. Do tego aktualizacje bibliotek.`

## Release notes 1.2.0 (draft)

- EN: `Daily challenge: the same shift for everyone, one scored try a day, with its own leaderboard. 11 achievements, leaderboards and trophies right on the title screen, a short tutorial for your first shift, lifetime stats, and much more feedback - score pops, streaks, a shaking screen when cups break.`
- PL: `Wyzwanie dnia: ta sama zmiana dla wszystkich, jedna punktowana próba dziennie i osobny ranking. 11 osiągnięć, ranking i trofea prosto z ekranu tytułowego, krótki samouczek na pierwszą zmianę, statystyki i dużo więcej reakcji gry - punkty nad tacą, serie, drżący ekran przy stłuczce.`

## Release notes 1.3.0 (draft)

- EN: `The café comes alive: rain and winter snow on the glass, passing headlights, a night that moves on as you level up. New: golden cups, power cuts lit by lightning, tips left on the counter. Three daily tasks, a day streak and four cup sets to unlock, four new achievements, and you can share your daily challenge score.`
- PL: `Kawiarnia ożyła: deszcz i zimowy śnieg na szybie, światła aut, noc mijająca z kolejnymi poziomami. Nowości: złote kubki, awarie prądu rozświetlane błyskawicami, napiwki na ladzie. Trzy zadania dnia, seria dni i cztery zestawy kubków do odblokowania, cztery nowe osiągnięcia i udostępnianie wyniku wyzwania dnia.`

## Release notes 1.3.1 (draft)

- EN: `The café now wakes up when you open the game: the neon flickers and the lights click on. Thunder rolls during a power cut and Sablé bolts across the counter. Order cards show your chosen cup set, Miro's speech bubble no longer covers the countdown, and the bonus sounds are quieter.`
- PL: `Kawiarnia budzi się przy uruchomieniu gry: neon mruga, światła się zapalają. W czasie awarii prądu słychać grzmot, a Sablé przebiega po ladzie. Karta zamówienia pokazuje wybrany zestaw kubków, dymek Miro nie zasłania już odliczania, a dźwięki premii są cichsze.`

## Screenshots 1.3.0 (2026-12-18)

`docs/store/shots/`, 2424x1363, English, staged in the editor's play mode (reflection through `unity cmd eval`,
`Time.timeScale = 0` at the right moment, `capture_game_view`): title with the TASKS card, a golden cup with a
tip on the floor, a blackout at a lightning flash, the daily tasks page, mode B with the winter cups. The
1.0.0 set they replace is in git history. Uploaded to the default (en-US) listing 2026-12-18.

## Publishing the privacy policy

GitHub Pages from the repo's `docs/` folder is enough (Settings → Pages → Deploy from branch →
`master` / `/docs`); the URL is then `https://mikoch81.github.io/night-cafe/privacy` — the repo
is private, so either make it public or host `privacy.md` as a public Gist / page elsewhere.

## Trailer

`docs/store/trailer_16x9.mp4` (44 s, 1080p; recut 2026-12-18 from a 1.3.1 session, Polish captions; on YouTube since 2026-12-18 as https://youtu.be/-B2tFHoZ1lI, public, not for kids; in the default listing since 2026-12-18, replacing the 1.0 video youtu.be/XVYFcDhV3Os) and `trailer_9x16.mp4` (stories) — cut by
`tools/make_trailer.py` from a phone screen recording (`adb shell screenrecord`, path written as
`//sdcard/...` from Git Bash) with the ART lo-fi loop and rain underneath. For the store's promo video
upload the 16:9 file to YouTube (unlisted is fine) and paste the link in the listing; for testers send
the file straight to WhatsApp/Messenger — the end card carries the opt-in link.

## Installing the AAB on a phone (what the store will ship)

```
JAVA="C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java.exe"
BT="C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Data/PlaybackEngines/AndroidPlayer/Tools/bundletool-all-1.17.2.jar"
"$JAVA" -jar "$BT" build-apks --bundle=build/NightCafe.aab --output=build/NightCafe.apks --connected-device \
    --adb=C:/Tools/Sdk/platform-tools/adb.exe --ks=<jks> --ks-pass=pass:<pw> --ks-key-alias=nightcafe --key-pass=pass:<pw>
adb uninstall com.mikoch81.nightcafe          # a sideloaded debug build has another signature
"$JAVA" -jar "$BT" install-apks --apks=build/NightCafe.apks --adb=C:/Tools/Sdk/platform-tools/adb.exe
```

Verified 2026-09-15 on the Pixel: `flags` without DEBUGGABLE, requested permissions = `VIBRATE` only,
10/10 cold starts. logcat shows `ClassNotFoundException: ...play.core.assetpacks.AssetPackManager` on
start — Unity probing for Play Asset Delivery, which this bundle does not use; harmless.

Screenshots: play a real round on the release build and capture with `adb exec-out screencap -p`
(the dev build carries a "Development Build" watermark and the fps counter).

## Path to production (new developer account)

Android developer verification (Console > Weryfikacja dewelopera): package `com.mikoch81.nightcafe` registered
2026-09-15 with 3 keys. Identity tab shows the account name and address with nothing pending. Both done; unregistered apps are removed from Play after 2026-09-30.

1. Internal testing: upload `build/NightCafe.aab`, add your own account as a tester, install
   from the Play link (uninstall the sideloaded debug build first: signatures differ).
2. Closed testing: 12 testers opted in, 14 days running, then apply for production access in
   the console (the questionnaire asks what you learned from the test).
3. Production: same AAB or a bumped `versionCode` (`AndroidBundleVersionCode` in
   ProjectSettings — every upload needs a higher one).
