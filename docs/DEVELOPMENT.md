# Company Pet development

## Build

```powershell
dotnet run --project tests
.\scripts\build.ps1 -BuildOnly
.\scripts\package.ps1
```

`build.ps1` without `-BuildOnly` installs into the Taxman Dev profile and keeps `mods.yml.bak-pet`. Override `REPOManagedDir`, `BepInExCoreDir` and `REPOLibDir` for another installation.

## Runtime

- The dog has no collider and no PhotonView. The host thinks for it (`Brain.cs`) and sends its state with Photon event 180, tag `CompanyPet/2`. Operations: 0 state, 1 motion ten times a second, 2 request from a player, 3 sound and text, 4 version. Raise the tag's number when the state's layout (`Wire`) changes.
- It walks on the game's NavMesh and looks for harmful zones itself (`Hurts.cs`).
- What it carries is a real object: the host moves its rigidbody to the mouth, so the game syncs it. While held it ignores doors, carts and loose objects (`Pass`), otherwise the pull tears doors off. Doors in the way are turned around their pin (`Doors`).
- `Destination` ranks drop places: 3 at the player's feet (baby only), 2 beside the open extraction point, 1 beside a cart, 0 at the truck. An object already delivered goes on only to a better place.
- `Quota` compares the loose value with what the extraction points still need, plus 20%, before a bite.
- Kibble and memory chip are built from a vanilla grenade (`Items.cs`). Kibble is a real shop item, added to the end of the shop's list, which the game reads first.
- The dog lives in the run's save: `companyPetOwned`, `Broken`, `Chip`, `Food`, `Name`, `Fetched`, `Dug`, `Hunger` in `StatsManager.runStats`.
- `companyPetHunger` follows `Rules.Starve`: 1 when a level ends with no food, then 2 plus the levels spent switched off. It moves on in `SetUp`, once per place, so a reloaded save counts nothing twice.
- Ages: `Rules.cs` holds each age's bar, shares and body (`Shape`). The hunger, range and health settings are those of a young dog; the others are shares of them, so a config from 1.0 stays valid. `Food` is in units of the bar, `CompanyPetApi.Food` a percentage.
- Growth: `companyPetOut` is 1 while a level runs. `Save.Grow`, called by the shop's stock and by `SetUp`, reads it once, counts the level in `companyPetGrowth` and clears it. Nothing grows by itself: `Manager.Offer` puts the upgrade kit in the truck (`PetState.Kit`, levels only) while the dog is ripe, `Ask.Grow` checks the player and the dog (5 m) and calls `Turn`.
- Beds: `Nest.cs` holds the model, size and place of each bed. Places are measured from `TruckSafetySpawnPoint` in the game's truck, the same in every start room. The shop always uses the cage.
- Orders (`Order`): follow, work, ship. Every level starts with follow (`PetState`). `S.Owner` is the actor number of the player who whistled or fed it last.
- Monsters: `Rules.Meet` decides, `Threat` applies. The stun is the game's own `StateStunned.Set`. `Difficulty3` enemies are never bitten.
- `Castle.cs` reaches Bouncy Castle by reflection: `CastleItem.All`, `Available`, `Pressure.State`, `Pressure.Patches`, `Hit(bool, int, bool)` and `ModConfig.Patches`. Keep those names there, or the dog logs a warning and leaves castles alone.
- Dev menu key: ScrollLock.

## Assets

- `tools/blender`: `model.py` (dog), `props.py` (cage, bag, chip), `beds.py` (kennel, basket, upgrade kit and its arrow), `bake.py` (mesh and atlas), `render.py` and `board.py` (pictures).
- `tools/blender/ages.py`: what the baby and the adult wear, one asset; the dog itself is `model.py` with scaled parts (`PetView`). `ages_board.py` renders the ages in any pose.
- `tools/anim/film.py` draws the poses of `Animator.cs`.
- `tools/sound/make.py` mixes the sounds from the npm package `game-sound-effects` (CC0) and the recordings in `tools/sound/recordings` (OwlishMedia and OpenGameArt, CC0).
- `tools/icon/icon.py` draws the icon with the shared `render3d.py`.

## Not checked yet

Solo in the game: 1.0, and the ages, whistle and castle bite of 1.1. The beds have been seen in the truck too. Not seen yet: the upgrade kit used on a real run, the bite on a monster, a second player's view.
