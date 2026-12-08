# Boot Camp: the tutorial phase

Status: **paper pass, waiting on wording approval.** Nothing here is built yet.
Branch: `nilly/boot-camp` (cut from Indev 692df409).

Boot Camp is four short levels that come before the Meadow. Each one teaches one family of
mechanics, a single new idea at a time, and asks the player to use the idea straight away. A
first-time name card follows the player into every level afterwards. The Queen speaks the lessons,
because the GDD says the player *is* the Queen's will.

It closes DESIGN_GAPS #8 ("the player is not taught") and answers #9 ("whose voice?").

## Rules for every lesson

1. **One new thing per wave.** The last wave of each level mixes everything taught so far.
2. **Gate the first time.** The first time a step appears, the game pauses and points at the
   target until the player does it once. On a replay, or once the player has done it before, the
   line shows but the game keeps running.
3. **Do, not read.** Each line is one sentence, at most about 90 characters, and names the key
   or the click.
4. **Answer first.** The tower that solves a threat is already in the shop before that threat
   arrives (book note on the Wasp, DESIGN_GAPS).
5. **Skippable.** Home offers "Skip Boot Camp", which unlocks the Meadow straight away.

## The chapter at a glance

| Level | Waves | Start Honeydew | Shop | New enemies | Hazards | Teaches |
|---|---|---|---|---|---|---|
| B1 First Dig | 3 | 200 | Ant, Bullet Ant | Basic, Scarab | none | build, send a wave, Honeydew, Queen health, upgrade, sell, fast speed |
| B2 Know Your Ants | 4 | 350 | + Crazy, Fire, Sap, Carpenter | Rhino Beetle, Rolly Polly | none | tower roles, target order, combos |
| B3 Weather the Hill | 4 | 400 | all six | Wasp, Silverfish | dust, pesticide, stingers, bird | burrow, flyers, squash |
| B4 Royal Decree | 3 | 400 | all six | Mantis Spawn, Centipede | one dust | power-ups, the slot, bosses |

B1 replaces the current Tutorial Hill (L00). Its id is kept so existing saves still count it as won.

## Tower role tags

The tags go on each tower's shop card and on the tower panel. Each is one word plus a tagline. The
role field is meant to carry the eight kingdom classes later.

| Tower | Role | Tagline | Later class |
|---|---|---|---|
| Ant | Brawler | Cheap and steady. Bites whatever walks past. | knight |
| Crazy Ant | Poisoner | Fast bites that stack poison, even through shields. | assassin |
| Fire Ant | Flamer | Sprays a cone of fire. Best against crowds. | alchemist |
| Sap Ant | Slower | No damage. Leaves sap puddles that halve speed. | cleric |
| Bullet Ant | Sniper | Long reach. The only ant that hits flyers. | sniper |
| Carpenter Ant | Trapper | Plants up to 3 mines on the road. | artificer |

## B1 First Dig

| # | Trigger | Queen line | Points at | Done when | Gate |
|---|---|---|---|---|---|
| 1 | level start | "Enemies are marching on our hill. Build an Ant: press 1 or click its card." | Ant card | a placement starts | yes |
| 2 | Ant is in hand | "Click a bright square beside the road. Red means you can't build there." | a free cell by the first bend | tower placed | yes |
| 3 | first tower placed | "One Ant is weak. Click your Ant, then press U to make it stronger." | the Ant, then the Upgrade button | upgraded (see the read timer below) | yes |
| 4 | right after | "Honeydew left over? Build a second Ant near the bend." | Ant card | tower placed, or 12 s | no |
| 5 | right after | "Ready? Press Space to send the wave." | Next Wave button | wave 1 sent | yes |
| 6 | first kill | "Each kill pays Honeydew. Spend it on more ants." | Honeydew counter | 3 s pass | no |
| 7 | first enemy reaches the Queen (or wave 1 ends) | "That bar is me. If it empties, the hill falls." | Queen bar | 3.5 s pass | no |
| 8 | wave 1 cleared | "Clearing a wave pays 50 more. Spend it before the next one." | Honeydew counter | 4 s pass | no |
| 9 | wave 2 starts | "Scarabs! Fast, weak, and many. More ants help more than bigger ones." | none | 4 s pass | no |
| 10 | wave 2 cleared | "Ants in the wrong place? Select one and press Sell for 75% back." | Sell button | sold, or 8 s | no (optional) |
| 11 | wave 3 starts | "Press T to double the speed. Press it again to slow down." | none | speed toggled, or 8 s | no |
| 12 | Bullet Ant affordable | "The Bullet Ant shoots from far away. Try one on a long straight." | Bullet Ant card | 5 s | no |

