# Turtle Rush – startovní balíček (Unity)

Základní skripty pro první hratelný prototyp: želva jezdí, zatáčí, skáče, sbírá předměty,
používá boost a odrazové plochy, závodí s AI, projíždí checkpointy a kola, dojede do cíle
a hra uloží body a nejlepší čas.

## 1. Co nainstalovat

- **Unity Hub** + **Unity 6 LTS** (nejnovější LTS verze, kterou Hub nabízí), modul *Windows Build Support*.
- **Visual Studio Community** nebo **JetBrains Rider** (pro studenty zdarma) – editor C#.
- **Git** + **GitHub Desktop** (nebo jiný klient) – sdílení projektu mezi dvěma lidmi.

## 2. Založení projektu

1. Unity Hub → New project → šablona **Universal 3D (URP)** → název `TurtleRush`.
2. Window → Package Manager → doinstalovat **ProBuilder** (stavění tratí přímo v editoru).
   *Input System* a *TextMeshPro* (součást uGUI) jsou v Unity 6 už v projektu.
   Pokud se objeví dotaz na import „TMP Essentials“, potvrďte.
3. Rozbalte tento balíček do kořene projektu (složka `Assets/_TurtleRush/Scripts` + `.gitignore`).
4. Edit → Project Settings → Player → *Active Input Handling* = **Input System Package** nebo **Both**.
5. Edit → Project Settings → Tags and Layers – přidejte vrstvu `Turtle` (hodí se později).

> Skripty jsou psané pro Unity 6 (`Rigidbody.linearVelocity`). Kdybyste použili Unity 2022,
> nahraďte v `TurtleController.cs` všechna `linearVelocity` za `velocity`.

### Git pro dva lidi
- Repozitář na GitHubu, `.gitignore` z tohoto balíčku (bez něj se nahraje složka Library = gigabajty).
- Edit → Project Settings → Editor: *Version Control Mode* = **Visible Meta Files**, *Asset Serialization* = **Force Text**.
- **Nikdy needitujte stejnou scénu současně** – scény se špatně slučují. Domluvte se, kdo má kterou scénu,
  a své věci dělejte jako **prefaby** (ty se pak jen vloží do scény).

## 3. Struktura složek

```
Assets/_TurtleRush/
  Scripts/
    Turtle/  TurtleStats, TurtleController, PlayerTurtleInput, AITurtleDriver
    Race/    RaceManager, RacerProgress, Checkpoint
    Track/   WaypointPath, Surface, BoostPad, JumpPad, Collectible, KillZone
    Core/    CameraFollow, ProgressManager
    UI/      RaceHUD, MainMenu
  Prefabs/  Materials/  Models/  Scenes/  Data/   (vytvořte si)
```

## 4. Postavení první scény krok za krokem

Scéna `Assets/_TurtleRush/Scenes/Track01`.

### a) Trať
1. Podlaha: 3D Object → Plane (zvětšete Scale na 20,1,20) nebo ProBuilder → New Shape.
2. Okruh poskládejte z ProBuilder kostek/ramp (zdi po stranách, aby želvy nevypadávaly).
   Na začátek stačí obdélníkový ovál.
3. Pod celou trať dejte velkou kostku → zrušte Mesh Renderer, Box Collider = **Is Trigger** → přidejte **KillZone**.

### b) Želva hráče (z primitiv, model přijde později)
1. Prázdný GameObject `PlayerTurtle`, Y = 1.
2. Komponenty: **Rigidbody** (Mass 1), **Capsule Collider** (Direction = Z-Axis, Radius 0.5, Height 1.6)
   nebo Box Collider, **TurtleController**, **RacerProgress** (zaškrtnout `isPlayer`, jméno), **PlayerTurtleInput**.
3. Vytvořte **Physic Material** (Create → Physic Material): Dynamic i Static Friction = 0,
   Friction Combine = Minimum → přiřaďte do Collideru. Jinak se želva bude „lepit“ na zdi.
4. Vizuál jako potomci (BEZ colliderů!): zploštělá Sphere = krunýř, menší Sphere = hlava vepředu (osa Z+).
5. Create → Turtle Rush → Turtle Stats → `Stats_Shelly`, přiřaďte do TurtleController.
6. Přetáhněte do `Prefabs` → vznikne prefab.

### c) Kamera
Main Camera → **CameraFollow** → Target = PlayerTurtle.

