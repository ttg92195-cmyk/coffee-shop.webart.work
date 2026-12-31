# AI.md: 3d-unity-till (for coding agents)

`com.itkamianets.3d-unity-till`: receipts and a cash drawer. One assembly, `ITKamianets.Engine.Till` (`noEngineReferences`), no dependencies. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/Receipt.cs` | `PaymentKind`, `ReceiptLine`, `Receipt` (`Add`, `Pay`), `ReceiptBook` (`Next`, `Find`) |
| `Runtime/Drawer.cs` | `Drawer` (`Open`, `Take`, `Give`, `Lose`, `Close`) |

## Usage rules

- All types are plain data for a save. `ShouldSerialize...` keeps empty fields out of JSON made by Newtonsoft.
- Numbers of receipts grow by one and are never used twice.
- `Give` is money the receipts know about (a refund), `Lose` is money they do not know about (theft, wrong change).

## Traps

- `Next` reuses the oldest receipt when the book is full. Do not keep a reference to a receipt: keep its number and use `Find`.
