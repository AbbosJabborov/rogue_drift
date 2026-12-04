# Smashy Dawn: Game Design Doc

Dec 3, 2026 · @Claive

## Vision and pillars

Smashy Dawn is a one-thumb mobile car survivor: enemy cars chase you through the night, and you win by making them wreck each other until dawn. Think 20 Minutes Till Dawn meets Smashy Road, with Need for Speed's garage, rivals and risk-versus-reward heat. Portrait, angled 3D, runs of about 10 minutes.

**Pillars**

1. **Evade, don't shoot.** Most kills come from enemy-on-enemy crashes, walls, barrels and burning wrecks, not from your own gun.
2. **One thumb, readable chaos.** Drag to steer; the car drives itself. At 60 enemies the screen must still be legible.
3. **Short runs, real payoff.** Every run ends with money toward a new car or upgrade, win or lose.
4. **The car is the build.** Each car has its own handling, mass and starting perk, so switching cars changes how you play.

## Core loop

Steer, bait, wreck, collect, upgrade, repeat; every run feeds the garage.

- **Moment (seconds):** steer away from a pack, line enemies up with a wall, barrel or burning wreck, and let them crash. Every wreck drops scrap; crash kills drop more.
- **Run (10 minutes):** scrap fills the XP bar, each level offers 3 upgrades, enemies escalate in tiers, bosses arrive on a schedule, and dawn ends the run.
- **Meta (days):** run money buys cars, performance upgrades and cosmetics. Better cars unlock higher Heat levels and new maps.

## Run modes

Timed is the main game; Endless is a score chase unlocked after the first timed clear.

|  | Timed | Endless |
| --- | --- | --- |
| Length | 10:00, dawn ends the run | No cap |
| Goal | Survive to dawn | Survive as long as possible |
| Bosses | 2 to 4 by Heat level, final boss at 8:30 | One every 3:00, cycling and scaling |
| Difficulty | Fixed curve, enemy tiers unlock on schedule | Keeps scaling, no ceiling |
| Lose | Health reaches 0 | Health reaches 0 |
| Money | Kills + bosses + $500 completion bonus; death keeps all kill money | Kills + bosses; payout halves after 15:00 to block farming |
| Score | Kills, crashes, best combo | Survival time, then kills |

## Combat and systems

You never shoot: you steer, and the world does the killing. Values below are the current prototype defaults.

- **Health:** 100 HP, 34 damage per hit (3 hits), 1s invulnerability after a hit.
- **Crash kills:** an enemy hitting another enemy, a wall, a barrel or a burning wreck at over 100 closing speed takes 1 damage (2 over 260). Crash kills drop double scrap and build a combo (2.5s window); every 4th chain triggers slow-mo.
- **Wrecks:** dead cars stay about 20s, burning. Enemies touching one take 1 damage per second and crash into it.
- **Hazards:** concrete barriers, cones and explosive barrels (blast radius about 100, it hurts you too).
- **Scrap and levels:** scrap fills XP; each level offers 3 random upgrade cards. Target about 14 levels per 10-minute run.
- **Upgrades:** passive weapons (Oil Slick, Horn Blast, Road Mines), stats (Nitro, Grippy Tires, Armor Plating, Ram Plate, Magnet, Repair Kit) and Wrecker (longer, hotter wrecks).
- **Planned:** weapon evolutions (Oil Slick + flame exhaust = burning slick), sawblade wheels, tow chain, EMP.

## Enemies

Seven enemy types arrive in tiers across the 10 minutes, each one changing how you bait crashes. Chaser, Van and Interceptor exist in the prototype; the rest are proposed. Times are proposals for a 10:00 run (the prototype ran 3:00).

