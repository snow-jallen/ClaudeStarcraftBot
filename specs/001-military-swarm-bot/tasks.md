# Tasks: Military Swarm Bot

**Input**: Design documents from `specs/001-military-swarm-bot/`
**Prerequisites**: plan.md (required), spec.md (required), data-model.md, contracts/, research.md, quickstart.md

**Tests**: Constitution specifies TDD. Unit tests will be created for decision logic; integration testing via manual game execution.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Shared project**: `Shared/` for bot logic
- **Web project**: `Web/` for UI (minimal changes needed)
- **Test project**: `Shared.Tests/` for unit tests

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and folder structure

- [x] T001 Create folder structure in Shared/ per plan.md: Managers/, Models/, Strategies/, Helpers/
- [x] T002 Create Shared.Tests project with xUnit: `dotnet new xunit -o Shared.Tests`
- [x] T003 Add Shared.Tests to solution and reference Shared project
- [x] T004 [P] Create IManager base interface in Shared/Managers/IManager.cs
- [x] T005 [P] Create enums file with WorkerTask, ArmyState, GamePhase in Shared/Models/Enums.cs
- [x] T006 [P] Create UnitExtensions helper class in Shared/Helpers/UnitExtensions.cs with IsMilitaryUnit(), IsWorker() methods

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

- [x] T007 Create GameState model in Shared/Models/GameState.cs with frame count, resources, supply tracking
- [x] T008 [P] Create BaseInfo model in Shared/Models/BaseInfo.cs with position, mineral patches, workers
- [x] T009 [P] Create configuration constants class in Shared/Config/BotConstants.cs
- [x] T010 Update MyStarcraftBot.cs to instantiate manager fields (null initially) and add Initialize pattern
- [x] T011 Create manager orchestration in MyStarcraftBot.OnFrame() calling Update() on each manager in order
- [x] T012 Add OnUnitComplete routing in MyStarcraftBot.cs to dispatch to appropriate manager
- [x] T013 Add OnUnitDestroy routing in MyStarcraftBot.cs to handle unit deaths

**Checkpoint**: Foundation ready - user story implementation can now begin

---

## Phase 3: User Story 1 - Efficient Resource Gathering (Priority: P1) 🎯 MVP

**Goal**: Workers automatically gather minerals and gas, new workers are trained, resource income is steady

**Independent Test**: Start a game and observe workers gathering resources, new workers being queued, and steady income

### Tests for User Story 1

- [x] T014 [P] [US1] Create EconomyManagerTests.cs in Shared.Tests/Managers/ with test stubs for AssignIdleWorker
- [x] T015 [P] [US1] Add test: TryQueueWorker_WhenBelowSaturation_ReturnsTrue in EconomyManagerTests.cs
- [x] T016 [P] [US1] Add test: AssignIdleWorker_WhenMineralsAvailable_AssignsToClosest in EconomyManagerTests.cs

### Implementation for User Story 1

- [x] T017 [P] [US1] Create WorkerAssignment model in Shared/Models/WorkerAssignment.cs
- [x] T018 [US1] Create IEconomyManager interface in Shared/Managers/IEconomyManager.cs per contracts
- [x] T019 [US1] Create EconomyManager class in Shared/Managers/EconomyManager.cs implementing IEconomyManager
- [x] T020 [US1] Implement Initialize() in EconomyManager.cs to detect initial workers and base
- [x] T021 [US1] Implement AssignIdleWorker() in EconomyManager.cs with closest mineral logic
- [x] T022 [US1] Implement TryQueueWorker() in EconomyManager.cs to train workers when below saturation
- [x] T023 [US1] Implement Update() in EconomyManager.cs to reassign idle workers and check saturation
- [x] T024 [US1] Implement gas worker assignment in EconomyManager.cs OnRefinereyComplete logic
- [x] T025 [US1] Implement BalanceWorkers() in EconomyManager.cs for expansion transfers
- [x] T026 [US1] Wire EconomyManager into MyStarcraftBot.cs OnStart() and OnFrame()
- [x] T027 [US1] Add debug drawing in EconomyManager.cs showing worker count and saturation

