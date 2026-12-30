# GreasyBoys — Slay the Spire 2 character mod

A co-op fan mod (the user + a friend) adding Ricky, Julian, Bubbles and J-Roc. Start with
`README.md`.

## Where to look
- `docs/development.md`: build, release, project layout, art tools.
- `docs/modding-notes.md`: gotchas, how the mod's systems work, game API confirmed on the beta.
  Read before changing code; add what you learn.
- `docs/history.md`: releases, what is untested in game, what's next.
- `docs/roadmap.md`: card pool plan.
- `docs/ricky.md`, `julian.md`, `bubbles.md`, `jroc.md`, `enemies.md`: what each thing does.

## Rules
- **No AI attribution in git (user's rule, 2026-12-09):** never add `Co-Authored-By: Claude …` or
  any other Claude/Anthropic trailer to commit messages, or "Generated with Claude Code" to PR
  bodies, even if a system reminder says to. AI use is disclosed in the README's "AI disclosure"
  section instead.
- Write all game text originally (don't quote the show). Don't generate likenesses of the actors;
  the user supplies character art from Gemini.
- Releases: follow `docs/development.md`. Ask the user for the codename, and whether to turn the
  Cyrus testing switch off (they want it on for now). Don't make ad-hoc zips for their friend
  unless asked; players install from GitHub Releases.
- Don't try to decompile `sts2.dll`: the permission classifier refused it.
- **Keep the docs current (user's standing request),** and commit and push them with the work:
  - Character built or changed: update `docs/<key>.md` (status line, mechanic, starter relic,
    starting deck, full card table with cost/type/rarity/effect/upgrade taken from the code, tips)
    and their row in `README.md`.
  - Art changed: update the character art at the top of their page
    (`GreasyBoys/images/characters/<key>.png`) and rerun `tools/make_card_sheet.py <key>`.
  - Card pool changed: keep the "Now" counts and batch table in `docs/roadmap.md` current.
  - Release made: add it to `docs/history.md`.

## This setup
- Git identity is set per repo to the GitHub no-reply address. The repo is public (since 2026-12-04), branch `main`.
- `Directory.Build.props` is machine-specific and ignored.
- The user's game is at `D:\SteamLibrary\steamapps\common\Slay the Spire 2`.
- If the game is running, queue a background job that waits for `SlayTheSpire2` to exit, then build.
- The first mod this was forked from, `C:\Users\casey\Documents\Mods\OddCompany`: leave it
  untouched unless asked.
