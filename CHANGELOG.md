# Core Utils Changelog

## 3.0.0
BREAKING: requires Unity 6000.7 or newer
BREAKING: removed ResetOnPlayModeAttribute and its Editor handler, use Unity's AutoStaticsCleanup instead
BREAKING: removed Singleton.ResetStaticState
Singleton, GameUpdater and MessagingSystem now reset their static state through AutoStaticsCleanup
Marked the FSM with NoAutoStaticsCleanup, its only static is an immutable comparer

## 2.0.0
BREAKING: the FSM no longer starts its default state in the constructor, call Initialize() once the owner is fully constructed
BREAKING: ResetOnPlayModeAttribute moved from CodeUtils.EditorUtils to CodeUtils, stays Editor-only and compiles out of player builds, usages must be guarded with #if UNITY_EDITOR
BREAKING: RegisterNewState and UnregisterState return bool and log an error instead of throwing
Fixed the runtime assembly referencing the Editor-only assembly, which broke player builds
Fixed the FSM throwing whenever a state could be exited but no transition target accepted entry
Fixed UnregisterState leaving a dangling subscription that broke the next transition
Fixed the FSM throwing when updated after Dispose, and made Dispose idempotent
Fixed an unauthored transition request throwing instead of being rejected
Added EditMode tests covering the FSM
GameStateManager no longer exposes its FSM, it raises a StateChanged event instead

## 1.2.0
Moved the FSM to its own CodeUtils.FiniteStateMachine namespace
Added the Game FSM sample, showing the FSM driven by ScriptableObject state assets
Each state asset now declares its own allowed transitions and creates its runtime state
Added a sample scene with a UI to switch between game states at runtime

## 1.1.0
Changed namespace to be CodeUtils instead of UnityTechnologies.CodeUtils
Updated FSM to a better design, and better memory management

## 1.0.2
Added Changelod.md
Added more text in Readme
Fixed build error in KDTree

## 1.0.1
Added suport for Unsafe code in the asmdef.

## 1.0.0
Added all the basic feature to the project.