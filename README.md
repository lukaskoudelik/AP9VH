# Turtle Rush

3D arkádová závodní hra pro jednoho hráče, ve které proti sobě závodí želvy. Hráč si vybere
želvu s vlastními vlastnostmi, závodí na okruhu proti počítačovým soupeřům, sbírá body
a za ně vylepšuje svou želvu nebo odemyká další trati.

Školní projekt dvoučlenného týmu, vytvořený v Unity.

> **Stav:** ve vývoji – hotové jsou herní systémy (jízda, závod, AI, progrese, UI),
> první trať se staví.

## Hlavní prvky

- **Ovladatelná želva** – zrychlování, brzdění, couvání, zatáčení, skok, jízda po svazích
  a odraz od zdí.
- **Závod** – odpočet, více kol, checkpointy proti zkracování trati, průběžné pořadí a cíl.
- **AI soupeři** – jezdí po trase z bodů, mají nastavitelnou obtížnost a po uvíznutí se
  vrátí na trať.
- **Prvky trati** – zrychlovací plochy, odrazové plochy, sběratelné předměty, zpomalující
  povrchy (bláto, tráva) a návrat na trať po pádu.
- **Různé želvy** – každá má vlastní rychlost, zrychlení, ovladatelnost, stabilitu a sílu skoku.
- **Progrese** – body za umístění a sebrané předměty, nejlepší čas pro každou trať,
  odemykání další tratě a vylepšování atributů.
- **Rozhraní** – hlavní menu, HUD během závodu (kolo, pozice, čas, rychlost) a obrazovka výsledků.

Mimo rozsah projektu: multiplayer, power-upy a souboje, otevřený svět, pokročilá fyzika.

## Ovládání

| Akce | Klávesnice | Gamepad |
|---|---|---|
| Plyn | W / ↑ | RT |
| Brzda / couvání | S / ↓ | LT |
| Zatáčení | A / D, ← / → | levá páčka |
| Skok | Mezerník | A |
| Návrat na trať | R | Y |

## Technologie

- **Unity 6** (6000.3.29f1), Universal Render Pipeline
- **C#**, nový Input System, TextMeshPro
- **ProBuilder** pro stavbu tratí
- Cílová platforma: **Windows (PC)**

## Spuštění projektu

1. Naklonovat repozitář.
2. V Unity Hubu zvolit **Add → Add project from disk** a vybrat složku projektu.
3. Otevřít ve verzi editoru **6000.3.29f1** (Unity při prvním otevření stáhne balíčky
   a vytvoří složku `Library`, což chvíli trvá).
4. Pokud se objeví dialog TMP Importer, potvrdit **Import TMP Essentials**.

## Struktura projektu

```
Assets/_TurtleRush/
  Scripts/
    Turtle/   pohyb želvy, vstup hráče, AI řidič, atributy želv
    Race/     řízení závodu, checkpointy, stav závodníků
    Track/    trasa pro AI, povrchy, boost, odrazové plochy, sběratelné předměty, pád z trati
    Core/     kamera, ukládání postupu
    UI/       HUD závodu, hlavní menu
```

## Architektura

| Oblast | Skripty | Popis |
|---|---|---|
| Želva | `TurtleController` | Arkádová fyzika nad `Rigidbody`. Vstup dostává přes `SetInput()`, takže hráč i AI používají stejný pohyb. |
| | `PlayerTurtleInput`, `AITurtleDriver` | Zdroje vstupu – klávesnice/gamepad, nebo sledování `WaypointPath`. |
| | `TurtleStats` | ScriptableObject s atributy želvy (*Create → Turtle Rush → Turtle Stats*). |
| Závod | `RaceManager` | Singleton scény: odpočet, kola, pořadí, cíl, výpočet odměn, událost `OnPlayerFinished`. |
| | `Checkpoint`, `RacerProgress` | Brány na trati (index 0 = cílová čára) a průběžný stav každého závodníka. |
| Trať | `WaypointPath`, `Surface`, `BoostPad`, `JumpPad`, `Collectible`, `KillZone` | Interaktivní prvky trati. |
| Systémy | `ProgressManager` | Ukládání bodů, nejlepších časů a odemčených tratí (PlayerPrefs). |
| | `CameraFollow`, `RaceHUD`, `MainMenu` | Kamera a uživatelské rozhraní. |

## Želvy

| Želva | Charakter |
|---|---|
| Rychlík | vysoká maximální rychlost, horší ovladatelnost a stabilita |
| Tank | nižší rychlost, vysoká stabilita – při nárazech skoro neztrácí rychlost |
| Hbitá | rychlé zrychlení a výborná ovladatelnost |

## Tým

| Role | Zodpovědnost |
|---|---|
| Gameplay programming | ovládání želvy, AI, trať, checkpointy, řízení závodu |
| Game systems & design | atributy želv, progrese, menu, HUD, výběr postav, balancování |

## Plán vývoje

- [x] Herní systémy – jízda, závod, AI, progrese, UI
- [ ] První hratelná trať (Track01) s AI soupeři a cílem
- [ ] Překážky, povrchy, ladění jízdy a AI
- [ ] Výběr želvy, vylepšování atributů za body, druhá odemykatelná trať
- [ ] Modely, zvuky a efekty
- [ ] Testování a Windows build

Odevzdání: 29. 12. 2026
