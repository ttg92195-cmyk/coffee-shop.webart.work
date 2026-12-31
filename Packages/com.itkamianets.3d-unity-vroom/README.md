# 3d-unity-vroom

Loads a room made in [VRoom](https://github.com/IT-Kamianets/VRoom) by its project id and builds it in a Unity scene: outside and inner walls, doors, windows, finishes and furniture from the Assetra catalog. It also knows where people can walk. It has no words, prices or rules of a game.

```csharp
var client = new VRoomClient(folder);                              // keeps copies, so a room opens without a network
var (project, problem) = await client.Project("a link or an id", false);
if (problem != VRoomProblem.None) return;
var catalog = await client.Catalog(false);

project = VRoomGeometry.FaceStreet(project, new Vector2(0, 0));    // the entrance at this point, looking to -z
var room = VRoomRoom.Build(project, catalog, transform, view, sizeOf);
await room.Furnish(client, catalog, light: false);

var map = new WalkMap(VRoomGeometry.Bounds(project));              // mark walls and furniture, then ask for ways
```

- `room.Inside = false` cuts the walls near the camera low, for a view from above. `true` shows whole walls and the ceiling.
- `VRoomThing.Model.Tags` says what a piece is. A game reads its own tags, for example `coffee:till`.
- `light: true` loads the small model files, for phones.

Unity 6000.7 with URP. The materials are in `Runtime/Resources/VRoom`, so a player has their shaders.
