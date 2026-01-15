# Feature Specification: Military Swarm Bot

**Feature Branch**: `001-military-swarm-bot`
**Created**: 2026-01-15
**Status**: Draft
**Input**: User description: "Build a starcraft bot that optimizes for efficiently building and upgrading a military, and destroying all the other players. Make sure you are gathering enough resources to build quickly. Look online for recommendations on how to set your build order. Don't attack players in a stream of units, bunch up nearby and swarm them all at once to overwhelm them. Identify choke points on the map and set up defensive positions there to keep enemies away from your base."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Efficient Resource Gathering (Priority: P1)

The bot continuously harvests minerals and gas to sustain military production. Workers are assigned to optimal mineral patches and refineries, ensuring the economy can support rapid unit creation without resource bottlenecks.

**Why this priority**: Without a functioning economy, no military can be built. Resource gathering is the foundation that enables all other bot behaviors.

**Independent Test**: Can be fully tested by starting a game and observing that workers automatically gather resources, new workers are trained, and resource income remains steady. Delivers value by establishing economic foundation.

**Acceptance Scenarios**:

1. **Given** the game has just started, **When** the first frame executes, **Then** all idle workers begin gathering minerals within 2 seconds
2. **Given** workers are gathering, **When** a refinery completes, **Then** 3 workers are reassigned to gas collection within 5 seconds
3. **Given** the main base has 16+ workers on minerals, **When** an expansion command center completes, **Then** excess workers transfer to the new base automatically
4. **Given** resources are available, **When** worker count drops below optimal (2 per mineral patch + 3 per refinery), **Then** new workers are queued for production

---

### User Story 2 - Build Order Execution (Priority: P2)

The bot follows a predefined build order sequence to efficiently construct buildings and train units in optimal timing windows. The build order adapts based on game phase (early, mid, late) and available resources.

**Why this priority**: A well-executed build order maximizes early-game efficiency and sets up the military infrastructure needed for later attacks.

**Independent Test**: Can be fully tested by running a game and verifying that buildings and units are constructed in the specified sequence at appropriate supply counts. Delivers value by establishing military production capability.

**Acceptance Scenarios**:

1. **Given** the game starts, **When** supply reaches the first build order milestone, **Then** the specified building construction begins
2. **Given** a building is under construction, **When** it completes, **Then** the next item in the build order is initiated without delay
3. **Given** insufficient resources for the next build order item, **When** resources become available, **Then** construction resumes immediately
4. **Given** the build order specifies a unit, **When** the production building is available, **Then** unit training begins

---

### User Story 3 - Choke Point Defense (Priority: P3)

The bot identifies natural choke points on the map and establishes defensive positions there. Defensive structures and units are positioned to protect the main base and expansions from enemy incursions.

**Why this priority**: Defense enables economic growth without interruption and provides safety while accumulating forces for attacks.

**Independent Test**: Can be fully tested by observing that the bot identifies narrow passages near the base and positions defensive units/structures at those locations. Delivers value by protecting economic operations.

**Acceptance Scenarios**:

1. **Given** the game starts, **When** map analysis completes, **Then** at least one choke point is identified within 30 seconds
2. **Given** a choke point is identified, **When** defensive units are available, **Then** units move to defend the choke point
3. **Given** defensive structures are part of the build order, **When** construction is possible, **Then** structures are placed at or near choke points
4. **Given** enemy units approach the choke point, **When** they enter weapon range, **Then** defensive units engage automatically

---

### User Story 4 - Army Accumulation (Priority: P4)

The bot accumulates military units at a staging area near the base rather than sending them individually toward enemies. Units gather until a critical mass is reached before launching coordinated attacks.

**Why this priority**: Attacking with grouped forces overwhelms opponents more effectively than trickling units one at a time.

**Independent Test**: Can be fully tested by observing that newly produced units move to a rally point and wait there until sufficient forces accumulate. Delivers value by enabling effective coordinated attacks.

**Acceptance Scenarios**:

1. **Given** military units are produced, **When** they complete training, **Then** they move to a designated staging area
2. **Given** units are at the staging area, **When** army size is below the attack threshold, **Then** units remain at staging area
3. **Given** army size reaches the attack threshold, **When** no attack is in progress, **Then** the accumulated army moves as a group toward the target
4. **Given** units are moving to attack, **When** new units finish training, **Then** new units join the staging area (not the active attack)

---

### User Story 5 - Coordinated Swarm Attack (Priority: P5)

The bot executes attacks by moving the entire accumulated army as a unified force. Units advance together, engage enemies simultaneously, and focus fire on targets to maximize damage output.

**Why this priority**: Coordinated attacks are more effective than uncoordinated ones, but require all previous systems (economy, build order, army accumulation) to function.

**Independent Test**: Can be fully tested by observing an accumulated army move together toward enemy positions and engage as a group. Delivers value by destroying enemy forces efficiently.

**Acceptance Scenarios**:

1. **Given** the attack threshold is met, **When** an attack is initiated, **Then** all accumulated units move toward the enemy together
2. **Given** the army is advancing, **When** enemy units are encountered, **Then** all friendly units engage simultaneously
3. **Given** combat is occurring, **When** multiple enemies are present, **Then** units focus fire on one target at a time until it is destroyed
4. **Given** all enemies in an area are destroyed, **When** the enemy base location is known, **Then** the army continues toward enemy structures

---

### User Story 6 - Military Upgrades (Priority: P6)

The bot researches military upgrades (weapons, armor, abilities) as resources allow to improve the effectiveness of combat units over time.

**Why this priority**: Upgrades multiply the effectiveness of existing units but are only valuable after a functioning military is established.

**Independent Test**: Can be fully tested by observing that upgrade research begins when prerequisites are met and resources are available. Delivers value by improving combat unit effectiveness.