Changed after Nilly's first playtest (12-04): upgrading moved before wave 1, because a fresh Ant alone can't finish a Basic (8 damage every 0.8 s against 30 health). If the player already did a lesson's action before it showed (maybe by accident), or the upgrade can't happen (top level, or too little Honeydew), the lesson stays up for 4 s with a small draining ring at the right of the box, lets go of the game, and then moves on. Doing the action while the lesson is up still ends it at once.

The waves: (1) 3 Basic, 2.6 s apart. (2) 3 Basic, then 8 Scarabs. (3) a mix of 6 Basic and 10 Scarabs.

## B2 Know Your Ants

| # | Trigger | Queen line | Points at | Done when | Gate |
|---|---|---|---|---|---|
| 1 | level start | "Every ant has a job. Read the tag on each card." | the shop row | 4 s | no |
| 2 | wave 1 name card closed | "Rhino Beetles grow back a shield. Crazy Ant poison bites through it." | Crazy Ant card | Crazy Ant placed | yes |
| 3 | wave 2 starts | "A Scarab swarm. The Fire Ant's cone burns a whole crowd at once." | Fire Ant card | Fire Ant placed, or 10 s | no |
| 4 | wave 2 cleared | "Click a tower and change its order: First, Last, or Closest." | Target order button | order changed | yes |
| 5 | wave 3 name card closed | "Rolly Pollies curl and race when hit. Slow them with Sap, catch them with mines." | Sap Ant card, then Carpenter Ant card | either one placed | yes |
| 6 | wave 4 starts | "Sap slows them, fire burns them. Put both on the same stretch." | the best combo bend | 4 s | no |

The waves: (1) 3 Rhino and 4 Basic. (2) 16 Scarabs, tightly packed. (3) 4 Rolly Polly and 4 Basic.
(4) a mix of everything, with a Scarab swarm right behind a Rhino.

## B3 Weather the Hill

| # | Trigger | Queen line | Points at | Done when | Gate |
|---|---|---|---|---|---|
| 1 | dust warning starts | "Dust is settling! Towers inside it are stunned. Enemies in it get hurt." | dust ring | dust lands | yes (first time) |
| 2 | wave 2 pesticide warning | "Poison cloud! Press B to burrow. Burrowed ants are safe but stop fighting." | Burrow button / B | burrowed | yes |
| 3 | cloud clears | "Press B again to come back up." | Burrow button | unburrowed, or the pesticide passes | no |
| 4 | wave 3 name card closed | "Wasps fly over the road. Only Bullet Ants can hit them." | Bullet Ant card | Bullet Ant placed (or one already standing) | yes |
| 5 | first stinger lands | "Stingers make nearby towers miss for a moment. Spread your ants out." | stinger | 4 s | no |
| 6 | wave 4 bird shadow appears | "A bird's shadow! Burrow before it lands or it takes your tower." | shadow | burrowed, or the bird passes | yes |
| 7 | first silverfish | "Silverfish! Click them to squash them." | silverfish | one squashed | yes |

The waves: (1) 6 Basic with dust. (2) 8 Basic with pesticide. (3) 5 Wasps and 6 Basic.
(4) Silverfish, Wasps and Scarabs, with the bird.

## B4 Royal Decree

| # | Trigger | Queen line | Points at | Done when | Gate |
|---|---|---|---|---|---|
| 1 | first drop appears | "A gift fell! Click it before it fades." | the drop | collected | yes |
| 2 | collected | "Gifts wait in this slot. It holds one. Click it to use it." | power-up slot | used, or 6 s | yes, if Swarm Frenzy |
| 3 | Royal Gift held | "A Royal Gift: click the slot, then click any tower for a free upgrade." | slot, then a tower | gift used | yes |
| 4 | Mantis Spawn name card closed | "Mantis Spawn are small but come in numbers. You know what to do." | none | none | no |
| 5 | wave 3 Centipede name card closed | "The Centipede splits each time it dies, and the pieces are faster. Keep hitting." | Centipede | 4 s | no |
| 6 | win | "The hill is held. You're ready for the Meadow." | Next Level button | click | no |