**Checkpoint**: Bot gathers resources efficiently and maintains worker production

---

## Phase 4: User Story 2 - Build Order Execution (Priority: P2)

**Goal**: Bot executes predefined build order based on supply triggers

**Independent Test**: Start a game and verify buildings/units are constructed in sequence at correct supply counts

### Tests for User Story 2

- [x] T028 [P] [US2] Create BuildOrderManagerTests.cs in Shared.Tests/Managers/
- [x] T029 [P] [US2] Add test: TryExecuteNextItem_WhenSupplyReached_StartsBuilding in BuildOrderManagerTests.cs
- [x] T030 [P] [US2] Create TerranBuildOrdersTests.cs in Shared.Tests/Strategies/ validating build order data

### Implementation for User Story 2

- [x] T031 [P] [US2] Create BuildOrderItem record in Shared/Models/BuildOrderItem.cs
- [x] T032 [P] [US2] Create BuildOrder class in Shared/Models/BuildOrder.cs with Items list and CurrentIndex
- [x] T033 [US2] Create TerranBuildOrders static class in Shared/Strategies/TerranBuildOrders.cs with OneRaxFE build
- [x] T034 [US2] Create IBuildOrderManager interface in Shared/Managers/IBuildOrderManager.cs per contracts
- [x] T035 [US2] Create BuildOrderManager class in Shared/Managers/BuildOrderManager.cs
- [x] T036 [US2] Implement SetBuildOrder() and Initialize() in BuildOrderManager.cs
- [x] T037 [US2] Implement TryExecuteNextItem() in BuildOrderManager.cs with supply trigger check
- [x] T038 [US2] Implement building placement logic in BuildOrderManager.cs using GetBuildLocation
- [x] T039 [US2] Implement TryBuildSupply() in BuildOrderManager.cs for supply block prevention
- [x] T040 [US2] Implement OnUnitCompleted() in BuildOrderManager.cs to advance build order index
- [x] T041 [US2] Wire BuildOrderManager into MyStarcraftBot.cs OnStart() and OnFrame()
- [x] T042 [US2] Add debug drawing in BuildOrderManager.cs showing current build order item

**Checkpoint**: Bot executes build order and avoids supply blocks

---

## Phase 5: User Story 3 - Choke Point Defense (Priority: P3)

**Goal**: Bot identifies choke points and positions defensive units there

**Independent Test**: Start a game and verify choke point is identified within 30 seconds, units move to defend it

### Tests for User Story 3

- [x] T043 [P] [US3] Create DefenseManagerTests.cs in Shared.Tests/Managers/
- [x] T044 [P] [US3] Create MapAnalyzerTests.cs in Shared.Tests/Helpers/

### Implementation for User Story 3

- [x] T045 [P] [US3] Create ChokePoint model in Shared/Models/ChokePoint.cs
- [x] T046 [US3] Create MapAnalyzer helper in Shared/Helpers/MapAnalyzer.cs with FindChokePoints()
- [x] T047 [US3] Implement simple choke detection in MapAnalyzer.cs using base positions
- [x] T048 [US3] Create IDefenseManager interface in Shared/Managers/IDefenseManager.cs per contracts
- [x] T049 [US3] Create DefenseManager class in Shared/Managers/DefenseManager.cs
- [x] T050 [US3] Implement AnalyzeMap() in DefenseManager.cs calling MapAnalyzer
- [x] T051 [US3] Implement AssignDefender() in DefenseManager.cs to move unit to choke
- [x] T052 [US3] Implement EngageThreats() in DefenseManager.cs to attack enemies at choke
- [x] T053 [US3] Implement Update() in DefenseManager.cs to maintain defensive positions
- [x] T054 [US3] Wire DefenseManager into MyStarcraftBot.cs OnStart() and OnFrame()
- [x] T055 [US3] Add debug drawing in DefenseManager.cs showing choke point positions

**Checkpoint**: Bot defends choke points and engages enemies automatically

---

