# Dropping in your own art and sound

Everything has a built-in placeholder, so the game runs with zero art files.
To replace a placeholder, put a file in the right place. You don't need to change any code.

## Logo
`Assets/Resources/logo.png`. The splash screen, home screen and app icon use it.
It's imported automatically with its real aspect ratio. A transparent PNG works best, ideally 1024 px or larger.

## Sheru Bhai (pick ONE of the three options)

### A) A rigged 3D model (best looking)
`Assets/Resources/sheru/Sheru.prefab` (or `Sheru.fbx`)
- Faces **+Z**, feet at y = 0, about **1.8 units tall**.
- Has an `Animator` whose controller has states named:
  `Run`, `Jump`, `DoubleJump`, `Slide`, `Crash`, `Idle`.
  If `DoubleJump`/`Idle` are missing, the game falls back to `Jump`/`Run`.
- Skins: either add `Sheru_gold.prefab`, `Sheru_blacksuit.prefab`, `Sheru_sherwani.prefab`,
  or name the kurta material something containing "Kurta" and the game will tint it.

### B) 2D frames (your sprite sheets, shown as a billboard in the 3D world)
`Assets/Resources/sheru/sprites/`
```
run_00.png  run_01.png  run_02.png ...
jump_00.png ...
slide_00.png ...
crash_00.png ...
idle_00.png ...   (optional)
```
They're imported as sprites automatically (pivot at the bottom centre). They're shown at about 1.9 m tall and played at 14 fps.
Running speeds the frames up.

### C) Nothing
You get the procedural lion: white kurta, gold chains, black shades and a mane.

## Obstacles, coins, skyline (optional prefabs)
| File | Hitbox used by the game |
|---|---|
| `Resources/obstacles/Cone.prefab` | 0.64 × 0.9 × 0.64 m |
| `Resources/obstacles/Camel.prefab` | 1.1 × 2.6 × 2.4 m (needs a held jump or a double jump) |
| `Resources/obstacles/PoliceCar.prefab` | 1.8 × 1.52 × 4.3 m (you can run on the roof) |
| `Resources/obstacles/Chappal.prefab` | 0.6 × 0.4 × 0.8 m, flies at 1.35 m (slide under it) |
| `Resources/pickups/Coin.prefab` | – |
| `Resources/environment/Skyline.prefab` | far layer, about 460 m away |

Model each one facing **−Z** (toward the player), standing on y = 0, at the sizes above.

## Sound
`Assets/Resources/audio/` in mp3, ogg or wav:
`music`, `jump`, `coin`, `crash`, `record` (optional: `doublejump`, `slide`, `click`, `whoosh`).
Any missing sound is synthesized at startup.

## Font
`Assets/Resources/fonts/GameFont.ttf` (optional). For Devanagari speech bubbles, use a font that has Hindi glyphs,
such as Noto Sans Devanagari, and write the lines in `GameManager.cs`.
