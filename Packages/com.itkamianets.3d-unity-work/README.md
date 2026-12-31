# 3d-unity-work

Hands-on tasks for a simulator game: a task is a list of steps at places, and the result is one number from 0 to 1. No scene objects, no engine references.

### Logic

- `WorkStep<TPlace>`: one step at a place of the game. Kinds: `Do` (press), `Timing` (start, stop in the good part), `Hold`, `Ask` (a question), `Change` (count money back), `Photo`, `Recipe` (put the right parts in) `Wait` (start it, it ends by itself), `Choose` (a question of taste, nothing is judged), `Watch` (goes on when the game says so) and `Enter` (the player enters things by id, for example on a till; all of `Wanted` and nothing else is right).
- `WorkTime(from, to, full, pace)`: how long the work takes in reality, in seconds, and how much faster the game shows it. `new WorkTime(25, 30, 40, 2.75)` is an espresso: good from 25 to 30 seconds, about 10 seconds of play.
- `WorkRun<TStep, TPlace>`: goes through the steps and judges them.
- `Skill` and `Help`: how many good tasks a player needs until nobody has to help.

### Status

v0.2, not a repository of its own yet: it is embedded in Coffee Shop Business Simulator, the first game that uses it. To use it in another game now, copy the folder into `Packages/`. The folder is a complete package, so it can move to its own repository without changes.
