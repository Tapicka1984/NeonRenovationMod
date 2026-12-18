# Adding a flat

Make a new folder in `flats` and put a `flat.json` in it. The mod loads every folder it finds when the game starts, no programming needed. The easiest start is a copy of an existing flat with a new `id`.

```
flats/
  08_my_flat/
    flat.json
    plan.jpg      (optional picture for the catalogue, plan.png works too)
```

Then, in the mod folder:

1. `python check_flat.py` tells you if Zoey could walk out through a wall or can't reach the bed, the shower or the door.
2. `get_sprites.bat` gets any new furniture from the game and draws `plan.jpg` if it's missing. To draw it again, delete it first.

If a file is broken, the mod skips that flat and writes the reason to `NeonRenovationMod.log`.

## flat.json

| Key | Meaning |
| --- | --- |
| `id` | Unique name, saved in the player's save. Don't change it later. |
| `name`, `description`, `author` | Texts in the catalogue. |
| `price` | Price in game money. |
| `size`, `bedrooms`, `bathrooms`, `balcony`, `features` | Facts in the catalogue. Up to five features are shown. |
| `order` | Position in the catalogue, lowest first. |
| `ambient` | Colour and strength of the light in the whole flat. |
| `markers` | Places with a function. |
| `lights` | Lamps. |
| `colliders` | Boxes Zoey can't walk through. |
| `objects` | Everything you can see. |

One unit is about one metre, `x` goes right and `y` goes up. Positions can be negative. Colours go from 0 to 1.

### markers

`kind`, `x`, `y`, `w`, `h`. The position is the centre.

- `Spawn`: where Zoey appears (required)
- `Exit`: the front door (required)
- `Bed`: sleep until morning
- `Shower`: the shower minigame, there can be more of them

### lights

`x`, `y`, `radius`, `inner` (radius of full light), `intensity`, `falloff` (0 to 1), `r`, `g`, `b`.

### colliders

`x`, `y`, `w`, `h`, `rot` (degrees). Close the flat all around, the front door too. Zoey uses the `Exit` marker, she doesn't walk out.

### objects

| Key | Default | Meaning |
| --- | --- | --- |
| `sprite` | | Picture, see below. |
| `x`, `y` | 0 | Position of the pivot. |
| `pivotX`, `pivotY` | 0.5 | Pivot in the picture, 0 to 1 from the bottom left. |
| `ppu` | 100 | Pixels per unit. |
| `sx`, `sy`, `rot`, `flipX`, `flipY` | 1, 1, 0, false, false | Scale, rotation, mirroring. |
| `r`, `g`, `b`, `a` | 1 | Tint and opacity. |
| `kind` | `object` | `floor` is always under Zoey, `overlay` always over her, `object` depends on `sortY`. |
| `order` | 0 | Drawing order for `floor` and `overlay`, higher is on top. |
| `sortY` | 0 | For `object`: the line on the floor where the thing stands. Zoey is in front of it when she is below this line. |
| `sortOffset` | 0 | Order of things with the same `sortY`. |
| `rw`, `rh` | 0 | Size of the picture in pixels. Needed when the game has more pictures with the same name. |
| `name` | | Any name. `AutoDoor` has a function, see below. |

### Pictures

- Game pictures: `GameSprites/<any folder>/<name of the sprite in the game>.png`. `get_sprites.bat` finds them by name and puts them in `sprites`. Please don't share that folder, it's the game's art.
- Your own pictures: put the PNG in the folder of your flat and use its name, for example `"sprite": "my_poster.png"`.
- Plain colours: `GameSprites/Basic/White.png`, scaled and tinted. All walls and floors are made of it.

### Sliding doors

Parts of a door are called `AutoDoorL#kitchen` and `AutoDoorR#kitchen`. They slide left and right when Zoey comes closer. `AutoDoorU` and `AutoDoorD` slide up and down. Use a different word after `#` for each door, and one more `#` for extra parts of the same leaf, for example `AutoDoorL#kitchen#handle`.
