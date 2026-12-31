# 3d-unity-journal

What the programs of a business record: activities. A sale of the day is a good one; a guest who left without paying is a negative one. The game shows them, the player acts on them, and later the same activities can go to real software.

### Logic

- `Activity`: which program, what happened, the money, the person or the goods, and whether it is negative.
- `ActivityBook`: the latest 100 activities, totals of every kind of failure, and how many failures the player has not seen. It is plain data for a save.
- `IActivitySink` and `Outbox`: the place where real software connects. The outbox offers every activity until the software confirms it.
- `JournalView`: the list on uGUI, with the look and the texts of the game.

### Connecting real software

Write one class that implements `IActivitySink`, send the activities to the API of the program, and answer with the id of the last one that arrived. Then call `Outbox.Send()` from time to time. The rules of the game do not change.

### Status

v0.2, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`. No real software is connected yet.