### d) Checkpointy a cíl
1. Prázdný objekt `Checkpoints`, pod ním `CP_00_Finish`, `CP_01`, `CP_02`… rozmístěné po okruhu.
2. Každý: **Box Collider** (Is Trigger, např. size 12×4×1 – přes celou šířku trati) + **Checkpoint**.
   Modrá osa (Z) musí mířit **ve směru jízdy**.
3. `CP_00_Finish` = startovní/cílová čára. Dejte na ni vizuální pruh.
4. Startovní pozice želv dejte **kousek ZA cílovou čáru** (ve směru jízdy) – závod začíná v 1. kole.
5. Prázdný objekt `RaceManager` + skript **RaceManager** → do seznamu Checkpoints přetáhněte checkpointy
   **v pořadí jízdy** (prvek 0 = cíl). Nastavte `trackId = Track01`, `totalLaps`.

### e) AI soupeři
1. Prázdný objekt `AIPath` + **WaypointPath**, pod ním prázdné objekty `WP_00, WP_01…` po středu trati
   v pořadí jízdy (v zatáčkách hustěji). Ve Scene view uvidíte zelenou čáru.
2. Duplikujte prefab želvy → `AITurtle`: odeberte PlayerTurtleInput, přidejte **AITurtleDriver** (Path = AIPath),
   v RacerProgress **odškrtněte** isPlayer a dejte jméno. Každé AI jiný `skill` (např. 0.8 / 0.9 / 0.95)
   a klidně jiný Stats asset.

### f) Interaktivní objekty
- **BoostPad**: plochá kostka na trati, Is Trigger, svítivý materiál.
- **JumpPad**: plochá kostka před propastí/přes překážku, Is Trigger.
- **Collectible**: např. zelená Sphere/lístek nad tratí, Is Trigger.
- **Surface**: na plochy bláta/trávy vedle trati (normální, NE trigger collider), `speedMultiplier` 0.5–0.7.

### g) HUD
1. UI → Canvas (Canvas Scaler: Scale With Screen Size, 1920×1080).
2. TextMeshPro texty: Countdown (střed, velký), Lap, Position, Timer, Speed (rohy).
3. Panel `ResultsPanel` (vypnutý) s textem a tlačítky Restart / Menu.
4. Na Canvas přidejte **RaceHUD**, přetáhněte reference, tlačítka → OnClick → RaceHUD.Restart / BackToMenu.
5. Pokud se místo č/ř/ě zobrazují čtverečky, vytvořte font asset z fontu s diakritikou (Window → TextMeshPro → Font Asset Creator) nebo nastavte Atlas Population Mode = Dynamic.

### h) Menu
Scéna `MainMenu`: Canvas, tlačítka Hrát/Konec, texty body a nejlepší čas, skript **MainMenu**.
File → Build Profiles (Build Settings) → přidejte scény `MainMenu` (index 0) a `Track01`.

## 5. Ovládání

| Akce | Klávesnice | Gamepad |
|---|---|---|
| Plyn / brzda+couvání | W / S, šipky | RT / LT |
| Zatáčení | A / D | levá páčka |
| Skok | Mezerník | A |
| Návrat na trať | R | Y |

## 6. Ladění pocitu z jízdy

Všechno se ladí v Stats assetu za běhu hry (Play mode) – hodnoty si pak zapište, Unity je po ukončení vrátí.
Doporučený start: maxSpeed 20, acceleration 12, handling 120, jumpForce 6.
Návrh tří želv: **Rychlík** (maxSpeed 24, handling 100, stability 0.3), **Tank** (maxSpeed 18, stability 0.9),
**Hbitá** (acceleration 16, handling 150).

## 7. Co dál (návrh pořadí)

1. **Prototyp** – jedna trať z kostek, jízda, checkpointy, AI, HUD, cíl. ← tento balíček
2. **Hratelná trať** – lepší okruh, překážky, povrchy, ladění AI a jízdy.
3. **Postavy a progrese** – výběr želvy (seznam TurtleStats v menu, předání do závodu přes statickou třídu),
   vylepšení atributů za body (`ProgressManager.TrySpendPoints` + bonus k atributům), 2. trať odemykaná výsledkem.
4. **Grafika a zvuk** – modely (Kenney.nl, Quaternius – zdarma, low-poly), zvuky, částice u boostu, náklon modelu podle `GroundNormal`.
5. **Testování a build** – File → Build Profiles → Windows → Build.

Rozdělení dle konceptu: **Gameplay programming** – TurtleController, AI, trať, checkpointy, RaceManager. **Game systems & design** – TurtleStats, ProgressManager, menu, HUD, výběr postav, balancování.