| Enemy | Role | Behavior | HP | Appears |
| --- | --- | --- | --- | --- |
| Chaser | Fodder | Steers straight at you; low grip, so it overshoots | 2 | 0:00 |
| Van | Heavy | Slow, mass 2.5, shoves other cars; best killed against walls | 5 | 2:00 |
| Interceptor | Flanker | Fast, aims ahead of your velocity | 2 | 3:00 |
| Motorcycle swarm | Fodder | Packs of 5, very fast, dies to anything | 1 | 3:30 |
| Cop | Zone control | Drops spike strips that slow you for 2s | 3 | 5:00 |
| Truck | Area denial | Drops barrels behind it; you can detonate them | 6 | 6:00 |
| Kamikaze | Burst | Dives at you and explodes on contact, hurting nearby enemies too | 2 | 7:00 |

**Elites** (from 6:00): any type with double HP, a glowing outline and triple scrap and money.

**Scaling:** spawn gap shrinks from 1.5s to 0.4s, enemy speed rises 30% by dawn, +1 HP every 2:30, and a pack of 6 arrives from one side every 45s.

## Boss fights

A timed run has 2 to 4 bosses depending on Heat level, and the final boss always arrives at 8:30. Bosses are puzzles first: you hurt them with the environment, not by ramming.

&#91;embedded content: run timeline · 7 enemy tiers, boss slots by Heat\]

Higher Heat adds earlier bosses; the 8:30 final boss is fixed.

| Boss | Gimmick | How to beat it |
| --- | --- | --- |
| Bulldozer | Huge mass, shoves everything; charges in a straight line after a 1s red telegraph | Dodge the charge so it hits barriers or mines |
| Tow Truck | Fires a chain that grabs you and drags you toward it | Loop around a wall so the chain snags; it takes damage when the chain pulls it into the obstacle |
| Road Train | Long segmented truck; each segment has its own HP and the tail whips | Make it turn into walls so segments crash and break off |
| Dawn Hunter (final) | Black muscle car that drifts, leaves a flame trail and calls a pack at 66% and 33% health | Bait it through its own flame trail, barrels and wrecks; it enrages at 33% |

**Rules for every boss**

- Direct ram deals 5% of boss HP. Crashes into walls, barrels and wrecks deal 10 to 20%; mines deal 10%.
- Every attack has a telegraph of at least 1s.
- Reward: a guaranteed rare upgrade card, $250 (scaled by Heat) and a cosmetic drop chance.
- If the final boss is alive at 10:00 it flees: the run still counts as a win, without the boss bonus.

## Economy

Money is earned only from runs, mostly from eliminations. A first timed clear should pay about $2,500, so a second car is two to three runs away. All figures are balance targets to validate in playtests.

| Source | Payout |
| --- | --- |
| Chaser | $2 |
| Motorcycle | $1 |
| Interceptor, Kamikaze | $4 / $3 |
| Cop | $5 |
| Van | $6 |
| Truck | $8 |
| Elite | Triple the base type |
| Crash kill | x1.5; with a combo up to x2.5 |
| Boss | $250 each |
| Timed completion | $300 |
| Heat multiplier | Heat 1 to 5: x1.0, 1.25, 1.5, 1.75, 2.0 |

- **Death:** you keep every kill and boss payout; only the completion bonus is lost.
- **Endless:** payout halves after 15:00 so long runs cannot be farmed.
- **Pacing targets:** Heat 1 clear about $2,500, Heat 3 clear about $4,500, death at 3:00 about $400.
- **Sinks:** cars, performance upgrades, cosmetics and map unlocks (prices in the next sections).

## Cars and garage

Seven cars at launch, each with its own handling profile and one starting perk; the starter is free. Ratings are 1 to 5 and prices are proposals.

| Car | Archetype | HP | Speed | Grip | Mass | Starting perk | Price |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Pocket Rocket | Balanced hatchback | 3 | 3 | 3 | 3 | None | Free |
| Brute | Heavy muscle | 4 | 3 | 2 | 5 | Ram hits deal +1 damage | $6,000 |
| Drifter | Light tuner | 2 | 4 | 5 | 2 | Hard drifts leave short oil patches | $10,000 |
| Hauler | Pickup | 5 | 2 | 2 | 4 | Wide scrap magnet | $16,000 |
| Dust Devil | Rally car | 3 | 4 | 4 | 3 | Immune to oil and spike strips | $26,000 |
| Bulwark | Armored sedan | 5 | 2 | 2 | 5 | Blocks the first hit every 10s | $40,000 |
| Dawnbreaker | Hypercar | 2 | 5 | 4 | 2 | Starts with Horn Blast | $80,000 |

