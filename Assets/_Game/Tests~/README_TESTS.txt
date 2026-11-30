OPTIONAL - EditMode tests (only if you have time)
1) In repo root:
   git mv Assets/_Game/Scripts/Data       Assets/_Game/Scripts/Logic/Data
   git mv Assets/_Game/Scripts/Interfaces Assets/_Game/Scripts/Logic/Interfaces
   git mv Assets/_Game/Scripts/Gameplay   Assets/_Game/Scripts/Logic/Gameplay
   (create Assets/_Game/Scripts/Logic first; move the .meta files too - git mv on folders handles it)
2) Create Assets/_Game/Scripts/Logic/CaseOpening.Logic.asmdef with: { "name": "CaseOpening.Logic" }
3) Rename this folder from "Tests~" to "Tests" (remove the ~).
4) Window > General > Test Runner > EditMode > Run All.
