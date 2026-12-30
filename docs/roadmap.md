# Card pool roadmap: 75 cards per character

Goal (chosen 2026-12-05): bring each character's pool close to a stock character's.
Stock pools are roughly 20 Common, 35 Uncommon and 17 Rare plus basics; small pools broke
"random card" effects (Room Full of Cheese needs 8 Commons, Jackpot pulls 0-cost cards).

| Rarity | Target | Now (each) | Still to add (each) |
|---|---|---|---|
| Basic | 4 | 4 | 0 |
| Common | 20 | 20 | 0 |
| Uncommon | 34 | 34 | 0 |
| Rare | 17 | 17 | 0 |
| **Total** | **75** | **75** | **0** |

Keep "Now" current after each batch.

## Build paths

Each character gets 2–3 paths, so card rewards can steer a run.

| Character | Path 1 (built) | Path 2 | Path 3 |
|---|---|---|---|
| Ricky | Heat → Freak Out burst | Self-damage: hurt yourself, get stronger | Grudge: counterattacks when hit |
| Julian | Drink: Block and draw while holding it | Co-op support: protect and buff the team | Plan ahead: Retain and payoffs for held cards |
| Bubbles | Kitty swarm | Team protection: Block for everyone, Kitties guard allies | Junk and tools: Parts for a Go-Kart that rams each turn |
| J-Roc | Flow chains and Mic Drop finishers | Tempo: lots of 0-cost cards and draw | Hype: buff yourself and teammates as Flow builds |

## Variety to cover across the pool

- At least 6 cards that cost 0 (for Jackpot and similar effects).
- 2–3 X-cost cards, several Powers per path, Ethereal and Exhaust synergies.
- Cards that target or help a co-op partner (`TargetType.AnyAlly` / `AllAllies`).
- Character relics and potions: 3 relics (Common, Uncommon, Rare) and 2 potions each (batch 10).

## Batches

About 6–8 cards per character per batch: code, text, MS Paint art, docs, then a playtest.

| Batch | Focus | Status |
|---|---|---|
| 1 | Two 0-cost cards each (Jackpot fix), seeding Path 2 | Done 2026-12-05 |
| 2 | Path 2 core: 6 cards each | Done 2026-12-05 |
| 3 | Path 3 core: 6 cards each | Done 2026-12-05 |
| 4 | Remaining Commons | Done 2026-12-05 |
| 5 | Uncommons (1 of 3): 7 each | Done 2026-12-05 |
| 6 | Uncommons (2 of 3): 8 each, one X-cost card each | Done 2026-12-05 |
| 7 | Uncommons (3 of 3): 7 each, first Ethereal cards | Done 2026-12-05 |
| 8 | Rares (1 of 2): 6 each, 2 capstone Powers each | Done 2026-12-05 |
| 9 | Rares (2 of 2): 6 each | Done 2026-12-05 |
| 10 | Character relics and potions: 3 relics and 2 potions each | Done 2026-12-05 |

## Batch notes

All ten batches shipped in 0.0.7. Card lists are on each character's page.

- **1:** Bottle Smash / Rough Night, Heads Up / Quick Sip, Nuts and Bolts / Look Out Boys, Beatbox /
  Shout Out. Jackpot only offers your own pool's 0-cost cards.
- **2:** powers Thick Skull, Lookout Duty, Run the Park, Neighborhood Watch, No Pause.
- **3:** powers Revenge Plot, Never Back Down, Long Game, Workshop, Junkyard King, Stage Presence.
  Bubbles' junk first used base-game Shiv tokens; the Go-Kart replaced them.
- **5:** powers Scar Tissue, Recycling, Echo.
- **6:** powers Hard Living, Organized, Rhythm Section.
- **7:** no new powers.
- **8:** capstone powers Seething, Rock Bottom, Mastermind, Head of Security, Night Shift, Scrap
  Genius, Legend Status, Fireworks.
- **9:** powers Spite, Iron Liver, Turbo, Cat Cuddles, Back to Back.
- **10:** relic icons were placeholders; Gemini icons can replace them via `tools/import_icon.py`.
