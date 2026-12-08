# WindowStrike.Core.Tests

Runs the Core EditMode tests without Unity. `WindowStrike.Core` is compiled with
`noEngineReferences: true`, and the tests only depend on NUnit, so this project
links both source trees directly.

```bash
dotnet test Tests/WindowStrike.Core.Tests/WindowStrike.Core.Tests.csproj
```

CI runs this before the desktop builds. The Unity Test Runner remains the
authoritative EditMode run inside the Editor.
