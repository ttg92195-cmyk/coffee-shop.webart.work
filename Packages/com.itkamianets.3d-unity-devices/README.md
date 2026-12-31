# 3d-unity-devices

Devices that people use inside a 3D world, so that a game can show information where a real person would look for it: on a tablet on the wall, on a till, on a phone or on a watch.

### Logic

- `MountedScreen`: a dark body with a world space canvas on its front. `Create` makes it, `Put` turns it to the reader, `PlaceFor` finds the wall in front of somebody, or a place in the air for a screen that hangs from the ceiling.
- `HeldDevice`: the motion of a phone or a watch. `Notice(seconds)` buzzes and brings it up, `Keep` holds it there, `Up` (0 to 1) and `Shake` move what the game draws.
- `Bearing`: how far to turn and how far to walk from a person to a place, for an arrow on a watch.

The package draws no words, colours or programs: the game does.

### Status

v0.1, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`. The folder is a complete package, so it can move to its own repository without changes.
