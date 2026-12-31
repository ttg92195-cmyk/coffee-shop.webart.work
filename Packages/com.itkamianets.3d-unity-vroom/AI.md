# AI.md: 3d-unity-vroom (for coding agents)

`com.itkamianets.3d-unity-vroom`: reads VRoom projects by id. Assembly `ITKamianets.Engine.VRoom`, on glTFast, Newtonsoft and URP. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/VRoomProject.cs` | `VRoomProject` (`FindId`, `Read`, `Placed`), walls, openings, pieces, finishes |
| `Runtime/VRoomClient.cs` | `VRoomClient` (`Project`, `Catalog`, `Model`), `VRoomProblem`, `Answer` |
| `Runtime/VRoomCatalog.cs` | `VRoomCatalog` (`Read`, `Find`, `FileFor`), `VRoomModel` |
| `Runtime/VRoomGeometry.cs` | `Outline`, `Bounds`, `Area`, `Inside`, `Entrance`, `FaceStreet`, `Solid` |
| `Runtime/WalkMap.cs` | `BlockLine`, `BlockBox`, `BlockWhere`, `Reach`, `CanStand`, `StandNear`, `StandWhere`, `Way` |
| `Runtime/VRoomRoom.cs` | `VRoomRoom` (`Build`, `Furnish`, `Inside`), `VRoomThing`, `RoomGrid` |
| `Runtime/FinishCatalog.cs` | Finishes of VRoom by id, a copy of its code |

## Usage rules

- The format is that of `ApartmentWallBuilder.Scene.cs` and `ApartmentWallBuilder.Inner.cs` in VRoom. When it changes there, change `VRoomProject` and add a test.
- Read only. The package never signs in and never writes to VRoom.
- Order of `WalkMap`: block everything, call `Reach` once from a free place, then ask.
- Tests give `VRoomClient` their own answers: no network in tests.

## Traps

- An opening is measured from the start of its wall. An inner wall that is joined to the outside wall moves its start, so `Read` moves the openings too.
- Never wait for `FinishCatalog.Prepare` on the main thread (`Wait`, `Result`): it ends there.
- A piece has its front to +z at angle 0. Walls of VRoom go around with the inside on the left.
- New finishes of VRoom must be copied by hand. An unknown id gives the plain material.
