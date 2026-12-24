# Company Pet development

## Build

```powershell
dotnet run --project tests
.\scripts\build.ps1 -BuildOnly
.\scripts\package.ps1
```

`build.ps1` without `-BuildOnly` installs into the Taxman Dev profile and keeps `mods.yml.bak-pet`. Override `REPOManagedDir`, `BepInExCoreDir` and `REPOLibDir` for another installation.

## Runtime

- The dog has no collider and no PhotonView. The host thinks for it (`Brain.cs`) and sends its state with Photon event 180, tag `CompanyPet/1`. Operations: 0 state, 1 motion ten times a second, 2 request from a player, 3 sound and text, 4 version. Raise the tag's number when the state's layout (`Wire`) changes.
- It walks on the game's NavMesh and looks for harmful zones itself (`Hurts.cs`).
- What it carries is a real object: the host moves its rigidbody to the mouth, so the game syncs it. While held it ignores doors, carts and loose objects (`Pass`), otherwise the pull tears doors off. Doors in the way are turned around their pin (`Doors`).
- `Destination` ranks drop places: 2 beside the open extraction point, 1 beside a cart, 0 at the truck. An object already delivered goes on only to a better place.
- `Quota` compares the loose value with what the extraction points still need, plus 20%, before a bite.
- Kibble and memory chip are built from a vanilla grenade (`Items.cs`). Kibble is a real shop item, added to the end of the shop's list, which the game reads first.
- The dog lives in the run's save: `companyPetOwned`, `Broken`, `Chip`, `Food`, `Name`, `Fetched`, `Dug`, `Hunger` in `StatsManager.runStats`.
- `companyPetHunger` follows `Rules.Starve`: 1 when a level ends with no food, then 2 plus the levels spent switched off. It moves on in `SetUp`, once per place, so a reloaded save counts nothing twice.
- Dev menu key: ScrollLock.

## Assets

- `tools/blender`: `model.py` (dog), `props.py` (cage, bag, chip), `bake.py` (mesh and atlas), `render.py` and `board.py` (pictures).
- `tools/anim/film.py` draws the poses of `Animator.cs`.
- `tools/sound/make.py` mixes the sounds from the npm package `game-sound-effects` (CC0) and the two recordings in `tools/sound/recordings` (OwlishMedia, CC0).
- `tools/icon/icon.py` draws the icon with the shared `render3d.py`.

## Not checked yet

Nothing has run in the game. First things to look at: the cage's place in the truck and the shop, the feeding key, a full fetch with and without an open extraction point, a second player's view.
