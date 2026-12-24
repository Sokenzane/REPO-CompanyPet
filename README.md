<p align="center">
  <img src="https://raw.githubusercontent.com/Sokenzane/REPO-CompanyPet/main/icon.png" alt="" width="160">
</p>

# Company Pet

A robot dog on the company payroll. It lives in the truck and brings back the small objects you walk past. Forget to feed it and it starts on the merchandise.

Everyone needs the mod and [REPOLib](https://thunderstore.io/c/repo/p/Zehs/REPOLib/). The host sets the rules. Works in solo and multiplayer.

## How it works

1. Find the cage in the shop and hold **E** to adopt the dog for $10,000. The whole crew shares it.
2. In a level, the dog fetches small light objects by itself. It drops them beside the open extraction point, never inside. If none is open, it drops them beside the cart.
3. Buy **kibble**, sold in every shop. Grab a bag, stand near the dog and press **E**.
4. Press **H** to whistle. The dog goes back to the truck and waits there. Whistle again to send it back to work.

Tap **E** on the dog to pet it, hold **E** to carry it. Carry it to its cage and close the door if you want it out of the way.

## Food and mood

The bulb on its tail shows its mood. So does the dial on its back.

| Mood | Food | What it does |
|---|---:|---|
| Very happy | 80 to 100 | Works fast and digs up as many as two cheap objects per level |
| Fine | 40 to 79 | Works |
| Hungry | 15 to 39 | Slow, and often stays lying about |
| Starving | 1 to 14 | Bites as many as two objects per level. Each loses 30% of its value |
| Empty | 0 | Crawls, whines, stops working |

It never bites when the crew would no longer have enough to finish the level.

<details>
<summary>Numbers: food, prices, bags</summary>

- A full dog has 100 food. It burns 15 at the start of each level and 5 for each object it brings back.
- A bag gives 40. Each shop has one or two bags, from $2,000 to $5,000 each.
- The dog carries small objects up to a weight of 1.6, from 45 metres around. It leaves alone whatever is in a cart, in an extraction point or in someone's hands.

</details>

<details>
<summary>What happens if nobody feeds it</summary>

At 0 food you have until the end of the level to bring it a bag. After that the dog **switches off**.

- It stays in its cage. One bag of kibble wakes it up, but it is still hungry.
- The shop can also repair it for $4,000.
- After two levels switched off, it is gone for good and you have to adopt a new one. Turn off `StarveForGood` if you find that too harsh.

</details>

<details>
<summary>Monsters, broken dogs and repairs</summary>

The dog is a coward. When it sees a monster it drops everything, yelps and runs to the truck. Monsters nearby can hear the yelp.

It has 60 health and heals slowly. When it breaks, a glowing **memory chip** falls out. Bring the chip back to the truck and the next shop repairs the dog for $4,000. Leave the chip behind and you have to adopt a new dog.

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
| Hunger | PerLevel (15), PerObject (5), PerBag (40), StarveForGood (on) |
| Work | Range (45 metres), MaxWeight (1.6), DigPerLevel (2), BitesPerLevel (2), BiteDamage (30%) |
| Danger | Fear (on), YelpAttracts (on), Health (60), FriendlyFire (off) |
| Dev | DevMenuEnabled (off), DevMenuKey (ScrollLock) |

</details>

<details>
<summary>Language: English and French</summary>

Set `Language` in **1. General** to `Auto`, `English` or `French`. Auto follows the game. Each player can choose separately.

</details>

<details>
<summary>Test menu (off by default)</summary>

Enable the test menu and press **ScrollLock**, or open the optional Sokenzane Dev Hub with **F9**. Use ↑ / ↓ and Enter. The host can give the crew a dog, change its hunger, starve it step by step, make it dig, bite, flee or break, and spawn kibble or a small object.

</details>

## With other mods

<details>
<summary>Vending machines, contract, trophies and API</summary>

- [Vending Machines](https://thunderstore.io/c/repo/p/Sokenzane/VendingMachines/) 1.1.0 sells kibble in the levels, a little dearer than the shop, once the crew has a dog.
- [Taxman Contracts](https://thunderstore.io/c/repo/p/Sokenzane/TaxmanContracts/) 1.10.0 adds **Good Dog**: finish the level with a very happy dog. Offered only to crews with a dog.
- [Trophy Room](https://thunderstore.io/c/repo/p/Sokenzane/TrophyRoom/) 1.1.0 adds three trophies.

`CompanyPet.CompanyPetApi` exposes `IsEnabled`, `HasPet`, `IsOwned`, `IsBroken`, `IsOff`, `CanEat`, `Food`, `Mood`, `Fetched`, `Dug`, `Bites`, `Starved` and `Name`. `Bites` counts on the host only.

</details>

## AI disclosure

This mod was made with generative AI. The code, texts, 3D models and icon were made by Anthropic's Claude. The barks, breaths, whistle, bites and clicks are edited CC0 recordings. Sokenzane designed and directed the mod.

## Source and license

[Source code](https://github.com/Sokenzane/REPO-CompanyPet) · [MIT license](LICENSE). Made by Sokenzane.
