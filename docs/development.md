# Development

[← Back to the README](../README.md) · See also the [modding notes](modding-notes.md)

## Building

You need the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and the game installed
(the build references its `sts2.dll`). The game is on the beta branch (built against v0.114.0).

- `dotnet build` compiles the mod, packs the art and text into `GreasyBoys.pck`, and copies
  everything into the game's `mods\GreasyBoys` folder.
- **Close the game first.** It locks the mod's `.dll` while running (error MSB3027).
- If the game isn't in your default Steam library, copy `Directory.Build.props.example` to
  `Directory.Build.props` (ignored by git) and set `<Sts2Path>`.
- BaseLib comes from your Steam Workshop subscription. Don't also install a local copy: duplicates
  conflict.

## Making a release

Releases are built locally, because the mod compiles against the game's own `sts2.dll`, which
can't be uploaded to GitHub. With the game closed, all changes committed, and the
[GitHub CLI](https://cli.github.com/) signed in:

```powershell
.\tools\release.ps1 -Version 0.1.0 -Codename "Liquor Run" -Notes "Ricky is playable."
```

This sets the version in `GreasyBoys.json` and commits it, does a Release build, zips the
`GreasyBoys` folder as `GreasyBoys-0.1.0.zip`, tags `0.1.0`, pushes, and publishes the GitHub
release **GreasyBoys 0.1.0**. Add `-DryRun` to build and zip without publishing, or `-Draft` to
publish as a draft. The repo is public, so anyone with the link can download releases.

**Naming rules**
- Versions have no `v` prefix (manifest, tags, titles, zips).
- Every release needs a new version and a codename.
- The codename appears only in the release notes ("**Codename:** Liquor Run", above the install
  instructions).

Check the Cyrus testing switch (`TestingFlags.ForceCyrusFirst` in `Monsters/TestingPatches.cs`)
before releasing.

## Project layout

| Path | What's there |
|---|---|
| `GreasyBoysCode/Character/` | `GreasyCharacterBase` (art loading, select background, `DecorateVisuals` hook), `Characters.cs` (the four characters and their card/relic/potion pools), `CharacterAnimations.cs` (idle, attack, cast, hurt and death on a static PNG), `FlowMeter.cs` |
| `GreasyBoysCode/Cards/` | `StarterCards.cs` (per-character card base classes, `Basics` helpers, Strike/Defend) and each character's cards |
| `GreasyBoysCode/Powers/`, `Relics/`, `Potions/` | Each character's mechanic, relics and potions |
| `GreasyBoysCode/Monsters/` | Enemies, their encounters, and testing switches |
| `GreasyBoysCode/Team.cs` | Co-op helpers (`Team.All` / `Team.Others`) |
| `GreasyBoys/localization/eng/` | All in-game text |
| `GreasyBoys/images/` | Card art, character art, icons, select backgrounds |
| `GreasyBoys/scenes/` | Character select, rest site and shop scenes |
| `tools/` | Python art tools and the release script |
| `docs/` | Character pages, card sheets and these notes |
| `art_source/` | Original character and enemy illustrations |

A character is made of `Powers/<Char>Powers.cs` (resource power plus a static helper class that
owns all changes to it), `Relics/<Char>Relics.cs` (starter relic) and `Cards/<Char>Cards.cs`.

## Art tools

The tools are Python scripts that need [Pillow](https://pypi.org/project/pillow/). If your system
Python is externally managed, use a venv (`python -m venv <dir>`, then
`<dir>/Scripts/python -m pip install Pillow`), and run the tools with `-I`.

**Card art** (MS Paint style)
- `python tools/gen_placeholder_art.py` finds every card, power and relic in the code and draws any
  missing art (`--force` redraws cards). It finds cards by their base class (`: <Name>Card(` /
  `: <Name>Attack(`).
- For a custom doodle, add a function named after the card's snake_case id to
  `tools/mspaint_art.py` and list it in `RECIPES`. `ricky()` and `guy()` draw the characters.
- Strike/Defend use their own `strike_<name>` / `defend_<name>` recipes, and fall back to the base
  game's art if the file is missing.
- `python tools/make_card_sheet.py <name>` rebuilds `docs/cards_<name>.png`.

**Character art**
1. Save an illustration on a plain white background, facing right, as `art_source/<name>.png`
   (the current four were made with Gemini).
2. Run `python tools/cutout_character.py art_source/<name>.png <name>`.
3. Set `"face"` (x, y, radius as fractions) for that name in `CHARS` in
   `tools/gen_placeholder_art.py`.
4. Run `python tools/gen_placeholder_art.py` (portrait icons, map marker, select tile).
5. Run `python tools/make_select_bg.py art_source/<name>.png <name>` (select background and its
   `.tres` scene).
6. Build. In combat the character gets idle, attack, cast, hurt and death animations
   automatically.

`python tools/make_rest_shop_scenes.py` writes the rest site and shop scenes from the combat art;
tune `REST_SCALE` / `SHOP_SCALE` in it, rerun and rebuild.

**Relic and energy orb art:** save icons on a plain white background as
`art_source/relic_<relic>.png` (e.g. `relic_cheap_lighter.png`) or `art_source/energy_<name>.png`,
then run `python tools/import_icon.py` (optionally with just the names to import). It makes every size the game needs, and
`gen_placeholder_art.py` leaves them alone.

**Potion art:** `python tools/make_potions.py`.

**Enemy art:** save an illustration on a plain white background as `art_source/<name>.png` (either
facing), then run `python tools/cutout_character.py art_source/<name>.png <name> --monster`. It's
flipped to face left and saved to `GreasyBoys/images/monsters/<name>.png`.
`python tools/make_monster_placeholder.py <name>` draws an MS Paint stand-in until real art exists.