The waves: (1) 10 Basic. Drops are set to 25% here, and the first drop is promised. (2) 12 Mantis
Spawn and a dust patch. (3) the Centipede, with Scarabs and Silverfish.

## Name cards

A name card shows once, the first time a kind appears in any level, Meadow included. It pauses the
game until the player clicks. Each card has art, a name, what it does and one tip. The cards seen
so far are kept in the save file (new `seenCards` list, save version 4).

| Kind | What it does | Tip |
|---|---|---|
| Basic Beetle | Walks the road to the hill. | Any ant can stop it. |
| Scarab | Fast and fragile; comes in swarms. | Fire Ants burn the crowd. |
| Rhino Beetle | Has a shield that grows back if you stop hitting it. | Poison from Crazy Ants gets through. |
| Rolly Polly | Curls up when hit: takes less damage and rolls fast. | Sap slows it; mines catch it. |
| Wasp | Flies over everything and drops stingers. | Only Bullet Ants hit flyers. |
| Silverfish | Quick and slippery. | Click it to squash it. |
| Mantis Spawn | Small, cheap, many. | Splash and poison clear them. |
| Centipede | Splits into faster pieces each time it dies. | Keep damage on the road behind it. |
| Queen Mantis | White: heals her kind. Black: raises the dead. | Hit her while she prays between shades. |
| Dust | Stuns towers inside it; hurts enemies inside it. | Build away from the ring, or wait it out. |
| Pesticide | Stuns every tower that isn't burrowed. | Press B before the cloud lands. |
| Stinger | Makes towers nearby miss for a moment. | Spread your ants out. |
| Bird shadow | Snatches any tower under it. | Burrow before it lands. |
| Swarm Frenzy | Every tower attacks twice as fast for 10 s. | Save it for a big wave. |
| Royal Gift | A free upgrade for one tower. | Spend it on your best ant. |

## Hint after a loss

The result screen picks one line, chosen by which kind of enemy reached the Queen most often:

| Most damage from | Hint |
|---|---|
| Wasp | "Wasps got through. Only Bullet Ants hit flyers." |
| Rhino Beetle | "Rhinos shrugged you off. Crazy Ant poison ignores shields." |
| Scarab / Mantis Spawn | "The swarm got through. Fire Ants burn crowds." |
| Rolly Polly | "Rolly Pollies rolled past. Slow them with Sap Ants." |
| Centipede | "Each Centipede piece is faster. Put more damage near the hill." |
| anything else | "Try upgrading fewer towers and building more." |

## Meadow fixes in the same pass

- Wave 1: "The Meadow is wide. Spread your ants along the road."
- Wave 4: change "Bees" to "Wasps fly. Only Bullet Ants can hit them."
- Waves 7, 8, 9 are blank now. Proposed:
  - 7: "Two roads of trouble. Check your target orders."
  - 8: "Dust again. Build where it can't reach."
  - 9: "The bird is back. Keep a finger on B."
- The lessons replace the F1 controls box. It becomes a small key strip at the bottom edge,
  still toggled with F1.

## Past the GDD (after Boot Camp is played)

- **Field Guide.** Every name card collected in one book, reachable from Home and Pause. Each entry
  adds a real ant or insect fact.
- **Training Grounds.** A sandbox with free Honeydew, where you can spawn any enemy or hazard.
- **Drills.** Short challenges with bronze, silver and gold medals: Burrow Drill, Air Raid,
  Squash Rush, Budget Hold.
- **Class bridge.** When kingdom towers come in, a B2 variant teaches the eight classes.

## Build order

1. Step engine and pointer, then B1. Nilly plays it.
2. Role tags, then B2.
3. Name cards (saved in `seenCards`, save version 4), then B3. Name cards also turn on in the Meadow.
4. B4, chapter unlocks, Skip Boot Camp, hint after a loss, Meadow fixes.
5. Outside playtest with the 11-20 observation sheet.

## Questions for Nilly

1. Is the wording right? Mark any line to change.
2. Four levels, or fold them into one longer Tutorial Hill?
3. Gate the first time, or prompts that never pause?
4. Is the Queen the voice?
5. Are 200 Honeydew for B1 and a 25% drop chance for B4 right?
6. Which extras, in what order?