## Phase 6: User Story 4 - Army Accumulation (Priority: P4)

**Goal**: Military units rally to staging area and wait for critical mass before attacking

**Independent Test**: Observe units gathering at rally point, not trickling to enemy

### Tests for User Story 4

- [x] T056 [P] [US4] Create ArmyManagerTests.cs in Shared.Tests/Managers/
- [x] T057 [P] [US4] Add test: AddUnit_IncreasesArmySupply in ArmyManagerTests.cs
- [x] T058 [P] [US4] Add test: TryLaunchAttack_WhenBelowThreshold_ReturnsFalse in ArmyManagerTests.cs

### Implementation for User Story 4

- [x] T059 [P] [US4] Create ArmyGroup model in Shared/Models/ArmyGroup.cs with state, units, positions
- [x] T060 [US4] Create IArmyManager interface in Shared/Managers/IArmyManager.cs per contracts
- [x] T061 [US4] Create ArmyManager class in Shared/Managers/ArmyManager.cs
- [x] T062 [US4] Implement Initialize() in ArmyManager.cs with staging position calculation
- [x] T063 [US4] Implement AddUnit() in ArmyManager.cs to track military units
- [x] T064 [US4] Implement RemoveUnit() in ArmyManager.cs for destroyed units
- [x] T065 [US4] Implement SetStagingPosition() and staging logic in ArmyManager.cs
- [x] T066 [US4] Implement TryLaunchAttack() in ArmyManager.cs with threshold check
- [x] T067 [US4] Implement Update() in ArmyManager.cs to rally units to staging area
- [x] T068 [US4] Wire ArmyManager AddUnit into MyStarcraftBot.OnUnitComplete() for military units
- [x] T069 [US4] Wire ArmyManager RemoveUnit into MyStarcraftBot.OnUnitDestroy()
- [x] T070 [US4] Add debug drawing in ArmyManager.cs showing army supply and threshold

**Checkpoint**: Bot accumulates forces before attacking

---

## Phase 7: User Story 5 - Coordinated Swarm Attack (Priority: P5)

**Goal**: Army moves as unified group and uses focus fire on enemies

**Independent Test**: Observe army moving together and focusing fire on single targets

### Implementation for User Story 5

- [x] T071 [US5] Implement CoordinateAttack() in ArmyManager.cs for unified army movement
- [x] T072 [US5] Implement FocusFire() in ArmyManager.cs targeting lowest HP enemy
- [x] T073 [US5] Implement attack state machine transitions in ArmyManager.cs (Staging → Attacking → Regrouping)
- [x] T074 [US5] Implement enemy base targeting in ArmyManager.cs using Game.GetStartLocations()
- [x] T075 [US5] Add army cohesion check in ArmyManager.cs to keep units together
- [x] T076 [US5] Add debug drawing for attack state and target in ArmyManager.cs

**Checkpoint**: Bot executes coordinated swarm attacks with focus fire

---

## Phase 8: User Story 6 - Military Upgrades (Priority: P6)

**Goal**: Bot researches upgrades when resources allow, prioritizing weapons over armor

**Independent Test**: Observe upgrade research starting when resources are abundant

### Tests for User Story 6

- [x] T077 [P] [US6] Create UpgradeManagerTests.cs in Shared.Tests/Managers/
- [x] T078 [P] [US6] Add test: GetNextPriorityUpgrade_ReturnsWeaponsFirst in UpgradeManagerTests.cs

### Implementation for User Story 6

- [x] T079 [P] [US6] Create UpgradeInfo model in Shared/Models/UpgradeInfo.cs
- [x] T080 [US6] Create IUpgradeManager interface in Shared/Managers/IUpgradeManager.cs per contracts
- [x] T081 [US6] Create UpgradeManager class in Shared/Managers/UpgradeManager.cs
- [x] T082 [US6] Implement SetPriorities() in UpgradeManager.cs with weapon > armor order
- [x] T083 [US6] Implement TryQueueUpgrade() in UpgradeManager.cs checking resources and prerequisites
- [x] T084 [US6] Implement GetNextPriorityUpgrade() in UpgradeManager.cs
- [x] T085 [US6] Implement Update() in UpgradeManager.cs to queue upgrades when affordable
- [x] T086 [US6] Wire UpgradeManager into MyStarcraftBot.cs OnStart() and OnFrame()
- [x] T087 [US6] Add debug drawing in UpgradeManager.cs showing current upgrade research