- **Garage:** 3D turntable, stat bars, buy and select, plus a test-drive lot with no enemies (proposed).
- **Unlocks:** cars are bought with money; Dawnbreaker also needs a Heat 3 clear on any car (proposed).

## Customization

Performance upgrades are permanent per car and capped at about +20%, so no car outgrows the roster. Cosmetics change looks only.

| Upgrade | Per tier | Tiers | Cost per tier |
| --- | --- | --- | --- |
| Engine | +4% speed | 5 | $400, 700, 1,200, 2,200, 4,000 |
| Tires | +4% grip | 5 | Same |
| Armor | +5 max HP | 5 | Same |
| Bumper | +1 ram damage at tiers 3 and 5 | 5 | Same |
| Magnet | +8% pickup radius | 5 | Same |

Maxing one car costs about $42,000.

- **Starting module:** one slot, unlocked by boss kills, that starts the run with a chosen weapon (Oil Slick, Mines or Horn Blast).
- **Cosmetics ($200 to $3,000):** paint and finishes, wheels, decals, body kits, underglow, exhaust flames, skid-mark color, crash-explosion style, horn sound.
- **Earned extras:** some cosmetics drop from bosses or come from challenges and are never sold.

## Need for Speed inspiration

We borrow the risk-versus-reward loop, the rivals and the garage from Need for Speed, and skip the racing itself.

| Idea | Inspired by | How it fits here | Priority |
| --- | --- | --- | --- |
| Heat level | Need for Speed Heat | Pick Heat 1 to 5 before a run: more and tougher enemies, more bosses, bigger money multiplier. Replaces easy, normal, hard | Core |
| Rival bosses | Most Wanted (Blacklist) | Bosses are named rivals with a portrait, an intro line and a reward for wrecking them | Core |
| Garage and visual tuning | Underground | Paint, body kits, wheels and underglow on a turntable | Core |
| Takedown cam | Hot Pursuit, Rivals | Slow-mo and a TAKEDOWN banner on big crash kills; short replay on death | High |
| Pursuit tech | Hot Pursuit | Spike strips, EMP and roadblocks used by enemies and as player upgrades | Medium |
| Police escalation | Hot Pursuit | At Heat 4 to 5, cops bring roadblocks and a helicopter spotlight | Medium |
| Challenges and leaderboards | Autolog (Hot Pursuit, 2010) | Daily seeded run with a friends leaderboard | Later |
| Night racing mood | Underground | Already in: the run is a dusk-to-dawn palette shift | Done |

## Maps

Six maps, each with one signature hazard that changes how you bait crashes. The first is the prototype's parking lot. Prices are proposals.

| Map | Setting | Signature hazard | Unlock |
| --- | --- | --- | --- |
| Night Lot | Open parking lot | Walls, cones and barrels | Start |
| Highway Overpass | Lanes with guard rails | Rails funnel enemies into lines | $8,000 |
| Harbor Docks | Containers and a water edge | Water destroys any car instantly | $15,000 |
| Salt Flat | Open desert | Low-grip patches, no walls | $20,000 |
| Snow Pass | Narrow icy road | Ice for everyone, cliff edges | $30,000 |
| Neon City | Tight streets | Dense walls, short sight lines | $45,000 |

## Controls, camera and mobile UX

The whole game is playable with one thumb dragging anywhere on screen.

- **Input:** drag to steer with a floating stick; the car drives itself and slides. No gas or brake buttons. Arrow keys or WASD for desktop testing.
- **Camera:** chase camera tilted about 46 degrees, field of view 52, about 440 world units visible across a portrait screen. Orientation is fixed, so screen-up is always forward.
- **HUD:** health and XP bars top-left, dawn timer top-right, red arrows for off-screen enemies, a boss bar during boss fights, combo counter.
- **Level-up:** the game pauses and shows 3 cards; tap one to continue.
- **Performance:** 60 fps on a mid-range phone; 60 enemies maximum, one pooled particle system, one merged mesh per car.
- **Comfort:** haptics on hits and crashes, a reduced-shake option and colorblind-safe enemy markers.
- **Quitting:** leaving a run keeps the money earned so far.