**Acceptance Scenarios**:

1. **Given** upgrade prerequisites are met, **When** resources exceed a threshold, **Then** upgrade research begins
2. **Given** an upgrade is researching, **When** it completes, **Then** the next priority upgrade begins
3. **Given** multiple upgrades are available, **When** choosing which to research, **Then** weapon upgrades are prioritized over armor upgrades

---

### Edge Cases

- What happens when the bot is supply blocked? The bot MUST detect supply cap approaching and preemptively build supply structures.
- How does the system handle worker deaths from harassment? The bot MUST detect reduced worker count and produce replacements.
- What happens when the choke point is overrun? The bot MUST fall back to secondary defensive positions or the main base.
- How does the bot handle multiple enemy players? The bot MUST track all enemy players and prioritize the closest or weakest threat.
- What happens when resources at the main base are depleted? The bot MUST expand to new resource locations proactively.
- How does the bot handle being rushed early? The bot MUST detect early aggression and shift to defensive unit production.

## Requirements *(mandatory)*

### Functional Requirements

#### Economy Management
- **FR-001**: Bot MUST assign idle workers to gather resources within 2 seconds of game start or worker creation
- **FR-002**: Bot MUST distribute workers across mineral patches to maximize gathering efficiency (approximately 2 workers per patch)
- **FR-003**: Bot MUST assign 3 workers to each refinery once gas collection begins
- **FR-004**: Bot MUST continuously produce workers until optimal saturation is reached (16 per mineral line, 3 per refinery)
- **FR-005**: Bot MUST transfer workers to new expansions when main base is oversaturated

#### Build Order System
- **FR-006**: Bot MUST execute a configurable build order sequence based on supply count milestones
- **FR-007**: Bot MUST pause build order execution when resources are insufficient and resume when available
- **FR-008**: Bot MUST track construction progress and initiate the next build order item upon completion
- **FR-009**: Bot MUST preemptively build supply structures to avoid supply blocks (building when within 4 of cap)

#### Map Analysis and Defense
- **FR-010**: Bot MUST analyze the map to identify choke points (narrow passages) near the main base
- **FR-011**: Bot MUST position defensive units at identified choke points
- **FR-012**: Bot MUST place defensive structures at strategic locations when specified in build order
- **FR-013**: Bot MUST automatically engage enemies that enter defensive perimeter range

#### Army Management
- **FR-014**: Bot MUST rally newly produced military units to a designated staging area
- **FR-015**: Bot MUST accumulate units at staging area until army size meets attack threshold
- **FR-016**: Bot MUST track current army supply and compare against attack threshold
- **FR-017**: Bot MUST prevent units from trickling toward enemies individually

#### Attack Coordination
- **FR-018**: Bot MUST move accumulated army as a unified group when attack threshold is reached
- **FR-019**: Bot MUST coordinate unit movement to keep army together during advance
- **FR-020**: Bot MUST implement focus fire targeting (all units attack single target until destroyed)
- **FR-021**: Bot MUST continue attacking toward enemy base after destroying encountered enemies

#### Upgrades
- **FR-022**: Bot MUST research available upgrades when resources exceed military production needs
- **FR-023**: Bot MUST prioritize weapon upgrades over armor upgrades
- **FR-024**: Bot MUST ensure upgrade prerequisites are met before attempting research

### Key Entities

- **Worker**: Resource-gathering unit; attributes include current task (idle, minerals, gas), assigned resource patch/refinery
- **Building**: Structures for production, research, or defense; attributes include type, completion status, current production queue
- **Military Unit**: Combat units; attributes include type, health, current order, assigned group (staging/attacking)
- **Resource Patch**: Mineral field or vespene geyser; attributes include remaining resources, assigned workers
- **Choke Point**: Narrow map passage; attributes include location, width, nearby defensive positions
- **Build Order**: Sequence of construction/training actions; attributes include supply trigger, item type, completion status
- **Army Group**: Collection of military units; attributes include unit list, current state (staging/attacking), target location

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Bot maintains continuous worker production until reaching 60+ workers across all bases
- **SC-002**: Bot executes at least 90% of build order items within 10 seconds of resource availability
- **SC-003**: Bot identifies at least one choke point within 30 seconds of game start
- **SC-004**: Bot accumulates minimum 20 supply worth of military units before initiating first attack
- **SC-005**: Bot defeats the default StarCraft AI opponent within 15 minutes on standard maps
- **SC-006**: Bot maintains army cohesion during attacks (units stay within screen width of each other)
- **SC-007**: Bot researches at least 2 weapon upgrades before the 12-minute mark when uncontested
- **SC-008**: Bot never sends fewer than 5 military units in a single attack wave
- **SC-009**: Bot recovers from early harassment (worker losses) by replacing workers within 60 seconds
- **SC-010**: Bot expands to at least one additional resource location by the 8-minute mark

## Assumptions

- The bot will play as a single race (Terran is assumed based on project context and beginner-friendliness, but the architecture should accommodate race changes)
- Build orders will be predefined and configurable, not dynamically generated
- Map analysis will use BWAPI terrain analysis capabilities or compatible libraries
- The default attack threshold will be approximately 40 supply of military units (configurable)
- Focus fire targeting will prioritize high-threat or low-health units
- The bot will play 1v1 matches primarily, with multi-player support as a secondary consideration

## Research References

Build order and strategy concepts informed by:
- [Liquipedia StarCraft Build Order Guide](https://liquipedia.net/starcraft/Build_order)
- [Liquipedia Terran Strategy](https://liquipedia.net/starcraft/Terran_Strategy)
- [BWAPI Documentation](https://bwapi.github.io/)
- [StarCraft AI Community](https://www.starcraftai.com/)
