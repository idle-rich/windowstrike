# Desktop prototype

Play directly over your live desktop. Replace this introduction with the first
goal, controls and restart path. Give one concrete window adjustment to try,
what changes on screen and how to use that change. This scaffold supplies the
transparent host only. It has no level, floor, controller or game rules.

## Host controls

With game focus: Esc pauses/resumes, F10 quits, F8 switches desktop source,
F9 toggles native mouse pass-through. Use P in simulation to add a window.

During native click-through play, move or resize windows without pausing.
When you release the window, keyboard control returns. Other focus loss
pauses and hides the game, including when you switch apps. Switching back
does not resume. Click the right-side button, press Esc or use Ctrl+Option+R
(macOS) / Ctrl+Alt+R (Windows) to continue. No Accessibility access is needed.

Launch with `-windowstrike-simulated` to start in simulation.

## Development

Implement the entry point in `Assets/Forge/Runtime/ForgeGame.cs` as a concrete
`ForgeGame : MonoBehaviour` before building. The builder attaches it to the scene.
Use Unity 2021.3.19f1, .NET 8 and the target's Unity build-support module.
From the project root, with UNITY set to the editor executable:

```sh
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj --configuration Release
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod ChildhoodForge.EditorTools.ForgeSceneBuilder.Rebuild -logFile -
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget StandaloneOSX -executeMethod ChildhoodForge.EditorTools.ForgeBuild.BuildMac -logFile -
```

Check the new build ID in the Unity log against the adjacent `.build.txt` file.
Rebuild replaces the scene. Keep scene setup reproducible in the builder.
For Windows, use `StandaloneWindows64` and `ForgeBuild.BuildWindows` in the
same namespace. Pass `-forgeName` and `-forgeCompany` for the player identity.

Keep the source LICENSE and complete NOTICE. Document imported media and
their terms in ASSET-LICENSES.md, provenance.json and LICENSES/.
