# RGDVD — Godot 4.8

Godot is the active engine direction for RGDVD. This project uses the standard GDScript build of Godot 4.8; no Unity account, activation, paid module, or C#/.NET installation is required.

## Current foundation

- Procedurally generated midnight city blockout with a road grid, sidewalks, lit windows, atmospheric fog and directional moonlight.
- RigidBody3D player vehicle with keyboard throttle, brake/reverse, steering, handbrake, suspension raycasts and lateral tyre forces.
- Chase camera with speed-sensitive field of view.
- Speed and gear HUD.
- Compatibility renderer selected to support a wider range of graphics hardware.

## Controls

- W / Up: accelerate
- S / Down: brake, then reverse
- A / Left and D / Right: steer
- Space: handbrake

## Open and run

Download the standard Godot 4.8 build, extract it, and open this folder with the executable. Godot is portable and does not require an installer. The game can also be validated and exported headlessly in GitHub Actions.

## License

Godot Engine is MIT-licensed. Include the Godot copyright and license notice in the distributed game. Third-party assets must retain their own license notices. The 4.30 GB RGDVD target remains a real-content target; the project must not be padded with dummy files to fake its size.
