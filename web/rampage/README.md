# Sheru Bhai: Rooftop Rampage (web, Three.js)

An original 3D rooftop survival game starring Sheru Bhai. No Unity needed: it runs in any modern browser
(phone or PC) using Three.js with real-time shadows, a sunset sky, bloom and PBR reflections.

## Play locally
```
cd web/rampage
python3 -m http.server 8000
# open http://localhost:8000
```
(It must be served over http; opening index.html as a file won't load the modules.)

## Controls
| Action | PC | Phone |
|---|---|---|
| Move | WASD / arrows | drag on the left side |
| Jump / double jump | Space (press twice) | JUMP (tap twice) |
| Glide with the gamcha | hold Space while falling | hold JUMP |
| Roar (clears goons around you) | Shift / Q | ROAR |
| Pause | Esc / P | II button |

Sheru Bhai throws chai flasks at the nearest goon on his own. Walk into ziplines' glowing rings to ride them,
land on trampolines to bounce high. Collect coins to level up and pick upgrades (Kadak Chai, Gold Chain
Orbit, Louder Roar, Thick Mane...). Rocket crates fire a homing barrage; samosas heal. A "Bada Don" boss
arrives every 55 seconds.

## Files
- `index.html` — page, HUD and screens
- `game.js` — the whole game (world generation, Sheru Bhai model, goons, weapons, effects, audio)

To ship on Android later, wrap this folder with Capacitor (or a Trusted Web Activity).
