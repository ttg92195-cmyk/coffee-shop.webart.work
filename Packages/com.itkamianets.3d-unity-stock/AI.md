# AI.md: 3d-unity-stock (for coding agents)

`com.itkamianets.3d-unity-stock`: batches, suppliers and deliveries. One assembly, `ITKamianets.Engine.Stock` (`noEngineReferences`), no dependencies. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/Shelf.cs` | `Batch`, `Shelf` (`Put`, `Has`, `Take`, `Expire`, `Left`, `Value`) |
| `Runtime/Delivery.cs` | `Supplier`, `DeliveryLine`, `Delivery` (`Total`, `Judge`), `Arrival`, `Packs.For` |

## Usage rules

- Amounts are whole numbers of the smallest unit (gram, millilitre, piece). Prices are for one such unit.
- All types are plain data for a save. `Left` and `Value` are methods, so they are not written into it.
- The game keeps the names, the prices and the rules of ordering.

## Traps

- `Take` gives what is there, which can be less than you asked for. Ask `Has` first.
- `LastDay` is the last day the goods can be used. 0 means they never go bad.
- `Judge` can answer `Late` only once for a delivery: set `Late` after it.
