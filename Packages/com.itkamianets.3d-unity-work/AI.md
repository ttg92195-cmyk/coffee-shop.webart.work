# AI.md: 3d-unity-work (for coding agents)

`com.itkamianets.3d-unity-work`: tasks of people at work, step by step. Namespace and assembly `ITKamianets.Engine.Work`, plain C# (`noEngineReferences`). It depends on no other package. Unity 6000.7.

| File | Public API |
| --- | --- |
| `Runtime/WorkStep.cs` | `StepKind`, `WorkQuestion`, `WorkStep<TPlace>` (`Take(WorkTime)` fills the durations and the good part), `WorkTime` (`Of(seconds, pace)`, `GameSeconds`, `GoodAfter`) |
| `Runtime/WorkRun.cs` | `WorkRun<TStep, TPlace>`: `Step`, `Progress`, `Running`, `Asking`, `Showing`, `Waiting`, `Note`, `Done`, `AverageQuality`; input `Press`, `Hold`, `Answer`, `Pay`, `GiveChange`, `TakeOver`; `Update(seconds)`; events `Marked`, `StepDone` |
| `Runtime/Skill.cs` | `Help`, `Skill.HelpAfter(learned)` |

## Usage rules

- A game derives its step (hand, sound) and its run. The run plans the steps of a task and gets the result of a finished one.
- `TPlace` is an enum of the game. The package knows nothing about scenes: the game decides when the player stands at a place and calls `Press`.
- Give real durations with `WorkTime`, never a bare number of seconds, so a screen can show the real time.
- Texts pass through the translate hook of the run. Translate the sentences in `WorkRun.cs` too.

## Traps

- A `Wait` step is pressed once. Pressing again does not stop it.
- Only `Timing` steps have a good part that costs quality.
- `Watch` needs `When`, and `Choose` keeps the order of its options and has no right one: never read `Question.Right` there.
