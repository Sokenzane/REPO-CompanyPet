<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-CompanyPet/main/icon.png" alt="" width="160">
</p>

# Company Pet

**Adds a robot dog that fetches loot for your crew. Feed it, or it starts biting the merchandise.**

You adopt it as a baby on training wheels. Keep it well fed and you can turn it into a big dog that bites monsters.

Everyone needs the mod and [REPOLib](https://thunderstore.io/c/repo/p/Zehs/REPOLib/). The host sets the rules. Works in solo and multiplayer.

## How it works

1. Find the cage in the shop and hold **E** to adopt the dog for $10,000. The whole crew shares it.
2. The dog starts each level at your side. Press **H** to whistle, and each whistle gives the next order: **work**, go **back to the truck** and wait, or **follow** you again without working.
3. At work, a baby stays near you and lays tiny objects at your feet. Older dogs go off on their own and drop things beside the open extraction point, never inside, or beside the cart.
4. Buy **kibble**, sold in every shop. Grab a bag, stand near the dog and press **E**.

Tap **E** on the dog to pet it, hold **E** to carry it. Carry it to its bed at the back of the truck to put it to sleep there. The baby's cage has a door you can close.

## Three ages

| | Baby | Young dog | Adult |
|---|---|---|---|
| Works | Within 8 m of you | Alone, up to 45 m | Alone, up to 60 m |
| Carries | Tiny objects | Small ones | Small and medium ones |
| Sees a monster | Whimpers and hides behind you | Growls, then runs to the truck if it comes closer | Bites it once, then backs off |
| Sleeps in | A small cage under the counter | A kennel | A basket woven from old cables |
| Food bar | 60 | 100 | 150 |
| Burned per level / per object | 10 / 3 | 15 / 5 | 25 / 6 |
| Health | 40 | 60 | 120 |

A level counts when the dog ends it with at least 40% of its food bar. After two of those a baby can become a young dog, after three more an adult. A bad level is simply not counted.

**The dog never grows by itself.** When it is ready, an upgrade kit with a glowing arrow appears against the back wall of the truck, at the start of the next level. Any player can hold **E** on it for two seconds, with the dog nearby. Leave the kit alone and the dog keeps its age for the whole run, at no cost. There is no way back once it has grown.

The baby stays with whoever whistled or fed it last. Dogs adopted before 1.1.0 are young dogs.

## Food and mood

The bulb on its tail shows its mood. So does the dial on its back.

| Mood | Food bar | What it does |
|---|---:|---|
| Very happy | 80% and up | Works fast and digs up as many as two cheap objects per level |
| Fine | 40% to 79% | Works |
| Hungry | 15% to 39% | Slow, and often stays lying about |
| Starving | Below 15% | Bites as many as two objects per level. Each loses 30% of its value |
| Empty | 0 | Crawls, whines, stops working |

It never bites when the crew would no longer have enough to finish the level.

<details>
<summary>Numbers: food, prices, bags</summary>

- A bag gives 40, whatever the dog's age. One bag per level keeps a baby or a young dog in shape. An adult slowly runs down on that and needs a second bag now and then.
- Each shop has one or two bags, from $2,000 to $5,000 each. Crews with an adult find one more.
- A dog that only follows you burns nothing for objects.
- It carries up to a weight of 1.6, an adult up to 4. It leaves alone whatever is in a cart, in an extraction point or in someone's hands.

</details>

<details>
<summary>What happens if nobody feeds it</summary>

At 0 food you have until the end of the level to bring it a bag. After that the dog **switches off**.

- It stays in its bed. One bag of kibble wakes it up, but it is still hungry.
- The shop can also repair it for $4,000.
- After two levels switched off, it is gone for good and you have to adopt a new one. Turn off `StarveForGood` if you find that too harsh.

</details>

<details>
<summary>Monsters, broken dogs and repairs</summary>

Whatever its age, a dog that sees a monster drops what it carries. Monsters nearby can hear the cry of a frightened one.

An adult in good shape bites a monster once and stuns it for 3 seconds. It then waits a minute before it dares again, and it can get hurt. It only growls at the biggest monsters. With an empty stomach it runs like the others. Turn off `AdultBites` if you want a peaceful dog.

The dog heals slowly. When it breaks, a glowing **memory chip** falls out. Bring the chip back to the truck and the next shop repairs the dog for $4,000. Leave the chip behind and you have to adopt a new dog.

</details>

## Installation

Use a mod manager (r2modman, Thunderstore Mod Manager): it also installs BepInEx and REPOLib. By hand, copy `CompanyPet.dll` into `BepInEx/plugins/`.

## Configuration

Edit `BepInEx/config/Sokenzane.CompanyPet.cfg` or use REPOConfig.

<details>
<summary>All settings</summary>

| Section | Settings |
|---|---|
| General | Enabled, Language, Volume, WhistleKey (H), PetName (empty: random) |
| Shop | AdoptPriceK (10), RepairPriceK (4), KibbleBagsMin / KibbleBagsMax (1–2), KibblePriceMinK / KibblePriceMaxK (2–5) |
| Hunger | PerLevel (15), PerObject (5), both for a young dog, PerBag (40), StarveForGood (on) |
| Work | Range (45 metres), BabyRange (8 metres), MaxWeight (1.6), DigPerLevel (2), BitesPerLevel (2), BiteDamage (30%), CastleBite (15%) |
| Danger | Fear (on), AdultBites (on), BiteStun (3 s), BiteEvery (60 s), YelpAttracts (on), Health (60, young dog), FriendlyFire (off) |
| Growth | Ages (on), WellFed (40%), LevelsToYoung (2), LevelsToAdult (3) |
| Dev | DevMenuEnabled (off), DevMenuKey (ScrollLock) |

</details>

<details>
<summary>Language: English and French</summary>

Set `Language` in **1. General** to `Auto`, `English` or `French`. Auto follows the game. Each player can choose separately.

</details>

<details>
<summary>Test menu (off by default)</summary>

Enable the test menu and press **ScrollLock**, or use the optional [Sokenzane Mods Dev Menu](https://thunderstore.io/c/repo/p/Sokenzane/Sokenzane_Mods_Dev_Menu/) (**F9**). Use ↑ / ↓ and Enter. The host can give the crew a dog, change its age and hunger, make it ready to grow, starve it step by step, make it dig, bite an object or the bouncy castle, flee or break, and spawn kibble or an object its size.

</details>

## With other mods

<details>
<summary>Bouncy castle, vending machines, contract, trophies and API</summary>

- [Bouncy Castle](https://thunderstore.io/c/repo/p/Sokenzane/BouncyCastle/) 1.0.1 or later: a hungry or starving dog may bite a castle left on the floor. That makes one hole, which you patch like any other. Once per level at most, and never when the castle has no patch left (setting `CastleBite`).
- [Vending Machines](https://thunderstore.io/c/repo/p/Sokenzane/VendingMachines/) 1.1.0 sells kibble in the levels, a little dearer than the shop, once the crew has a dog.
- [Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.10.0 adds **Good Dog**: finish the level with a very happy dog. Offered only to crews with a dog.
- [Trophy Room](https://thunderstore.io/c/repo/p/Sokenzane/TrophyRoom/) 1.1.0 adds three trophies.

`CompanyPet.CompanyPetApi` exposes `IsEnabled`, `HasPet`, `IsOwned`, `IsBroken`, `IsOff`, `CanEat`, `Food` (0 to 100), `Mood`, `Age`, `Fetched`, `Dug`, `Bites`, `Starved` and `Name`. `Bites` counts on the host only.

</details>

## AI disclosure

This mod was made with generative AI. The code, texts, 3D models and icon were made by Anthropic's Claude. The barks, growl, breaths, whistle, bites and clicks are edited CC0 recordings. Sokenzane designed and directed the mod.

## Source and license

[Source code](https://github.com/Sokenzane/REPO-CompanyPet) · [MIT license](LICENSE). Made by Sokenzane.
