# 3d-unity-stock

The goods of a business: what lies on the shelf, what it cost, when it goes bad, and what is on its way.

### Logic

- `Shelf`: one kind of goods in batches. The batch that goes bad first is used first. `Take` and `Expire` tell what the goods were worth.
- `Supplier`: price, delivery time, smallest order, and how often a delivery is late or too small.
- `Delivery`: an open order with its lines. `Judge` decides from a number between 0 and 1 whether it comes on time, late or short.

There is no clock and no random generator inside: the game gives the time and the numbers, so time away can equal time watched.

### Status

v0.1, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`.
