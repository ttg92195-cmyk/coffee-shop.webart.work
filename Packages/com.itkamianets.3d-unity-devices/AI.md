# AI.md: 3d-unity-devices (for coding agents)

`com.itkamianets.3d-unity-devices`: screens in the world and devices in the hand. Namespace and assembly `ITKamianets.Engine.Devices`. It depends on `com.unity.ugui` only. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/MountedScreen.cs` | `MountedScreen`: `Create(name, parent, width, units, body)`, `Page`, `Size`, `Put(place, reader, lean)`, `PlaceFor(eye, way, far, out onWall)` |
| `Runtime/HeldDevice.cs` | `HeldDevice`: `Notice(seconds)`, `Keep`, `PutAway()`, `Update(seconds)`, `Up`, `Shake`, `IsUp`, event `Buzzed` |
| `Runtime/Bearing.cs` | `Bearing(from, yaw, to)`: `Turn`, `Distance` |

## Traps

- `Page` is a canvas without a raycaster: it is for reading. Open a large copy on the screen when something has to be pressed.
- `PlaceFor` needs colliders on the walls, and an eye outside of every collider, or it measures from the wrong place.
- A canvas is read from behind its forward axis: use `Put`, never `LookAt`.