## Art and audio direction

Color is the progress bar: the run moves from deep-navy night to orange dawn, and everything else stays simple and readable.

- **Look:** low-poly, vertex-colored, flat-shaded cars with blob shadows, readable as small silhouettes on a phone.
- **Readability:** enemy types differ by silhouette and color, bosses are about twice the size with their own glow, wrecks burn orange.
- **Effects:** sparks, smoke, skid marks, slow-mo on combos, screen shake scaled to hit size.
- **Audio:** engine pitch follows speed; crash sounds layered by size; a driving synth score that adds a layer each level and resolves at dawn; one theme per boss.

## Parked ideas

The drift nitro boost stays out of the main game: in the 3D prototype it felt out of control, so we revisit it later.

| Idea | Why parked | Revisit |
| --- | --- | --- |
| Drift nitro boost | Charge by drifting, release to boost at 1.8x speed with invulnerability; steering felt hard to control | After the core loop and bosses are tuned; try a shorter boost, tap to fire, or a per-car ability |
| Ramps and jumps | Needs vertical physics | With the maps milestone |
| Weapon evolutions | Needs 6 or more weapons first | After the weapon roster is set |
| Daily seeds and ghost replays | Needs a backend | After launch |
| Co-op | Large scope | Not planned |

## Prototype findings

The core idea works; bosses, the economy and late-game density are still untested.

- The 2D top-down prototype of Smashy Dawn looked promising.
- The 3D chase-camera prototype (Three.js, 46 degree tilt) adds walls, barrels, burning wrecks and crash combos.
- The drift nitro boost felt out of control and is parked.
- Prototype defaults are tuned for a 3:00 run. For 10:00 set `dawnTime` to 600, keep `xpGrowth` at 1.4 (about 14 levels at roughly 1,200 scrap, an estimate), and use the enemy scaling in the Enemies section.
- Untested: boss fights, 60 enemies on a real phone, upgrade balance and the money curve.

## Roadmap

Five milestones, each with an exit gate. No dates yet.

1. **Core feel:** retune the prototype for a 10:00 run on one map, nitro removed. Gate: a full run is fun start to finish.
2. **Vertical slice:** 3 cars, 7 enemy types, the first 2 bosses, Heat 1 to 3. Gate: friends replay it unprompted.
3. **Meta loop:** run payout, garage, car purchase, upgrades, first cosmetics. Gate: players buy a second car within 3 runs.
4. **Content:** all 7 cars, 4 bosses, 6 maps, Heat 4 to 5, Endless mode.
5. **Polish:** takedown cam, audio, haptics, low-end phone performance pass.

## Open questions

- [ ] Must the final boss die for the win, or may it flee at 10:00 as proposed?
- [ ] On death, keep all kill money (proposed) or a reduced share?
- [ ] Heat levels 1 to 5, or fixed easy, normal and hard?
- [ ] No ads, paid currency or purchases (assumed), or add some later?
- [ ] Are cars bought with money only, or also gated by Heat clears?
- [ ] Is a once-per-run revive allowed?
- [ ] Engine for the real build: Unity or web?
- [ ] Final art style: flat-shaded low-poly as in the prototype, or a PSX look?

answers to open questions:

1. flee at 10
2. on unlim, keep all money, on timed, you dont get money if dead. there's set bounty if you finish and you get bonus money of kills.
3. heat levels
4. not really planning monetization, everything comes with grind.
5. money only, but some behind achievements, where you may have to get N number of kills, or distance covered to unlock the car or parts.
6. yea, but costs big money, increases per revive and resets after run ends
7. im building on unity, will publish for android on play store and webgl on itch.io
8. lets keep it low poly for now, i havent decided yet, let me make mvp on lowpoly