**Checkpoint**: Bot researches upgrades according to priority

---

## Phase 9: Polish & Cross-Cutting Concerns

**Purpose**: Final integration, cleanup, and validation

- [x] T088 [P] Add comprehensive debug HUD in MyStarcraftBot.OnFrame() consolidating all manager status
- [x] T089 [P] Add XML documentation comments to all public interfaces
- [x] T090 Run all unit tests and fix any failures: `dotnet test Shared.Tests`
- [ ] T091 Manual integration test: Play full game against Easy AI and verify all user stories
- [ ] T092 Manual integration test: Verify bot defeats default AI within 15 minutes (SC-005)
- [x] T093 Code cleanup: Remove unused code, ensure consistent formatting with `dotnet format`
- [ ] T094 Verify quickstart.md instructions work for new setup

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Story 1 (Phase 3)**: Depends on Foundational - MVP, implement first
- **User Story 2 (Phase 4)**: Depends on Foundational + uses EconomyManager.RequestBuilder()
- **User Story 3 (Phase 5)**: Depends on Foundational
- **User Story 4 (Phase 6)**: Depends on Foundational
- **User Story 5 (Phase 7)**: Depends on User Story 4 (extends ArmyManager)
- **User Story 6 (Phase 8)**: Depends on Foundational
- **Polish (Phase 9)**: Depends on all user stories being complete

### User Story Dependencies

```
Phase 1 (Setup)
    ↓
Phase 2 (Foundational)
    ↓
    ├─→ Phase 3 (US1: Economy) ─────────────────────────┐
    ├─→ Phase 4 (US2: Build Order) ← uses Economy ──────┤
    ├─→ Phase 5 (US3: Defense) ─────────────────────────┤
    ├─→ Phase 6 (US4: Army Accumulation) ───────────────┼─→ Phase 9 (Polish)
    │       ↓                                           │
    │   Phase 7 (US5: Swarm Attack) ← extends US4 ──────┤
    └─→ Phase 8 (US6: Upgrades) ────────────────────────┘
```

### Parallel Opportunities

- **Phase 1**: T004, T005, T006 can run in parallel
- **Phase 2**: T008, T009 can run in parallel
- **Phase 3**: T014, T015, T016 (tests) can run in parallel; T017 can run parallel with interface creation
- **Phase 4**: T028, T029, T030 (tests) can run in parallel; T031, T032 can run in parallel
- **Phase 5**: T043, T044 (tests) can run in parallel; T045 before T046
- **Phase 6**: T056, T057, T058 (tests) can run in parallel; T059 before T060
- **Phase 8**: T077, T078 (tests) can run in parallel; T079 before T080

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational
3. Complete Phase 3: User Story 1 (Economy)
4. **STOP and VALIDATE**: Start a game, verify workers gather and produce
5. Demo MVP if ready

### Incremental Delivery

1. Setup + Foundational → Foundation ready
2. Add US1 (Economy) → Test independently → **MVP!**
3. Add US2 (Build Order) → Test independently → Bot builds structures
4. Add US3 (Defense) → Test independently → Bot defends base
5. Add US4 + US5 (Army) → Test independently → Bot attacks
6. Add US6 (Upgrades) → Test independently → Bot researches

### Suggested Order for Single Developer

1. Phase 1 → Phase 2 → Phase 3 (MVP)
2. Phase 4 (need buildings for army)
3. Phase 6 → Phase 7 (army before attack)
4. Phase 5 (defense can come after attack)
5. Phase 8 (upgrades last)
6. Phase 9 (polish)

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- BWAPI types (Unit, Game, Position) come from BWAPI.NET library
- Use debug drawing (Game.DrawTextScreen) extensively for testing
